// Documents.cs -- plain text out of the files the converter opens, with nothing but .NET
// Framework and Windows (author, 2026-12-29): plain text (txt, md, ini, scripts: anything not
// listed below), docx, odt, rtf (the Windows RichEdit control), htm and html, epub.
// Paragraphs become line breaks, so the voice pauses where the reader would.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;

namespace EspeakDs9
{
    static class Documents
    {
        public static string Read(string path)
        {
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".docx": return Docx(path);
                case ".odt": return Odt(path);
                case ".rtf": return Rtf(File.ReadAllBytes(path));
                case ".htm": case ".html": case ".xhtml": return Html(Decode(File.ReadAllBytes(path)));
                case ".epub": return Epub(path);
                default: return Decode(File.ReadAllBytes(path));
            }
        }

        /// <summary>Text from bytes: a BOM decides, then strict UTF-8, then the Windows ANSI code page.</summary>
        public static string Decode(byte[] b)
        {
            if (b.Length >= 3 && b[0] == 0xEF && b[1] == 0xBB && b[2] == 0xBF) return Encoding.UTF8.GetString(b, 3, b.Length - 3);
            if (b.Length >= 2 && b[0] == 0xFF && b[1] == 0xFE) return Encoding.Unicode.GetString(b, 2, b.Length - 2);
            if (b.Length >= 2 && b[0] == 0xFE && b[1] == 0xFF) return Encoding.BigEndianUnicode.GetString(b, 2, b.Length - 2);
            try { return new UTF8Encoding(false, true).GetString(b); }
            catch (DecoderFallbackException) { return Encoding.Default.GetString(b); }
        }

        // ---------- docx and odt: XML in a zip ----------

        static string Docx(string path)
        {
            using (ZipArchive z = new ZipArchive(File.OpenRead(path), ZipArchiveMode.Read))
            {
                ZipArchiveEntry e = z.GetEntry("word/document.xml");
                if (e == null) return "";
                using (Stream s = e.Open()) return WordXml(s);
            }
        }

