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
[assembly: AssemblyVersion("1.0.3.0")]

static class Program
{
    // El mismo nombre que usaba la primera versión: dos copias a la vez se pisarían el mando.
    const string MutexName = "HapticaDualSenseBT";

    [STAThread]
    static int Main(string[] args)
    {
        // --autotest <archivo>: pruebas sin hardware.
        if (args.Length == 2 && args[0] == "--autotest") return SelfTest.Run(args[1]);

        bool first;
        using (var mutex = new Mutex(true, MutexName, out first))
        {
            // --diagnostico <archivo>: vibra 1 s, escucha 5 s y anota el resultado.
            bool diag = args.Length == 2 && args[0] == "--diagnostico";
            if (!first)
            {
                if (diag) File.WriteAllText(args[1], "Ya hay otra copia abierta / Another copy is running\r\n");
                else MessageBox.Show(L.T("Ya hay una copia abierta. Mira junto al reloj de Windows.", "Already running. Check the system tray."));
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
            Application.Run(new MainForm(engine, cfg, path));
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
