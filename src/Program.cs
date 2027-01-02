using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("VibRaider")]
[assembly: AssemblyProduct("VibRaider")]
[assembly: AssemblyDescription("Audio-driven vibration for DualSense and Xbox controllers over Bluetooth")]
[assembly: AssemblyCopyright("MIT License")]
[assembly: AssemblyVersion("1.0.4.0")]

static class Program
{
    const string MutexName = "HapticaDualSenseBT";

    const string ShowName = MutexName + ".Mostrar";

    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);

    public static bool ShowOther()
    {
        try
        {
            EventWaitHandle other;
            if (!EventWaitHandle.TryOpenExisting(ShowName, out other)) return false;
            AllowSetForegroundWindow(-1);
            using (other) return other.Set();
        }
        catch (UnauthorizedAccessException) { return false; }
    }

    public static void RunWindow(MainForm form)
    {
        using (var ask = new EventWaitHandle(false, EventResetMode.AutoReset, ShowName))
        {
            var wait = ThreadPool.RegisterWaitForSingleObject(ask, delegate
            {
                try { form.BeginInvoke(new Action(form.Open)); }
                catch (InvalidOperationException) { }
            }, null, -1, false);
            Application.Run(form);
            wait.Unregister(null);
        }
    }

    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--autotest") return SelfTest.Run(args[1]);

        bool first;
        using (var mutex = new Mutex(true, MutexName, out first))
        {
            bool diag = args.Length == 2 && args[0] == "--diagnostico";
            if (!first)
            {
                if (diag) File.WriteAllText(args[1], "Ya hay otra copia abierta / Another copy is running\r\n");
                else if (!ShowOther()) MessageBox.Show(L.T("Ya hay una copia abierta. Mira junto al reloj de Windows.", "Already running. Check the system tray."));
                return 2;
            }
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ajustes.txt");
            var cfg = Settings.Load(path);
            var engine = new Engine(cfg);
            if (diag) cfg.Triggers = true;
            System.Runtime.GCSettings.LatencyMode = System.Runtime.GCLatencyMode.SustainedLowLatency;
            engine.Start();
            if (diag) return Diagnose(engine, args[1]);
            Application.EnableVisualStyles();
            using (var g = System.Drawing.Graphics.FromHwnd(IntPtr.Zero)) Ui.Load(g.DpiX / 96.0, Ui.WindowsIsDark());
            RunWindow(new MainForm(engine, cfg, path));
        }
        return 0;
    }

    static int Diagnose(Engine e, string file)
    {
        Thread.Sleep(500);
        e.Test(); Thread.Sleep(Engine.TestMs + 500);
        int ds = e.DualSenseSent, xb = e.XboxSent;
        float max = 0;
        for (int i = 0; i < 100; i++) { max = Math.Max(max, e.Level); Thread.Sleep(50); }
        string r = "DualSense: " + e.DualSenseStatus + " | test=" + ds + " audio=" + (e.DualSenseSent - ds) + " descartados=" + e.DualSenseDropped + " errores=" + e.DualSenseFailed
            + "\r\nGatillos: escrituras=" + e.TriggerWrites + " estado " + e.TriggerFeedback
            + "\r\nXbox: " + e.XboxStatus + " | test=" + xb + " audio=" + (e.XboxSent - xb) + " errores=" + e.XboxFailed
            + "\r\nAudio: " + e.AudioStatus + " | max=" + max.ToString("0.00", CultureInfo.InvariantCulture) + "\r\n";
        e.Stop();
        File.WriteAllText(file, r);
        return ds + xb > 0 && e.DualSenseFailed + e.XboxFailed == 0 ? 0 : 1;
    }
}
