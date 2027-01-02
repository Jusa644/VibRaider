using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Microsoft.Win32;

// Colores, letras y medidas de la ventana. Sigue el tema claro, oscuro o de alto contraste de Windows.
static class Ui
{
    public static double Scale = 1;
    public static Color Back, Card, Line, Text, Muted, Accent, OnAccent, Track, Field, Good, Warn, Bad, Off;
    public static bool Dark;
    public static Font Normal, Small, Strong, Title;

    public static int P(double x) { return (int)Math.Round(x * Scale); }
    static Color C(int rgb) { return Color.FromArgb(255, Color.FromArgb(rgb)); }

    public static bool WindowsIsDark()
    {
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                return k != null && Convert.ToInt32(k.GetValue("AppsUseLightTheme", 1)) == 0;
        }
        catch (Exception) { return false; }
    }

    public static void Load(double scale, bool dark)
    {
        Scale = scale; Dark = dark;
        Normal = new Font("Segoe UI", P(13), GraphicsUnit.Pixel);
        Small = new Font("Segoe UI", P(12), GraphicsUnit.Pixel);
        Strong = new Font("Segoe UI Semibold", P(13), GraphicsUnit.Pixel);
        Title = new Font("Segoe UI Semibold", P(20), GraphicsUnit.Pixel);
        if (SystemInformation.HighContrast)
        {
            Dark = false; Back = Card = Field = SystemColors.Window; Line = Text = Muted = Good = Warn = Bad = SystemColors.WindowText;
            Track = Off = SystemColors.GrayText; Accent = SystemColors.Highlight; OnAccent = SystemColors.HighlightText;
            return;
        }
        Back = C(dark ? 0x1B1917 : 0xF4F1EE); Card = C(dark ? 0x272321 : 0xFFFFFF); Line = C(dark ? 0x403A36 : 0xE0DAD5);
        Text = C(dark ? 0xF3EFEC : 0x211C19); Muted = C(dark ? 0xB5ABA4 : 0x6A605A); Track = C(dark ? 0x4A433F : 0xDDD5CF);
        Field = C(dark ? 0x302B28 : 0xFAF8F6); Accent = C(dark ? 0xCB4D1B : 0xB83F12); OnAccent = Color.White;
        Good = C(dark ? 0x62B866 : 0x2E7D32); Warn = C(dark ? 0xE0A030 : 0xB26A00); Bad = C(dark ? 0xEF6B62 : 0xC62828); Off = C(dark ? 0x857B75 : 0x9A908A);
    }

    public static GraphicsPath Round(RectangleF r, float radius)
    {
        var p = new GraphicsPath(); float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure(); return p;
    }

    public static void Box(Graphics g, RectangleF r, float radius, Color fill, Color border)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        r = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1);
        using (var p = Round(r, radius))
        {
            using (var b = new SolidBrush(fill)) g.FillPath(b, p);
            if (border != fill) using (var l = new Pen(border)) g.DrawPath(l, p);
        }
    }

    public static void Focus(Graphics g, Rectangle r, float radius)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var p = Round(new RectangleF(r.X + 1, r.Y + 1, r.Width - 3, r.Height - 3), radius)) using (var l = new Pen(Text, P(2))) g.DrawPath(l, p);
    }

    public static void Write(Graphics g, string s, Font f, Rectangle r, Color c, TextFormatFlags extra)
    {
        TextRenderer.DrawText(g, s, f, r, c, TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | extra);
    }
}

// Recuadro con esquinas redondas.
sealed class CardPanel : Panel
{
    public CardPanel() { DoubleBuffered = true; BackColor = Ui.Card; }
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        e.Graphics.Clear(Ui.Back);
        Ui.Box(e.Graphics, ClientRectangle, Ui.P(10), Ui.Card, Ui.Line);
    }
}

