// Program.cs -- the eSpeak DS9 settings window (decisions: author, 2026-12-29,
// ds9\pregled\sucelje-prijedlog.txt). A real Win32 dialog with tabs; tab 1, Settings:
// languages by continent with check boxes, a variant, Add; the registered voices with Remove;
// base rate, pitch and volume; automatic language switching. Nothing is written before
// OK or Apply. The voices are registered for all users (HKLM, so that JAWS and NVDA see them),
// so Apply starts this program again elevated with /apply <request file>.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace EspeakDs9
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length == 2 && args[0] == "/apply")
            {
                try { return Voices.ApplyRequest(args[1]); } catch { return 2; }
            }
            L.Init();
            W2.InitControls();
            SettingsWindow.Run(args.Length == 1 && args[0] == "/uicheck");
            return 0;
        }
    }

    static class SettingsWindow
    {
        const int ID_TABS = 100, ID_TREE_LABEL = 101, ID_TREE = 102, ID_VARIANT_LABEL = 103, ID_VARIANT = 104,
            ID_ADD = 105, ID_LIST_LABEL = 106, ID_LIST = 107, ID_REMOVE = 108,
            ID_RATE_LABEL = 109, ID_RATE = 110, ID_PITCH_LABEL = 111, ID_PITCH = 112, ID_VOLUME_LABEL = 113, ID_VOLUME = 114,
            ID_SWITCH = 115, ID_APPLY = 116;

        static readonly DlgProc proc = Proc;
        static IntPtr hwnd, tabs, tree, variantBox, list, removeButton, rate, pitch, volume, switchBox;
        static List<Language> languages;
        static List<string> variants;
        static readonly Dictionary<IntPtr, Language> itemLanguage = new Dictionary<IntPtr, Language>();
        static List<VoiceEntry> registered, wanted;
        static bool checkMode;

        public static void Run(bool check)
        {
            checkMode = check;
            var t = new DlgTemplate();
            const uint TAB = W.WS_TABSTOP;
            t.Add(TAB | 0x4000000 /* WS_CLIPSIBLINGS */, 0, 4, 4, 292, 258, ID_TABS, "SysTabControl32", "");
            t.Add(W.SS_LEFT, 0, 12, 22, 130, 9, ID_TREE_LABEL, W.STATIC, L.T("&Jezici:"));
            t.Add(TAB | 0x1 | 0x2 | 0x4 | 0x20 /* HASBUTTONS, HASLINES, LINESATROOT, SHOWSELALWAYS */, W.WS_EX_CLIENTEDGE,
                12, 32, 130, 222, ID_TREE, "SysTreeView32", "");
            t.Add(W.SS_LEFT, 0, 150, 22, 138, 9, ID_VARIANT_LABEL, W.STATIC, L.T("&Varijanta:"));
            t.Add(TAB | W.CBS_DROPDOWNLIST | W.WS_VSCROLL, 0, 150, 32, 138, 120, ID_VARIANT, W.COMBOBOX, "");
            t.Add(TAB, 0, 150, 48, 60, 14, ID_ADD, W.BUTTON, L.T("&Dodaj"));
            t.Add(W.SS_LEFT, 0, 150, 68, 138, 9, ID_LIST_LABEL, W.STATIC, L.T("&Registrirani glasovi:"));
            t.Add(TAB | W.WS_VSCROLL | 0x1 /* LBS_NOTIFY */ | 0x800000 /* WS_BORDER */, 0, 150, 78, 138, 60, ID_LIST, (ushort)0x83 /* LISTBOX */, "");
            t.Add(TAB, 0, 150, 140, 60, 14, ID_REMOVE, W.BUTTON, L.T("&Ukloni"));
            t.Add(W.SS_LEFT, 0, 150, 162, 138, 9, ID_RATE_LABEL, W.STATIC, L.T("&Brzina (posto):"));
            t.Add(TAB, 0, 150, 172, 138, 14, ID_RATE, "msctls_trackbar32", "");
            t.Add(W.SS_LEFT, 0, 150, 190, 138, 9, ID_PITCH_LABEL, W.STATIC, L.T("V&isina:"));
            t.Add(TAB, 0, 150, 200, 138, 14, ID_PITCH, "msctls_trackbar32", "");
            t.Add(W.SS_LEFT, 0, 150, 218, 138, 9, ID_VOLUME_LABEL, W.STATIC, L.T("&Glasnoća (posto):"));
            t.Add(TAB, 0, 150, 228, 138, 14, ID_VOLUME, "msctls_trackbar32", "");
            t.Add(TAB | W.BS_AUTOCHECKBOX, 0, 150, 246, 140, 10, ID_SWITCH, W.BUTTON, L.T("&Automatska promjena jezika"));
            t.Add(TAB | 1 /* BS_DEFPUSHBUTTON */, 0, 134, 270, 50, 14, W.IDOK, W.BUTTON, L.T("U redu"));
            t.Add(TAB, 0, 188, 270, 50, 14, W.IDCANCEL, W.BUTTON, L.T("Odustani"));
            t.Add(TAB, 0, 242, 270, 54, 14, ID_APPLY, W.BUTTON, L.T("&Primijeni"));
            // Not visible yet: shown after everything is in place (JAWS reads hidden labels otherwise).
            IntPtr p = t.Build(L.T("eSpeak DS9, postavke"), W.WS_POPUP | W.WS_CAPTION | W.WS_SYSMENU | W.WS_MINIMIZEBOX | W.DS_MODALFRAME | W.DS_CENTER,
                W.WS_EX_APPWINDOW, 300, 290);
            // the template has WS_VISIBLE only on the controls, not on the dialog
            hwnd = W.CreateDialogIndirectParam(W.GetModuleHandle(IntPtr.Zero), p, IntPtr.Zero, proc, IntPtr.Zero);
            Marshal.FreeHGlobal(p);
            if (hwnd == IntPtr.Zero) return;
            if (check) { Check(); return; }
            W2.ShowWindow(hwnd, 5 /* SW_SHOW */);
            W2.SetForegroundWindow(hwnd);
            W2.SetFocus(tree);

            W2.MSG m;
            while (W2.GetMessage(out m, IntPtr.Zero, 0, 0) > 0)
            {
                if (PreTranslate(ref m)) continue;
                if (W2.IsDialogMessage(hwnd, ref m)) continue;
                W2.TranslateMessage(ref m);
                W2.DispatchMessage(ref m);
            }
        }


        /// <summary>/uicheck: the window is made but never shown (it would take the focus);
        /// its controls, tree and list are written to uicheck.txt next to the program.</summary>
        static void Check()
        {
            var sb = new StringBuilder();
            foreach (IntPtr c in W.Children(hwnd))
                sb.AppendLine(W.ClassOf(c) + " | " + W.GetText(c) + (W.IsWindowEnabled(c) ? "" : " (disabled)"));
            int items = (int)W.SendMessage(tree, 0x1105 /* TVM_GETCOUNT */, IntPtr.Zero, IntPtr.Zero);
            sb.AppendLine("tree items: " + items + ", languages: " + languages.Count + ", variants: " + variants.Count);
            foreach (Language lang in languages) sb.AppendLine("  " + lang.Continent + " / " + lang.Name + " (" + lang.Code + ") lcid " + Voices.Lcid(lang.Code));
            sb.AppendLine("registered:");
            foreach (VoiceEntry e in registered) sb.AppendLine("  " + e.Key + " | " + e.Name + " | " + e.VoiceName);
            sb.AppendLine("rate " + W2.TrackbarGet(rate) + ", pitch " + W2.TrackbarGet(pitch) + ", volume " + W2.TrackbarGet(volume));
            File.WriteAllText(Path.Combine(Voices.DataDir, "uicheck.txt"), sb.ToString(), new UTF8Encoding(true));
            W.DestroyWindow(hwnd);
        }

        /// <summary>Keys the dialog manager does not do: Ctrl+Tab between tabs (convention for all
        /// programs), Delete in the voice list.</summary>
        static bool PreTranslate(ref W2.MSG m)
        {
            if (m.message != W.WM_KEYDOWN) return false;
            int key = (int)m.wParam;
            bool ctrl = W2.GetKeyState(0x11) < 0, shift = W2.GetKeyState(0x10) < 0;
            if (key == 0x09 && ctrl)
            {
                int n = (int)W.SendMessage(tabs, 0x1304 /* TCM_GETITEMCOUNT */, IntPtr.Zero, IntPtr.Zero);
                if (n > 1)
                {
                    int cur = (int)W.SendMessage(tabs, 0x130B /* TCM_GETCURSEL */, IntPtr.Zero, IntPtr.Zero);
                    W.SendMessage(tabs, 0x130C /* TCM_SETCURSEL */, (IntPtr)((cur + (shift ? n - 1 : 1)) % n), IntPtr.Zero);
                    W2.SetFocus(tabs);
                }
                return true;
            }
            if (key == 0x2E /* VK_DELETE */ && m.hwnd == list && !ctrl && !shift) { Remove(); return true; }
            return false;
        }

        static IntPtr Proc(IntPtr h, uint msg, IntPtr w, IntPtr l)
        {
            try
            {
                switch (msg)
                {
                    case W.WM_INITDIALOG:
                        hwnd = h;
                        Init();
                        return IntPtr.Zero;   // focus is set after showing
                    case W.WM_COMMAND:
                        int id = W.Low(w), code = W.High(w);
                        if (id == W.IDOK) { if (Apply()) Close(); }
                        else if (id == W.IDCANCEL) Close();
                        else if (id == ID_APPLY) Apply();
                        else if (id == ID_ADD) Add();
                        else if (id == ID_REMOVE) Remove();
                        else if (id == ID_LIST && code == 1 /* LBN_SELCHANGE */) UpdateRemove();
                        return (IntPtr)1;
                    case W.WM_CLOSE:
                        Close();
                        return (IntPtr)1;
                }
            }
            catch (Exception e)
            {
                if (checkMode) { File.AppendAllText(Path.Combine(Voices.DataDir, "uicheck.txt"), "ERROR " + e + Environment.NewLine); return IntPtr.Zero; }
                W.MessageBox(h, e.Message, L.T("eSpeak DS9, postavke"), W.MB_OK | W.MB_ICONERROR);
            }
            return IntPtr.Zero;
        }

        static void Close()
        {
            W.DestroyWindow(hwnd);
            W2.PostQuitMessage(0);
        }

        // ---------- filling ----------

        static void Init()
        {
            tabs = W.GetDlgItem(hwnd, ID_TABS);
            tree = W.GetDlgItem(hwnd, ID_TREE);
            variantBox = W.GetDlgItem(hwnd, ID_VARIANT);
            list = W.GetDlgItem(hwnd, ID_LIST);
            removeButton = W.GetDlgItem(hwnd, ID_REMOVE);
            rate = W.GetDlgItem(hwnd, ID_RATE);
            pitch = W.GetDlgItem(hwnd, ID_PITCH);
            volume = W.GetDlgItem(hwnd, ID_VOLUME);
            switchBox = W.GetDlgItem(hwnd, ID_SWITCH);

            W2.AddTab(tabs, 0, L.T("Postavke"));

            // check boxes: set after creating, before filling (documented for TVS_CHECKBOXES)
            W2.SetWindowLong(tree, -16 /* GWL_STYLE */, W2.GetWindowLong(tree, -16) | 0x100 /* TVS_CHECKBOXES */);
            languages = Voices.Languages();
            itemLanguage.Clear();
            IntPtr selectFirst = IntPtr.Zero;
            foreach (string continent in Voices.Continents)
            {
                IntPtr node = IntPtr.Zero;
                foreach (Language lang in languages)
                {
                    if (lang.Continent != continent) continue;
                    if (node == IntPtr.Zero)
                    {
                        node = W2.TreeAdd(tree, IntPtr.Zero, L.T(continent));
                        W2.TreeSetCheck(tree, node, 0);   // a continent has no check box
                    }
                    IntPtr item = W2.TreeAdd(tree, node, L.T(lang.Name) + " (" + lang.Code + ")");
                    itemLanguage[item] = lang;
                }
                if (selectFirst == IntPtr.Zero) selectFirst = node;
            }
            if (selectFirst != IntPtr.Zero) W.SendMessage(tree, 0x110B /* TVM_SELECTITEM */, (IntPtr)9 /* TVGN_CARET */, selectFirst);

            variants = Voices.Variants();
            W.SendMessage(variantBox, 0x143 /* CB_ADDSTRING */, IntPtr.Zero, L.T("(zadana)"));
            foreach (string v in variants) W.SendMessage(variantBox, 0x143, IntPtr.Zero, v);
            W.SendMessage(variantBox, 0x14E /* CB_SETCURSEL */, IntPtr.Zero, IntPtr.Zero);

            registered = Voices.Registered();
            wanted = new List<VoiceEntry>(registered);
            FillList(null);

            W2.TrackbarSetup(rate, 25, 400, 5, 25, Clamp(Voices.GetSetting("Rate", 100), 25, 400));
            W2.TrackbarSetup(pitch, 0, 100, 1, 10, Clamp(Voices.GetSetting("Pitch", 50), 0, 100));
            W2.TrackbarSetup(volume, 0, 200, 5, 25, Clamp(Voices.GetSetting("Volume", 100), 0, 200));
            W.SendMessage(switchBox, W.BM_SETCHECK, (IntPtr)(Voices.GetSetting("LanguageSwitch", 0) != 0 ? 1 : 0), IntPtr.Zero);
        }

        static int Clamp(int v, int lo, int hi) { return v < lo ? lo : v > hi ? hi : v; }

        static void FillList(string selectKey)
        {
            W.SendMessage(list, 0x184 /* LB_RESETCONTENT */, IntPtr.Zero, IntPtr.Zero);
            int sel = -1;
            for (int i = 0; i < wanted.Count; i++)
            {
                W.SendMessage(list, 0x180 /* LB_ADDSTRING */, IntPtr.Zero, wanted[i].Name);
                if (wanted[i].Key == selectKey) sel = i;
            }
            if (sel < 0 && wanted.Count > 0) sel = 0;
            W.SendMessage(list, 0x186 /* LB_SETCURSEL */, (IntPtr)sel, IntPtr.Zero);
            UpdateRemove();
        }

        static void UpdateRemove()
        {
            int sel = (int)W.SendMessage(list, 0x188 /* LB_GETCURSEL */, IntPtr.Zero, IntPtr.Zero);
            W.EnableWindow(removeButton, sel >= 0);
        }

        // ---------- Add and Remove (only the list; the registry changes on OK or Apply) ----------

        static void Add()
        {
            var chosen = new List<Language>();
            foreach (var kv in itemLanguage)
                if (W2.TreeGetCheck(tree, kv.Key) == 2) chosen.Add(kv.Value);
            if (chosen.Count == 0)
            {
                // nothing checked: the language the tree is on
                IntPtr cur = W.SendMessage(tree, 0x110A /* TVM_GETNEXTITEM */, (IntPtr)9 /* TVGN_CARET */, IntPtr.Zero);
                Language lang;
                if (cur != IntPtr.Zero && itemLanguage.TryGetValue(cur, out lang)) chosen.Add(lang);
            }
            if (chosen.Count == 0)
            {
                W.MessageBox(hwnd, L.T("Označite jedan ili više jezika u stablu Jezici."), L.T("eSpeak DS9, postavke"), W.MB_OK | W.MB_ICONINFORMATION);
                return;
            }
            int vi = (int)W.SendMessage(variantBox, 0x147 /* CB_GETCURSEL */, IntPtr.Zero, IntPtr.Zero);
            string variant = vi > 0 && vi - 1 < variants.Count ? variants[vi - 1] : null;
            string last = null;
            foreach (Language lang in chosen)
            {
                VoiceEntry e = Voices.Make(lang.Code, variant);
                last = e.Key;
                if (wanted.Exists(x => string.Equals(x.Key, e.Key, StringComparison.OrdinalIgnoreCase))) continue;
                wanted.Add(e);
            }
            foreach (var kv in itemLanguage) if (W2.TreeGetCheck(tree, kv.Key) == 2) W2.TreeSetCheck(tree, kv.Key, 1);
            wanted.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            FillList(last);
        }

        static void Remove()
        {
            int sel = (int)W.SendMessage(list, 0x188 /* LB_GETCURSEL */, IntPtr.Zero, IntPtr.Zero);
            if (sel < 0 || sel >= wanted.Count) return;
            wanted.RemoveAt(sel);
            FillList(sel < wanted.Count ? wanted[sel].Key : (wanted.Count > 0 ? wanted[wanted.Count - 1].Key : null));
            if (wanted.Count == 0) W2.SetFocus(list);   // Remove went grey; keep the focus somewhere sensible
        }

        // ---------- OK and Apply ----------

        static bool Apply()
        {
            Voices.SetSetting("Rate", W2.TrackbarGet(rate));
            Voices.SetSetting("Pitch", W2.TrackbarGet(pitch));
            Voices.SetSetting("Volume", W2.TrackbarGet(volume));
            Voices.SetSetting("LanguageSwitch", (int)W.SendMessage(switchBox, W.BM_GETCHECK, IntPtr.Zero, IntPtr.Zero) == 1 ? 1 : 0);

            var lines = new List<string>();
            foreach (VoiceEntry r in registered)
                if (!wanted.Exists(x => string.Equals(x.Key, r.Key, StringComparison.OrdinalIgnoreCase))) lines.Add("remove|" + r.Key);
            foreach (VoiceEntry e in wanted)
                if (!registered.Exists(x => string.Equals(x.Key, e.Key, StringComparison.OrdinalIgnoreCase))) lines.Add("add|" + e.Key + "|" + e.VoiceName);
            if (lines.Count == 0) return true;

            string file = Path.Combine(Path.GetTempPath(), "espeak-ds9-voices-" + Guid.NewGuid().ToString("N") + ".txt");
            File.WriteAllLines(file, lines.ToArray(), new UTF8Encoding(false));
            int exit;
            try
            {
                var psi = new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName, "/apply \"" + file + "\"")
                { UseShellExecute = true, Verb = "runas" };
                using (Process p = Process.Start(psi)) { p.WaitForExit(); exit = p.ExitCode; }
            }
            catch (Win32Exception e)
            {
                exit = -1;
                if (e.NativeErrorCode == 1223 /* cancelled */)
                {
                    W.MessageBox(hwnd, L.T("Glasovi nisu registrirani ni uklonjeni, jer administratorska prava nisu dana. Ostale postavke su spremljene."),
                        L.T("eSpeak DS9, postavke"), W.MB_OK | W.MB_ICONWARNING);
                    return false;
                }
            }
            finally { try { File.Delete(file); } catch { } }

            string keep = null;
            int sel = (int)W.SendMessage(list, 0x188, IntPtr.Zero, IntPtr.Zero);
            if (sel >= 0 && sel < wanted.Count) keep = wanted[sel].Key;
            registered = Voices.Registered();
            wanted = new List<VoiceEntry>(registered);
            FillList(keep);
            if (exit != 0)
            {
                W.MessageBox(hwnd, L.T("Registracija glasova nije uspjela do kraja. Popis prikazuje glasove koji su sada registrirani."),
                    L.T("eSpeak DS9, postavke"), W.MB_OK | W.MB_ICONERROR);
                return false;
            }
            return true;
        }
    }

    /// <summary>Win32 calls this program needs beyond Win32.cs.</summary>
    static class W2
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct MSG { public IntPtr hwnd; public uint message; public IntPtr wParam, lParam; public uint time; public int x, y; }

        [DllImport("user32.dll")] public static extern int GetMessage(out MSG m, IntPtr h, uint min, uint max);
        [DllImport("user32.dll")] public static extern bool TranslateMessage(ref MSG m);
        [DllImport("user32.dll")] public static extern IntPtr DispatchMessage(ref MSG m);
        [DllImport("user32.dll")] public static extern bool IsDialogMessage(IntPtr h, ref MSG m);
        [DllImport("user32.dll")] public static extern void PostQuitMessage(int code);
        [DllImport("user32.dll")] public static extern short GetKeyState(int key);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr SetFocus(IntPtr h);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int index);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int index, int value);

        [StructLayout(LayoutKind.Sequential)] struct INITCOMMONCONTROLSEX { public int size; public uint icc; }
        [DllImport("comctl32.dll")] static extern bool InitCommonControlsEx(ref INITCOMMONCONTROLSEX icc);
        public static void InitControls()
        {
            var i = new INITCOMMONCONTROLSEX { size = 8, icc = 0x4 | 0x2 | 0x8 /* BAR, TREEVIEW, TAB */ };
            InitCommonControlsEx(ref i);
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct TCITEM { public uint mask, state, stateMask; [MarshalAs(UnmanagedType.LPWStr)] public string text; public int cchTextMax, image; public IntPtr lParam; }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, uint msg, IntPtr w, ref TCITEM l);
        public static void AddTab(IntPtr tabs, int index, string text)
        {
            var it = new TCITEM { mask = 1 /* TCIF_TEXT */, text = text };
            SendMessage(tabs, 0x133E /* TCM_INSERTITEMW */, (IntPtr)index, ref it);
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct TVINSERTSTRUCT
        {
            public IntPtr hParent, hInsertAfter;
            public uint mask; public IntPtr hItem; public uint state, stateMask;
            [MarshalAs(UnmanagedType.LPWStr)] public string pszText;
            public int cchTextMax, iImage, iSelectedImage, cChildren; public IntPtr lParam;
        }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct TVITEM
        {
            public uint mask; public IntPtr hItem; public uint state, stateMask;
            public IntPtr pszText; public int cchTextMax, iImage, iSelectedImage, cChildren; public IntPtr lParam;
        }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, uint msg, IntPtr w, ref TVINSERTSTRUCT l);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, uint msg, IntPtr w, ref TVITEM l);

        public static IntPtr TreeAdd(IntPtr tree, IntPtr parent, string text)
        {
            var ins = new TVINSERTSTRUCT { hParent = parent, hInsertAfter = (IntPtr)(-65534) /* TVI_LAST */, mask = 0x1 /* TEXT */, pszText = text };
            return SendMessage(tree, 0x1132 /* TVM_INSERTITEMW */, IntPtr.Zero, ref ins);
        }

        /// <summary>State image: 0 none, 1 unchecked, 2 checked.</summary>
        public static void TreeSetCheck(IntPtr tree, IntPtr item, int state)
        {
            var it = new TVITEM { mask = 0x8 /* TVIF_STATE */, hItem = item, state = (uint)(state << 12), stateMask = 0xF000 };
            SendMessage(tree, 0x113F /* TVM_SETITEMW */, IntPtr.Zero, ref it);
        }

        public static int TreeGetCheck(IntPtr tree, IntPtr item)
        {
            return ((int)W.SendMessage(tree, 0x1127 /* TVM_GETITEMSTATE */, item, (IntPtr)0xF000) >> 12) & 0xF;
        }

        public static void TrackbarSetup(IntPtr tb, int min, int max, int line, int page, int pos)
        {
            W.SendMessage(tb, 0x407 /* TBM_SETRANGEMIN */, IntPtr.Zero, (IntPtr)min);
            W.SendMessage(tb, 0x408 /* TBM_SETRANGEMAX */, IntPtr.Zero, (IntPtr)max);
            W.SendMessage(tb, 0x417 /* TBM_SETLINESIZE */, IntPtr.Zero, (IntPtr)line);
            W.SendMessage(tb, 0x415 /* TBM_SETPAGESIZE */, IntPtr.Zero, (IntPtr)page);
            W.SendMessage(tb, 0x405 /* TBM_SETPOS */, (IntPtr)1, (IntPtr)pos);
        }

        public static int TrackbarGet(IntPtr tb) { return (int)W.SendMessage(tb, 0x400 /* TBM_GETPOS */, IntPtr.Zero, IntPtr.Zero); }
    }
}
