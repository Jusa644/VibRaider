using System;
using System.Globalization;
using System.IO;

// Textos en español o en inglés según el idioma de Windows.
static class L
{
    static readonly bool Es = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "es";
    public static string T(string es, string en) { return Es ? es : en; }
}

// Las cuatro barras de un perfil.
struct Tuning { public float Gain, Gate, Detail; public int Cutoff; }

sealed class Settings
{
    public static readonly Tuning Default = new Tuning { Gain = 4f, Gate = 0.02f, Detail = 1f, Cutoff = 160 };
    public volatile float Gain = 4f, Gate = 0.02f, Detail = 1f;
    public volatile int Cutoff = 160;
    public volatile bool Arc = false;   // perfil ARC Raiders
    Tuning other = Default;             // barras del perfil que no se está usando
    public volatile string Ignore = ""; // programa cuyo sonido no hace vibrar; vacío = ninguno
    public volatile string Audio = "";  // salida que se escucha; vacío = la predeterminada de Windows
    public volatile bool DualSense = true, Xbox = true, Triggers = false;

    public static Settings Parse(string text)
    {
        var s = new Settings(); Tuning general = Default, arc = Default; bool own = false;
        foreach (string line in text.Split('\n'))
        {
            int eq = line.IndexOf('=');
            if (eq < 0) continue;
            string key = line.Substring(0, eq).Trim(), val = line.Substring(eq + 1).Trim();
            float f; bool b;
            if (key == "profile") s.Arc = val == "arc";
            if (key == "audio") s.Audio = val;
            if (key == "ignore") s.Ignore = val;
            if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out f) && !float.IsNaN(f))
            {
                if (key.StartsWith("arc_")) { own = true; Read(ref arc, key.Substring(4), f); }
                else Read(ref general, key, f);
            }
            else if (bool.TryParse(val, out b))
            {
                if (key == "dualsense") s.DualSense = b;
                if (key == "xbox") s.Xbox = b;
                if (key == "triggers") s.Triggers = b;
            }
        }
        if (!own) arc = general; // hasta la 1.0.2 los dos perfiles compartían las barras
        s.Tune(s.Arc ? arc : general); s.other = s.Arc ? general : arc;
        return s;
    }

    static void Read(ref Tuning t, string key, float f)
    {
        if (key == "gain") t.Gain = Clamp(f, 0.5f, 20f);
        if (key == "gate") t.Gate = Clamp(f, 0.002f, 0.1f);
        if (key == "detail") t.Detail = Clamp(f, 0f, 3f);
        if (key == "cutoff") t.Cutoff = (int)Clamp(f, 60, 400);
    }

    Tuning Now { get { return new Tuning { Gain = Gain, Gate = Gate, Detail = Detail, Cutoff = Cutoff }; } }
    public void Tune(Tuning t) { Gain = t.Gain; Gate = t.Gate; Detail = t.Detail; Cutoff = t.Cutoff; }

    // Cambia de perfil; cada uno recuerda sus barras.
    public void Switch(bool arc)
    {
        if (arc == Arc) return;
        var now = Now; Tune(other); other = now; Arc = arc;
    }

    public override string ToString()
    {
        return string.Format(CultureInfo.InvariantCulture,
            "{0}{1}dualsense={2}\nxbox={3}\ntriggers={4}\nprofile={5}\naudio={6}\nignore={7}\n",
            Write("", Arc ? other : Now), Write("arc_", Arc ? Now : other), DualSense, Xbox, Triggers, Arc ? "arc" : "general", Audio, Ignore);
    }

    static string Write(string name, Tuning t)
    {
        return string.Format(CultureInfo.InvariantCulture, "{0}gain={1}\n{0}gate={2}\n{0}cutoff={3}\n{0}detail={4}\n", name, t.Gain, t.Gate, t.Cutoff, t.Detail);
    }

    public static Settings Load(string path)
    {
        try { return Parse(File.ReadAllText(path)); }
        catch (IOException) { return new Settings(); }
        catch (UnauthorizedAccessException) { return new Settings(); }
    }

    public void Save(string path)
    {
        try
        {
            // Primero aparte y luego se cambia: si el PC se apaga a mitad, queda el anterior.
            string fresh = path + ".nuevo";
            File.WriteAllText(fresh, ToString());
            if (File.Exists(path)) File.Replace(fresh, path, null); else File.Move(fresh, path);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    static float Clamp(float x, float min, float max) { return Math.Max(min, Math.Min(max, x)); }
}
