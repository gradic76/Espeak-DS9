// Info.cs -- the Help menu: Help (F1), What's New and About. Help and What's New are HTML files
// (help*-<language>.html, written by the author, translated) opened in the default browser.
using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;

[assembly: AssemblyVersion("2.0.0.0")]
[assembly: AssemblyTitle("eSpeak DS9")]
[assembly: AssemblyProduct("eSpeak DS9")]

namespace EspeakDs9
{
    static class Info
    {
        public static string Version
        {
            get { Version v = Assembly.GetExecutingAssembly().GetName().Version; return v.Major + "." + v.Minor + "." + v.Build; }
        }

        public static void Help(IntPtr owner)
        {
            if (!Open("help")) W.MessageBox(owner, L.T("Pomoć je u pripremi."), Program.Title, W.MB_OK | W.MB_ICONINFORMATION);
        }

        public static void WhatsNew(IntPtr owner)
        {
            if (!Open("whatsnew")) W.MessageBox(owner, L.T("Popis novosti je u pripremi."), Program.Title, W.MB_OK | W.MB_ICONINFORMATION);
        }

        /// <summary>Opens help\&lt;doc&gt;-&lt;language&gt;.html (the interface language, else English, else
        /// Croatian) in the default browser.</summary>
        static bool Open(string doc)
        {
            string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "help");
            foreach (string tag in new[] { L.Current, "en", "hr" })
            {
                string f = Path.Combine(dir, doc + "-" + tag + ".html");
                if (!File.Exists(f)) continue;
                try { Process.Start(new ProcessStartInfo(f) { UseShellExecute = true }); return true; }
                catch { return false; }
            }
            return false;
        }

        public static void About(IntPtr owner)
        {
            string text = "eSpeak DS9 " + Version + "\r\n\r\n"
                + L.T("Glas eSpeak DS9 nastao je iz eSpeaka 1.48.04 Jonathana Duddingtona.") + "\r\n\r\n"
                + L.T("Dizajn i projekt: Nemoguća vizija") + "\r\n"
                + L.T("Kodiranje: Claude (Anthropic)") + "\r\n\r\n"
                + L.T("Licenca: GNU GPL, inačica 3.");
            W.MessageBox(owner, text, L.T("O programu"), W.MB_OK | W.MB_ICONINFORMATION);
        }
    }
}
