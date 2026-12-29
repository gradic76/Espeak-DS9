// AudioFile.cs -- the converter's output: WAV as eSpeak gives it (22050 Hz, mono, 16 bit), or MP3
// through the encoder that comes with Windows (Media Foundation; the package does not grow).
// The Windows MP3 encoder takes MPEG-1 rates only (32, 44.1, 48 kHz), so the samples are doubled
// to 44100 Hz with linear interpolation: nothing is added above the original band.
// Media Foundation is called through its vtables directly (slot numbers from mfobjects.h and
// mfreadwrite.h), which needs far less code than declaring the whole interfaces.
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace EspeakDs9
{
    interface IAudioWriter : IDisposable
    {
        void Write(short[] samples, int count);
        void Finish();
    }

    sealed class WavWriter : IAudioWriter
    {
        readonly FileStream f;
        readonly BinaryWriter w;
        readonly int rate;
        long bytes;

        public WavWriter(string path, int rate)
        {
            this.rate = rate;
            f = new FileStream(path, FileMode.Create, FileAccess.Write);
            w = new BinaryWriter(f);
            Header();
        }

        void Header()
        {
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write((uint)Math.Min(uint.MaxValue, 36 + bytes)); w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write((uint)Math.Min(uint.MaxValue - 36, bytes));
        }

        public void Write(short[] s, int n)
        {
            for (int i = 0; i < n; i++) w.Write(s[i]);
            bytes += n * 2;
        }

        public void Finish() { f.Position = 0; Header(); w.Flush(); }
        public void Dispose() { w.Close(); }
    }

    sealed class Mp3Writer : IAudioWriter
    {
        const int OutRate = 44100;
        IntPtr writer, inType, outType;
        int stream;
        long time;     // 100 ns units
        short last;
        bool started;
        bool finished;
        readonly string path;

        [DllImport("mfplat.dll")] static extern int MFStartup(uint version, uint flags);
        [DllImport("mfplat.dll")] static extern int MFShutdown();
        [DllImport("mfplat.dll")] static extern int MFCreateMediaType(out IntPtr t);
        [DllImport("mfplat.dll")] static extern int MFCreateSample(out IntPtr s);
        [DllImport("mfplat.dll")] static extern int MFCreateMemoryBuffer(int max, out IntPtr b);
        [DllImport("mfreadwrite.dll", CharSet = CharSet.Unicode)] static extern int MFCreateSinkWriterFromURL(string url, IntPtr byteStream, IntPtr attrs, out IntPtr writer);

        delegate uint DRelease(IntPtr self);
        delegate int DSetU32(IntPtr self, ref Guid key, int value);
        delegate int DSetGuid(IntPtr self, ref Guid key, ref Guid value);
        delegate int DI64(IntPtr self, long v);
        delegate int DPtr(IntPtr self, IntPtr p);
        delegate int DAddStream(IntPtr self, IntPtr type, out int index);
        delegate int DSetInput(IntPtr self, int index, IntPtr type, IntPtr attrs);
        delegate int DNone(IntPtr self);
        delegate int DWriteSample(IntPtr self, int index, IntPtr sample);
        delegate int DLock(IntPtr self, out IntPtr buf, out int max, out int cur);
        delegate int DI32(IntPtr self, int v);

        static T Slot<T>(IntPtr obj, int slot) where T : class
        {
            IntPtr vt = Marshal.ReadIntPtr(obj);
            return Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(vt, slot * IntPtr.Size), typeof(T)) as T;
        }
        static void Check(int hr, string what) { if (hr < 0) throw new InvalidOperationException(what + " 0x" + hr.ToString("X8")); }
        static void Release(IntPtr p) { if (p != IntPtr.Zero) Slot<DRelease>(p, 2)(p); }

        // IMFAttributes slots (after IUnknown's 3): SetUINT32 = 21, SetGUID = 24
        static void U32(IntPtr t, string key, int v) { Guid k = new Guid(key); Check(Slot<DSetU32>(t, 21)(t, ref k, v), "SetUINT32"); }
        static void G(IntPtr t, string key, string v) { Guid k = new Guid(key), g = new Guid(v); Check(Slot<DSetGuid>(t, 24)(t, ref k, ref g), "SetGUID"); }

        const string MAJOR = "48eba18e-f8c9-4687-bf11-0a74c9f96a8f", SUBTYPE = "f7e34c9a-42e8-4714-b74b-cb29d72c35e5",
            AUDIO = "73647561-0000-0010-8000-00AA00389B71", PCM = "00000001-0000-0010-8000-00AA00389B71", MP3 = "00000055-0000-0010-8000-00AA00389B71",
            CHANNELS = "37e48bf5-645e-4c5b-89de-ada9e29b696a", RATE = "5faeeae7-0290-4c31-9e8a-c534f68d9dba",
            AVG_BYTES = "1aab75c8-cfef-451c-ab95-ac034b8e1731", BLOCK = "322de230-9eeb-43bd-ab7a-ff412251541d", BITS = "f2deb57f-40fa-4764-aa33-ed4f2d1ff669";

        [DllImport("ole32.dll")] static extern int CoInitializeEx(IntPtr reserved, uint model);

        public Mp3Writer(string path, int kbps)
        {
            this.path = path;
            CoInitializeEx(IntPtr.Zero, 0 /* COINIT_MULTITHREADED; already initialised is fine */);
            Check(MFStartup(0x20070, 0), "MFStartup");
            started = true;
            Check(MFCreateSinkWriterFromURL(path, IntPtr.Zero, IntPtr.Zero, out writer), "MFCreateSinkWriterFromURL");
            Check(MFCreateMediaType(out outType), "MFCreateMediaType");
            G(outType, MAJOR, AUDIO); G(outType, SUBTYPE, MP3);
            U32(outType, RATE, OutRate); U32(outType, CHANNELS, 1); U32(outType, AVG_BYTES, kbps * 1000 / 8);
            // IMFSinkWriter: AddStream 3, SetInputMediaType 4, BeginWriting 5, WriteSample 6, Finalize 11
            Check(Slot<DAddStream>(writer, 3)(writer, outType, out stream), "AddStream");
            Check(MFCreateMediaType(out inType), "MFCreateMediaType");
            G(inType, MAJOR, AUDIO); G(inType, SUBTYPE, PCM);
            U32(inType, RATE, OutRate); U32(inType, CHANNELS, 1); U32(inType, BITS, 16); U32(inType, BLOCK, 2); U32(inType, AVG_BYTES, OutRate * 2);
            Check(Slot<DSetInput>(writer, 4)(writer, stream, inType, IntPtr.Zero), "SetInputMediaType");
            Check(Slot<DNone>(writer, 5)(writer), "BeginWriting");
        }

        public void Write(short[] s, int n)
        {
            if (n <= 0) return;
            int outN = n * 2, bytes = outN * 2;
            var up = new short[outN];
            for (int i = 0; i < n; i++)
            {
                up[2 * i] = (short)((last + s[i]) / 2);   // between the previous sample and this one
                up[2 * i + 1] = s[i];
                last = s[i];
            }
            IntPtr buf, sample;
            Check(MFCreateMemoryBuffer(bytes, out buf), "MFCreateMemoryBuffer");
            try
            {
                IntPtr p; int max, cur;
                // IMFMediaBuffer: Lock 3, Unlock 4, SetCurrentLength 6
                Check(Slot<DLock>(buf, 3)(buf, out p, out max, out cur), "Lock");
                Marshal.Copy(up, 0, p, outN);
                Slot<DNone>(buf, 4)(buf);
                Check(Slot<DI32>(buf, 6)(buf, bytes), "SetCurrentLength");
                Check(MFCreateSample(out sample), "MFCreateSample");
                try
                {
                    long dur = (long)outN * 10000000L / OutRate;
                    // IMFSample: SetSampleTime 36, SetSampleDuration 38, AddBuffer 42
                    Check(Slot<DI64>(sample, 36)(sample, time), "SetSampleTime");
                    Check(Slot<DI64>(sample, 38)(sample, dur), "SetSampleDuration");
                    Check(Slot<DPtr>(sample, 42)(sample, buf), "AddBuffer");
                    Check(Slot<DWriteSample>(writer, 6)(writer, stream, sample), "WriteSample");
                    time += dur;
                }
                finally { Release(sample); }
            }
            finally { Release(buf); }
        }

        public void Finish() { Check(Slot<DNone>(writer, 11)(writer), "Finalize"); finished = true; }

        public void Dispose()
        {
            Release(inType); Release(outType); Release(writer);
            inType = outType = writer = IntPtr.Zero;
            if (started) { MFShutdown(); started = false; }
            if (finished) { finished = false; FixGapless(path); }
        }

        /// <summary>The Windows MP3 sink writes the gapless information (ID3 COMM "iTunSMPB": delay,
        /// end padding, sample count) with a wrong, negative end padding: -80810 for a 3.7 s file,
        /// -758978324 for a 9.5 hour book, on which Winamp's in_mp3 crashed (author's report,
        /// 2026-12-29). The padding is counted again from the MPEG frames and written in place.
        /// Returns the padding written, or -1 when the file has no such information.</summary>
        public static long FixGapless(string file)
        {
            using (var f = new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                var head = new byte[10];
                if (f.Read(head, 0, 10) != 10 || head[0] != 'I' || head[1] != 'D' || head[2] != '3') return -1;
                int tagEnd = 10 + ((head[6] & 0x7F) << 21 | (head[7] & 0x7F) << 14 | (head[8] & 0x7F) << 7 | (head[9] & 0x7F));
                var tag = new byte[tagEnd];
                f.Position = 0;
                if (f.Read(tag, 0, tagEnd) != tagEnd) return -1;
                string s = Encoding.ASCII.GetString(tag);
                int at = s.IndexOf("iTunSMPB");
                if (at < 0) return -1;
                // " 00000000 DDDDDDDD PPPPPPPP CCCCCCCCCCCCCCCC ..." after the description and its NUL
                int p = at + 9;
                while (p < s.Length && s[p] == ' ') p++;
                string[] parts = s.Substring(p, Math.Min(60, s.Length - p)).Split(' ');
                if (parts.Length < 4 || parts[2].Length != 8) return -1;
                long delay = System.Convert.ToInt64(parts[1], 16), count = System.Convert.ToInt64(parts[3], 16);
                int padAt = p + parts[0].Length + 1 + parts[1].Length + 1;

                long frames = CountFrames(f, tagEnd);
                long pad = frames * 1152 - delay - count;
                if (pad < 0) pad = 0;
                byte[] hex = Encoding.ASCII.GetBytes(pad.ToString("x8"));
                if (hex.Length != 8) return -1;
                f.Position = padAt;
                f.Write(hex, 0, 8);
                return pad;
            }
        }

        static readonly int[] kbpsTable = { 0, 32, 40, 48, 56, 64, 80, 96, 112, 128, 160, 192, 224, 256, 320, 0 };
        static readonly int[] rateTable = { 44100, 48000, 32000, 0 };

        /// <summary>MPEG-1 Layer III frames from the end of the ID3 tag (1152 samples each).</summary>
        static long CountFrames(FileStream f, long start)
        {
            var buf = new byte[1 << 20];
            long pos = start, frames = 0, len = f.Length;
            long bufStart = -1; int bufLen = 0;
            while (pos + 4 <= len)
            {
                if (bufStart < 0 || pos < bufStart || pos + 4 > bufStart + bufLen)
                {
                    f.Position = pos; bufStart = pos; bufLen = f.Read(buf, 0, buf.Length);
                    if (bufLen < 4) break;
                }
                int o = (int)(pos - bufStart);
                byte b1 = buf[o + 1], b2 = buf[o + 2];
                if (buf[o] != 0xFF || (b1 & 0xFE) != 0xFA) break;   // not an MPEG-1 Layer III frame: the end
                int kbps = kbpsTable[b2 >> 4], rate = rateTable[(b2 >> 2) & 3];
                if (kbps == 0 || rate == 0) break;
                pos += 144 * kbps * 1000 / rate + ((b2 >> 1) & 1);
                frames++;
            }
            return frames;
        }
    }
}
