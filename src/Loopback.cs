using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
class MMDeviceEnumerator { }

[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceEnumerator
{
    void EnumAudioEndpoints(int flow, int mask, out IMMDeviceCollection c);
    void GetDefaultAudioEndpoint(int flow, int role, out IMMDevice d);
    void GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice d);
}

[ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceCollection
{
    void GetCount(out uint n);
    void Item(uint i, out IMMDevice d);
}

[StructLayout(LayoutKind.Sequential)]
struct PropertyKey { public Guid Group; public int Id; }

[StructLayout(LayoutKind.Sequential)]
struct PropVariant { public short Type, A, B, C; public IntPtr Value, More; }

[ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IPropertyStore
{
    void GetCount(out uint n);
    void GetAt(uint i, out PropertyKey k);
    void GetValue(ref PropertyKey k, out PropVariant v);
}

[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDevice
{
    void Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
    void OpenPropertyStore(int access, out IPropertyStore store);
    void GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    void GetState(out int state);
}

[ComImport, Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioClient
{
    void Initialize(int mode, uint flags, long duration, long period, IntPtr format, IntPtr session);
    void GetBufferSize(out uint n);
    void GetStreamLatency(out long l);
    void GetCurrentPadding(out uint n);
    void IsFormatSupported(int mode, IntPtr f, out IntPtr closest);
    void GetMixFormat(out IntPtr f);
    void GetDevicePeriod(out long def, out long min);
    void Start();
    void Stop();
    void Reset();
    void SetEventHandle(IntPtr h);
    void GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o);
}

[ComImport, Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioCaptureClient
{
    void GetBuffer(out IntPtr data, out uint frames, out uint flags, out long pos, out long qpc);
    void ReleaseBuffer(uint frames);
    void GetNextPacketSize(out uint frames);
}

sealed class AudioOutput { public string Id, Name; public override string ToString() { return Name; } }

sealed class Loopback : IDisposable
{
    const uint LoopbackFlag = 0x00020000, EventFlag = 0x00040000, AutoConvert = 0x80000000, GoodResampler = 0x08000000, Silent = 2;

    IAudioClient client;
    IAudioCaptureClient capture;
    float[] buffer = new float[0];
    readonly AutoResetEvent ready = new AutoResetEvent(false);
    bool eventsWork;
    int idle;
    public readonly string DeviceId = "";

    static IMMDevice Default()
    {
        var en = (IMMDeviceEnumerator)new MMDeviceEnumerator();
        try { IMMDevice d; en.GetDefaultAudioEndpoint(0, 0, out d); return d; }
        finally { Marshal.ReleaseComObject(en); }
    }

    public static string DefaultId()
    {
        IMMDevice d = Default();
        try { string id; d.GetId(out id); return id; }
        finally { Marshal.ReleaseComObject(d); }
    }

    public static List<AudioOutput> Outputs()
    {
        var list = new List<AudioOutput>();
        var en = (IMMDeviceEnumerator)new MMDeviceEnumerator();
        IMMDeviceCollection all = null;
        try
        {
            en.EnumAudioEndpoints(0, 1, out all);
            uint n; all.GetCount(out n);
            for (uint i = 0; i < n; i++)
            {
                IMMDevice d; all.Item(i, out d);
                try { string id; d.GetId(out id); list.Add(new AudioOutput { Id = id, Name = NameOf(d) ?? id }); }
                finally { Marshal.ReleaseComObject(d); }
            }
        }
        finally { if (all != null) Marshal.ReleaseComObject(all); Marshal.ReleaseComObject(en); }
        return list;
    }

    public static string Explain(Exception e)
    {
        switch ((uint)e.HResult)
        {
            case 0x88890004: return L.T("la salida ha cambiado; reconectando", "the output changed; reconnecting");
            case 0x80070490: return L.T("no hay ninguna salida de sonido", "no sound output found");
            case 0x88890010: return L.T("el sonido de Windows no responde", "Windows audio is not responding");
            case 0x8889000A: return L.T("otro programa usa la salida en exclusiva", "another app is using the output exclusively");
            default: return L.T("fallo de sonido; reintentando (0x", "sound error; retrying (0x") + e.HResult.ToString("X8") + ")";
        }
    }

    public static List<uint> Sounding()
    {
        var pids = new List<uint>();
        foreach (var output in Outputs())
        {
            IMMDevice d = null; object m = null; IAudioSessionEnumerator all = null;
            try
            {
                d = Find(output.Id); Guid iid = typeof(IAudioSessionManager2).GUID;
                d.Activate(ref iid, 23, IntPtr.Zero, out m); ((IAudioSessionManager2)m).GetSessionEnumerator(out all);
                int n; all.GetCount(out n);
                for (int i = 0; i < n; i++)
                {
                    object s; all.GetSession(i, out s); uint pid;
                    try { ((IAudioSessionControl2)s).GetProcessId(out pid); if (!pids.Contains(pid)) pids.Add(pid); }
                    finally { Marshal.ReleaseComObject(s); }
                }
            }
            catch (COMException) { }
            finally { foreach (object o in new object[] { all, m, d }) if (o != null) Marshal.ReleaseComObject(o); }
        }
        return pids;
    }

    [DllImport("ole32.dll")] static extern int PropVariantClear(ref PropVariant v);

    static string NameOf(IMMDevice d)
    {
        IPropertyStore store = null; var v = new PropVariant();
        var key = new PropertyKey { Group = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), Id = 14 };
        try
        {
            d.OpenPropertyStore(0, out store); store.GetValue(ref key, out v);
            return v.Type == 31 ? Marshal.PtrToStringUni(v.Value) : null;
        }
        catch (COMException) { return null; }
        finally { PropVariantClear(ref v); if (store != null) Marshal.ReleaseComObject(store); }
    }

    public static string Choose(string wanted)
    {
        if (string.IsNullOrEmpty(wanted)) return DefaultId();
        var en = (IMMDeviceEnumerator)new MMDeviceEnumerator();
        IMMDevice d = null; int state = 0;
        try { en.GetDevice(wanted, out d); d.GetState(out state); }
        catch (COMException) { }
        catch (ArgumentException) { }
        finally { if (d != null) Marshal.ReleaseComObject(d); Marshal.ReleaseComObject(en); }
        return state == 1 ? wanted : DefaultId();
    }

    static IMMDevice Find(string id)
    {
        var en = (IMMDeviceEnumerator)new MMDeviceEnumerator();
        try { IMMDevice d; en.GetDevice(id, out d); return d; }
        finally { Marshal.ReleaseComObject(en); }
    }

    public Loopback(string id)
    {
        IMMDevice dev = Find(id);
        try
        {
            dev.GetId(out DeviceId);
            client = Client(DeviceId);
            Begin();
        }
        catch { Dispose(); throw; }
        finally { Marshal.ReleaseComObject(dev); }
    }

    public Loopback(uint ignored)
    {
        try { client = AppAudio.Without(ignored); Begin(); }
        catch { Dispose(); throw; }
    }

    public static IntPtr Format()
    {
        IntPtr f = Marshal.AllocHGlobal(18);
        Marshal.WriteInt16(f, 0, 3);
        Marshal.WriteInt16(f, 2, 2);
        Marshal.WriteInt32(f, 4, Processor.InputRate);
        Marshal.WriteInt32(f, 8, Processor.InputRate * 8);
        Marshal.WriteInt16(f, 12, 8);
        Marshal.WriteInt16(f, 14, 32);
        Marshal.WriteInt16(f, 16, 0);
        return f;
    }

    public static IAudioClient Client(string id)
    {
        IMMDevice d = Find(id);
        try { object o; Guid iid = typeof(IAudioClient).GUID; d.Activate(ref iid, 23, IntPtr.Zero, out o); return (IAudioClient)o; }
        finally { Marshal.ReleaseComObject(d); }
    }

    void Begin()
    {
        IntPtr f = Format();
        try
        {
            client.Initialize(0, LoopbackFlag | EventFlag | AutoConvert | GoodResampler, 1000000, 0, f, IntPtr.Zero);
            object o; Guid iid = typeof(IAudioCaptureClient).GUID;
            client.GetService(ref iid, out o);
            capture = (IAudioCaptureClient)o;
            client.SetEventHandle(ready.SafeWaitHandle.DangerousGetHandle());
            client.Start();
        }
        finally { Marshal.FreeHGlobal(f); }
    }

    public void Wait()
    {
        if (ready.WaitOne(eventsWork ? 20 : idle < 100 ? 2 : 10)) eventsWork = true; else idle++;
    }

    public int Read(out float[] data)
    {
        data = buffer;
        uint n; capture.GetNextPacketSize(out n);
        if (n == 0) return 0;
        idle = 0;
        IntPtr p; uint flags; long a, b;
        capture.GetBuffer(out p, out n, out flags, out a, out b);
        if (buffer.Length < n * 2) buffer = new float[n * 2];
        data = buffer;
        if ((flags & Silent) != 0) Array.Clear(buffer, 0, buffer.Length);
        else if (n > 0) Marshal.Copy(p, buffer, 0, (int)n * 2);
        capture.ReleaseBuffer(n);
        return (int)n;
    }

    public void Dispose()
    {
        if (capture != null) { Marshal.ReleaseComObject(capture); capture = null; }
        if (client != null)
        {
            try { client.Stop(); } catch (COMException) { }
            Marshal.ReleaseComObject(client); client = null;
        }
        ready.Dispose();
    }
}
