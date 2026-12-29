// W2.cs -- Win32 calls this program needs beyond Win32.cs.
using System;
using System.Runtime.InteropServices;

namespace EspeakDs9
{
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
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SendMessage(IntPtr h, uint msg, IntPtr w, string l);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool SetDlgItemText(IntPtr h, int id, string text);
        [DllImport("user32.dll")] public static extern int GetDlgCtrlID(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr GetParent(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr GetFocus();
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr CreateMenu();
        [DllImport("user32.dll")] public static extern bool SetMenu(IntPtr h, IntPtr menu);
        [DllImport("user32.dll")] public static extern int GetSystemMetrics(int index);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool InsertMenu(IntPtr m, uint pos, uint flags, IntPtr id, string text);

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
            Acc.TrackbarValue(tb);   // the real value for screen readers, not a percentage of the range
        }

        public static int TrackbarGet(IntPtr tb) { return (int)W.SendMessage(tb, 0x400 /* TBM_GETPOS */, IntPtr.Zero, IntPtr.Zero); }
    }
}
