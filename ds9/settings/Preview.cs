// Preview.cs -- the program speaks by itself, through its own copy of the engine
// (espeak_ds9.dll, synchronous synthesis into memory) and waveOut on the chosen device,
// not through SAPI or a screen reader. All engine calls are on one worker thread; a new
// request or Stop cuts the current one (generation counter), so moving a slider restarts
// the speech at once.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace EspeakDs9
{
    static class Preview
    {
        public const uint WM_PREVIEW_DONE = W.WM_APP + 1, WM_PREVIEW_ERROR = W.WM_APP + 2;

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        delegate int SynthCallback(IntPtr wav, int numsamples, IntPtr events);
        [DllImport("espeak_ds9.dll", CallingConvention = CallingConvention.Cdecl)]
        static extern int espeak_Initialize(int output, int buflength, byte[] path, int options);
        [DllImport("espeak_ds9.dll", CallingConvention = CallingConvention.Cdecl)]
        static extern void espeak_SetSynthCallback(SynthCallback cb);
        [DllImport("espeak_ds9.dll", CallingConvention = CallingConvention.Cdecl)]
        static extern int espeak_ds9_SetVoiceVariantFile(byte[] voice, byte[] variantPath);
        [DllImport("espeak_ds9.dll", CallingConvention = CallingConvention.Cdecl)]
        static extern int espeak_Synth(byte[] text, UIntPtr size, uint position, int positionType, uint endPosition, uint flags, IntPtr uid, IntPtr userData);

        sealed class Request { public string Text, Language, VariantPath; public int Device; public int Gen; }

        static readonly object lk = new object();
        static readonly AutoResetEvent wake = new AutoResetEvent(false);
        static Request pending;
        static volatile int gen;
        static Thread worker;
        static IntPtr notify;
        static int sampleRate;
        static SynthCallback keep;
        // playback state of the request being synthesized (worker thread only)
        static IntPtr waveOut;
        static readonly List<IntPtr> headers = new List<IntPtr>();
        static int myGen;
        public static int Playing;   // generation now being spoken, 0 = silent

        /// <summary>Speaks text in a language (voice file name) with a variant file (null = none),
        /// on a waveOut device (-1 = default). Replaces whatever is being spoken.</summary>
        public static int Speak(IntPtr hwnd, string text, string language, string variantPath, int device)
        {
            lock (lk)
            {
                notify = hwnd;
                int g = ++gen;
                pending = new Request { Text = text, Language = language, VariantPath = variantPath, Device = device, Gen = g };
                if (worker == null)
                {
                    worker = new Thread(Run) { IsBackground = true, Name = "preview" };
                    worker.Start();
                }
                wake.Set();
                return g;
            }
        }

        public static void Stop() { lock (lk) { gen++; pending = null; } }

        static void Run()
        {
            while (true)
            {
                wake.WaitOne();
                Request r;
                lock (lk) { r = pending; pending = null; }
                if (r == null || r.Gen != gen) continue;
                try { Say(r); }
                catch (Exception e) { lastError = e.Message; W.PostMessage(notify, WM_PREVIEW_ERROR, IntPtr.Zero, IntPtr.Zero); }
                Playing = 0;
                W.PostMessage(notify, WM_PREVIEW_DONE, (IntPtr)r.Gen, IntPtr.Zero);
            }
        }

        public static string lastError;

        static byte[] Ansi(string s) { return s == null ? null : Encoding.Default.GetBytes(s + "\0"); }

        static void Say(Request r)
        {
            if (sampleRate == 0)
            {
                sampleRate = espeak_Initialize(2 /* SYNCHRONOUS */, 0, Ansi(Voices.DataDir), 0);
                if (sampleRate <= 0) { sampleRate = 0; throw new InvalidOperationException("espeak_Initialize"); }
                keep = OnSynth;
                espeak_SetSynthCallback(keep);
            }
            if (espeak_ds9_SetVoiceVariantFile(Ansi(r.Language), Ansi(r.VariantPath)) != 0)
                espeak_ds9_SetVoiceVariantFile(Ansi(r.Language), null);
            myGen = r.Gen;
            Playing = r.Gen;
            var fmt = new WAVEFORMATEX { wFormatTag = 1, nChannels = 1, nSamplesPerSec = sampleRate, nAvgBytesPerSec = sampleRate * 2, nBlockAlign = 2, wBitsPerSample = 16 };
            int res = waveOutOpen(out waveOut, r.Device < 0 ? 0xFFFFFFFF : (uint)r.Device, ref fmt, IntPtr.Zero, IntPtr.Zero, 0);
            if (res != 0) { waveOut = IntPtr.Zero; throw new InvalidOperationException("waveOutOpen " + res); }
            try
            {
                byte[] t = Encoding.UTF8.GetBytes(r.Text + "\0");
                espeak_Synth(t, (UIntPtr)t.Length, 0, 1 /* POS_CHARACTER */, 0, 1 /* espeakCHARS_UTF8 */, IntPtr.Zero, IntPtr.Zero);
                // wait for the device to play everything, or for a newer request
                while (gen == myGen && !AllDone()) Thread.Sleep(15);
                if (gen != myGen) waveOutReset(waveOut);
            }
            finally
            {
                waveOutReset(waveOut);
                foreach (IntPtr h in headers)
                {
                    waveOutUnprepareHeader(waveOut, h, HdrSize);
                    Marshal.FreeHGlobal(Marshal.ReadIntPtr(h, 0));
                    Marshal.FreeHGlobal(h);
                }
                headers.Clear();
                waveOutClose(waveOut);
                waveOut = IntPtr.Zero;
            }
        }

        static int OnSynth(IntPtr wav, int n, IntPtr events)
        {
            if (gen != myGen) return 1;   // abort the synthesis
            if (wav == IntPtr.Zero || n <= 0) return 0;
            int bytes = n * 2;
            IntPtr data = Marshal.AllocHGlobal(bytes);
            var buf = new byte[bytes];
            Marshal.Copy(wav, buf, 0, bytes);
            Marshal.Copy(buf, 0, data, bytes);
            IntPtr h = Marshal.AllocHGlobal(HdrSize);
            Marshal.StructureToPtr(new WAVEHDR { lpData = data, dwBufferLength = (uint)bytes }, h, false);
            waveOutPrepareHeader(waveOut, h, HdrSize);
            waveOutWrite(waveOut, h, HdrSize);
            headers.Add(h);
            return 0;
        }

        static bool AllDone()
        {
            foreach (IntPtr h in headers)
                if ((Marshal.ReadInt32(h, FlagsOffset) & 1 /* WHDR_DONE */) == 0) return false;
            return true;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 2)]
        struct WAVEFORMATEX { public ushort wFormatTag, nChannels; public int nSamplesPerSec, nAvgBytesPerSec; public ushort nBlockAlign, wBitsPerSample, cbSize; }
        [StructLayout(LayoutKind.Sequential)]
        struct WAVEHDR { public IntPtr lpData; public uint dwBufferLength, dwBytesRecorded; public IntPtr dwUser; public uint dwFlags, dwLoops; public IntPtr lpNext, reserved; }
        static readonly int HdrSize = Marshal.SizeOf(typeof(WAVEHDR));
        static readonly int FlagsOffset = (int)Marshal.OffsetOf(typeof(WAVEHDR), "dwFlags");

        [DllImport("winmm.dll")] static extern int waveOutOpen(out IntPtr h, uint device, ref WAVEFORMATEX fmt, IntPtr cb, IntPtr inst, uint flags);
        [DllImport("winmm.dll")] static extern int waveOutPrepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] static extern int waveOutUnprepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] static extern int waveOutWrite(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] static extern int waveOutReset(IntPtr h);
        [DllImport("winmm.dll")] static extern int waveOutClose(IntPtr h);
    }

    /// <summary>waveOut devices with their full names (waveOut caps cut names at 31 characters,
    /// so the name comes from the endpoint the device belongs to).</summary>
    static class AudioDevices
    {
        [DllImport("winmm.dll")] static extern int waveOutGetNumDevs();
        [DllImport("winmm.dll", CharSet = CharSet.Unicode)] static extern int waveOutGetDevCaps(IntPtr id, ref WAVEOUTCAPS caps, int size);
        [DllImport("winmm.dll")] static extern int waveOutMessage(IntPtr id, uint msg, ref int size, IntPtr unused);
        [DllImport("winmm.dll")] static extern int waveOutMessage(IntPtr id, uint msg, IntPtr buf, int size);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct WAVEOUTCAPS { public ushort mid, pid; public uint version; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string name; public uint formats; public ushort channels, reserved; public uint support; }

        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumeratorCo { }
        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceEnumerator
        {
            int EnumAudioEndpoints(int flow, int mask, out IntPtr devices);
            int GetDefaultAudioEndpoint(int flow, int role, out IntPtr device);
            [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
        }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDevice
        {
            int Activate(ref Guid iid, int ctx, IntPtr p, out IntPtr o);
            [PreserveSig] int OpenPropertyStore(int access, out IPropertyStore store);
        }
        [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IPropertyStore
        {
            int GetCount(out int n);
            int GetAt(int i, out PROPERTYKEY key);
            [PreserveSig] int GetValue(ref PROPERTYKEY key, out PROPVARIANT v);
        }
        [StructLayout(LayoutKind.Sequential)] struct PROPERTYKEY { public Guid fmtid; public int pid; }
        [StructLayout(LayoutKind.Sequential)] struct PROPVARIANT { public ushort vt, r1, r2, r3; public IntPtr p; public IntPtr p2; }

        /// <summary>Names of the waveOut devices, index = device id.</summary>
        public static List<string> Names()
        {
            var r = new List<string>();
            IMMDeviceEnumerator en = null;
            try { en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCo(); } catch { }
            int n = waveOutGetNumDevs();
            for (int i = 0; i < n; i++)
            {
                string name = null;
                try { if (en != null) name = EndpointName(en, i); } catch { }
                if (string.IsNullOrEmpty(name))
                {
                    var caps = new WAVEOUTCAPS();
                    waveOutGetDevCaps((IntPtr)i, ref caps, Marshal.SizeOf(typeof(WAVEOUTCAPS)));
                    name = caps.name;
                }
                r.Add(name);
            }
            return r;
        }

        static string EndpointName(IMMDeviceEnumerator en, int id)
        {
            int size = 0;
            if (waveOutMessage((IntPtr)id, 0x812 /* DRV_QUERYFUNCTIONINSTANCEIDSIZE */, ref size, IntPtr.Zero) != 0 || size <= 0) return null;
            IntPtr buf = Marshal.AllocHGlobal(size);
            try
            {
                if (waveOutMessage((IntPtr)id, 0x811 /* DRV_QUERYFUNCTIONINSTANCEID */, buf, size) != 0) return null;
                string endpoint = Marshal.PtrToStringUni(buf);
                IMMDevice dev;
                if (en.GetDevice(endpoint, out dev) != 0 || dev == null) return null;
                IPropertyStore store;
                if (dev.OpenPropertyStore(0 /* STGM_READ */, out store) != 0 || store == null) return null;
                var key = new PROPERTYKEY { fmtid = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), pid = 14 /* FriendlyName */ };
                PROPVARIANT v;
                if (store.GetValue(ref key, out v) != 0 || v.vt != 31 /* VT_LPWSTR */) return null;
                return Marshal.PtrToStringUni(v.p);
            }
            finally { Marshal.FreeHGlobal(buf); }
        }
    }
}