        static string WordXml(Stream s)
        {
            const string ns = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
            var sb = new StringBuilder();
            using (XmlReader r = XmlReader.Create(s, new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore }))
            {
                while (r.Read())
                {
                    if (r.NamespaceURI != ns) continue;
                    if (r.NodeType == XmlNodeType.Element)
                    {
                        if (r.LocalName == "t" && !r.IsEmptyElement) sb.Append(r.ReadElementContentAsString());
                        else if (r.LocalName == "tab") sb.Append('\t');
                        else if (r.LocalName == "br" || r.LocalName == "cr") sb.Append("\r\n");
                    }
                    else if (r.NodeType == XmlNodeType.EndElement && r.LocalName == "p") sb.Append("\r\n");
                }
            }
            return sb.ToString();
        }

        static string Odt(string path)
        {
            const string ns = "urn:oasis:names:tc:opendocument:xmlns:text:1.0";
            var sb = new StringBuilder();
            using (ZipArchive z = new ZipArchive(File.OpenRead(path), ZipArchiveMode.Read))
            {
                ZipArchiveEntry e = z.GetEntry("content.xml");
                if (e == null) return "";
                using (Stream s = e.Open())
                using (XmlReader r = XmlReader.Create(s, new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore }))
                {
                    bool inBody = false;
                    while (r.Read())
                    {
                        if (r.NodeType == XmlNodeType.Element && r.LocalName == "body") inBody = true;
                        if (!inBody) continue;
                        if (r.NodeType == XmlNodeType.Text || r.NodeType == XmlNodeType.SignificantWhitespace) sb.Append(r.Value);
                        else if (r.NodeType == XmlNodeType.Element && r.NamespaceURI == ns)
                        {
                            if (r.LocalName == "s") { int c; sb.Append(' ', int.TryParse(r.GetAttribute("c", ns), out c) ? c : 1); }
                            else if (r.LocalName == "tab") sb.Append('\t');
                            else if (r.LocalName == "line-break") sb.Append("\r\n");
                            else if ((r.LocalName == "p" || r.LocalName == "h") && r.IsEmptyElement) sb.Append("\r\n");
                        }
                        else if (r.NodeType == XmlNodeType.EndElement && r.NamespaceURI == ns && (r.LocalName == "p" || r.LocalName == "h")) sb.Append("\r\n");
                    }
                }
            }
            return sb.ToString();
        }

        // ---------- rtf: the Windows RichEdit control reads it ----------

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr LoadLibrary(string f);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr CreateWindowEx(uint ex, string cls, string name, uint style, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr inst, IntPtr param);
        [StructLayout(LayoutKind.Sequential)] struct SETTEXTEX { public uint flags, codepage; }
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, uint msg, ref SETTEXTEX w, byte[] l);
        [StructLayout(LayoutKind.Sequential)] struct GETTEXTLENGTHEX { public uint flags, codepage; }
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, uint msg, ref GETTEXTLENGTHEX w, IntPtr l);

        static string Rtf(byte[] rtf)
        {
            LoadLibrary("msftedit.dll");
            IntPtr h = CreateWindowEx(0, "RICHEDIT50W", "", 0x4 /* ES_MULTILINE */, 0, 0, 0, 0, (IntPtr)(-3) /* HWND_MESSAGE */, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
            if (h == IntPtr.Zero) throw new InvalidOperationException("RichEdit");
            try
            {
                W.SendMessage(h, 0x435 /* EM_EXLIMITTEXT */, IntPtr.Zero, (IntPtr)int.MaxValue);
                byte[] z = new byte[rtf.Length + 1];
                Array.Copy(rtf, z, rtf.Length);
                var st = new SETTEXTEX { flags = 0, codepage = 0 /* CP_ACP: RTF is 7-bit */ };
                SendMessage(h, 0x461 /* EM_SETTEXTEX */, ref st, z);
                var gl = new GETTEXTLENGTHEX { flags = 1 /* GTL_USECRLF */, codepage = 1200 };
                int n = (int)SendMessage(h, 0x45F /* EM_GETTEXTLENGTHEX */, ref gl, IntPtr.Zero);
                return W.GetText(h).Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", "\r\n");
            }
            finally { W.DestroyWindow(h); }
        }

        // ---------- html and epub ----------

        static readonly Regex dropped = new Regex(@"<(script|style|head|title)\b[^>]*>.*?</\1\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);
        static readonly Regex block = new Regex(@"<\s*/?\s*(p|div|br|h[1-6]|li|tr|td|th|dt|dd|blockquote|pre|section|article|hr|table|ul|ol)\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        static readonly Regex tag = new Regex(@"<[^>]*>", RegexOptions.Compiled);
        static readonly Regex comment = new Regex(@"<!--.*?-->", RegexOptions.Singleline | RegexOptions.Compiled);
        static readonly Regex spaces = new Regex(@"[ \t\f\v ]+", RegexOptions.Compiled);

        static string Html(string html)
        {
            string s = comment.Replace(html, " ");
            s = dropped.Replace(s, " ");
            s = s.Replace("\r", " ").Replace("\n", " ");
            s = block.Replace(s, "\n");
            s = tag.Replace(s, "");
            s = WebUtility.HtmlDecode(s);
            var sb = new StringBuilder();
            foreach (string line in s.Split('\n'))
            {
                string t = spaces.Replace(line, " ").Trim();
                if (t.Length > 0) sb.Append(t).Append("\r\n");
            }
            return sb.ToString();
        }

        static string Epub(string path)
        {
            var sb = new StringBuilder();
            using (ZipArchive z = new ZipArchive(File.OpenRead(path), ZipArchiveMode.Read))
            {
                string opf = null;
                ZipArchiveEntry c = z.GetEntry("META-INF/container.xml");
                if (c != null)
                {
                    var d = new XmlDocument();
                    using (Stream s = c.Open()) d.Load(s);
                    foreach (XmlElement e in d.GetElementsByTagName("rootfile")) { opf = e.GetAttribute("full-path"); break; }
                }
                if (string.IsNullOrEmpty(opf)) return "";
                ZipArchiveEntry oe = z.GetEntry(opf);
                if (oe == null) return "";
                var od = new XmlDocument();
                using (Stream s = oe.Open()) od.Load(s);
                string dir = opf.Contains("/") ? opf.Substring(0, opf.LastIndexOf('/') + 1) : "";
                var items = new Dictionary<string, string>();
                foreach (XmlElement e in od.GetElementsByTagName("item")) items[e.GetAttribute("id")] = e.GetAttribute("href");
                foreach (XmlElement e in od.GetElementsByTagName("itemref"))
                {
                    string href;
                    if (!items.TryGetValue(e.GetAttribute("idref"), out href)) continue;
                    string name = Normalize(dir + Uri.UnescapeDataString(href.Split('#')[0]));
                    ZipArchiveEntry ch = z.GetEntry(name);
                    if (ch == null) continue;
                    using (Stream s = ch.Open())
                    using (var ms = new MemoryStream())
                    {
                        s.CopyTo(ms);
                        sb.Append(Html(Decode(ms.ToArray())));
                    }
                }
            }
            return sb.ToString();
        }

        /// <summary>a/b/../c -> a/c, as zip entry names are written.</summary>
        static string Normalize(string p)
        {
            var parts = new List<string>();
            foreach (string s in p.Split('/'))
            {
                if (s == "..") { if (parts.Count > 0) parts.RemoveAt(parts.Count - 1); }
                else if (s != "." && s.Length > 0) parts.Add(s);
            }
            return string.Join("/", parts.ToArray());
        }
    }
}
