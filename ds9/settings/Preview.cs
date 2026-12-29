// Preview.cs -- the program speaks by itself, through its own copy of the engine
// (espeak_ds9.dll, synchronous synthesis into memory): waveOut on the chosen device for the
// editor's preview, or a WAV or MP3 file for the converter. Not through SAPI or a screen reader.
// All engine calls are on one worker thread; a new request or Stop cuts the current one
// (generation counter), so moving a slider restarts the speech at once. A preview does not
// cut a running conversion.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace EspeakDs9
{
    static class Preview
    {
        public const uint WM_PREVIEW_DONE = W.WM_APP + 1, WM_PREVIEW_ERROR = W.WM_APP + 2,
            WM_CONVERT_PROGRESS = W.WM_APP + 3, WM_CONVERT_DONE = W.WM_APP + 4;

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
        [DllImport("espeak_ds9.dll", CallingConvention = CallingConvention.Cdecl)]
        static extern int espeak_SetParameter(int parameter, int value, int relative);

        public sealed class Request
        {
            public string Text, Language, VariantPath;
            public int Device;
            public int Gen;
            public int Rate = 100, Pitch = 50, Volume = 100;   // percent, 0..100, percent (as on tab 1)
            public string Output;                              // a file to write, or null to play
            public bool Mp3;
        }

        static readonly object lk = new object();
        static readonly AutoResetEvent wake = new AutoResetEvent(false);
        static Request pending;
        static volatile int gen;
        static Thread worker;
        static IntPtr notify;
        static int sampleRate;
        static SynthCallback keep;
        // state of the request being synthesized (worker thread only)
        static IntPtr waveOut;
        static readonly List<IntPtr> headers = new List<IntPtr>();
        static long queued;          // samples written to the device and not played yet
        static int myGen;
        static IAudioWriter writer;
        static short[] chunk = new short[0];
        static int textChars, lastPercent;
        public static volatile bool Converting;
        public static string lastError;

        /// <summary>Speaks text in a language (voice file name) with a variant file (null = none),
        /// on a waveOut device (-1 = default). Replaces whatever is being spoken.
        /// Returns 0 while a conversion runs.</summary>
        public static int Speak(IntPtr hwnd, string text, string language, string variantPath, int device)
        {
            if (Converting) return 0;
            return Queue(hwnd, new Request { Text = text, Language = language, VariantPath = variantPath, Device = device });
        }

        /// <summary>Converts text into a file: WM_CONVERT_PROGRESS (wParam percent), then WM_CONVERT_DONE
        /// (wParam generation, lParam 1 finished, 0 stopped) or WM_PREVIEW_ERROR (lParam 1).</summary>
        public static int Convert(IntPtr hwnd, Request r)
        {
            Converting = true;
            return Queue(hwnd, r);
        }

        /// <summary>Plays text with the parameters of a request (the converter's test). 0 while converting.</summary>
        public static int Play(IntPtr hwnd, Request r)
        {
            if (Converting) return 0;
            r.Output = null;
            return Queue(hwnd, r);
        }

        static int Queue(IntPtr hwnd, Request r)
        {
            lock (lk)
            {
                notify = hwnd;
                r.Gen = ++gen;
                pending = r;
                if (worker == null)
                {
                    worker = new Thread(Run) { IsBackground = true, Name = "engine" };
                    worker.Start();
                }
                wake.Set();
                return r.Gen;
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
                if (r == null) continue;
                if (r.Gen != gen) { if (r.Output != null) Converting = false; continue; }
                bool done = false;
                Thread.CurrentThread.Priority = r.Output != null ? ThreadPriority.BelowNormal : ThreadPriority.Normal;   // a conversion leaves the computer responsive
                try { done = Say(r); }
                catch (Exception e) { lastError = e.Message; W.PostMessage(notify, WM_PREVIEW_ERROR, (IntPtr)r.Gen, (IntPtr)(r.Output != null ? 1 : 0)); }
                if (r.Output != null) { Converting = false; W.PostMessage(notify, WM_CONVERT_DONE, (IntPtr)r.Gen, (IntPtr)(done ? 1 : 0)); }
                else W.PostMessage(notify, WM_PREVIEW_DONE, (IntPtr)r.Gen, IntPtr.Zero);
            }
        }

        static byte[] Ansi(string s) { return s == null ? null : Encoding.Default.GetBytes(s + "\0"); }

        /// <summary>For the command line (/convert): the same work on the calling thread.</summary>
        public static bool ConvertHere(Request r)
        {
            r.Gen = ++gen;
            return Say(r);
        }

        static bool Say(Request r)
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
            espeak_SetParameter(1 /* espeakRATE */, Math.Max(80, Math.Min(900, 175 * r.Rate / 100)), 0);
            espeak_SetParameter(2 /* espeakVOLUME */, Math.Max(0, Math.Min(200, r.Volume)), 0);
            espeak_SetParameter(3 /* espeakPITCH */, Math.Max(0, Math.Min(100, r.Pitch)), 0);
            myGen = r.Gen;
            byte[] t = Encoding.UTF8.GetBytes(r.Text + "\0");
            if (r.Output != null)
            {
                textChars = Math.Max(1, r.Text.Length);
                lastPercent = -1;
                bool ok = false;
                writer = r.Mp3 ? (IAudioWriter)new Mp3Writer(r.Output, 64) : new WavWriter(r.Output, sampleRate);
                try
                {
                    espeak_Synth(t, (UIntPtr)t.Length, 0, 1 /* POS_CHARACTER */, 0, 1 /* espeakCHARS_UTF8 */, IntPtr.Zero, IntPtr.Zero);
                    if (gen == myGen) { writer.Finish(); ok = true; }
                }
                finally
                {
                    writer.Dispose();
                    writer = null;
                    if (!ok) try { File.Delete(r.Output); } catch { }
                }
                return ok;
            }
            var fmt = new WAVEFORMATEX { wFormatTag = 1, nChannels = 1, nSamplesPerSec = sampleRate, nAvgBytesPerSec = sampleRate * 2, nBlockAlign = 2, wBitsPerSample = 16 };
            int res = waveOutOpen(out waveOut, r.Device < 0 ? 0xFFFFFFFF : (uint)r.Device, ref fmt, IntPtr.Zero, IntPtr.Zero, 0);
            if (res != 0) { waveOut = IntPtr.Zero; throw new InvalidOperationException("waveOutOpen " + res); }
            try
            {
                espeak_Synth(t, (UIntPtr)t.Length, 0, 1 /* POS_CHARACTER */, 0, 1 /* espeakCHARS_UTF8 */, IntPtr.Zero, IntPtr.Zero);
                // wait for the device to play everything, or for a newer request
                while (gen == myGen && !AllDone()) Thread.Sleep(15);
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
                queued = 0;
                waveOutClose(waveOut);
                waveOut = IntPtr.Zero;
            }
            return gen == myGen;
        }

        static int OnSynth(IntPtr wav, int n, IntPtr events)
        {
            if (gen != myGen) return 1;   // abort the synthesis
            if (writer != null)
            {
                if (wav != IntPtr.Zero && n > 0)
                {
                    if (chunk.Length < n) chunk = new short[n];
                    Marshal.Copy(wav, chunk, 0, n);
                    writer.Write(chunk, n);
                }
                // progress from the text position of word and sentence events (espeak_EVENT:
                // type, unique_identifier, text_position, length, audio_position, sample, user_data, id)
                if (events != IntPtr.Zero && notify != IntPtr.Zero)
                {
                    int pos = 0, size = 24 + 2 * IntPtr.Size;
                    for (IntPtr e = events; ; e = e + size)
                    {
                        int type = Marshal.ReadInt32(e, 0);
                        if (type == 0 /* LIST_TERMINATED */) break;
                        if (type == 1 || type == 2) pos = Math.Max(pos, Marshal.ReadInt32(e, 8));
                    }
                    if (pos > 0)
                    {
                        int pc = (int)Math.Min(99L, (long)pos * 100 / textChars);
                        if (pc != lastPercent) { lastPercent = pc; W.PostMessage(notify, WM_CONVERT_PROGRESS, (IntPtr)pc, IntPtr.Zero); }
                    }
                }
                return 0;
            }
            if (wav == IntPtr.Zero || n <= 0) return 0;
            int bytes = n * 2;
            IntPtr data = Marshal.AllocHGlobal(bytes);
            var buf = new byte[bytes];
            Marshal.Copy(wav, buf, 0, bytes);
            Marshal.Copy(buf, 0, data, bytes);
            IntPtr hd = Marshal.AllocHGlobal(HdrSize);
            Marshal.StructureToPtr(new WAVEHDR { lpData = data, dwBufferLength = (uint)bytes }, hd, false);
            waveOutPrepareHeader(waveOut, hd, HdrSize);
            waveOutWrite(waveOut, hd, HdrSize);
            headers.Add(hd);
            queued += n;
            // Stay about a second ahead of the device: a long text (a whole book in the converter's
            // test) is not synthesized at full speed into memory, which kept a core busy for minutes.
            while (gen == myGen)
            {
                Reap();
                if (queued < sampleRate) break;
                Thread.Sleep(20);
            }
            return 0;
        }

        /// <summary>Frees the buffers the device has played.</summary>
        static void Reap()
        {
            for (int i = headers.Count - 1; i >= 0; i--)
            {
                IntPtr h = headers[i];
                if ((Marshal.ReadInt32(h, FlagsOffset) & 1 /* WHDR_DONE */) == 0) continue;
                queued -= Marshal.ReadInt32(h, IntPtr.Size) / 2;   // dwBufferLength
                waveOutUnprepareHeader(waveOut, h, HdrSize);
                Marshal.FreeHGlobal(Marshal.ReadIntPtr(h, 0));
                Marshal.FreeHGlobal(h);
                headers.RemoveAt(i);
            }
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
}
