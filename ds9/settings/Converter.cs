// Converter.cs -- tab 3, a handy tool (author, 2026-12-29): a text file (txt and other plain
// text, docx, odt, rtf, htm/html, epub) into a WAV or MP3 file, with its own language, variant,
// rate, pitch and volume (independent of tab 1). Test plays the text with these settings on the
// preview device (the editor's choice); Start asks for the output file (name and format in the
// Save As dialog) and converts, with a progress bar. The end of a conversion is said by the
// screen reader without moving the focus (Izgovor).
using System;
using System.Collections.Generic;
using System.IO;

namespace EspeakDs9
{
    static class Converter
    {
        const int ID_IN_LABEL = 400, ID_IN = 401, ID_OPEN = 402, ID_LANG_LABEL = 403, ID_LANG = 404, ID_VARIANT_LABEL = 405, ID_VARIANT = 406,
            ID_RATE_LABEL = 407, ID_RATE = 408, ID_PITCH_LABEL = 409, ID_PITCH = 410, ID_VOLUME_LABEL = 411, ID_VOLUME = 412,
            ID_TEST = 413, ID_START = 414, ID_PROGRESS_LABEL = 415, ID_PROGRESS = 416;
        static readonly int[] ids = { ID_IN_LABEL, ID_IN, ID_OPEN, ID_LANG_LABEL, ID_LANG, ID_VARIANT_LABEL, ID_VARIANT, ID_RATE_LABEL, ID_RATE,
            ID_PITCH_LABEL, ID_PITCH, ID_VOLUME_LABEL, ID_VOLUME, ID_TEST, ID_START, ID_PROGRESS_LABEL, ID_PROGRESS };

        static IntPtr hwnd, input, langBox, variantBox, rate, pitch, volume, test, start, progress;
        static string text;          // the text of the opened file
        static List<KeyValuePair<string, string>> variants;
        static int running;          // generation of the conversion, 0 = none
        static int testing;          // generation of the test, 0 = none

        public static void AddControls(DlgTemplate t)
        {
            const uint TAB = W.WS_TABSTOP;
            // the label column and the buttons are as wide as the texts of the current language
            int lw = 70, tw, sw;
            using (var m = new W.Measure())
            {
                foreach (string s in new[] { "Ulazna datoteka:", "&Jezik:", "&Varijanta:", "&Brzina (posto):", "V&isina:", "&Glasnoća (posto):", "Napredak:" })
                    lw = Math.Max(lw, m.Width(L.T(s)) + 2);
                tw = Math.Max(80, Math.Max(m.Width(L.T("Pokreni &test")), m.Width(L.T("Zaustavi &test"))) + 14);
                sw = Math.Max(60, Math.Max(m.Width(L.T("&Start...")), m.Width(L.T("&Stop"))) + 14);
            }
            lw = Math.Min(lw, 150);
            int cx = 14 + lw, cw = 288 - cx;
            t.Add(W.SS_LEFT, 0, 12, 24, lw, 9, ID_IN_LABEL, W.STATIC, L.T("Ulazna datoteka:"));
            t.Add(TAB | W.ES_READONLY | W.ES_AUTOHSCROLL, W.WS_EX_CLIENTEDGE, cx, 22, cw - 54, 12, ID_IN, W.EDIT, "");
            t.Add(TAB, 0, 238, 21, 50, 14, ID_OPEN, W.BUTTON, L.T("Otv&ori..."));
            t.Add(W.SS_LEFT, 0, 12, 42, lw, 9, ID_LANG_LABEL, W.STATIC, L.T("&Jezik:"));
            t.Add(TAB | W.CBS_DROPDOWNLIST | W.WS_VSCROLL, 0, cx, 40, cw, 150, ID_LANG, W.COMBOBOX, "");
            t.Add(W.SS_LEFT, 0, 12, 58, lw, 9, ID_VARIANT_LABEL, W.STATIC, L.T("&Varijanta:"));
            t.Add(TAB | W.CBS_DROPDOWNLIST | W.WS_VSCROLL, 0, cx, 56, cw, 150, ID_VARIANT, W.COMBOBOX, "");
            t.Add(W.SS_LEFT, 0, 12, 76, lw, 9, ID_RATE_LABEL, W.STATIC, L.T("&Brzina (posto):"));
            t.Add(TAB, 0, cx, 74, cw, 14, ID_RATE, "msctls_trackbar32", "");
            t.Add(W.SS_LEFT, 0, 12, 94, lw, 9, ID_PITCH_LABEL, W.STATIC, L.T("V&isina:"));
            t.Add(TAB, 0, cx, 92, cw, 14, ID_PITCH, "msctls_trackbar32", "");
            t.Add(W.SS_LEFT, 0, 12, 112, lw, 9, ID_VOLUME_LABEL, W.STATIC, L.T("&Glasnoća (posto):"));
            t.Add(TAB, 0, cx, 110, cw, 14, ID_VOLUME, "msctls_trackbar32", "");
            t.Add(TAB, 0, 12, 134, tw, 14, ID_TEST, W.BUTTON, L.T("Pokreni &test"));
            t.Add(TAB, 0, 18 + tw, 134, sw, 14, ID_START, W.BUTTON, L.T("&Start..."));
            t.Add(W.SS_LEFT, 0, 12, 158, lw, 9, ID_PROGRESS_LABEL, W.STATIC, L.T("Napredak:"));
            t.Add(0, 0, cx, 156, cw, 12, ID_PROGRESS, "msctls_progress32", "");
        }

