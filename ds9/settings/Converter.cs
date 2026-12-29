// Converter.cs -- tab 3, a handy tool (author, 2026-12-29): a text file (txt and other plain
// text, docx, odt, rtf, htm/html, epub) into a WAV or MP3 file, with its own language, variant,
// rate, pitch and volume (independent of tab 1), Start/Stop and a progress bar.
// The end of a conversion is said by the screen reader without moving the focus (Izgovor).
using System;
using System.Collections.Generic;
using System.IO;

namespace EspeakDs9
{
    static class Converter
    {
        const int ID_IN_LABEL = 400, ID_IN = 401, ID_OPEN = 402, ID_LANG_LABEL = 403, ID_LANG = 404, ID_VARIANT_LABEL = 405, ID_VARIANT = 406,
            ID_RATE_LABEL = 407, ID_RATE = 408, ID_PITCH_LABEL = 409, ID_PITCH = 410, ID_VOLUME_LABEL = 411, ID_VOLUME = 412,
            ID_GROUP = 413, ID_FOLDER_LABEL = 414, ID_FOLDER = 415, ID_BROWSE = 416, ID_NAME_LABEL = 417, ID_NAME = 418,
            ID_FORMAT_LABEL = 419, ID_FORMAT = 420, ID_START = 421, ID_PROGRESS_LABEL = 422, ID_PROGRESS = 423;
        static readonly int[] ids = { ID_IN_LABEL, ID_IN, ID_OPEN, ID_LANG_LABEL, ID_LANG, ID_VARIANT_LABEL, ID_VARIANT, ID_RATE_LABEL, ID_RATE,
            ID_PITCH_LABEL, ID_PITCH, ID_VOLUME_LABEL, ID_VOLUME, ID_GROUP, ID_FOLDER_LABEL, ID_FOLDER, ID_BROWSE, ID_NAME_LABEL, ID_NAME,
            ID_FORMAT_LABEL, ID_FORMAT, ID_START, ID_PROGRESS_LABEL, ID_PROGRESS };

        static IntPtr hwnd, input, langBox, variantBox, rate, pitch, volume, folder, name, format, start, progress;
        static string text;          // the text of the opened file
        static List<KeyValuePair<string, string>> variants;
        static int running;          // generation of the conversion, 0 = none