// Texto sin los márgenes de Label, para que todo empiece en la misma línea.
sealed class Words : Label
{
    public Words(string text, Font font, Color color) { Text = text; Font = font; ForeColor = color; UseMnemonic = false; BackColor = Color.Transparent; }
    protected override void OnPaint(PaintEventArgs e) { Ui.Write(e.Graphics, Text, Font, ClientRectangle, ForeColor, TextFormatFlags.VerticalCenter); }
}

enum Light { Off, Good, Warn, Bad }

// Punto de color, nombre y estado. El texto dice lo mismo que el color.
sealed class StatusRow : Control
{
    readonly string name; string detail = "", raw = ""; Light light;
    readonly ToolTip tip = new ToolTip();
    public StatusRow(string name) { this.name = name; DoubleBuffered = true; SetStyle(ControlStyles.Selectable, false); BackColor = Ui.Card; AccessibleRole = AccessibleRole.StaticText; }

    public void Set(Light l, string text)
    {
        if (l == light && text == raw) return;
        light = l; detail = text.Length > 0 ? char.ToUpper(text[0]) + text.Substring(1) : ""; raw = text; text = detail; AccessibleName = name + ": " + text; tip.SetToolTip(this, text); Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
        int d = Ui.P(10), x = Ui.P(20), half = Height / 2;
        using (var b = new SolidBrush(light == Light.Good ? Ui.Good : light == Light.Warn ? Ui.Warn : light == Light.Bad ? Ui.Bad : Ui.Off)) g.FillEllipse(b, 0, half - Ui.P(9) - d / 2f, d, d);
        Ui.Write(g, name, Ui.Strong, new Rectangle(x, 0, Width - x, half), Ui.Text, TextFormatFlags.Bottom);
        Ui.Write(g, detail, Ui.Small, new Rectangle(x, half, Width - x, half), Ui.Muted, TextFormatFlags.Top);
    }
    protected override void Dispose(bool all) { if (all) tip.Dispose(); base.Dispose(all); }
}

// Nivel de vibración en directo.
sealed class Meter : Control
{
    int level;
    public Meter() { DoubleBuffered = true; SetStyle(ControlStyles.Selectable, false); BackColor = Ui.Card; AccessibleRole = AccessibleRole.ProgressBar; }
    public int Level { get { return level; } set { if (value == level) return; level = value; Invalidate(); } } // 0..100
    protected override void OnPaint(PaintEventArgs e)
    {
        Ui.Box(e.Graphics, ClientRectangle, Height / 2f, Ui.Track, Ui.Track);
        if (level > 0) Ui.Box(e.Graphics, new RectangleF(0, 0, Math.Max(Height, Width * level / 100f), Height), Height / 2f, Ui.Accent, Ui.Accent);
    }
}

// Interruptor: una casilla normal con otro dibujo.
sealed class Toggle : CheckBox
{
    public Toggle() { AutoSize = false; Size = new Size(Ui.P(44), Ui.P(26)); BackColor = Ui.Card; Cursor = Cursors.Hand; }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(BackColor); float m = Ui.P(3), h = Height - 2 * m;
        Ui.Box(g, new RectangleF(m, m, Width - 2 * m, h), h / 2, Checked ? Ui.Accent : Ui.Card, Checked ? Ui.Accent : Ui.Muted);
        float d = h - Ui.P(6), x = Checked ? Width - m - Ui.P(3) - d : m + Ui.P(3);
        using (var b = new SolidBrush(Checked ? Ui.OnAccent : Ui.Muted)) g.FillEllipse(b, x, m + Ui.P(3), d, d);
        if (Focused && ShowFocusCues) Ui.Focus(g, ClientRectangle, Height / 2f);
    }
}

