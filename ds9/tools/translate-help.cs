// translate-help.cs -- translates the help and What's New (ds9\help\help-en.html, whatsnew-en.html)
// into the languages of the settings program's interface through Gemini, with the key the author
// keeps in Nemoviz Book Reader (as translate-ui.cs). English is the source: the model copied the
// Croatian when it saw it. Every language also gets its interface words (from <tag>.lang), so the
// help names the buttons and tabs as the program shows them. An answer is accepted only with the
// same HTML tags in the same order.
// Build: csc -nologo -platform:x64 -r:System.Web.Extensions.dll -out:translate-help.exe translate-help.cs
// Run:   translate-help.exe <help folder> <jezici folder> <Book Reader exe> [tag ...]
//        (no tags: every <tag>.lang except en, hr, sr-Latn, sr-Cyrl; an existing file is skipped)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

class TranslateHelp
{
    const string Endpoint = "https://generativelanguage.googleapis.com/v1beta/models/";
    const string Model = "gemini-3.1-flash-lite";
    static string apiKey;

    const string System1 =
        "You translate the help of a small Windows program, \"eSpeak DS9\": a text-to-speech voice used by blind people with "
      + "screen readers (JAWS, NVDA). Translate the HTML document from English into {LANG}.\n"
      + "Rules:\n"
      + "- Reply with the whole HTML document and nothing else: no notes, no code fences.\n"
      + "- Keep every HTML tag and attribute exactly as it is, in the same order; translate only the text between tags. "
      + "Keep entities such as &amp; and &gt; as they are.\n"
      + "- Do not translate: Espeak DS9, eSpeak, Espeak NG, Speak, Nemoguća vizija, Jonathan Duddington, Reece H. Dunn, GitHub, "
      + "Microsoft, Windows, MS Windows, SAPI 5, SAPI 5X, SAPI 5X 64, Speech API, JAWS, JAWS for Windows, NVDA, CLDR, Unicode, "
      + "PCM, wav, mp3, txt, docx, odt, rtf, html, epub, kbps, MB, PC, Michael, or quoted voice names such as \"eSpeak DS9 en + Michael\" "
      + "(but use the code of {LANG} instead of en in that example, {CODE}).\n"
      + "- Star Trek: use the usual {LANG} name of the series.\n"
      + "- Names of the program's tabs, buttons and boxes: use exactly the {LANG} words from the interface list below (without &). "
      + "Names in NVDA and JAWS: the words those programs use in {LANG}, if you know them; otherwise translate plainly.\n"
      + "- Speak to the reader as a group, in a relaxed, simple tone, as a Windows help text does in {LANG}.\n"
      + "- Keep examples of spoken words (in quotation marks) translated naturally into {LANG}.\n"
      + "Interface words (English = {LANG}):\n{GLOSSARY}";

