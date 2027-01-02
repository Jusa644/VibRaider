using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

sealed class AppItem { public string Id, Name; public override string ToString() { return Name; } }

sealed class MainForm : Form
{
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int what, ref int value, int size);

    readonly Engine engine;
    readonly Settings cfg;
    readonly string path;
    readonly StatusRow pad = new StatusRow("DualSense"), xbox = new StatusRow("Xbox"), sound = new StatusRow(L.T("Sonido", "Sound"));
    readonly Meter meter = new Meter();
    readonly FlatButton test = new FlatButton(true);
    readonly Words heading;
    readonly Label notice;
    readonly FlatButton calibrate = new FlatButton(false);
    readonly Slide delay;
    Metronome beat;
    readonly List<Action> refresh = new List<Action>();
    readonly NotifyIcon tray = new NotifyIcon();
    readonly Timer timer = new Timer { Interval = 100 };
    string saved, last;
    int ticks, failures;
    bool undoing;

    public MainForm(Engine e, Settings cfg, string path)
    {
        engine = e; this.cfg = cfg; this.path = path; saved = last = cfg.ToString();
        Text = "VibRaider";
        Font = Ui.Normal; BackColor = Ui.Back; ForeColor = Ui.Text;
        AutoScaleMode = AutoScaleMode.None;
        ClientSize = new Size(Ui.P(752), Ui.P(488));
        FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Icon = LoadIcon(SystemInformation.IconSize);

        var logo = new PictureBox { SizeMode = PictureBoxSizeMode.Zoom, Image = Logo(Ui.P(40)) };
        Put(this, logo, 16, 12, 40, 40);
        var v = typeof(MainForm).Assembly.GetName().Version;
        Put(this, new Words("VibRaider", Ui.Title, Ui.Text), 68, 9, 200, 28);
        Put(this, new Words(L.T("Versión ", "Version ") + v.Major + "." + v.Minor + "." + v.Build, Ui.Small, Ui.Muted), 69, 37, 200, 18);
        test.Text = TestText(-1); test.Click += delegate { Test(); };
        Put(this, test, 566, 14, 170, 36);

        notice = new Label { Font = Ui.Small, ForeColor = Ui.Warn, TextAlign = ContentAlignment.MiddleRight, UseMnemonic = false, Visible = false,
            Text = L.T("No se pueden guardar los ajustes aquí.\nMueve VibRaider a otra carpeta.", "Settings cannot be saved here.\nMove VibRaider to another folder.") };
        Put(this, notice, 274, 12, 280, 40);

        var state = new CardPanel(); Put(this, state, 16, 66, 360, 178);
        Put(state, pad, 16, 10, 276, 46); Put(state, xbox, 16, 58, 276, 46); Put(state, sound, 16, 106, 328, 46); Put(state, meter, 16, 158, 328, 6);
        meter.AccessibleName = L.T("Nivel de vibración", "Vibration level");
        Put(state, Switch("DualSense", cfg.DualSense, x => { cfg.DualSense = x; return true; }), 302, 20, 44, 26);
        Put(state, Switch("Xbox", cfg.Xbox, x => { cfg.Xbox = x; return true; }), 302, 68, 44, 26);

        var source = new CardPanel(); Put(this, source, 16, 256, 360, 216);
        Put(source, new Words(L.T("Perfil", "Profile"), Ui.Strong, Ui.Text), 16, 16, 72, 32);
        var group = new Panel { BackColor = Ui.Card, AccessibleName = L.T("Perfil", "Profile") }; Put(source, group, 92, 16, 252, 32);
        var general = new Segment { Text = "General", AccessibleDescription = L.T("Para cualquier juego", "For any game"), Checked = !cfg.Arc }; Put(group, general, 0, 0, 122, 32);
        var arc = new Segment { Text = "ARC Raiders", Checked = cfg.Arc }; Put(group, arc, 130, 0, 122, 32);
        arc.CheckedChanged += delegate { this.cfg.Switch(arc.Checked); ShowSliders(); };

        Put(source, new Words(L.T("Audio de", "Audio from"), Ui.Strong, Ui.Text), 16, 60, 76, 32);
        var audio = new Drop { AccessibleName = L.T("Audio de", "Audio from") }; Put(source, audio, 92, 60, 252, 32);
        FillAudio(audio, cfg.Audio);
        audio.DropDown += delegate { FillAudio(audio, this.cfg.Audio); };
        audio.SelectionChangeCommitted += delegate { Calibrate(false); this.cfg.Audio = ((AudioOutput)audio.SelectedItem).Id; };

        Put(source, new Words(L.T("Ignorar", "Ignore"), Ui.Strong, Ui.Text), 16, 104, 76, 32);
        var ignore = new Drop { AccessibleName = L.T("Ignorar", "Ignore") }; Put(source, ignore, 92, 104, 252, 32);
        FillApps(ignore, cfg.Ignore, false);
        ignore.DropDown += delegate { FillApps(ignore, this.cfg.Ignore, true); };
        ignore.SelectionChangeCommitted += delegate { Calibrate(false); this.cfg.Ignore = ((AppItem)ignore.SelectedItem).Id; audio.Enabled = this.cfg.Ignore == ""; };
        audio.Enabled = cfg.Ignore == "";

        delay = Slider(source, 150, L.T("Retraso de la vibración", "Vibration delay"), "",
            0, 40, () => cfg.Delay / 10, x => cfg.Delay = x * 10, () => cfg.Delay + " ms", 96);
        calibrate.Click += delegate { Calibrate(beat == null); };
        Put(source, calibrate, 260, 166, 84, 28);
        Calibrate(false);

        var feel = new CardPanel(); Put(this, feel, 388, 66, 348, 406);
        heading = new Words("", Ui.Strong, Ui.Muted); Put(feel, heading, 16, 10, 210, 26);
        var reset = new FlatButton(false) { Text = L.T("Restablecer", "Reset") }; Put(feel, reset, 232, 10, 100, 26);
        reset.Click += delegate
        {
            if (MessageBox.Show(this, L.T("Las cuatro barras de este perfil volverán a sus valores iniciales. El otro perfil no cambia.\n\n¿Restablecer?",
                "The four sliders of this profile will return to their initial values. The other profile does not change.\n\nReset?"),
                Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            this.cfg.Tune(Settings.Default); ShowSliders();
        };
        Slider(feel, 48, L.T("Intensidad", "Strength"), L.T("Fuerza general de la vibración", "Overall vibration strength"),
            1, 40, () => (int)Math.Round(cfg.Gain * 2), x => cfg.Gain = x / 2f, () => cfg.Gain.ToString("0.#"));
        Slider(feel, 122, L.T("Frecuencia máxima", "Maximum frequency"), L.T("Más alta: más detalle y más zumbido", "Higher: more detail and more buzz"),
            6, 40, () => cfg.Cutoff / 10, x => cfg.Cutoff = x * 10, () => cfg.Cutoff + " Hz");
        Slider(feel, 196, L.T("Ignorar sonidos flojos", "Ignore quiet sounds"), L.T("Súbelo si vibra todo el rato", "Raise it if it vibrates all the time"),
            1, 50, () => (int)Math.Round(cfg.Gate * 500), x => cfg.Gate = x / 500f, () => (cfg.Gate * 100).ToString("0.#") + " %");
        Slider(feel, 270, L.T("Detalle de golpes", "Impact detail"), L.T("Golpe seco de disparos e impactos (solo DualSense)", "Sharp hit of shots and impacts (DualSense only)"),
            0, 30, () => (int)Math.Round(cfg.Detail * 10), x => cfg.Detail = x / 10f, () => cfg.Detail.ToString("0.0"));
        Put(feel, new Panel { BackColor = Ui.Line }, 16, 342, 316, 1);
        Put(feel, new Words(L.T("Gatillos PS5", "PS5 triggers"), Ui.Strong, Ui.Text), 16, 353, 250, 20);
        Put(feel, new Words(L.T("Experimental. Apágalos al jugar en línea", "Experimental. Keep them off in online games"), Ui.Small, Ui.Muted), 16, 373, 266, 18);
        Put(feel, Switch(L.T("Gatillos PS5", "PS5 triggers"), cfg.Triggers, delegate(bool on)
        {
            if (on && MessageBox.Show(this, L.T(
                "Los gatillos leen cuánto aprietas R2 y su vibración puede mover el gatillo mientras disparas. No se recomienda en juegos en línea con anti-cheat.\n\n¿Activarlos?",
                "Trigger effects read how far R2 is pressed, and their vibration can move the trigger while you shoot. Not recommended in online games with anti-cheat.\n\nEnable them?"),
                Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return false;
            cfg.Triggers = on; return true;
        }), 290, 360, 44, 26);
        ShowSliders();

        tray.Icon = LoadIcon(SystemInformation.SmallIconSize); tray.Text = Text;
        tray.DoubleClick += delegate { Open(); };
        tray.ContextMenuStrip = new ContextMenuStrip();
        tray.ContextMenuStrip.Items.Add(L.T("Abrir VibRaider", "Open VibRaider"), null, delegate { Open(); });
        tray.ContextMenuStrip.Items.Add(L.T("Salir", "Exit"), null, delegate { Close(); });
        Resize += delegate { if (WindowState == FormWindowState.Minimized) { tray.Visible = true; Hide(); timer.Stop(); Calibrate(false); SaveNow(); } };
        timer.Tick += delegate
        {
            ShowState();
            if (++ticks % 20 == 0) SaveSoon();
        };
        ShowState();
        timer.Start();
        FormClosed += delegate(object o, FormClosedEventArgs c)
        {
            timer.Stop(); tray.Dispose(); Calibrate(false); SaveNow(); engine.Stop();
            if (failures > 0 && c.CloseReason == CloseReason.UserClosing) MessageBox.Show(notice.Text, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        };
    }

    public void Open()
    {
        Show(); WindowState = FormWindowState.Normal; tray.Visible = false; timer.Start();
        TopMost = true; TopMost = false;
        Activate();
    }

    void Test() { if (Ready()) engine.Test(); }

    void Calibrate(bool on)
    {
        if (on && !Ready()) return;
        if (beat != null) { beat.Dispose(); beat = null; }
        if (on) beat = new Metronome(cfg.Ignore == "" ? cfg.Audio : "", 1);
        calibrate.Text = on ? L.T("Parar", "Stop") : L.T("Calibrar", "Calibrate");
        delay.Hint = on ? L.T("Muévelo hasta que coincida con el toc", "Move it until it matches the tap") : L.T("Para auriculares Bluetooth", "For Bluetooth headphones");
    }

    bool Ready()
    {
        if (engine.DualSenseOn || engine.XboxOn) return true;
        MessageBox.Show(this, L.T("Ahora mismo no hay ningún mando que pueda vibrar.", "There is no controller that can vibrate right now.")
            + "\n\nDualSense: " + engine.DualSenseStatus + "\nXbox: " + engine.XboxStatus + "\n\n"
            + L.T("Conecta el mando y comprueba que su interruptor está encendido.", "Connect the controller and check that its switch is on."),
            Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        return false;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int on = Ui.Dark ? 1 : 0;
        try { DwmSetWindowAttribute(Handle, 20, ref on, 4); } catch (DllNotFoundException) { }
    }

    void ShowState()
    {
        bool gaps = engine.Congested && engine.DualSenseOn;
        pad.Set(gaps ? Light.Warn : engine.DualSenseOn ? Light.Good : Light.Off, gaps ? L.T("conectado, pero con cortes en la vibración", "connected, but with gaps in the vibration") : engine.DualSenseStatus);
        xbox.Set(engine.XboxOn ? Light.Good : Light.Off, engine.XboxStatus);
        sound.Set(engine.AudioOn ? Light.Good : Light.Bad, engine.AudioStatus);
        meter.Level = Math.Max(0, Math.Min(100, (int)(engine.Level * 100)));
        if (beat != null && beat.Ended)
        {
            string error = beat.Error; Calibrate(false);
            if (error != null) MessageBox.Show(this, L.T("No se puede reproducir el toc: ", "The tap cannot be played: ") + error, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        string t = TestText(engine.TestSide); if (test.Text != t) test.Text = t;
    }

    static string TestText(int side) { return side < 0 ? L.T("Probar vibración", "Test vibration") : side < 2 ? L.T("◀ Izquierda", "◀ Left") : L.T("Derecha ▶", "Right ▶"); }

    static void Put(Control parent, Control c, int x, int y, int w, int h)
    {
        c.SetBounds(Ui.P(x), Ui.P(y), Ui.P(w), Math.Max(1, Ui.P(h))); parent.Controls.Add(c);
    }

    Toggle Switch(string name, bool value, Func<bool, bool> set)
    {
        var t = new Toggle { Text = name, AccessibleName = name, Checked = value };
        t.CheckedChanged += delegate
        {
            if (undoing) return;
            if (!set(t.Checked)) { undoing = true; t.Checked = !t.Checked; undoing = false; }
        };
        return t;
    }

    void SaveSoon()
    {
        string now = cfg.ToString();
        if (now == last) SaveNow();
        last = now;
    }

    void SaveNow()
    {
        string now = cfg.ToString();
        bool ok = now == saved || cfg.Save(path);
        if (ok) saved = now;
        failures = ok ? 0 : failures + 1;
        notice.Visible = failures > 1;
    }

    static void FillAudio(ComboBox box, string chosen)
    {
        box.BeginUpdate();
        box.Items.Clear();
        box.Items.Add(new AudioOutput { Id = "", Name = L.T("Salida predeterminada de Windows", "Windows default output") });
        try { foreach (var o in Loopback.Outputs()) box.Items.Add(o); }
        catch (COMException) { }
        int at = 0;
        for (int i = 1; i < box.Items.Count; i++) if (((AudioOutput)box.Items[i]).Id == chosen) at = i;
        if (chosen != "" && at == 0) at = box.Items.Add(new AudioOutput { Id = chosen, Name = L.T("Salida elegida (no conectada)", "Selected output (not connected)") });
        box.SelectedIndex = at;
        box.EndUpdate();
    }

    static void FillApps(ComboBox box, string chosen, bool look)
    {
        box.BeginUpdate();
        box.Items.Clear();
        box.Items.Add(new AppItem { Id = "", Name = L.T("Nada (vibra con todo lo que suena)", "Nothing (vibrates with every sound)") });
        try { if (look) foreach (string a in AppAudio.Names()) box.Items.Add(new AppItem { Id = a, Name = AppAudio.Show(a) }); }
        catch (COMException) { }
        int at = 0;
        for (int i = 1; i < box.Items.Count; i++) if (string.Equals(((AppItem)box.Items[i]).Id, chosen, StringComparison.OrdinalIgnoreCase)) at = i;
        if (chosen != "" && at == 0) at = box.Items.Add(new AppItem { Id = chosen, Name = AppAudio.Show(chosen) });
        box.SelectedIndex = at;
        box.EndUpdate();
    }

    void ShowSliders()
    {
        heading.Text = L.T("Vibración · perfil ", "Vibration · profile ") + (cfg.Arc ? "ARC Raiders" : "General");
        foreach (var r in refresh) r();
    }

    static Icon LoadIcon(Size size)
    {
        using (var s = typeof(MainForm).Assembly.GetManifestResourceStream("icono")) return new Icon(s, size);
    }

    static Image Logo(int size)
    {
        using (var s = typeof(MainForm).Assembly.GetManifestResourceStream("icono")) using (var r = new System.IO.BinaryReader(s))
        {
            s.Position = 4; int n = r.ReadUInt16(), best = 0, at = 0, length = 0;
            for (int i = 0; i < n; i++)
            {
                s.Position = 6 + 16 * i; int w = r.ReadByte(); if (w == 0) w = 256;
                s.Position += 7; int bytes = r.ReadInt32(), where = r.ReadInt32();
                if (w > best) { best = w; length = bytes; at = where; }
            }
            s.Position = at; byte[] d = r.ReadBytes(length);
            if (d.Length < 4 || d[0] != 0x89 || d[1] != 'P') return LoadIcon(new Size(size, size)).ToBitmap();
            var small = new Bitmap(size, size);
            using (var big = new Bitmap(new System.IO.MemoryStream(d))) using (var g = Graphics.FromImage(small))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                g.DrawImage(big, 0, 0, size, size);
            }
            return small;
        }
    }

    Slide Slider(Control parent, int top, string name, string hint, int min, int max, Func<int> get, Action<int> set, Func<string> shown, int less = 0)
    {
        var s = new Slide(name, hint, min, max, shown); Put(parent, s, 16, top, (int)Math.Round(parent.Width / Ui.Scale) - 32 - less, 56);
        s.Moved += delegate { set(s.Value); };
        refresh.Add(delegate { s.Value = get(); });
        return s;
    }
}
