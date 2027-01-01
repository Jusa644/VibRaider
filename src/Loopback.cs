using System;
using System.Runtime.InteropServices;
using System.Threading;

[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
class MMDeviceEnumerator { }

[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceEnumerator
{
    void EnumAudioEndpoints(int flow, int mask, out IntPtr c);
    void GetDefaultAudioEndpoint(int flow, int role, out IMMDevice d);
}

[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDevice
{
    void Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
    void OpenPropertyStore(int access, out IntPtr store);
    void GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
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

// Escucha la salida de sonido predeterminada (WASAPI loopback).
// Siempre en float estéreo a 48 kHz; Windows hace la conversión.
sealed class Loopback : IDisposable
{
    const uint LoopbackFlag = 0x00020000, EventFlag = 0x00040000, AutoConvert = 0x80000000, GoodResampler = 0x08000000, Silent = 2;

    IAudioClient client;
    IAudioCaptureClient capture;
    float[] buffer = new float[0];
    readonly AutoResetEvent ready = new AutoResetEvent(false);
    bool eventsWork;
    public readonly string DeviceId;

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

    public Loopback()
    {
        IMMDevice dev = Default();
        IntPtr f = Marshal.AllocHGlobal(18);
        try
        {
            dev.GetId(out DeviceId);
            object o; Guid iid = typeof(IAudioClient).GUID;
            dev.Activate(ref iid, 23, IntPtr.Zero, out o);
            client = (IAudioClient)o;
            Marshal.WriteInt16(f, 0, 3);          // WAVE_FORMAT_IEEE_FLOAT
            Marshal.WriteInt16(f, 2, 2);
            Marshal.WriteInt32(f, 4, Processor.InputRate);
            Marshal.WriteInt32(f, 8, Processor.InputRate * 8);
            Marshal.WriteInt16(f, 12, 8);
            Marshal.WriteInt16(f, 14, 32);
            Marshal.WriteInt16(f, 16, 0);
            client.Initialize(0, LoopbackFlag | EventFlag | AutoConvert | GoodResampler, 1000000, 0, f, IntPtr.Zero);
            iid = typeof(IAudioCaptureClient).GUID;
            client.GetService(ref iid, out o);
            capture = (IAudioCaptureClient)o;
            client.SetEventHandle(ready.SafeWaitHandle.DangerousGetHandle());
            client.Start();
        }
        catch { Dispose(); throw; }
        finally { Marshal.FreeHGlobal(f); Marshal.ReleaseComObject(dev); }
    }

    // Espera a que Windows avise de que hay sonido. Hasta el primer aviso se consulta cada
    // pocos ms, porque las versiones antiguas de Windows 10 no avisan al escuchar la salida.
    public void Wait()
    {
        if (ready.WaitOne(eventsWork ? 20 : 2)) eventsWork = true;
    }

    // Devuelve cuántas muestras estéreo hay en data (0 = nada pendiente).
    public int Read(out float[] data)
    {
        data = buffer;
        uint n; capture.GetNextPacketSize(out n);
        if (n == 0) return 0;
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
