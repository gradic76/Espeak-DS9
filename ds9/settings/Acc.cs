// Acc.cs -- what a screen reader gets for a control, set directly (MSAA Dynamic Annotation,
// IAccPropServices.SetHwndPropStr), based on Skladiste\kod\win32\AccName.cs.
// Why: a trackbar gives screen readers the position as a percentage of its range: JAWS and NVDA
// said "20" for a rate of 100 (range 25..400) and in the variant editor (0..400) changed the
// number only every fourth arrow press (author, 2026-12-29). The real value is given instead,
// updated on every move (WM_HSCROLL comes while the trackbar handles the key, before the reader
// asks for the new value).
using System;
using System.Runtime.InteropServices;

namespace EspeakDs9
{
    static class Acc
    {
        [ComImport, Guid("6e26e776-04f0-495d-80e4-3330352e3169"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAccPropServices
        {
            void SetPropValue(IntPtr idString, int idStringLen, Guid idProp, object var);
            void SetPropServer(IntPtr idString, int idStringLen, IntPtr paProps, int cProps, IntPtr pServer, int annoScope);
            void ClearProps(IntPtr idString, int idStringLen, IntPtr paProps, int cProps);
            void SetHwndProp(IntPtr hwnd, uint idObject, uint idChild, Guid idProp, object var);
            void SetHwndPropStr(IntPtr hwnd, uint idObject, uint idChild, Guid idProp, [MarshalAs(UnmanagedType.LPWStr)] string str);
        }

        [ComImport, Guid("b5f8350b-0548-48b1-a6ee-88bd00b4a5e7")] class AccPropServices { }

        static readonly Guid PROPID_ACC_VALUE = new Guid("123fe443-211a-4615-9527-c45a7e93717a");
        static IAccPropServices svc;

        /// <summary>The value a screen reader gets for the control. Never throws.</summary>
        public static void SetValue(IntPtr h, string value)
        {
            try
            {
                if (svc == null) svc = (IAccPropServices)new AccPropServices();
                svc.SetHwndPropStr(h, 0xFFFFFFFC /* OBJID_CLIENT */, 0 /* CHILDID_SELF */, PROPID_ACC_VALUE, value ?? "");
            }
            catch { }
        }

        /// <summary>A trackbar's own position as its value.</summary>
        public static void TrackbarValue(IntPtr tb)
        {
            if (W.ClassOf(tb) == "msctls_trackbar32") SetValue(tb, W2.TrackbarGet(tb).ToString());
        }

        // JAWS still skipped a value now and then (author, 2026-12-29): it asks for the value as soon as
        // the trackbar reports the move, which can be before WM_HSCROLL reaches the dialog. So the
        // trackbar is subclassed and the value it is about to take is set before it moves.
        static readonly SubclassProc trackbarProc = TrackbarProc;

        public static void Watch(IntPtr tb)
        {
            W.SetWindowSubclass(tb, trackbarProc, (IntPtr)3, IntPtr.Zero);
            TrackbarValue(tb);
        }

        static IntPtr TrackbarProc(IntPtr h, uint msg, IntPtr w, IntPtr l, IntPtr id, IntPtr data)
        {
            try
            {
                if (msg == W.WM_KEYDOWN)
                {
                    int pos = W2.TrackbarGet(h);
                    int min = (int)W.SendMessage(h, 0x401 /* TBM_GETRANGEMIN */, IntPtr.Zero, IntPtr.Zero);
                    int max = (int)W.SendMessage(h, 0x402 /* TBM_GETRANGEMAX */, IntPtr.Zero, IntPtr.Zero);
                    int line = (int)W.SendMessage(h, 0x418 /* TBM_GETLINESIZE */, IntPtr.Zero, IntPtr.Zero);
                    int page = (int)W.SendMessage(h, 0x416 /* TBM_GETPAGESIZE */, IntPtr.Zero, IntPtr.Zero);
                    int next = pos;
                    switch ((int)w)
                    {
                        case 0x27: case 0x28: next = pos + line; break;   // Right, Down
                        case 0x25: case 0x26: next = pos - line; break;   // Left, Up
                        case 0x22: next = pos + page; break;              // Page Down
                        case 0x21: next = pos - page; break;              // Page Up
                        case 0x24: next = min; break;                     // Home
                        case 0x23: next = max; break;                     // End
                    }
                    if (next != pos) SetValue(h, Math.Max(min, Math.Min(max, next)).ToString());
                }
                IntPtr r = W.DefSubclassProc(h, msg, w, l);
                if (msg == W.WM_KEYDOWN) TrackbarValue(h);   // whatever it really took
                return r;
            }
            catch { return W.DefSubclassProc(h, msg, w, l); }
        }
    }
}