        public static void AddControls(DlgTemplate t)
        {
            const uint TAB = W.WS_TABSTOP;
            t.Add(W.SS_LEFT, 0, 12, 24, 70, 9, ID_IN_LABEL, W.STATIC, L.T("Ulazna datoteka:"));
            t.Add(TAB | W.ES_READONLY | W.ES_AUTOHSCROLL, W.WS_EX_CLIENTEDGE, 84, 22, 150, 12, ID_IN, W.EDIT, "");
            t.Add(TAB, 0, 238, 21, 50, 14, ID_OPEN, W.BUTTON, L.T("Otv&ori..."));
            t.Add(W.SS_LEFT, 0, 12, 42, 70, 9, ID_LANG_LABEL, W.STATIC, L.T("&Jezik:"));
            t.Add(TAB | W.CBS_DROPDOWNLIST | W.WS_VSCROLL, 0, 84, 40, 204, 150, ID_LANG, W.COMBOBOX, "");
            t.Add(W.SS_LEFT, 0, 12, 58, 70, 9, ID_VARIANT_LABEL, W.STATIC, L.T("&Varijanta:"));
            t.Add(TAB | W.CBS_DROPDOWNLIST | W.WS_VSCROLL, 0, 84, 56, 204, 150, ID_VARIANT, W.COMBOBOX, "");
            t.Add(W.SS_LEFT, 0, 12, 76, 70, 9, ID_RATE_LABEL, W.STATIC, L.T("&Brzina (posto):"));
            t.Add(TAB, 0, 84, 74, 204, 14, ID_RATE, "msctls_trackbar32", "");
            t.Add(W.SS_LEFT, 0, 12, 94, 70, 9, ID_PITCH_LABEL, W.STATIC, L.T("V&isina:"));
            t.Add(TAB, 0, 84, 92, 204, 14, ID_PITCH, "msctls_trackbar32", "");
            t.Add(W.SS_LEFT, 0, 12, 112, 70, 9, ID_VOLUME_LABEL, W.STATIC, L.T("&Glasnoća (posto):"));
            t.Add(TAB, 0, 84, 110, 204, 14, ID_VOLUME, "msctls_trackbar32", "");
            t.Add(7 /* BS_GROUPBOX */, 0, 8, 130, 284, 64, ID_GROUP, W.BUTTON, L.T("Izlazna datoteka"));
            t.Add(W.SS_LEFT, 0, 16, 144, 64, 9, ID_FOLDER_LABEL, W.STATIC, L.T("&Mapa:"));
            t.Add(TAB | W.ES_AUTOHSCROLL, W.WS_EX_CLIENTEDGE, 84, 142, 150, 12, ID_FOLDER, W.EDIT, "");
            t.Add(TAB, 0, 238, 141, 50, 14, ID_BROWSE, W.BUTTON, L.T("Odabe&ri..."));
            t.Add(W.SS_LEFT, 0, 16, 160, 64, 9, ID_NAME_LABEL, W.STATIC, L.T("Im&e:"));
            t.Add(TAB | W.ES_AUTOHSCROLL, W.WS_EX_CLIENTEDGE, 84, 158, 204, 12, ID_NAME, W.EDIT, "");
            t.Add(W.SS_LEFT, 0, 16, 176, 64, 9, ID_FORMAT_LABEL, W.STATIC, L.T("&Format:"));
            t.Add(TAB | W.CBS_DROPDOWNLIST, 0, 84, 174, 60, 60, ID_FORMAT, W.COMBOBOX, "");
            t.Add(TAB, 0, 12, 202, 60, 14, ID_START, W.BUTTON, L.T("&Start"));
            t.Add(W.SS_LEFT, 0, 80, 205, 40, 9, ID_PROGRESS_LABEL, W.STATIC, L.T("Napredak:"));
            t.Add(0, 0, 124, 203, 164, 12, ID_PROGRESS, "msctls_progress32", "");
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
            folder = W.GetDlgItem(hwnd, ID_FOLDER);
            name = W.GetDlgItem(hwnd, ID_NAME);
            format = W.GetDlgItem(hwnd, ID_FORMAT);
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
            W2.TrackbarSetup(rate, 25, 400, 5, 25, 100);
            W2.TrackbarSetup(pitch, 0, 100, 1, 10, 50);
            W2.TrackbarSetup(volume, 0, 200, 5, 25, 100);
            W.SendMessage(format, 0x143, IntPtr.Zero, "WAV");
            W.SendMessage(format, 0x143, IntPtr.Zero, "MP3");
            W.SendMessage(format, 0x14E, (IntPtr)1, IntPtr.Zero);
            W.SetWindowText(folder, Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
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

        public static bool Busy { get { return running != 0; } }

        public static void Command(int id, int code)
        {
            if (id == ID_OPEN) Open();
            else if (id == ID_BROWSE)
            {
                string f = FolderPicker.Pick(hwnd, L.T("Mapa za izlaznu datoteku"), W.GetText(folder));
                if (f != null) W.SetWindowText(folder, f);
            }
            else if (id == ID_START) StartOrStop();
        }

        public static bool PreTranslate(ref W2.MSG m, int key, bool ctrl)
        {
            if (key == 0x0D && !ctrl && W.ClassOf(m.hwnd) != "Button") { StartOrStop(); return true; }
            return false;
        }

        static void Open()
        {
            string f = FilePicker.Pick(hwnd, false, L.T("Otvori tekst"), Path.GetDirectoryName(W.GetText(input)), null);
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
            W.SetWindowText(folder, Path.GetDirectoryName(f));
            W.SetWindowText(name, Path.GetFileNameWithoutExtension(f));
            W.SendMessage(progress, 0x402 /* PBM_SETPOS */, IntPtr.Zero, IntPtr.Zero);
        }

        static void StartOrStop()
        {
            if (running != 0) { Preview.Stop(); return; }   // WM_CONVERT_DONE puts the button back
            if (text == null)
            {
                W.MessageBox(hwnd, L.T("Prvo otvorite datoteku s tekstom."), Program.Title, W.MB_OK | W.MB_ICONINFORMATION);
                return;
            }
            bool mp3 = (int)W.SendMessage(format, 0x147, IntPtr.Zero, IntPtr.Zero) == 1;
            string ext = mp3 ? ".mp3" : ".wav";
            string n = W.GetText(name).Trim();
            if (n.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) || n.EndsWith(".wav", StringComparison.OrdinalIgnoreCase)) n = n.Substring(0, n.Length - 4);
            string dir = W.GetText(folder).Trim();
            if (n.Length == 0 || n.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                W.MessageBox(hwnd, L.T("Upišite ispravno ime izlazne datoteke."), Program.Title, W.MB_OK | W.MB_ICONWARNING);
                return;
            }
            if (!Directory.Exists(dir))
            {
                W.MessageBox(hwnd, L.T("Mapa za izlaznu datoteku ne postoji."), Program.Title, W.MB_OK | W.MB_ICONWARNING);
                return;
            }
            string output = Path.Combine(dir, n + ext);
            if (File.Exists(output) && W.MessageBox(hwnd, L.F("Datoteka {0} već postoji. Zamijeniti je?", n + ext), Program.Title,
                W.MB_YESNO | W.MB_ICONQUESTION | W.MB_DEFBUTTON2) != W.IDYES) return;

            int li = (int)W.SendMessage(langBox, 0x147, IntPtr.Zero, IntPtr.Zero);
            int vi = (int)W.SendMessage(variantBox, 0x147, IntPtr.Zero, IntPtr.Zero);
            var r = new Preview.Request
            {
                Text = text,
                Language = li >= 0 && li < SettingsWindow.Languages.Count ? SettingsWindow.Languages[li].Code : "hr",
                VariantPath = vi > 0 && vi - 1 < variants.Count ? variants[vi - 1].Value : null,
                Rate = W2.TrackbarGet(rate), Pitch = W2.TrackbarGet(pitch), Volume = W2.TrackbarGet(volume),
                Output = output, Mp3 = mp3,
            };
            Editor.StopPreview();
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
            W.SetWindowText(start, L.T("&Start"));
            if (finished)
            {
                W.SendMessage(progress, 0x402, (IntPtr)100, IntPtr.Zero);
                Izgovor.Reci(hwnd, L.T("Pretvaranje je gotovo."));
            }
            else
            {
                W.SendMessage(progress, 0x402, IntPtr.Zero, IntPtr.Zero);
                Izgovor.Reci(hwnd, L.T("Pretvaranje je zaustavljeno."));
            }
        }

        public static void Failed()
        {
            W.MessageBox(hwnd, L.F("Pretvaranje nije uspjelo: {0}", Preview.lastError), Program.Title, W.MB_OK | W.MB_ICONERROR);
        }

        /// <summary>Asks before closing during a conversion. False = keep the window.</summary>
        public static bool CanClose()
        {
            if (running == 0) return true;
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
