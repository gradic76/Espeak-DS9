// AudioDevices.cs -- waveOut devices for the preview.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace EspeakDs9
{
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