        public static void Init(IntPtr dialog)
        {
            hwnd = dialog;
            input = W.GetDlgItem(hwnd, ID_IN);
            langBox = W.GetDlgItem(hwnd, ID_LANG);
            variantBox = W.GetDlgItem(hwnd, ID_VARIANT);
            rate = W.GetDlgItem(hwnd, ID_RATE);
            pitch = W.GetDlgItem(hwnd, ID_PITCH);
            volume = W.GetDlgItem(hwnd, ID_VOLUME);
            test = W.GetDlgItem(hwnd, ID_TEST);
            start = W.GetDlgItem(hwnd, ID_START);
            progress = W.GetDlgItem(hwnd, ID_PROGRESS);

            int hr = 0;
            for (int i = 0; i < SettingsWindow.Languages.Count; i++)
            {
                Language lang = SettingsWindow.Languages[i];
                W.SendMessage(langBox, 0x143 /* CB_ADDSTRING */, IntPtr.Zero, L.T(lang.Name) + " (" + lang.Code + ")");
                if (lang.Code == "hr") hr = i;
            }
            W.SendMessage(langBox, 0x14E /* CB_SETCURSEL */, (IntPtr)hr, IntPtr.Zero);
            FillVariants();
            W2.TrackbarSetup(rate, 20, 420, 4, 20, 100);   // 100 equal steps, as on tab 1
            W2.TrackbarSetup(pitch, 0, 100, 1, 10, 50);
            W2.TrackbarSetup(volume, 0, 200, 2, 20, 100);
            W.SendMessage(progress, 0x406 /* PBM_SETRANGE32 */, IntPtr.Zero, (IntPtr)100);
        }

        /// <summary>The variants again (the editor saved one), keeping the chosen one.</summary>
        public static void FillVariants()
        {
            string keep = null;
            if (variants != null)
            {
                int cur = (int)W.SendMessage(variantBox, 0x147 /* CB_GETCURSEL */, IntPtr.Zero, IntPtr.Zero);
                if (cur > 0 && cur - 1 < variants.Count) keep = variants[cur - 1].Key;
            }
            variants = Voices.Variants();
            W.SendMessage(variantBox, 0x14B /* CB_RESETCONTENT */, IntPtr.Zero, IntPtr.Zero);
            W.SendMessage(variantBox, 0x143, IntPtr.Zero, L.T("(zadana)"));
            int sel = 0;
            for (int i = 0; i < variants.Count; i++)
            {
                W.SendMessage(variantBox, 0x143, IntPtr.Zero, Voices.VariantDisplay(variants[i].Key));
                if (variants[i].Key == keep) sel = i + 1;
            }
            W.SendMessage(variantBox, 0x14E, (IntPtr)sel, IntPtr.Zero);
        }

        public static void Show(bool on)
        {
            foreach (int id in ids) W2.ShowWindow(W.GetDlgItem(hwnd, id), on ? 5 : 0);
        }

        public static void Command(int id, int code)
        {
            if (id == ID_OPEN) Open();
            else if (id == ID_TEST) TestOrStop();
            else if (id == ID_START) StartOrStop();
            else if (id == ID_VARIANT && code == 1 /* CBN_SELCHANGE */ && testing == 0 && !Preview.Converting)
            {
                Preview.Request r = Request();   // this tab's language, variant, rate, pitch and volume
                r.Text = null;
                Editor.SampleSoon(r);
            }
        }

        public static bool PreTranslate(ref W2.MSG m, int key, bool ctrl)
        {
            if (key == 0x0D && !ctrl && W.ClassOf(m.hwnd) != "Button") { StartOrStop(); return true; }
            return false;
        }

        static string Folder(string path)
        {
            try { if (!string.IsNullOrEmpty(path)) return Path.GetDirectoryName(path); } catch { }
            return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        }

        static void Open()
        {
            string f = FilePicker.Pick(hwnd, false, L.T("Otvori tekst"), Folder(W.GetText(input)), null);
            if (f == null) return;
            string t;
            try { t = Documents.Read(f); }
            catch (Exception e)
            {
                W.MessageBox(hwnd, L.F("Datoteka se ne može pročitati: {0}", e.Message), Program.Title, W.MB_OK | W.MB_ICONERROR);
                return;
            }
            if (t.Trim().Length == 0)
            {
                W.MessageBox(hwnd, L.T("U datoteci nema teksta."), Program.Title, W.MB_OK | W.MB_ICONINFORMATION);
                return;
            }
            text = t;
            W.SetWindowText(input, f);
            W.SendMessage(progress, 0x402 /* PBM_SETPOS */, IntPtr.Zero, IntPtr.Zero);
        }

