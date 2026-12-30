// Update.cs -- the new version check (author, 2026-12-30). The voice starts this program with
// /updatecheck at most once a day (ttsengobj.cpp Ds9MaybeCheckUpdate); it asks GitHub for the latest
// release and, when it is newer than this program, shows a Windows notification (it does not take the
// focus; screen readers read it), which opens the release page. Help, "Check for a new version" does
// the same on request and answers in a message box. The check box "Check for new versions" on the
// Settings tab turns the daily check off (HKCU UpdateCheck = 0).
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace EspeakDs9
{
    static class Update
    {
        const string Api = "https://api.github.com/repos/gradic76/Espeak-DS9/releases/latest";
        public const string ReleasesPage = "https://github.com/gradic76/Espeak-DS9/releases/latest";
        // The same AppUserModelID as the setup's Start menu shortcut: Windows shows a notification of a
        // desktop program only for an ID that a Start menu shortcut carries.
        public const string AppId = "Nemoviz.eSpeakDS9";

        sealed class Release { public Version Version; public string Tag, Page; }

        /// <summary>The latest release on GitHub, or an exception.</summary>
        static Release Latest()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var req = (HttpWebRequest)WebRequest.Create(Api);
            req.UserAgent = "eSpeakDS9-UpdateCheck";
            req.Accept = "application/vnd.github+json";
            req.Timeout = 15000;
            req.ReadWriteTimeout = 15000;
            string json;
            using (var r = (HttpWebResponse)req.GetResponse())
            using (var rd = new StreamReader(r.GetResponseStream(), Encoding.UTF8)) json = rd.ReadToEnd();
            Match tag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"v?([0-9]+(\\.[0-9]+){1,3})\"");
            Match page = Regex.Match(json, "\"html_url\"\\s*:\\s*\"(https://github\\.com/[^\"]+/releases/tag/[^\"]+)\"");
            if (!tag.Success) throw new InvalidDataException("no version in the answer");
            return new Release { Version = new Version(tag.Groups[1].Value), Tag = tag.Groups[1].Value, Page = page.Success ? page.Groups[1].Value : ReleasesPage };
        }

        static Version Current
        {
            get { Version v = typeof(Update).Assembly.GetName().Version; return new Version(v.Major, v.Minor, v.Build); }
        }

        static Version Normal(Version v) { return new Version(v.Major, v.Minor, Math.Max(v.Build, 0)); }

        /// <summary>/updatecheck: silent; a notification only when there is a newer version.</summary>
        public static int Background(bool force)
        {
            Release r;
            try { r = Latest(); } catch { return 1; }   // no network: try again another day
            if (!force && Normal(r.Version) <= Current) return 0;   // force: the notification anyway, for tests
            Notify(L.F("Izašla je nova inačica eSpeaka DS9: {0}. Odaberite ovu obavijest za preuzimanje.", r.Tag), r.Page);
            return 0;
        }

        /// <summary>Help menu: check now and say the result.</summary>
        public static void Manual(IntPtr owner)
        {
            Release r;
            try { r = Latest(); }
            catch (Exception e)
            {
                W.MessageBox(owner, L.F("Provjera nove inačice nije uspjela: {0}", e.Message), Program.Title, W.MB_OK | W.MB_ICONWARNING);
                return;
            }
            if (Normal(r.Version) <= Current)
            {
                W.MessageBox(owner, L.F("Imate najnoviju inačicu ({0}).", Info.Version), Program.Title, W.MB_OK | W.MB_ICONINFORMATION);
                return;
            }
            if (W.MessageBox(owner, L.F("Izašla je nova inačica eSpeaka DS9: {0}. Vi imate {1}. Otvoriti stranicu za preuzimanje?", r.Tag, Info.Version),
                    Program.Title, W.MB_YESNO | W.MB_ICONQUESTION) == W.IDYES)
                Open(r.Page);
        }

        static void Open(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
        }

        /// <summary>A Windows notification (toast) that opens the page when chosen.</summary>
        static void Notify(string text, string url)
        {
            string xml = "<toast activationType=\"protocol\" launch=\"" + Esc(url) + "\">"
                + "<visual><binding template=\"ToastGeneric\"><text>eSpeak DS9</text><text>" + Esc(text) + "</text></binding></visual>"
                + "<actions><action content=\"" + Esc(L.T("Preuzmi")) + "\" activationType=\"protocol\" arguments=\"" + Esc(url) + "\"/></actions>"
                + "</toast>";
            var doc = new Windows.Data.Xml.Dom.XmlDocument();
            doc.LoadXml(xml);
            Windows.UI.Notifications.ToastNotificationManager.CreateToastNotifier(AppId).Show(new Windows.UI.Notifications.ToastNotification(doc));
        }

        static string Esc(string s)
        {
            return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        }
    }
}
