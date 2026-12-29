// Info.cs -- the Help menu: Help (F1), What's New and About. Help and What's New are still being
// written (author, 2026-12-29); until then they say so.
using System;
using System.Reflection;

[assembly: AssemblyVersion("0.1.0.0")]
[assembly: AssemblyTitle("eSpeak DS9")]
[assembly: AssemblyProduct("eSpeak DS9")]

namespace EspeakDs9
{
    static class Info
    {
        public static string Version
        {
            get { Version v = Assembly.GetExecutingAssembly().GetName().Version; return v.Major + "." + v.Minor + (v.Build > 0 ? "." + v.Build : ""); }
        }

        public static void Help(IntPtr owner)
        {
            W.MessageBox(owner, L.T("Pomoć je u pripremi."), Program.Title, W.MB_OK | W.MB_ICONINFORMATION);
        }

        public static void WhatsNew(IntPtr owner)
        {
            W.MessageBox(owner, L.T("Popis novosti je u pripremi."), Program.Title, W.MB_OK | W.MB_ICONINFORMATION);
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
