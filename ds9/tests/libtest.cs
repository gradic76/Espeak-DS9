// Uses espeak_ds9.dll the way the settings program will: synchronous synthesis
// into memory, voice with a variant from a file. Writes WAV files.
// Usage: libtest <data dir with espeak-data> <out dir> <variant file> <text>
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

static class LibTest
{
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate int SynthCallback(IntPtr wav, int numsamples, IntPtr events);

    [DllImport("espeak_ds9.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern int espeak_Initialize(int output, int buflength, byte[] path, int options);
    [DllImport("espeak_ds9.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern void espeak_SetSynthCallback(SynthCallback cb);
    [DllImport("espeak_ds9.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern int espeak_SetVoiceByName(byte[] name);
    [DllImport("espeak_ds9.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern int espeak_ds9_SetVoiceVariantFile(byte[] voice, byte[] variantPath);
    [DllImport("espeak_ds9.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern int espeak_Synth(byte[] text, UIntPtr size, uint position, int positionType, uint endPosition, uint flags, IntPtr uid, IntPtr userData);

    static List<short> samples = new List<short>();
    static SynthCallback keep;   // keep the delegate alive

    static byte[] Z(string s) { return Encoding.UTF8.GetBytes(s + "\0"); }

    static int OnSynth(IntPtr wav, int n, IntPtr events)
    {
        if (wav != IntPtr.Zero && n > 0)
        {
            short[] buf = new short[n];
            Marshal.Copy(wav, buf, 0, n);
            samples.AddRange(buf);
        }
        return 0;
    }

    static void Speak(string text, string wavPath, int rate)
    {
        samples.Clear();
        byte[] t = Z(text);
        int r = espeak_Synth(t, (UIntPtr)t.Length, 0, 1, 0, 1 /* UTF8 */, IntPtr.Zero, IntPtr.Zero);
        using (var w = new BinaryWriter(File.Create(wavPath)))
        {
            int bytes = samples.Count * 2;
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write(bytes);
            foreach (short s in samples) w.Write(s);
        }
        Console.WriteLine("{0}: synth={1}, {2} samples", Path.GetFileName(wavPath), r, samples.Count);
    }

    static int Main(string[] a)
    {
        Console.WriteLine("64-bit: " + Environment.Is64BitProcess);
        int rate = espeak_Initialize(2 /* SYNCHRONOUS */, 0, Z(a[0]), 0);
        Console.WriteLine("samplerate: " + rate);
        keep = OnSynth;
        espeak_SetSynthCallback(keep);
        string mode = (a.Length > 4) ? a[4] : "all";
        if (mode == "file") { Console.WriteLine("SetVoiceVariantFile: " + espeak_ds9_SetVoiceVariantFile(Z("hr"), Z(a[2]))); Speak(a[3], Path.Combine(a[1], "first_file.wav"), rate); return 0; }
        if (mode == "name") { Console.WriteLine("SetVoiceByName hr+f2: " + espeak_SetVoiceByName(Z("hr+f2"))); Speak(a[3], Path.Combine(a[1], "first_name.wav"), rate); return 0; }
        Console.WriteLine("SetVoiceByName hr: " + espeak_SetVoiceByName(Z("hr")));
        Speak(a[3], Path.Combine(a[1], "lib_hr.wav"), rate);
        Console.WriteLine("SetVoiceByName hr+f2: " + espeak_SetVoiceByName(Z("hr+f2")));
        Speak(a[3], Path.Combine(a[1], "lib_hr_f2_name.wav"), rate);
        Console.WriteLine("SetVoiceVariantFile hr, " + a[2] + ": " + espeak_ds9_SetVoiceVariantFile(Z("hr"), Z(a[2])));
        Speak(a[3], Path.Combine(a[1], "lib_hr_f2_file.wav"), rate);
        return 0;
    }
}
