using System;
using System.IO;
using System.Text;

// Pruebas que no necesitan mando ni sonido.
static class SelfTest
{
    static StringBuilder log;
    static int failed;

    static void Check(string name, bool ok)
    {
        log.AppendLine((ok ? "OK    " : "FALLO ") + name);
        if (!ok) failed++;
    }

    // Pasa un tono de 1 s por el procesador y devuelve los picos de la segunda mitad.
    static void Tone(double hz, double amp, bool rightOnly, out float low, out float high, out int left, out int count)
    {
        float lo = 0, hi = 0; int n = 0, l = 0;
        var p = new Processor(new Settings(), delegate(HapticFrame f)
        {
            if (++n < 47) return;
            lo = Math.Max(lo, f.Low); hi = Math.Max(hi, f.High);
            for (int i = 0; i < f.Samples.Length; i += 2) l = Math.Max(l, Math.Abs((int)f.Samples[i]));
        });
        var d = new float[960];
        for (int b = 0; b < 100; b++)
        {
            for (int i = 0; i < 480; i++)
            {
                float x = (float)(amp * Math.Sin(2 * Math.PI * hz * (b * 480 + i) / Processor.InputRate));
                d[i * 2] = rightOnly ? 0 : x; d[i * 2 + 1] = x;
            }
            p.Process(d, 480);
        }
        low = lo; high = hi; left = l; count = n;
    }

    // Vibración media (0-127) de un sonido que se repite: fuerza(t) da su volumen en cada instante.
    static double Energy(bool arc, double hz, double period, Func<double, double> volume)
    {
        double sum = 0; int n = 0;
        var p = new Processor(new Settings { Arc = arc }, delegate(HapticFrame f)
        {
            foreach (sbyte x in f.Samples) { sum += x * x; n++; }
        });
        var d = new float[96000 * 2];
        for (int i = 0; i < 96000; i++)
        {
            double t = i / 48000.0;
            d[i * 2] = d[i * 2 + 1] = (float)(volume(t % period) * Math.Sin(2 * Math.PI * hz * t));
        }
        p.Process(d, 96000);
        return Math.Sqrt(sum / n);
    }

