using System;
using System.Globalization;
using System.IO;

// Textos en español o en inglés según el idioma de Windows.
static class L
{
    static readonly bool Es = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "es";
    public static string T(string es, string en) { return Es ? es : en; }
}

sealed class Settings
{
    public volatile float Gain = 4f, Gate = 0.02f, Detail = 1f;
    public volatile int Cutoff = 160;
    public volatile bool Arc = false;   // perfil ARC Raiders
    public volatile string Audio = "";  // salida que se escucha; vacío = la predeterminada de Windows
    public volatile bool DualSense = true, Xbox = true, Triggers = false;

    public static Settings Parse(string text)
    {
        var s = new Settings();
        foreach (string line in text.Split('\n'))
        {
            int eq = line.IndexOf('=');
            if (eq < 0) continue;
            string key = line.Substring(0, eq).Trim(), val = line.Substring(eq + 1).Trim();
            float f; bool b;
            if (key == "profile") s.Arc = val == "arc";
            if (key == "audio") s.Audio = val;
            if (float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out f) && !float.IsNaN(f))
            {
                if (key == "gain") s.Gain = Clamp(f, 0.5f, 20f);
                if (key == "gate") s.Gate = Clamp(f, 0.002f, 0.1f);
                if (key == "detail") s.Detail = Clamp(f, 0f, 3f);
                if (key == "cutoff") s.Cutoff = (int)Clamp(f, 60, 400);
            }
            else if (bool.TryParse(val, out b))
            {
                if (key == "dualsense") s.DualSense = b;
                if (key == "xbox") s.Xbox = b;
                if (key == "triggers") s.Triggers = b;
            }
        }
        return s;
    }

    public override string ToString()
    {
        return string.Format(CultureInfo.InvariantCulture,
            "gain={0}\ngate={1}\ncutoff={2}\ndualsense={3}\nxbox={4}\ntriggers={5}\ndetail={6}\nprofile={7}\naudio={8}\n", Gain, Gate, Cutoff, DualSense, Xbox, Triggers, Detail, Arc ? "arc" : "general", Audio);
    }

    public static Settings Load(string path)
    {
        try { return Parse(File.ReadAllText(path)); }
        catch (IOException) { return new Settings(); }
        catch (UnauthorizedAccessException) { return new Settings(); }
    }

    public void Save(string path)
    {
        try { File.WriteAllText(path, ToString()); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    static float Clamp(float x, float min, float max) { return Math.Max(min, Math.Min(max, x)); }
}
