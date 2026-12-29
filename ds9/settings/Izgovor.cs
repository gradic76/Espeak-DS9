// Izgovor.cs -- says a message to the screen reader without moving the focus, from a Win32
// dialog (the WPF live region is not there). The same two channels as Book Reader's
// ScreenReader.cs: a UIA notification (JAWS) and the NVDA Controller Client (NVDA); each reader
// ignores the other channel, so calling both does not speak twice (author, 2026-12-21).
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

static class Izgovor
{
    [DllImport("uiautomationcore.dll", CharSet = CharSet.Unicode)]
    static extern int UiaRaiseNotificationEvent(IRawElementProviderSimple provider, int kind, int processing, string display, string activity);

    [DllImport("uiautomationcore.dll")]
    static extern int UiaHostProviderFromHwnd(IntPtr hwnd, out IRawElementProviderSimple provider);

    [ComImport, Guid("d6dd68d1-86fd-4332-8666-9abedea2d24c"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IRawElementProviderSimple { }

    static readonly Dictionary<IntPtr, IRawElementProviderSimple> pruzatelji = new Dictionary<IntPtr, IRawElementProviderSimple>();
    static bool uiaNedostupan;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr LoadLibrary(string f);
    [DllImport("kernel32.dll")] static extern IntPtr GetProcAddress(IntPtr h, string n);
    [UnmanagedFunctionPointer(CallingConvention.StdCall, CharSet = CharSet.Unicode)] delegate int GovoriDelegat(string tekst);
    static GovoriDelegat nvdaGovori;
    static bool nvdaProbano;

    /// <summary>Speaks the text; never throws and never takes the focus.</summary>
    public static void Reci(IntPtr prozor, string tekst)
    {
        if (string.IsNullOrEmpty(tekst)) return;
        try { Uia(prozor, tekst); } catch { uiaNedostupan = true; }
        try { Nvda(tekst); } catch { }
    }

    static void Uia(IntPtr h, string tekst)
    {
        if (uiaNedostupan || h == IntPtr.Zero) return;
        IRawElementProviderSimple p;
        if (!pruzatelji.TryGetValue(h, out p))
        {
            if (UiaHostProviderFromHwnd(h, out p) != 0 || p == null) { uiaNedostupan = true; return; }
            pruzatelji[h] = p;
        }
        // 4 = Other, 3 = MostRecent: a reader drops what is stale instead of reading a backlog.
        UiaRaiseNotificationEvent(p, 4, 3, tekst, "");
    }

    /// <summary>A closed window has no use for its provider.</summary>
    public static void Zaboravi(IntPtr h) { pruzatelji.Remove(h); }

    // ---------- stopping speech when a window of the program is activated (author, 2026-12-27) ----------
    // The reader went on with what was left of the previous window before reading the new one. A CBT hook on the UI thread
    // hears of every activation before it happens (chat windows, dialogs, message boxes, those to come too), and speech
    // stops there: JAWS through its program interface (FreedomSci.JawsApi, RunFunction "StopSpeech"), NVDA through its controller.

    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int TisinaDelegat();
    static TisinaDelegat nvdaTisina;
    static object jaws;
    static bool jawsProbano;
    delegate IntPtr HookProc(int code, IntPtr w, IntPtr l);
    static readonly HookProc kuka = Kuka;
    static IntPtr kukaH;
    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr mod, uint thread);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();

    /// <summary>Installs the hook on the calling (UI) thread; once.</summary>
    public static void PrekidajPriAktiviranju()
    {
        if (kukaH == IntPtr.Zero) kukaH = SetWindowsHookEx(5 /* WH_CBT */, kuka, IntPtr.Zero, GetCurrentThreadId());
    }

    static IntPtr Kuka(int code, IntPtr w, IntPtr l)
    {
        if (code == 5 /* HCBT_ACTIVATE */) Prekini();
        return CallNextHookEx(kukaH, code, w, l);
    }

    /// <summary>Stops what the reader is saying now; never throws.</summary>
    public static void Prekini()
    {
        try
        {
            if (!jawsProbano)
            {
                jawsProbano = true;
                var t = Type.GetTypeFromProgID("FreedomSci.JawsApi");
                if (t != null) jaws = Activator.CreateInstance(t);
            }
            // JAWS' own script function: the API's StopSpeech method did nothing when called from here (measured 2026-12-27,
            // Gordan), RunFunction("StopSpeech") stops it.
            if (jaws != null) jaws.GetType().InvokeMember("RunFunction", System.Reflection.BindingFlags.InvokeMethod, null, jaws, new object[] { "StopSpeech" });
        }
        catch { jaws = null; }
        try
        {
            if (nvdaTisina == null && nvdaProbano == false) Nvda(null);
            if (nvdaTisina != null) nvdaTisina();
        }
        catch { }
    }

    static void Nvda(string tekst)
    {
        if (!nvdaProbano)
        {
            nvdaProbano = true;
            string put = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "nvdaControllerClient.dll");
            if (!File.Exists(put)) return;
            IntPtr dll = LoadLibrary(put);
            if (dll == IntPtr.Zero) return;
            IntPtr f = GetProcAddress(dll, "nvdaController_speakText");
            if (f != IntPtr.Zero) nvdaGovori = (GovoriDelegat)Marshal.GetDelegateForFunctionPointer(f, typeof(GovoriDelegat));
            IntPtr c = GetProcAddress(dll, "nvdaController_cancelSpeech");
            if (c != IntPtr.Zero) nvdaTisina = (TisinaDelegat)Marshal.GetDelegateForFunctionPointer(c, typeof(TisinaDelegat));
        }
        if (tekst != null && nvdaGovori != null) nvdaGovori(tekst);
    }
}