    static int Main(string[] a)
    {
        if (a.Length < 3) { Console.WriteLine("translate-help <help> <jezici> <Book Reader exe> [tag ...]"); return 2; }
        string help = a[0], jezici = a[1];
        apiKey = Key(a[2], "gemini");
        if (string.IsNullOrEmpty(apiKey)) { Console.WriteLine("nema Gemini kljuca"); return 1; }
        var skip = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "en", "hr", "sr-Latn", "sr-Cyrl" };
        var tags = a.Length > 3 ? a.Skip(3).ToList()
            : Directory.GetFiles(jezici, "*.lang").Select(Path.GetFileNameWithoutExtension).Where(t => !skip.Contains(t)).ToList();
        var en = ReadLang(Path.Combine(jezici, "en.lang"));
        var jobs = new List<Tuple<string, string>>();
        foreach (string t in tags) foreach (string doc in new[] { "help", "whatsnew" })
            if (!File.Exists(Path.Combine(help, doc + "-" + t + ".html"))) jobs.Add(Tuple.Create(t, doc));
        int failed = 0;
        Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = 6 }, job =>
        {
            string tag = job.Item1, doc = job.Item2;
            string langFile = Path.Combine(jezici, tag + ".lang");
            string name = LangName(langFile);
            var tr = ReadLang(langFile);
            var gl = new StringBuilder();
            foreach (var kv in en)
            {
                string e = Plain(kv.Value), t;
                if (e.Length == 0 || e.Length > 40 || !tr.TryGetValue(kv.Key, out t)) continue;
                gl.Append(e).Append(" = ").Append(Plain(t)).Append('\n');
            }
            string src = File.ReadAllText(Path.Combine(help, doc + "-en.html"), Encoding.UTF8);
            string sys = System1.Replace("{LANG}", name).Replace("{CODE}", tag.Split('-')[0]).Replace("{GLOSSARY}", gl.ToString());
            string why = null;
            for (int attempt = 1; attempt <= 3; attempt++)
            {
                try
                {
                    string got = Ask(sys, src).Trim();
                    got = Regex.Replace(got, @"^```[a-z]*\s*|\s*```$", "");
                    got = Regex.Replace(got, "<html lang=\"[^\"]*\">", "<html lang=\"en\">");   // the model sets it itself
                    why = SameTags(src, got);
                    if (why == null)
                    {
                        got = got.Replace("<html lang=\"en\">", "<html lang=\"" + tag + "\">");
                        File.WriteAllText(Path.Combine(help, doc + "-" + tag + ".html"), got + "\n", new UTF8Encoding(false));
                        lock (jobs) Console.WriteLine(doc + "-" + tag + " ok");
                        return;
                    }
                }
                catch (Exception e) { why = e.Message; }
            }
            lock (jobs) { failed++; Console.WriteLine(doc + "-" + tag + " NIJE: " + why); }
        });
        Console.WriteLine("gotovo, neuspjelih " + failed);
        return failed == 0 ? 0 : 1;
    }

    static string Plain(string s) { return Regex.Replace(s.Replace("&&", "\u0001"), @"\s*\(&\w\)|&", "").Replace("\u0001", "&").Trim(); }

    static string LangName(string file)
    {
        foreach (string r in File.ReadAllLines(file, Encoding.UTF8))
        {
            var m = Regex.Match(r, @"^# eSpeak DS9 settings, (.+?)\. ");
            if (m.Success) return m.Groups[1].Value;
        }
        return Path.GetFileNameWithoutExtension(file);
    }

    static Dictionary<string, string> ReadLang(string file)
    {
        var d = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string line in File.ReadAllLines(file, Encoding.UTF8))
        {
            string r = line.TrimEnd();
            if (r.Length == 0 || r[0] == '#') continue;
            int j = r.IndexOf('=');
            if (j > 0) d[r.Substring(0, j).Trim()] = r.Substring(j + 1).Trim();
        }
        return d;
    }

    /// <summary>null when both documents have the same tags (names and attributes) in the same order.</summary>
    static string SameTags(string src, string got)
    {
        var x = Regex.Matches(src, @"<[^>]+>").Cast<Match>().Select(m => m.Value).ToList();
        var y = Regex.Matches(got, @"<[^>]+>").Cast<Match>().Select(m => m.Value).ToList();
        if (x.Count != y.Count) return "oznaka " + y.Count + " umjesto " + x.Count;
        for (int i = 0; i < x.Count; i++) if (x[i] != y[i]) return "oznaka " + y[i] + " umjesto " + x[i];
        return null;
    }

    static string Ask(string sys, string text)
    {
        var sb = new StringBuilder();
        sb.Append("{\"systemInstruction\":{\"parts\":[{\"text\":").Append(JsonStr(sys)).Append("}]},");
        sb.Append("\"contents\":[{\"role\":\"user\",\"parts\":[{\"text\":").Append(JsonStr(text)).Append("}]}],");
        sb.Append("\"generationConfig\":{\"temperature\":0.2,\"maxOutputTokens\":32768}}");
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        byte[] body = Encoding.UTF8.GetBytes(sb.ToString());
        for (int attempt = 1; ; attempt++)
        {
            var req = (HttpWebRequest)WebRequest.Create(Endpoint + Model + ":generateContent");
            req.Method = "POST";
            req.ContentType = "application/json";
            req.Headers["x-goog-api-key"] = apiKey;
            req.Timeout = 300000;
            req.ContentLength = body.Length;
            try
            {
                using (var s = req.GetRequestStream()) s.Write(body, 0, body.Length);
                string json;
                using (var r = (HttpWebResponse)req.GetResponse())
                using (var rd = new StreamReader(r.GetResponseStream(), Encoding.UTF8)) json = rd.ReadToEnd();
                var ser = new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                var d = ser.DeserializeObject(json) as Dictionary<string, object>;
                var cands = d != null && d.ContainsKey("candidates") ? d["candidates"] as object[] : null;
                if (cands == null || cands.Length == 0) throw new Exception("nema odgovora");
                var content = ((Dictionary<string, object>)cands[0])["content"] as Dictionary<string, object>;
                var parts = content["parts"] as object[];
                return string.Concat(parts.Select(p => (string)((Dictionary<string, object>)p)["text"]));
            }
            catch (WebException e)
            {
                var hr = e.Response as HttpWebResponse;
                int code = hr == null ? 0 : (int)hr.StatusCode;
                if ((code == 429 || code == 503 || code == 500 || code == 0) && attempt < 5) { Thread.Sleep(8000 * attempt); continue; }
                throw new Exception("HTTP " + code + " " + e.Message);
            }
        }
    }

    static string JsonStr(string s)
    {
        var sb = new StringBuilder("\"");
        foreach (char c in s)
        {
            if (c == '"') sb.Append("\\\""); else if (c == '\\') sb.Append("\\\\");
            else if (c == '\n') sb.Append("\\n"); else if (c == '\r') sb.Append("\\r"); else if (c == '\t') sb.Append("\\t");
            else if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
            else sb.Append(c);
        }
        return sb.Append('"').ToString();
    }

    static string Key(string exe, string engineId)
    {
        var app = Assembly.LoadFrom(exe);
        Type tk = app.GetTypes().First(x => x.Name == "TranslationKeys");
        return (string)tk.GetMethod("Get", BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { engineId });
    }
}