    public static int Run(string file)
    {
        log = new StringBuilder(); failed = 0;

        uint c = 0xFFFFFFFFu;
        foreach (byte b in Encoding.ASCII.GetBytes("123456789")) c = DualSense.CrcStep(c, b);
        Check("CRC32 estándar", ~c == 0xCBF43926u);

        var s = new sbyte[64]; s[0] = 1; s[63] = -2;
        byte[] r = DualSense.BuildReport(s, 7, 547);
        Check("informe: cabecera", r[0] == 0x32 && r[2] == 0x91 && r[3] == 7 && r[4] == 0xFE && r[9] == 0xFF && r[10] == 7 && r[11] == 0x92 && r[12] == 64);
        Check("informe: muestras", r[13] == 1 && r[76] == 0xFE);
        Check("informe: CRC y longitud", r.Length == 547 && BitConverter.ToUInt32(r, 138) == DualSense.Crc(r, 138));

        float low, high; int left, count;
        Tone(60, 0.5, false, out low, out high, out left, out count);
        Check("un segundo de audio da 93 bloques", count == 93);
        Check("60 Hz va al motor grave", low > 0.8f && high < 0.2f);
        Tone(500, 0.5, false, out low, out high, out left, out count);
        Check("500 Hz va al motor agudo", low < 0.1f && high > 0.8f);
        Tone(5000, 0.5, false, out low, out high, out left, out count);
        Check("5 kHz no vibra", low < 0.02f && high < 0.02f);
        Tone(60, 0.01, false, out low, out high, out left, out count);
        Check("un sonido flojo no vibra", low == 0 && high == 0);
        Tone(60, 0.5, true, out low, out high, out left, out count);
        Check("se conserva el estéreo", low > 0.8f && left == 0);

        var at = new Attack(); double steady = 0, hit = 0;
        for (int i = 0; i < 48000; i++) { double k = at.Run(0.3 * Math.Sin(2 * Math.PI * 500 * i / 48000.0), 0.02); if (i > 24000) steady = Math.Max(steady, k); }
        for (int i = 0; i < 48000; i++) at.Run(0, 0.02);
        for (int i = 0; i < 480; i++) hit = Math.Max(hit, at.Run(0.3 * Math.Sin(2 * Math.PI * 500 * i / 48000.0), 0.02));
        Check("un zumbido no es un golpe", steady == 0);
        Check("un disparo sí es un golpe", hit > 0.9);

        Func<double, double> step = t => 0.02 * Math.Exp(-t / 0.025);
        Check("ARC: los pasos flojos se notan", Energy(false, 110, 0.5, step) == 0 && Energy(true, 110, 0.5, step) > 0.5);
        Check("ARC: lo casi inaudible no vibra", Energy(true, 110, 0.5, t => 0.2 * step(t)) == 0);
        Func<double, double> voice = t => 0.12 * Math.Sin(Math.PI * t / 0.25);
        Check("ARC: la voz vibra menos", Energy(true, 140, 0.25, voice) < 0.6 * Energy(false, 140, 0.25, voice));
        Check("ARC: las explosiones se refuerzan", Energy(true, 38, 2, t => 0.5 * Math.Exp(-t / 0.5)) > 1.1 * Energy(false, 38, 2, t => 0.5 * Math.Exp(-t / 0.5)));

        byte[] tr = DualSense.BuildTriggerReport(DualSense.TriggerFeedback(9, 8), DualSense.TriggerWeapon(2, 5, 5), 3, 547);
        Check("gatillos: informe", tr[0] == 0x31 && tr[1] == 0x30 && tr[2] == 0x10 && tr[3] == 0x0C && tr[4] == 0 && BitConverter.ToUInt32(tr, 74) == DualSense.Crc(tr, 74));
        Check("gatillos: arma en R2", tr[13] == 0x25 && tr[14] == 0x24 && tr[15] == 0 && tr[16] == 4);
        Check("gatillos: resistencia en L2", tr[24] == 0x21 && tr[25] == 0 && tr[26] == 2 && tr[30] == 0x38);
        byte[] vb = DualSense.TriggerVibration(0, 1, 30);
        Check("gatillos: vibración", vb[0] == 0x26 && vb[1] == 0xFF && vb[2] == 3 && vb[9] == 30);

        int bad = 0; float after = 0;
        var p = new Processor(new Settings(), delegate(HapticFrame f) { bad++; after = f.Low; });
        p.Process(new[] { float.NaN, float.PositiveInfinity }, 1);
        var d = new float[9600];
        for (int i = 0; i < 4800; i++) d[i * 2] = d[i * 2 + 1] = (float)(0.5 * Math.Sin(2 * Math.PI * 60 * i / 48000.0));
        p.Process(d, 4800);
        Check("se recupera de audio corrupto", bad > 0 && after > 0.5f);

        Check("cuantización sin desbordar", Processor.Quantize(1e9) == 127 && Processor.Quantize(-1e9) == -127);
        Check("motor de Xbox sin desbordar", Xbox.Motor(2f) == 65535 && Xbox.Motor(-1f) == 0);
        Check("ignora mandos virtuales", Xbox.Classify(0x28DE, 0x11FF) == Xbox.Kind.Virtual && Xbox.Classify(0x045E, 0x028E) == Xbox.Kind.Virtual);
        Check("acepta Xbox Series", Xbox.Classify(0x045E, 0x0B13) == Xbox.Kind.Real);

        var a = new Settings { Gain = 7.5f, Gate = 0.05f, Cutoff = 220, Xbox = false, Triggers = true, Detail = 0.5f, Arc = true };
        a.Audio = "{0.0.0.00000000}.{1b2c}";
        var q = Settings.Parse(a.ToString());
        Check("ajustes: guardar y leer", q.Gain == 7.5f && q.Gate == 0.05f && q.Cutoff == 220 && q.DualSense && !q.Xbox && q.Triggers && q.Detail == 0.5f && q.Arc);
        Check("ajustes: salida de audio elegida", q.Audio == a.Audio && Settings.Parse("gain=4").Audio == "" && Settings.Parse("audio=\r\ngain=4").Audio == "");
        Check("ajustes: los de la 1.0 siguen valiendo", !Settings.Parse("gain=4\ngate=0.02\ncutoff=160\nxbox=False").Arc);
        q = Settings.Parse("gain=abc\ncutoff=99999\nbasura\ngate=NaN");
        Check("ajustes: archivo dañado", q.Gain == 4f && q.Cutoff == 400 && q.Gate == 0.02f);

        log.AppendLine(failed == 0 ? "TODO OK" : failed + " FALLOS");
        File.WriteAllText(file, log.ToString());
        return failed == 0 ? 0 : 1;
    }
}
