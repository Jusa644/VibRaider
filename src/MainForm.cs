using System;
using System.Drawing;
using System.Windows.Forms;

sealed class MainForm : Form
{
    readonly Engine engine;
    readonly Label status = new Label { Left = 16, Top = 12, Width = 408, Height = 56 };
    readonly ProgressBar bar = new ProgressBar { Left = 16, Top = 72, Width = 408, Height = 12, Maximum = 100 };
    readonly NotifyIcon tray = new NotifyIcon();
    readonly Timer timer = new Timer { Interval = 100 };

    public MainForm(Engine e, Settings cfg, string path)
    {
        engine = e;
        Text = "VibRaider";
        Font = new Font("Segoe UI", 9f);
        AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(440, 438);
        FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Icon = LoadIcon(SystemInformation.IconSize);

        Controls.Add(status); Controls.Add(bar);
        Controls.Add(new Label { Text = L.T("Perfil", "Profile"), Left = 16, Top = 99, Width = 60, Height = 18 });
        var profile = new ComboBox { Left = 80, Top = 95, Width = 344, DropDownStyle = ComboBoxStyle.DropDownList };
        profile.Items.Add(L.T("General (cualquier juego)", "General (any game)"));
        profile.Items.Add(L.T("ARC Raiders (pasos, disparos y explosiones)", "ARC Raiders (footsteps, shots and explosions)"));
        profile.SelectedIndex = cfg.Arc ? 1 : 0;
        profile.SelectedIndexChanged += delegate { cfg.Arc = profile.SelectedIndex == 1; };
        Controls.Add(profile);

        Slider(L.T("Intensidad", "Strength"), 132, 1, 40, (int)Math.Round(cfg.Gain * 2), v => cfg.Gain = v / 2f);
        Slider(L.T("Frecuencia máxima (más alta = más detalle y más zumbido)", "Maximum frequency (higher = more detail and more buzz)"),
            194, 6, 40, cfg.Cutoff / 10, v => cfg.Cutoff = v * 10);
        Slider(L.T("Ignorar sonidos flojos", "Ignore quiet sounds"), 256, 1, 50, (int)Math.Round(cfg.Gate * 500), v => cfg.Gate = v / 500f);

        Slider(L.T("Detalle de golpes (solo DualSense)", "Impact detail (DualSense only)"), 318, 0, 30, (int)Math.Round(cfg.Detail * 10), v => cfg.Detail = v / 10f);

        Check("DualSense", 16, cfg.DualSense, v => cfg.DualSense = v);
        Check("Xbox", 108, cfg.Xbox, v => cfg.Xbox = v);
        var triggers = Check(L.T("Gatillos PS5", "PS5 triggers"), 170, cfg.Triggers, null);
        triggers.CheckedChanged += delegate
        {
            if (triggers.Checked && MessageBox.Show(this, L.T(
                "Los gatillos leen cuánto aprietas R2 y su vibración puede mover el gatillo mientras disparas. No se recomienda en juegos en línea con anti-cheat.\n\n¿Activarlos?",
                "Trigger effects read how far R2 is pressed, and their vibration can move the trigger while you shoot. Not recommended in online games with anti-cheat.\n\nEnable them?"),
                Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                triggers.Checked = false;
            cfg.Triggers = triggers.Checked;
        };
        var test = new Button { Text = L.T("Probar vibración", "Test vibration"), Left = 284, Top = 388, Width = 140, Height = 30 };
        test.Click += delegate { engine.Test(); };
        Controls.Add(test);

        tray.Icon = LoadIcon(SystemInformation.SmallIconSize); tray.Text = Text;
        tray.DoubleClick += delegate { Show(); WindowState = FormWindowState.Normal; tray.Visible = false; Activate(); };
        Resize += delegate { if (WindowState == FormWindowState.Minimized) { tray.Visible = true; Hide(); } };
        timer.Tick += delegate
        {
            status.Text = "DualSense: " + engine.DualSenseStatus + "\nXbox: " + engine.XboxStatus + "\nAudio: " + engine.AudioStatus;
            bar.Value = Math.Max(0, Math.Min(100, (int)(engine.Level * 100)));
        };
        timer.Start();
        FormClosed += delegate { timer.Stop(); tray.Dispose(); cfg.Save(path); engine.Stop(); };
    }

    static Icon LoadIcon(Size size)
    {
        using (var s = typeof(MainForm).Assembly.GetManifestResourceStream("icono")) return new Icon(s, size);
    }

    CheckBox Check(string text, int left, bool value, Action<bool> set)
    {
        var c = new CheckBox { Text = text, Left = left, Top = 392, AutoSize = true, Checked = value };
        if (set != null) c.CheckedChanged += delegate { set(c.Checked); };
        Controls.Add(c);
        return c;
    }

    void Slider(string text, int top, int min, int max, int value, Action<int> set)
    {
        Controls.Add(new Label { Text = text, Left = 16, Top = top, Width = 408, Height = 18 });
        var t = new TrackBar { Left = 10, Top = top + 18, Width = 420, Height = 36, AutoSize = false, Minimum = min, Maximum = max, TickStyle = TickStyle.None };
        t.Value = Math.Max(min, Math.Min(max, value));
        t.ValueChanged += delegate { set(t.Value); };
        Controls.Add(t);
    }
}
