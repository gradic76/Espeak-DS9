// Program.cs -- the eSpeak DS9 settings window (decisions: author, 2026-12-29,
// ds9\pregled\sucelje-prijedlog.txt). A real Win32 dialog with tabs:
// 1 Settings: languages by continent, a variant, Add; the registered voices with Remove;
//   base rate, pitch and volume; automatic language switching. Nothing is written before
//   OK or Apply. Voices are registered for all users (HKLM, so that JAWS and NVDA see them),
//   so Apply starts this program again elevated with /apply <request file>.
// 2 Variant editor: see Editor.cs.
// /uicheck makes the window without showing it and writes its controls to uicheck.txt.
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
            if (args.Length == 2 && args[0] == "/fixmp3")   // repairs an MP3 made before the gapless fix
            {
                try { return Mp3Writer.FixGapless(args[1]) >= 0 ? 0 : 1; } catch { return 2; }
            }
            if (args.Length == 3 && args[0] == "/text")   // the text the converter would read, for tests
            {
                try { File.WriteAllText(args[2], Documents.Read(args[1]), new UTF8Encoding(true)); return 0; } catch { return 2; }
            }
            if (args.Length >= 3 && args[0] == "/convert")
            {
                L.Init();
                try { return Converter.CommandLine(args); } catch (Exception e) { Console.Error.WriteLine(e.Message); return 2; }
            }
            if (args.Length >= 1 && args[0] == "/updatecheck")   // started by the voice, at most once a day; "force": test
            {
                L.Init();
                try { return Update.Background(args.Length > 1 && args[1] == "force"); } catch { return 2; }
            }
            bool check = args.Length >= 1 && args[0] == "/uicheck";
            L.Init(check && args.Length > 1 ? args[1] : null);   // /uicheck de: the window in another language
            W2.InitControls();
            SettingsWindow.Run(check);
            return 0;
        }

        public static string Title { get { return L.T("eSpeak DS9, postavke"); } }

        /// <summary>Runs a request (see Voices.ApplyRequest) as administrator.
        /// Returns the exit code, or -1 when the user refused (the message is shown here).</summary>
        public static int Elevated(IntPtr owner, List<string> lines)
        {
            string file = Path.Combine(Path.GetTempPath(), "espeak-ds9-voices-" + Guid.NewGuid().ToString("N") + ".txt");
            File.WriteAllLines(file, lines.ToArray(), new UTF8Encoding(false));
            try
            {
                var psi = new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName, "/apply \"" + file + "\"")
                { UseShellExecute = true, Verb = "runas" };
                using (Process p = Process.Start(psi)) { p.WaitForExit(); return p.ExitCode; }
            }
            catch (Win32Exception e)
            {
                if (e.NativeErrorCode == 1223 /* cancelled */)
                {
                    W.MessageBox(owner, L.T("Promjena nije provedena, jer administratorska prava nisu dana."), Title, W.MB_OK | W.MB_ICONWARNING);
                    return -1;
                }
                throw;
            }
            finally { try { File.Delete(file); } catch { } }
        }
    }

    static class SettingsWindow
    {
        const int ID_TABS = 100, ID_TREE_LABEL = 101, ID_TREE = 102, ID_VARIANT_LABEL = 103, ID_VARIANT = 104,
            ID_ADD = 105, ID_LIST_LABEL = 106, ID_LIST = 107, ID_REMOVE = 108,
            ID_RATE_LABEL = 109, ID_RATE = 110, ID_PITCH_LABEL = 111, ID_PITCH = 112, ID_VOLUME_LABEL = 113, ID_VOLUME = 114,
            ID_SWITCH = 115, ID_APPLY = 116, ID_CANCEL = 117, ID_UPDATECHECK = 118,
            CMD_HELP = 500, CMD_WHATS_NEW = 501, CMD_ABOUT = 502, CMD_EXIT = 503, CMD_UPDATE = 504;
        static readonly int[] page1 = { ID_TREE_LABEL, ID_TREE, ID_VARIANT_LABEL, ID_VARIANT, ID_ADD, ID_LIST_LABEL, ID_LIST, ID_REMOVE,
            ID_RATE_LABEL, ID_RATE, ID_PITCH_LABEL, ID_PITCH, ID_VOLUME_LABEL, ID_VOLUME, ID_SWITCH, ID_UPDATECHECK };

        static readonly DlgProc proc = Proc;
        public static IntPtr Hwnd;
        static IntPtr tabs, tree, variantBox, list, removeButton, rate, pitch, volume, switchBox, updateBox;
        public static List<Language> Languages;
        static List<KeyValuePair<string, string>> variants;
        static readonly Dictionary<IntPtr, Language> itemLanguage = new Dictionary<IntPtr, Language>();
        static List<VoiceEntry> registered, wanted;
        static bool checkMode;
        static int page;

        public static void Run(bool check)
        {
            checkMode = check;
            var t = new DlgTemplate();
            const uint TAB = W.WS_TABSTOP;
            t.Add(TAB | 0x4000000 /* WS_CLIPSIBLINGS */, 0, 4, 4, 292, 258, ID_TABS, "SysTabControl32", "");
            // tab 1
            t.Add(W.SS_LEFT, 0, 12, 22, 130, 9, ID_TREE_LABEL, W.STATIC, L.T("&Jezici:"));
            t.Add(TAB | 0x1 | 0x2 | 0x4 | 0x20 /* HASBUTTONS, HASLINES, LINESATROOT, SHOWSELALWAYS */, W.WS_EX_CLIENTEDGE,
                12, 32, 130, 222, ID_TREE, "SysTreeView32", "");
            t.Add(W.SS_LEFT, 0, 150, 22, 138, 9, ID_VARIANT_LABEL, W.STATIC, L.T("&Varijanta:"));
            t.Add(TAB | W.CBS_DROPDOWNLIST | W.WS_VSCROLL, 0, 150, 32, 138, 150, ID_VARIANT, W.COMBOBOX, "");
            t.Add(TAB, 0, 150, 48, 60, 14, ID_ADD, W.BUTTON, L.T("&Dodaj"));
            t.Add(W.SS_LEFT, 0, 150, 68, 138, 9, ID_LIST_LABEL, W.STATIC, L.T("&Registrirani glasovi:"));
            t.Add(TAB | W.WS_VSCROLL | 0x1 /* LBS_NOTIFY */ | 0x800000 /* WS_BORDER */, 0, 150, 78, 138, 50, ID_LIST, (ushort)0x83 /* LISTBOX */, "");
            t.Add(TAB, 0, 150, 130, 60, 14, ID_REMOVE, W.BUTTON, L.T("&Ukloni"));
            t.Add(W.SS_LEFT, 0, 150, 148, 138, 9, ID_RATE_LABEL, W.STATIC, L.T("&Brzina (posto):"));
            t.Add(TAB, 0, 150, 158, 138, 14, ID_RATE, "msctls_trackbar32", "");
            t.Add(W.SS_LEFT, 0, 150, 175, 138, 9, ID_PITCH_LABEL, W.STATIC, L.T("V&isina:"));
            t.Add(TAB, 0, 150, 185, 138, 14, ID_PITCH, "msctls_trackbar32", "");
            t.Add(W.SS_LEFT, 0, 150, 202, 138, 9, ID_VOLUME_LABEL, W.STATIC, L.T("&Glasnoća (posto):"));
            t.Add(TAB, 0, 150, 212, 138, 14, ID_VOLUME, "msctls_trackbar32", "");
            t.Add(TAB | W.BS_AUTOCHECKBOX, 0, 150, 230, 140, 10, ID_SWITCH, W.BUTTON, L.T("&Automatska promjena jezika"));
            t.Add(TAB | W.BS_AUTOCHECKBOX, 0, 150, 244, 140, 10, ID_UPDATECHECK, W.BUTTON, L.T("Provjeravaj &nove inačice"));
            // tab 2
            Editor.AddControls(t);
            // tab 3
            Converter.AddControls(t);
            // buttons
            t.Add(TAB | 1 /* BS_DEFPUSHBUTTON */, 0, 134, 270, 50, 14, W.IDOK, W.BUTTON, L.T("U redu"));
            // Not IDCANCEL: Esc does not close the window, only Alt+F4, Cancel and Exit do (author, 2026-12-29).
            t.Add(TAB, 0, 188, 270, 50, 14, ID_CANCEL, W.BUTTON, L.T("Odustani"));
            t.Add(TAB, 0, 242, 270, 54, 14, ID_APPLY, W.BUTTON, L.T("&Primijeni"));
            // Not visible yet: shown after the pages are in place (JAWS reads hidden labels otherwise).
            IntPtr p = t.Build(Program.Title, W.WS_POPUP | W.WS_CAPTION | W.WS_SYSMENU | W.WS_MINIMIZEBOX | W.DS_MODALFRAME | W.DS_CENTER,
                W.WS_EX_APPWINDOW, 300, 290);
            Hwnd = W.CreateDialogIndirectParam(W.GetModuleHandle(IntPtr.Zero), p, IntPtr.Zero, proc, IntPtr.Zero);
            Marshal.FreeHGlobal(p);
            if (Hwnd == IntPtr.Zero) return;
            if (check) { Check(); return; }
            W2.ShowWindow(Hwnd, 5 /* SW_SHOW */);
            W2.SetForegroundWindow(Hwnd);
            W2.SetFocus(tree);

            W2.MSG m;
            while (W2.GetMessage(out m, IntPtr.Zero, 0, 0) > 0)
            {
                if (PreTranslate(ref m)) continue;
                if (W2.IsDialogMessage(Hwnd, ref m)) continue;
                W2.TranslateMessage(ref m);
                W2.DispatchMessage(ref m);
            }
        }

        /// <summary>/uicheck: the window is made but never shown (it would take the focus);
        /// its controls, per page, are written to uicheck.txt next to the program.</summary>
        static void Check()
        {
            var sb = new StringBuilder();
            for (int pg = 0; pg < 3; pg++)
            {
                ShowPage(pg);
                sb.AppendLine("== page " + (pg + 1));
                foreach (IntPtr c in W.Children(Hwnd))
                    if (W2.IsWindowVisible(c) || true)
                    {
                        bool vis = (W2.GetWindowLong(c, -16) & 0x10000000) != 0;
                        if (vis) sb.AppendLine(W.ClassOf(c) + " | " + W.GetText(c) + (W.IsWindowEnabled(c) ? "" : " (disabled)"));
                    }
            }
            sb.AppendLine("tree items: " + (int)W.SendMessage(tree, 0x1105 /* TVM_GETCOUNT */, IntPtr.Zero, IntPtr.Zero)
                + ", languages: " + Languages.Count + ", variants: " + variants.Count);
            foreach (var v in variants) if (v.Key.StartsWith(Voices.UserPrefix)) sb.AppendLine("  user variant " + v.Key);
            sb.AppendLine("registered:");
            foreach (VoiceEntry e in registered) sb.AppendLine("  " + e.Key + " | " + e.Name + " | " + e.VoiceName);
            sb.Append(Editor.CheckReport());
            File.WriteAllText(Path.Combine(Voices.DataDir, "uicheck.txt"), sb.ToString(), new UTF8Encoding(true));
            W.DestroyWindow(Hwnd);
        }

        /// <summary>Keys the dialog manager does not do: Ctrl+Tab and Ctrl+Shift+Tab between tabs
        /// (convention for all programs), Delete in the voice list, the editor's keys.</summary>
        static bool PreTranslate(ref W2.MSG m)
        {
            if (m.message != W.WM_KEYDOWN) return false;
            int key = (int)m.wParam;
            bool ctrl = W2.GetKeyState(0x11) < 0, shift = W2.GetKeyState(0x10) < 0;
            if (key == 0x09 && ctrl)
            {
                int n = (int)W.SendMessage(tabs, 0x1304 /* TCM_GETITEMCOUNT */, IntPtr.Zero, IntPtr.Zero);
                int next = (page + (shift ? n - 1 : 1)) % n;
                W.SendMessage(tabs, 0x130C /* TCM_SETCURSEL */, (IntPtr)next, IntPtr.Zero);
                ShowPage(next);
                W2.SetFocus(tabs);
                return true;
            }
            if (page == 0 && key == 0x2E /* VK_DELETE */ && m.hwnd == list && !ctrl && !shift) { Remove(); return true; }
            if (page == 1) return Editor.PreTranslate(ref m, key, ctrl, shift);
            if (page == 2) return Converter.PreTranslate(ref m, key, ctrl);
            return false;
        }

        static void ShowPage(int pg)
        {
            page = pg;
            foreach (int id in page1) W2.ShowWindow(W.GetDlgItem(Hwnd, id), pg == 0 ? 5 : 0);
            Editor.Show(pg == 1);
            Converter.Show(pg == 2);
        }

        static IntPtr Proc(IntPtr h, uint msg, IntPtr w, IntPtr l)
        {
            try
            {
                switch (msg)
                {
                    case W.WM_INITDIALOG:
                        Hwnd = h;
                        Init();
                        return IntPtr.Zero;   // focus is set after showing
                    case W.WM_COMMAND:
                        int id = W.Low(w), code = W.High(w);
                        if (id == W.IDOK) { if (Apply() && CanClose()) Close(); }
                        else if (id == ID_CANCEL || id == CMD_EXIT) { if (CanClose()) Close(); }
                        else if (id == W.IDCANCEL) { }   // Esc: nothing
                        else if (id == CMD_HELP) Info.Help(Hwnd);
                        else if (id == CMD_WHATS_NEW) Info.WhatsNew(Hwnd);
                        else if (id == CMD_ABOUT) Info.About(Hwnd);
                        else if (id == CMD_UPDATE) Update.Manual(Hwnd);
                        else if (id == ID_APPLY) Apply();
                        else if (id == ID_ADD) Add();
                        else if (id == ID_REMOVE) Remove();
                        else if (id == ID_LIST && code == 1 /* LBN_SELCHANGE */) UpdateRemove();
                        else if (id == ID_VARIANT && code == 1 /* CBN_SELCHANGE */) SampleVariant();
                        else if (id >= 400) Converter.Command(id, code);
                        else Editor.Command(id, code);
                        return (IntPtr)1;
                    case 0x4E /* WM_NOTIFY */:
                        if (Marshal.ReadIntPtr(l, 0) == tabs && Marshal.ReadInt32(l, 2 * IntPtr.Size) == -551 /* TCN_SELCHANGE */)
                            ShowPage((int)W.SendMessage(tabs, 0x130B /* TCM_GETCURSEL */, IntPtr.Zero, IntPtr.Zero));
                        return IntPtr.Zero;
                    case 0x114 /* WM_HSCROLL */:
                        Acc.TrackbarValue(l);   // every trackbar: its value for screen readers
                        return IntPtr.Zero;
                    case W.WM_TIMER:
                        Editor.Timer((int)w);
                        return IntPtr.Zero;
                    case Preview.WM_PREVIEW_DONE:
                        if (!Converter.PreviewDone((int)w)) Editor.PreviewMessage(msg, (int)w);
                        return IntPtr.Zero;
                    case Preview.WM_PREVIEW_ERROR:
                        if ((long)l == 1) Converter.Failed(); else Editor.PreviewMessage(msg, (int)w);
                        return IntPtr.Zero;
                    case Preview.WM_CONVERT_PROGRESS:
                        Converter.Progress((int)w);
                        return IntPtr.Zero;
                    case Preview.WM_CONVERT_DONE:
                        Converter.Done((int)w, (long)l == 1);
                        return IntPtr.Zero;
                    case W.WM_HELP:
                        Info.Help(h);
                        return (IntPtr)1;
                    case W.WM_CLOSE:
                        if (CanClose()) Close();
                        return (IntPtr)1;
                }
            }
            catch (Exception e)
            {
                if (checkMode) { File.AppendAllText(Path.Combine(Voices.DataDir, "uicheck.txt"), "ERROR " + e + Environment.NewLine); return IntPtr.Zero; }
                W.MessageBox(h, e.Message, Program.Title, W.MB_OK | W.MB_ICONERROR);
            }
            return IntPtr.Zero;
        }

        static bool CanClose() { return Editor.CanClose() && Converter.CanClose(); }

        /// <summary>The menu bar: Help (F1), What's New, About, Exit (Alt+F4). The window grows by the menu's height.</summary>
        static void AddMenu()
        {
            IntPtr bar = W2.CreateMenu(), m = W.CreatePopupMenu();
            W.AppendMenu(m, 0, (IntPtr)CMD_HELP, L.T("&Pomoć") + "	F1");
            W.AppendMenu(m, 0, (IntPtr)CMD_WHATS_NEW, L.T("Š&to je novo"));
            W.AppendMenu(m, 0, (IntPtr)CMD_UPDATE, L.T("Provjeri &nove inačice"));
            W.AppendMenu(m, 0, (IntPtr)CMD_ABOUT, L.T("&O programu"));
            W.AppendMenu(m, 0x800 /* MF_SEPARATOR */, IntPtr.Zero, null);
            W.AppendMenu(m, 0, (IntPtr)CMD_EXIT, L.T("&Izlaz") + "	Alt+F4");
            W.AppendMenu(bar, 0x10 /* MF_POPUP */, m, L.T("Po&moć"));
            W.RECT r;
            W.GetWindowRect(Hwnd, out r);
            W2.SetMenu(Hwnd, bar);
            W2.SetWindowPos(Hwnd, IntPtr.Zero, 0, 0, r.R - r.L, r.B - r.T + W2.GetSystemMetrics(15 /* SM_CYMENU */), 0x2 | 0x4 /* NOMOVE, NOZORDER */);
        }

        /// <summary>The window gets the program's icon (taskbar, Alt+Tab), from the icon built into the exe.</summary>
        static void SetIcon()
        {
            IntPtr large, small;
            if (W.ExtractIconEx(System.Reflection.Assembly.GetExecutingAssembly().Location, 0, out large, out small, 1) > 0)
            {
                if (large != IntPtr.Zero) W.SendMessage(Hwnd, W.WM_SETICON, (IntPtr)1 /* ICON_BIG */, large);
                if (small != IntPtr.Zero) W.SendMessage(Hwnd, W.WM_SETICON, IntPtr.Zero /* ICON_SMALL */, small);
            }
        }

        static void Close()
        {
            Preview.Stop();
            W.DestroyWindow(Hwnd);
            W2.PostQuitMessage(0);
        }

        // ---------- filling ----------

        static void Init()
        {
            tabs = W.GetDlgItem(Hwnd, ID_TABS);
            tree = W.GetDlgItem(Hwnd, ID_TREE);
            variantBox = W.GetDlgItem(Hwnd, ID_VARIANT);
            list = W.GetDlgItem(Hwnd, ID_LIST);
            removeButton = W.GetDlgItem(Hwnd, ID_REMOVE);
            rate = W.GetDlgItem(Hwnd, ID_RATE);
            pitch = W.GetDlgItem(Hwnd, ID_PITCH);
            volume = W.GetDlgItem(Hwnd, ID_VOLUME);
            switchBox = W.GetDlgItem(Hwnd, ID_SWITCH);
            updateBox = W.GetDlgItem(Hwnd, ID_UPDATECHECK);

            W2.AddTab(tabs, 0, L.T("Postavke"));
            W2.AddTab(tabs, 1, L.T("Uređivač varijanti"));
            W2.AddTab(tabs, 2, L.T("Pretvarač"));

            Languages = Voices.Languages();
            itemLanguage.Clear();
            IntPtr selectFirst = IntPtr.Zero;
            foreach (string continent in Voices.Continents)
            {
                IntPtr node = IntPtr.Zero;
                foreach (Language lang in Languages)
                {
                    if (lang.Continent != continent) continue;
                    if (node == IntPtr.Zero) node = W2.TreeAdd(tree, IntPtr.Zero, L.T(continent));
                    IntPtr item = W2.TreeAdd(tree, node, L.T(lang.Name) + " (" + lang.Code + ")");
                    itemLanguage[item] = lang;
                }
                if (selectFirst == IntPtr.Zero) selectFirst = node;
            }
            if (selectFirst != IntPtr.Zero) W.SendMessage(tree, 0x110B /* TVM_SELECTITEM */, (IntPtr)9 /* TVGN_CARET */, selectFirst);

            FillVariants(null);

            registered = Voices.Registered();
            wanted = new List<VoiceEntry>(registered);
            FillList(null);

            // 100 equal steps each (author, 2026-12-29): JAWS speaks a trackbar as a percentage of its range,
            // so with 100 steps it counts 0..100 without skipping; NVDA gets the real value (Acc).
            W2.TrackbarSetup(rate, 20, 420, 4, 20, Snap(Voices.GetSetting("Rate", 100), 20, 420, 4));
            W2.TrackbarSetup(pitch, 0, 100, 1, 10, Snap(Voices.GetSetting("Pitch", 50), 0, 100, 1));
            W2.TrackbarSetup(volume, 0, 200, 2, 20, Snap(Voices.GetSetting("Volume", 100), 0, 200, 2));
            W.SendMessage(switchBox, W.BM_SETCHECK, (IntPtr)(Voices.GetSetting("LanguageSwitch", 0) != 0 ? 1 : 0), IntPtr.Zero);
            W.SendMessage(updateBox, W.BM_SETCHECK, (IntPtr)(Voices.GetSetting("UpdateCheck", 1) != 0 ? 1 : 0), IntPtr.Zero);

            AddMenu();
            SetIcon();
            Editor.Init(Hwnd);
            Converter.Init(Hwnd);
            ShowPage(0);
        }

        /// <summary>Fills the variant box again (after the editor saved one), keeping or choosing a variant.</summary>
        public static void FillVariants(string select)
        {
            if (select == null && variants != null)
            {
                int cur = (int)W.SendMessage(variantBox, 0x147 /* CB_GETCURSEL */, IntPtr.Zero, IntPtr.Zero);
                if (cur > 0 && cur - 1 < variants.Count) select = variants[cur - 1].Key;
            }
            variants = Voices.Variants();
            W.SendMessage(variantBox, 0x14B /* CB_RESETCONTENT */, IntPtr.Zero, IntPtr.Zero);
            W.SendMessage(variantBox, 0x143 /* CB_ADDSTRING */, IntPtr.Zero, L.T("(zadana)"));
            int sel = 0;
            for (int i = 0; i < variants.Count; i++)
            {
                W.SendMessage(variantBox, 0x143, IntPtr.Zero, Voices.VariantDisplay(variants[i].Key));
                if (variants[i].Key == select) sel = i + 1;
            }
            W.SendMessage(variantBox, 0x14E /* CB_SETCURSEL */, (IntPtr)sel, IntPtr.Zero);
        }

        static int Clamp(int v, int lo, int hi) { return v < lo ? lo : v > hi ? hi : v; }

        /// <summary>The nearest step of a 100-step trackbar.</summary>
        static int Snap(int v, int lo, int hi, int step) { v = Clamp(v, lo, hi); return lo + (int)Math.Round((v - lo) / (double)step) * step; }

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

        /// <summary>The chosen variant says the sample sentence in the language the tree is on (else the
        /// interface language), with the rate, pitch and volume set on this tab.</summary>
        static void SampleVariant()
        {
            IntPtr cur = W.SendMessage(tree, 0x110A /* TVM_GETNEXTITEM */, (IntPtr)9 /* TVGN_CARET */, IntPtr.Zero);
            Language lang;
            string code = cur != IntPtr.Zero && itemLanguage.TryGetValue(cur, out lang) ? lang.Code : L.Current.Split('-')[0].ToLowerInvariant();
            int vi = (int)W.SendMessage(variantBox, 0x147 /* CB_GETCURSEL */, IntPtr.Zero, IntPtr.Zero);
            Editor.SampleSoon(new Preview.Request
            {
                Language = code,
                VariantPath = vi > 0 && vi - 1 < variants.Count ? variants[vi - 1].Value : null,
                Rate = W2.TrackbarGet(rate), Pitch = W2.TrackbarGet(pitch), Volume = W2.TrackbarGet(volume),
            });
        }

        static void Add()
        {
            IntPtr cur = W.SendMessage(tree, 0x110A /* TVM_GETNEXTITEM */, (IntPtr)9 /* TVGN_CARET */, IntPtr.Zero);
            Language lang;
            if (cur == IntPtr.Zero || !itemLanguage.TryGetValue(cur, out lang))
            {
                W.MessageBox(Hwnd, L.T("U stablu Jezici odaberite jezik, a ne kontinent."), Program.Title, W.MB_OK | W.MB_ICONINFORMATION);
                return;
            }
            int vi = (int)W.SendMessage(variantBox, 0x147 /* CB_GETCURSEL */, IntPtr.Zero, IntPtr.Zero);
            KeyValuePair<string, string>? variant = null;
            if (vi > 0 && vi - 1 < variants.Count) variant = variants[vi - 1];
            VoiceEntry e = Voices.Make(lang.Code, variant.HasValue ? variant.Value.Key : null);
            if (variant.HasValue && variant.Value.Key.StartsWith(Voices.UserPrefix)) e.Source = variant.Value.Value;
            if (!wanted.Exists(x => string.Equals(x.Key, e.Key, StringComparison.OrdinalIgnoreCase)))
            {
                wanted.Add(e);
                wanted.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            }
            FillList(e.Key);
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
            Voices.SetSetting("UpdateCheck", (int)W.SendMessage(updateBox, W.BM_GETCHECK, IntPtr.Zero, IntPtr.Zero) == 1 ? 1 : 0);

            var lines = new List<string>();
            foreach (VoiceEntry r in registered)
                if (!wanted.Exists(x => string.Equals(x.Key, r.Key, StringComparison.OrdinalIgnoreCase))) lines.Add("remove|" + r.Key);
            foreach (VoiceEntry e in wanted)
                if (!registered.Exists(x => string.Equals(x.Key, e.Key, StringComparison.OrdinalIgnoreCase)))
                    lines.Add("add|" + e.Key + "|" + e.VoiceName + "|" + (e.Source ?? ""));
            if (lines.Count == 0) return true;

            int exit = Program.Elevated(Hwnd, lines);
            if (exit == -1) return false;
            string keep = null;
            int sel = (int)W.SendMessage(list, 0x188, IntPtr.Zero, IntPtr.Zero);
            if (sel >= 0 && sel < wanted.Count) keep = wanted[sel].Key;
            registered = Voices.Registered();
            wanted = new List<VoiceEntry>(registered);
            FillList(keep);
            if (exit != 0)
            {
                W.MessageBox(Hwnd, L.T("Registracija glasova nije uspjela do kraja. Popis prikazuje glasove koji su sada registrirani."),
                    Program.Title, W.MB_OK | W.MB_ICONERROR);
                return false;
            }
            return true;
        }
    }
}
