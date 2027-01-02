using System;
using System.Runtime.InteropServices;
using System.Threading;

[ComImport, Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioRenderClient
{
    void GetBuffer(uint frames, out IntPtr data);
    void ReleaseBuffer(uint frames, uint flags);
}

sealed class Metronome : IDisposable
{
    const int Rate = Processor.InputRate, Seconds = 120;
    const uint Convert = 0x88000000;
    readonly Thread thread;
    readonly string wanted;
    readonly float volume;
    volatile bool stop;
    public volatile bool Ended;
    public volatile string Error;

    public Metronome(string wanted, float volume)
    {
        this.wanted = wanted; this.volume = volume;
        thread = new Thread(Run) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.MTA);
        thread.Start();
    }

    public static double Sample(long n)
    {
        double t = (n % Rate) / (double)Rate - 0.3;
        if (t < 0 || t > 0.2) return 0;
        return 0.4 * Math.Sin(2 * Math.PI * 90 * t) * Math.Exp(-t / 0.03) + 0.1 * Math.Sin(2 * Math.PI * 1200 * t) * Math.Exp(-t / 0.006);
    }

    void Run()
    {
        IAudioClient client = null; object o = null; IntPtr f = Loopback.Format();
        try
        {
            client = Loopback.Client(Loopback.Choose(wanted));
            client.Initialize(0, Convert, 1000000, 0, f, IntPtr.Zero);
            Guid iid = typeof(IAudioRenderClient).GUID; client.GetService(ref iid, out o);
            var render = (IAudioRenderClient)o;
            uint size; client.GetBufferSize(out size);
            var x = new float[size * 2]; long n = 0;
            client.Start();
            while (!stop && n < (long)Rate * Seconds)
            {
                uint pending; client.GetCurrentPadding(out pending);
                int free = (int)(size - pending);
                if (free > 0)
                {
                    for (int i = 0; i < free; i++) x[i * 2] = x[i * 2 + 1] = (float)(Sample(n++) * volume);
                    IntPtr p; render.GetBuffer((uint)free, out p);
                    Marshal.Copy(x, 0, p, free * 2);
                    render.ReleaseBuffer((uint)free, 0);
                }
                Thread.Sleep(20);
            }
            client.Stop();
        }
        catch (Exception e) { Error = Loopback.Explain(e); }
        finally
        {
            Marshal.FreeHGlobal(f);
            if (o != null) Marshal.ReleaseComObject(o);
            if (client != null) Marshal.ReleaseComObject(client);
            Ended = true;
        }
    }

    public void Dispose() { stop = true; thread.Join(500); }
}