        static bool HaveText()
        {
            if (text != null) return true;
            W.MessageBox(hwnd, L.T("Prvo otvorite datoteku s tekstom."), Program.Title, W.MB_OK | W.MB_ICONINFORMATION);
            return false;
        }

        static Preview.Request Request()
        {
            int li = (int)W.SendMessage(langBox, 0x147, IntPtr.Zero, IntPtr.Zero);
            int vi = (int)W.SendMessage(variantBox, 0x147, IntPtr.Zero, IntPtr.Zero);
            return new Preview.Request
            {
                Text = text,
                Language = li >= 0 && li < SettingsWindow.Languages.Count ? SettingsWindow.Languages[li].Code : "hr",
                VariantPath = vi > 0 && vi - 1 < variants.Count ? variants[vi - 1].Value : null,
                Rate = W2.TrackbarGet(rate), Pitch = W2.TrackbarGet(pitch), Volume = W2.TrackbarGet(volume),
            };
        }

        // ---------- test ----------

        static void TestOrStop()
        {
            if (testing != 0) { StopTest(); return; }
            if (running != 0 || !HaveText()) return;
            Editor.StopPreview();
            Preview.Request r = Request();
            r.Device = Editor.Device;
            testing = Preview.Play(hwnd, r);
            if (testing != 0) W.SetWindowText(test, L.T("Zaustavi &test"));
        }

        public static void StopTest()
        {
            if (testing == 0) return;
            Preview.Stop();
            testing = 0;
            W.SetWindowText(test, L.T("Pokreni &test"));
        }

        /// <summary>The end of a preview: true if it was the test.</summary>
        public static bool PreviewDone(int gen)
        {
            if (gen == 0 || gen != testing) return false;
            testing = 0;
            W.SetWindowText(test, L.T("Pokreni &test"));
            return true;
        }

        // ---------- conversion ----------

        static void StartOrStop()
        {
            if (running != 0) { Preview.Stop(); return; }   // WM_CONVERT_DONE puts the button back
            if (!HaveText()) return;
            string inPath = W.GetText(input);
            int type;
            string output = FilePicker.Pick(hwnd, true, L.T("Spremi zvuk kao"), Folder(inPath), Path.GetFileNameWithoutExtension(inPath),
                new[] { L.T("MP3 zvuk"), L.T("WAV zvuk") }, new[] { "*.mp3", "*.wav" }, out type);
            if (output == null) return;
            string ext = Path.GetExtension(output).ToLowerInvariant();
            bool mp3 = ext == ".mp3" || (ext != ".wav" && type != 2);
            if (ext != ".mp3" && ext != ".wav") output += mp3 ? ".mp3" : ".wav";

            StopTest();
            Editor.StopPreview();
            Preview.Request r = Request();
            r.Output = output;
            r.Mp3 = mp3;
            W.SendMessage(progress, 0x402 /* PBM_SETPOS */, IntPtr.Zero, IntPtr.Zero);
            running = Preview.Convert(hwnd, r);
            W.SetWindowText(start, L.T("&Stop"));
        }

        public static void Progress(int percent)
        {
            if (running != 0) W.SendMessage(progress, 0x402 /* PBM_SETPOS */, (IntPtr)percent, IntPtr.Zero);
        }

        public static void Done(int gen, bool finished)
        {
            if (gen != running) return;
            running = 0;
            W.SetWindowText(start, L.T("&Start..."));
            W.SendMessage(progress, 0x402, (IntPtr)(finished ? 100 : 0), IntPtr.Zero);
            Izgovor.Reci(hwnd, finished ? L.T("Pretvaranje je gotovo.") : L.T("Pretvaranje je zaustavljeno."));
        }

        public static void Failed()
        {
            W.MessageBox(hwnd, L.F("Pretvaranje nije uspjelo: {0}", Preview.lastError), Program.Title, W.MB_OK | W.MB_ICONERROR);
        }

        /// <summary>Asks before closing during a conversion. False = keep the window.</summary>
        public static bool CanClose()
        {
            if (running == 0) { StopTest(); return true; }
            if (W.MessageBox(hwnd, L.T("Pretvaranje je u tijeku. Prekinuti ga?"), Program.Title, W.MB_YESNO | W.MB_ICONQUESTION | W.MB_DEFBUTTON2) != W.IDYES) return false;
            Preview.Stop();
            return true;
        }

        /// <summary>/convert input output [language] [variant file]: the same conversion without a window.</summary>
        public static int CommandLine(string[] a)
        {
            var r = new Preview.Request
            {
                Text = Documents.Read(a[1]),
                Output = Path.GetFullPath(a[2]),
                Mp3 = a[2].EndsWith(".mp3", StringComparison.OrdinalIgnoreCase),
                Language = a.Length > 3 ? a[3] : "hr",
                VariantPath = a.Length > 4 ? a[4] : null,
            };
            return Preview.ConvertHere(r) ? 0 : 1;
        }
    }
}
