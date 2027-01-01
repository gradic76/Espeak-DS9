// Editor.cs -- tab 2, the variant editor (author, 2026-12-29): File button with a menu (New,
// Open, Save, Save As, Open test text), the test language and the device for the preview,
// the test text (no length limit), Read/Stop, Bypass (the variant as opened, for comparison),
// the list of parameters and a spin box for the chosen one (author, 2026-12-29: precise steps, the exact
// number for screen readers, and a value can be typed). Every change is heard at once: the text is
// spoken again shortly after the value rests.
// Keys on this tab: Ctrl+N, Ctrl+O, Ctrl+S; Enter (outside the text and buttons) reads or stops.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace EspeakDs9
{
    static class Editor
    {
        const int ID_FILE = 200, ID_FILE_NAME = 201, ID_LANG_LABEL = 202, ID_LANG = 203, ID_DEVICE_LABEL = 204, ID_DEVICE = 205,
            ID_TEXT_LABEL = 206, ID_TEXT = 207, ID_READ = 208, ID_BYPASS = 209, ID_PARAMS_LABEL = 210, ID_PARAMS = 211,
            ID_VALUE_LABEL = 212, ID_VALUE = 213, ID_VALUE_SPIN = 214;
        const int CMD_NEW = 300, CMD_OPEN = 301, CMD_SAVE = 302, CMD_SAVE_AS = 303, CMD_OPEN_TEXT = 304;
        const int TIMER_SPEAK = 1;
        static readonly int[] ids = { ID_FILE, ID_FILE_NAME, ID_LANG_LABEL, ID_LANG, ID_DEVICE_LABEL, ID_DEVICE, ID_TEXT_LABEL, ID_TEXT,
            ID_READ, ID_BYPASS, ID_PARAMS_LABEL, ID_PARAMS, ID_VALUE_LABEL, ID_VALUE, ID_VALUE_SPIN };

        static IntPtr hwnd, fileButton, langBox, deviceBox, text, readButton, bypass, paramList, valueEdit, spin;
        static bool settingValue;   // the program writes the value: not a change by the user
        static Variant variant;
        static string original;      // the file as opened (Bypass), null for a new variant
        static int speaking;         // generation of the current preview, 0 = silent
        static List<string> devices;

        public static void AddControls(DlgTemplate t)
        {
            const uint TAB = W.WS_TABSTOP;
            // the label column and the buttons are as wide as the texts of the current language
            int lw = 70, fw, rw;
            using (var m = new W.Measure())
            {
                foreach (string s in new[] { "&Jezik probe:", "&Uređaj za probu:" }) lw = Math.Max(lw, m.Width(L.T(s)) + 2);
                fw = Math.Max(60, m.Width(L.T("&Datoteka")) + 14);
                rw = Math.Max(60, Math.Max(m.Width(L.T("Čit&aj")), m.Width(L.T("Zaust&avi"))) + 14);
            }
            lw = Math.Min(lw, 150);
            int cx = 14 + lw, cw = 288 - cx;
            t.Add(TAB, 0, 12, 22, fw, 14, ID_FILE, W.BUTTON, L.T("&Datoteka"));
            t.Add(W.SS_LEFT | W.SS_NOPREFIX, 0, 18 + fw, 25, 270 - fw, 9, ID_FILE_NAME, W.STATIC, "");
            t.Add(W.SS_LEFT, 0, 12, 42, lw, 9, ID_LANG_LABEL, W.STATIC, L.T("&Jezik probe:"));
            t.Add(TAB | W.CBS_DROPDOWNLIST | W.WS_VSCROLL, 0, cx, 40, cw, 150, ID_LANG, W.COMBOBOX, "");
            t.Add(W.SS_LEFT, 0, 12, 58, lw, 9, ID_DEVICE_LABEL, W.STATIC, L.T("&Uređaj za probu:"));
            t.Add(TAB | W.CBS_DROPDOWNLIST | W.WS_VSCROLL, 0, cx, 56, cw, 100, ID_DEVICE, W.COMBOBOX, "");
            t.Add(W.SS_LEFT, 0, 12, 74, 276, 9, ID_TEXT_LABEL, W.STATIC, L.T("&Tekst za probu:"));
            t.Add(TAB | W.ES_MULTILINE | W.ES_AUTOVSCROLL | 0x1000 /* ES_WANTRETURN */ | W.WS_VSCROLL, W.WS_EX_CLIENTEDGE,
                12, 84, 276, 50, ID_TEXT, W.EDIT, "");
            t.Add(TAB, 0, 12, 138, rw, 14, ID_READ, W.BUTTON, L.T("Čit&aj"));
            t.Add(TAB | W.BS_AUTOCHECKBOX, 0, 18 + rw, 140, 270 - rw, 10, ID_BYPASS, W.BUTTON, L.T("&Bypass (polazna varijanta)"));
            t.Add(W.SS_LEFT, 0, 12, 158, 150, 9, ID_PARAMS_LABEL, W.STATIC, L.T("Pa&rametri:"));
            t.Add(TAB | W.WS_VSCROLL | 0x1 /* LBS_NOTIFY */ | 0x800000 /* WS_BORDER */, 0, 12, 168, 150, 86, ID_PARAMS, (ushort)0x83 /* LISTBOX */, "");
            t.Add(W.SS_LEFT, 0, 170, 168, 118, 18, ID_VALUE_LABEL, W.STATIC, "");
            t.Add(TAB | W.ES_AUTOHSCROLL | 0x2000 /* ES_NUMBER */, W.WS_EX_CLIENTEDGE, 170, 188, 60, 12, ID_VALUE, W.EDIT, "");
            // the up-down control takes the edit before it as its buddy (AUTOBUDDY) and sets its number (SETBUDDYINT)
            t.Add(0x10 | 0x2 | 0x4 | 0x20 | 0x80 /* AUTOBUDDY, SETBUDDYINT, ALIGNRIGHT, ARROWKEYS, NOTHOUSANDS */, 0, 230, 188, 10, 12, ID_VALUE_SPIN, "msctls_updown32", "");
        }

        public static void Init(IntPtr dialog)
        {
            hwnd = dialog;
            fileButton = W.GetDlgItem(hwnd, ID_FILE);
            langBox = W.GetDlgItem(hwnd, ID_LANG);
            deviceBox = W.GetDlgItem(hwnd, ID_DEVICE);
            text = W.GetDlgItem(hwnd, ID_TEXT);
            readButton = W.GetDlgItem(hwnd, ID_READ);
            bypass = W.GetDlgItem(hwnd, ID_BYPASS);
            paramList = W.GetDlgItem(hwnd, ID_PARAMS);
            valueEdit = W.GetDlgItem(hwnd, ID_VALUE);
            spin = W.GetDlgItem(hwnd, ID_VALUE_SPIN);
            W.SetWindowSubclass(valueEdit, valueProc, (IntPtr)4, IntPtr.Zero);

            int hr = 0;
            for (int i = 0; i < SettingsWindow.Languages.Count; i++)
            {
                Language lang = SettingsWindow.Languages[i];
                W.SendMessage(langBox, 0x143 /* CB_ADDSTRING */, IntPtr.Zero, L.T(lang.Name) + " (" + lang.Code + ")");
                if (lang.Code == "hr") hr = i;
            }
            W.SendMessage(langBox, 0x14E /* CB_SETCURSEL */, (IntPtr)hr, IntPtr.Zero);

            devices = AudioDevices.Names();
            string saved = Voices.GetText("PreviewDevice");
            int dsel = 0;
            W.SendMessage(deviceBox, 0x143, IntPtr.Zero, L.T("Zadani uređaj"));
            for (int i = 0; i < devices.Count; i++)
            {
                W.SendMessage(deviceBox, 0x143, IntPtr.Zero, devices[i]);
                if (devices[i] == saved) dsel = i + 1;
            }
            W.SendMessage(deviceBox, 0x14E, (IntPtr)dsel, IntPtr.Zero);

            W.SendMessage(text, 0xC5 /* EM_LIMITTEXT */, IntPtr.Zero, IntPtr.Zero);   // no limit (about 2 GB)
            W.SetWindowText(text, L.T("Dobar dan, ovo je proba glasa eSpeak DS9."));
            W.SetWindowSubclass(text, textProc, (IntPtr)2, IntPtr.Zero);

            for (int i = 0; i < Variant.Params.Count; i++) W.SendMessage(paramList, 0x180 /* LB_ADDSTRING */, IntPtr.Zero, "");
            W.SendMessage(paramList, 0x186 /* LB_SETCURSEL */, IntPtr.Zero, IntPtr.Zero);
            Load(Variant.New(), null);
        }

        public static void Show(bool on)
        {
            foreach (int id in ids) W2.ShowWindow(W.GetDlgItem(hwnd, id), on ? 5 : 0);
        }

        // ---------- the variant on screen ----------

        static void Load(Variant v, string path)
        {
            variant = v;
            original = path;
            for (int i = 0; i < Variant.Params.Count; i++) UpdateLine(i);
            SelectParam();
            UpdateName();
        }

        static string LineText(int i) { Param p = Variant.Params[i]; return p.Label + ": " + variant.Get(p); }

        static void UpdateLine(int i)
        {
            int sel = (int)W.SendMessage(paramList, 0x188 /* LB_GETCURSEL */, IntPtr.Zero, IntPtr.Zero);
            W.SendMessage(paramList, 0x182 /* LB_DELETESTRING */, (IntPtr)i, IntPtr.Zero);
            W2.SendMessage(paramList, 0x181 /* LB_INSERTSTRING */, (IntPtr)i, LineText(i));
            if (sel == i) W.SendMessage(paramList, 0x186 /* LB_SETCURSEL */, (IntPtr)i, IntPtr.Zero);
        }

        static Param Current()
        {
            int i = (int)W.SendMessage(paramList, 0x188, IntPtr.Zero, IntPtr.Zero);
            return i >= 0 && i < Variant.Params.Count ? Variant.Params[i] : null;
        }

        static void SelectParam()
        {
            Param p = Current();
            if (p == null) return;
            W2.SetDlgItemText(hwnd, ID_VALUE_LABEL, L.T("&Vrijednost:") + " " + p.Label);
            settingValue = true;
            W.SendMessage(spin, 0x46F /* UDM_SETRANGE32 */, (IntPtr)p.Min, (IntPtr)p.Max);
            W.SetWindowText(valueEdit, Math.Max(p.Min, Math.Min(p.Max, variant.Get(p))).ToString());
            settingValue = false;
        }

        static void UpdateName()
        {
            string name = variant.Path == null ? L.T("Nova varijanta") : Path.GetFileName(variant.Path);
            if (variant.Changed) name = L.F("{0} (izmijenjena)", name);
            W2.SetDlgItemText(hwnd, ID_FILE_NAME, name);
        }

        // Page Up and Page Down in the spin box: ten steps (the up-down control itself only does one).
        static readonly SubclassProc valueProc = ValueProc;
        static IntPtr ValueProc(IntPtr h, uint msg, IntPtr w, IntPtr l, IntPtr id, IntPtr data)
        {
            try
            {
                if (msg == W.WM_KEYDOWN && ((int)w == 0x21 || (int)w == 0x22))
                {
                    Param p = Current();
                    if (p != null)
                    {
                        int v = variant.Get(p) + ((int)w == 0x21 ? 10 : -10);
                        W.SetWindowText(valueEdit, Math.Max(p.Min, Math.Min(p.Max, v)).ToString());
                        W.SendMessage(valueEdit, W.EM_SETSEL, (IntPtr)(-1), (IntPtr)(-1));   // caret at the end, nothing selected
                    }
                    return IntPtr.Zero;
                }
            }
            catch { }
            return W.DefSubclassProc(h, msg, w, l);
        }

        /// <summary>The value in the spin box changed (typed or by the arrows).</summary>
        static void ValueChanged()
        {
            if (settingValue) return;
            Param p = Current();
            if (p == null) return;
            int v;
            if (!int.TryParse(W.GetText(valueEdit), out v) || v < p.Min || v > p.Max) return;   // still being typed
            if (v == variant.Get(p)) return;
            bool was = variant.Changed;
            variant.Set(p, v);
            UpdateLine(Variant.Params.IndexOf(p));
            if (!was) UpdateName();
            W.SetTimer(hwnd, (IntPtr)TIMER_SPEAK, 350, IntPtr.Zero);   // speak when the value rests
        }

        public static void Timer(int id)
        {
            if (id == TIMER_SAMPLE)
            {
                W.KillTimer(hwnd, (IntPtr)TIMER_SAMPLE);
                Preview.Request r = sample;
                sample = null;
                if (r == null) return;
                if (speaking != 0) StopSpeaking();
                r.Text = L.T("Dobar dan, ovo je proba glasa eSpeak DS9.");
                r.Device = Device;
                Preview.Play(hwnd, r);   // 0 while converting: then nothing is heard
                return;
            }
            if (id != TIMER_SPEAK) return;
            W.KillTimer(hwnd, (IntPtr)TIMER_SPEAK);
            Speak();
        }

        // DS9: moving through a Variant list (Settings tab, Converter) says the sample sentence with that
        // variant, once the choice rests (author, 2027-01-01). Rate, pitch and volume come with the request.
        const int TIMER_SAMPLE = 2;
        static Preview.Request sample;

        public static void SampleSoon(Preview.Request r)
        {
            sample = r;
            W.SetTimer(hwnd, (IntPtr)TIMER_SAMPLE, 600, IntPtr.Zero);
        }

        // ---------- preview ----------

        static string PreviewFile { get { return Path.Combine(Path.GetTempPath(), "espeak-ds9-preview-variant.txt"); } }

        static void Speak()
        {
            string t = W.GetText(text);
            if (t.Trim().Length == 0) return;
            int li = (int)W.SendMessage(langBox, 0x147 /* CB_GETCURSEL */, IntPtr.Zero, IntPtr.Zero);
            string lang = li >= 0 && li < SettingsWindow.Languages.Count ? SettingsWindow.Languages[li].Code : "hr";
            string path;
            if ((int)W.SendMessage(bypass, W.BM_GETCHECK, IntPtr.Zero, IntPtr.Zero) == 1) path = original;
            else
            {
                path = PreviewFile;
                File.WriteAllText(path, variant.Text(null), Encoding.Default);
            }
            int di = (int)W.SendMessage(deviceBox, 0x147, IntPtr.Zero, IntPtr.Zero);
            speaking = Preview.Speak(hwnd, t, lang, path, di - 1);
            if (speaking == 0)
            {
                W.MessageBox(hwnd, L.T("Pretvarač upravo radi. Proba se može slušati kad pretvaranje završi."), Program.Title, W.MB_OK | W.MB_ICONINFORMATION);
                return;
            }
            W.SetWindowText(readButton, L.T("Zaust&avi"));
        }

        static void StopSpeaking()
        {
            Preview.Stop();
            speaking = 0;
            W.SetWindowText(readButton, L.T("Čit&aj"));
        }

        /// <summary>The waveOut device chosen for the preview, -1 = the default one.</summary>
        public static int Device { get { return (int)W.SendMessage(deviceBox, 0x147, IntPtr.Zero, IntPtr.Zero) - 1; } }

        public static void StopPreview() { if (speaking != 0) StopSpeaking(); }

        static void ReadOrStop() { if (speaking != 0) StopSpeaking(); else Speak(); }

        public static void PreviewMessage(uint msg, int gen)
        {
            if (msg == Preview.WM_PREVIEW_ERROR)
            {
                StopSpeaking();
                W.MessageBox(hwnd, L.F("Proba se ne može izgovoriti: {0}", Preview.lastError), Program.Title, W.MB_OK | W.MB_ICONERROR);
                return;
            }
            if (gen == speaking) { speaking = 0; W.SetWindowText(readButton, L.T("Čit&aj")); }
        }

        // ---------- commands ----------

        public static void Command(int id, int code)
        {
            if (id == ID_FILE) FileMenu();
            else if (id == ID_READ) ReadOrStop();
            else if (id == ID_BYPASS) { if (speaking != 0) Speak(); }
            else if (id == ID_PARAMS && code == 1 /* LBN_SELCHANGE */) SelectParam();
            else if (id == ID_VALUE && code == 0x300 /* EN_CHANGE */) ValueChanged();
            else if (id == ID_VALUE && code == 0x200 /* EN_KILLFOCUS */) SelectParam();   // an unfinished or out-of-range number goes back to the value
            else if (id == ID_DEVICE && code == 1 /* CBN_SELCHANGE */)
            {
                int di = (int)W.SendMessage(deviceBox, 0x147, IntPtr.Zero, IntPtr.Zero);
                Voices.SetText("PreviewDevice", di > 0 && di - 1 < devices.Count ? devices[di - 1] : "");
            }
            else if (id == CMD_NEW) New();
            else if (id == CMD_OPEN) Open();
            else if (id == CMD_SAVE) Save();
            else if (id == CMD_SAVE_AS) SaveAs();
            else if (id == CMD_OPEN_TEXT) OpenText();
        }

        static void FileMenu()
        {
            IntPtr m = W.CreatePopupMenu();
            W.AppendMenu(m, 0, (IntPtr)CMD_NEW, L.T("&Novo") + "\tCtrl+N");
            W.AppendMenu(m, 0, (IntPtr)CMD_OPEN, L.T("&Otvori...") + "\tCtrl+O");
            W.AppendMenu(m, 0, (IntPtr)CMD_SAVE, L.T("&Spremi") + "\tCtrl+S");
            W.AppendMenu(m, 0, (IntPtr)CMD_SAVE_AS, L.T("Spremi &kao..."));
            W.AppendMenu(m, 0x800 /* MF_SEPARATOR */, IntPtr.Zero, null);
            W.AppendMenu(m, 0, (IntPtr)CMD_OPEN_TEXT, L.T("Otvori &tekst za probu..."));
            W.RECT r;
            W.GetWindowRect(fileButton, out r);
            W2.SetForegroundWindow(hwnd);
            W.PostMessage(hwnd, W.WM_KEYDOWN, (IntPtr)0x28 /* VK_DOWN */, IntPtr.Zero);   // first item marked
            int cmd = W.TrackPopupMenu(m, 0x100 /* TPM_RETURNCMD */, r.L, r.B, 0, hwnd, IntPtr.Zero);
            W.DestroyMenu(m);
            if (cmd != 0) Command(cmd, 0);
        }

        public static bool PreTranslate(ref W2.MSG m, int key, bool ctrl, bool shift)
        {
            if (ctrl && !shift && key == 'N') { New(); return true; }
            if (ctrl && !shift && key == 'O') { Open(); return true; }
            if (ctrl && !shift && key == 'S') { Save(); return true; }
            if (key == 0x0D && !ctrl && m.hwnd != text && W.ClassOf(m.hwnd) != "Button") { ReadOrStop(); return true; }
            return false;
        }

        // The test text is multiline: Enter makes a new line, Tab and Esc work as in the rest of the dialog.
        static readonly SubclassProc textProc = TextProc;
        static IntPtr TextProc(IntPtr h, uint msg, IntPtr w, IntPtr l, IntPtr id, IntPtr data)
        {
            IntPtr r = W.DefSubclassProc(h, msg, w, l);
            if (msg == W.WM_GETDLGCODE)
            {
                bool enter = l != IntPtr.Zero && Marshal.ReadInt32(l, IntPtr.Size) == W.WM_KEYDOWN && (long)Marshal.ReadIntPtr(l, IntPtr.Size * 2) == 0x0D;
                if (enter) return (IntPtr)((long)r | 4 /* WANTALLKEYS */);
                r = (IntPtr)((long)r & ~(2L /* WANTTAB */ | 4L /* WANTALLKEYS */ | 8L /* HASSETSEL */));
            }
            return r;
        }

        // ---------- files ----------

        /// <summary>Asks about unsaved changes. False = the user cancelled.</summary>
        public static bool CanClose()
        {
            if (variant == null || !variant.Changed) return true;
            int a = W.MessageBox(hwnd, L.T("Varijanta je izmijenjena. Spremiti promjene?"), Program.Title, 3 /* MB_YESNOCANCEL */ | W.MB_ICONQUESTION);
            if (a == W.IDYES) return Save();
            return a == 7 /* IDNO */;
        }

        static void New()
        {
            if (!CanClose()) return;
            StopSpeaking();
            Load(Variant.New(), null);
        }


        // Variants are saved in their standard folder, espeak-data\voices\!v next to the engine
        // (author, 2026-12-29), where the voices and the other tabs find them. That folder is in
        // Program Files, so the file is written to a temporary one and copied in as administrator.

        static void Open()
        {
            if (!CanClose()) return;
            string f = FilePicker.Pick(hwnd, false, L.T("Otvori varijantu"), Voices.BuiltInVariantsDir, null);
            if (f == null) return;
            StopSpeaking();
            Load(Variant.Load(f), f);
        }

        static bool InBuiltIn(string path)
        {
            return path != null && string.Equals(Path.GetDirectoryName(Path.GetFullPath(path)).TrimEnd('\\'), Voices.BuiltInVariantsDir.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
        }

        static bool Save()
        {
            if (variant.Path == null) return SaveAs();
            return Write(variant.Path);
        }

        static bool SaveAs()
        {
            string start = variant.Path != null ? Path.GetFileName(variant.Path) : "";
            while (true)
            {
                string f = FilePicker.Pick(hwnd, true, L.T("Spremi varijantu kao"), Voices.BuiltInVariantsDir, start);
                if (f == null) return false;
                if (!InBuiltIn(f) || Voices.ValidVariantName(Path.GetFileName(f))) return Write(f);
                W.MessageBox(hwnd, L.T("Ime varijante smije imati samo engleska slova, brojke, crticu i podvlaku, najviše 30 znakova, bez nastavka."),
                    Program.Title, W.MB_OK | W.MB_ICONWARNING);
                start = Path.GetFileName(f);
            }
        }

        static bool Write(string path)
        {
            string name = Path.GetFileName(path);
            bool renamed = variant.Path == null || !string.Equals(Path.GetFileName(variant.Path), name, StringComparison.OrdinalIgnoreCase);
            string text = variant.Text(renamed ? name : null);
            if (InBuiltIn(path))
            {
                string temp = Path.Combine(Path.GetTempPath(), "espeak-ds9-variant-" + Guid.NewGuid().ToString("N"));
                File.WriteAllText(temp, text, Encoding.Default);
                int exit;
                try { exit = Program.Elevated(hwnd, new List<string> { "copy|" + temp + "|" + name }); }
                finally { try { File.Delete(temp); } catch { } }
                if (exit != 0)
                {
                    if (exit != -1) W.MessageBox(hwnd, L.T("Varijanta nije spremljena."), Program.Title, W.MB_OK | W.MB_ICONERROR);
                    return false;
                }
            }
            else File.WriteAllText(path, text, Encoding.Default);   // an export somewhere else
            variant.Saved(path);
            original = path;
            UpdateName();
            SettingsWindow.FillVariants(null);
            Converter.FillVariants();
            return true;
        }

        static void OpenText()
        {
            string f = FilePicker.Pick(hwnd, false, L.T("Otvori tekst za probu"), Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), null);
            if (f == null) return;
            byte[] b = File.ReadAllBytes(f);
            string s;
            try { s = new UTF8Encoding(false, true).GetString(b); if (s.Length > 0 && s[0] == '﻿') s = s.Substring(1); }
            catch (DecoderFallbackException) { s = Encoding.Default.GetString(b); }
            if (s.Length >= 2 && b.Length >= 2 && b[0] == 0xFF && b[1] == 0xFE) s = Encoding.Unicode.GetString(b, 2, b.Length - 2);
            W.SetWindowText(text, s.Replace("\r\n", "\n").Replace("\n", "\r\n"));
            W2.SetFocus(text);
        }

        public static string CheckReport()
        {
            var sb = new StringBuilder();
            sb.AppendLine("devices: " + string.Join(" / ", devices.ToArray()));
            sb.AppendLine("params: " + Variant.Params.Count + ", first: " + LineText(0) + ", last: " + LineText(Variant.Params.Count - 1));
            // the Michael file through the model: unchanged text, then one value changed
            string m = Path.Combine(Voices.BuiltInVariantsDir, "Michael");
            if (File.Exists(m))
            {
                Variant v = Variant.Load(m);
                sb.AppendLine("Michael unchanged equal: " + (v.Text(null).Replace("\r\n", "\n").TrimEnd() == File.ReadAllText(m).Replace("\r\n", "\n").TrimEnd()));
                v.Set(Variant.Params[3], 120);   // formant 0 frequency
                v.Set(Variant.Params[Variant.Params.Count - 1], 50);   // breath 8: a new line
                sb.AppendLine("Michael changed:");
                sb.Append(v.Text("Michael2"));
            }
            return sb.ToString();
        }
    }
}