// Botón principal (relleno) o secundario (solo texto).
sealed class FlatButton : Button
{
    readonly bool main; bool over, down;
    public FlatButton(bool main) { this.main = main; BackColor = main ? Ui.Back : Ui.Card; Cursor = Cursors.Hand; }
    protected override void OnMouseEnter(EventArgs e) { over = true; base.OnMouseEnter(e); Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { over = down = false; base.OnMouseLeave(e); Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { down = true; base.OnMouseDown(e); Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e) { down = false; base.OnMouseUp(e); Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(BackColor);
        Color fill = main ? (down ? ControlPaint.Dark(Ui.Accent, 0.1f) : over ? ControlPaint.Dark(Ui.Accent, 0.02f) : Ui.Accent) : over ? Ui.Field : Ui.Card;
        Ui.Box(g, ClientRectangle, Ui.P(8), fill, main ? fill : Ui.Line);
        Ui.Write(g, Text, main ? Ui.Strong : Ui.Small, ClientRectangle, main ? Ui.OnAccent : Ui.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        if (Focused && ShowFocusCues) Ui.Focus(g, ClientRectangle, Ui.P(8));
    }
}

// Opción de un grupo: un botón de radio normal con otro dibujo.
sealed class Segment : RadioButton
{
    public Segment() { AutoSize = false; BackColor = Ui.Card; Cursor = Cursors.Hand; }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(BackColor);
        Ui.Box(g, ClientRectangle, Ui.P(8), Checked ? Ui.Accent : Ui.Field, Checked ? Ui.Accent : Ui.Line);
        Ui.Write(g, Text, Checked ? Ui.Strong : Ui.Normal, ClientRectangle, Checked ? Ui.OnAccent : Ui.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        if (Focused && ShowFocusCues) Ui.Focus(g, ClientRectangle, Ui.P(8));
    }
}

// Lista desplegable normal con otro dibujo.
sealed class Drop : ComboBox
{
    public Drop()
    {
        DropDownStyle = ComboBoxStyle.DropDownList; DrawMode = DrawMode.OwnerDrawFixed; FlatStyle = FlatStyle.Flat;
        Font = Ui.Normal; ItemHeight = Ui.P(26); BackColor = Ui.Field; ForeColor = Ui.Text;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Ui.Card);
        Ui.Box(g, ClientRectangle, Ui.P(8), Enabled ? Ui.Field : Ui.Card, Ui.Line);
        int arrow = Ui.P(30);
        Ui.Write(g, GetItemText(SelectedItem), Ui.Normal, new Rectangle(Ui.P(10), 0, Width - Ui.P(10) - arrow, Height), Enabled ? Ui.Text : Ui.Off, TextFormatFlags.VerticalCenter);
        float x = Width - arrow / 2f - Ui.P(2), y = Height / 2f, s = Ui.P(4);
        using (var p = new Pen(Enabled ? Ui.Muted : Ui.Off, Ui.P(2))) g.DrawLines(p, new[] { new PointF(x - s, y - s / 2), new PointF(x, y + s / 2), new PointF(x + s, y - s / 2) });
        if (Focused && ShowFocusCues) Ui.Focus(g, ClientRectangle, Ui.P(8));
    }
    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        bool on = (e.State & DrawItemState.Selected) != 0;
        using (var b = new SolidBrush(on ? Ui.Accent : Ui.Field)) e.Graphics.FillRectangle(b, e.Bounds);
        var r = e.Bounds; r.X += Ui.P(10); r.Width -= Ui.P(14);
        Ui.Write(e.Graphics, GetItemText(Items[e.Index]), Ui.Normal, r, on ? Ui.OnAccent : Ui.Text, TextFormatFlags.VerticalCenter);
    }
    protected override void OnDropDown(EventArgs e)
    {
        base.OnDropDown(e); // aquí se rellena la lista; después se ensancha hasta el nombre más largo
        int w = Width;
        foreach (object o in Items) w = Math.Max(w, TextRenderer.MeasureText(GetItemText(o), Ui.Normal).Width + Ui.P(20));
        DropDownWidth = Math.Min(w, Ui.P(480));
    }
    protected override void OnSelectedIndexChanged(EventArgs e) { base.OnSelectedIndexChanged(e); Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
}

// Barra con nombre, explicación y valor. Ratón, flechas, Re Pág, Av Pág, Inicio y Fin.
sealed class Slide : Control
{
    readonly string name, hint; readonly int min, max; readonly Func<string> shown;
    int value; bool over, drag;
    public event Action Moved; // solo cuando la mueve la persona

    public Slide(string name, string hint, int min, int max, Func<string> shown)
    {
        this.name = name; this.hint = hint; this.min = min; this.max = max; this.shown = shown; value = min;
        DoubleBuffered = true; BackColor = Ui.Card; TabStop = true; SetStyle(ControlStyles.Selectable, true); Text = AccessibleName = name; AccessibleDescription = hint;
    }

    public int Value { get { return value; } set { this.value = Math.Max(min, Math.Min(max, value)); Invalidate(); AccessibilityNotifyClients(AccessibleEvents.ValueChange, -1); } }
    public string Shown { get { return shown(); } }
    void Move2(int v) { v = Math.Max(min, Math.Min(max, v)); if (v == value) return; value = v; if (Moved != null) Moved(); Value = v; }

    int Knob { get { return Ui.P(16); } }
    int LineY { get { return Height - Ui.P(12); } }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; int top = Ui.P(18), right = Ui.P(64);
        Ui.Write(g, name, Ui.Strong, new Rectangle(0, 0, Width - right, top), Ui.Text, TextFormatFlags.VerticalCenter);
        Ui.Write(g, shown(), Ui.Strong, new Rectangle(Width - right, 0, right, top), Ui.Text, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        Ui.Write(g, hint, Ui.Small, new Rectangle(0, top, Width, Ui.P(16)), Ui.Muted, TextFormatFlags.VerticalCenter);
        float h = Ui.P(4), k = Knob, x = (Width - k) * (value - min) / (float)(max - min);
        Ui.Box(g, new RectangleF(0, LineY - h / 2, Width, h), h / 2, Ui.Track, Ui.Track);
        Ui.Box(g, new RectangleF(0, LineY - h / 2, x + k / 2, h), h / 2, Ui.Accent, Ui.Accent);
        using (var b = new SolidBrush(Ui.Accent)) g.FillEllipse(b, x, LineY - k / 2, k, k);
        float inner = over || drag ? Ui.P(4) : Ui.P(6);
        using (var b = new SolidBrush(Ui.OnAccent)) g.FillEllipse(b, x + (k - inner) / 2, LineY - inner / 2, inner, inner);
        if (Focused && ShowFocusCues) using (var p = new Pen(Ui.Text, Ui.P(2))) g.DrawEllipse(p, x + 1, LineY - k / 2 + 1, k - 2, k - 2);
    }

    void To(int x) { Move2(min + (int)Math.Round((x - Knob / 2.0) * (max - min) / (Width - Knob))); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); Focus(); if (e.Button == MouseButtons.Left && e.Y > Ui.P(34)) { drag = true; To(e.X); Invalidate(); } }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e); bool on = e.Y > Ui.P(34);
        if (on != over) { over = on; Cursor = on ? Cursors.Hand : Cursors.Default; Invalidate(); }
        if (drag) To(e.X);
    }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); drag = false; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); over = false; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); drag = false; Invalidate(); }
    protected override bool IsInputKey(Keys k) { return k == Keys.Left || k == Keys.Right || k == Keys.Up || k == Keys.Down || base.IsInputKey(k); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        int page = Math.Max(1, (max - min) / 10);
        switch (e.KeyCode)
        {
            case Keys.Left: case Keys.Down: Move2(value - 1); break;
            case Keys.Right: case Keys.Up: Move2(value + 1); break;
            case Keys.PageDown: Move2(value - page); break;
            case Keys.PageUp: Move2(value + page); break;
            case Keys.Home: Move2(min); break;
            case Keys.End: Move2(max); break;
            default: base.OnKeyDown(e); return;
        }
        e.Handled = true; Invalidate();
    }

    protected override AccessibleObject CreateAccessibilityInstance() { return new Access(this); }
    sealed class Access : ControlAccessibleObject
    {
        readonly Slide s; public Access(Slide s) : base(s) { this.s = s; }
        public override AccessibleRole Role { get { return AccessibleRole.Slider; } }
        public override string Value { get { return s.Shown; } set { } }
    }
}
