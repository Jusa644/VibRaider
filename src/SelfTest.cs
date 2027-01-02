using System;
using System.IO;
using System.Text;

static class SelfTest
{
    static StringBuilder log;
    static int failed;

    static void Check(string name, bool ok)
    {
        log.AppendLine((ok ? "OK    " : "FALLO ") + name);
        if (!ok) failed++;
    }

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

    static void Protection()
    {
        double sum = 0, xb = 0; int n = 0, peak = 0;
        var p = new Processor(new Settings { Gain = 20 }, delegate(HapticFrame f) { foreach (sbyte x in f.Samples) { sum += x * x; n++; peak = Math.Max(peak, Math.Abs((int)x)); } xb = Math.Max(xb, f.Low); });
        Func<double, double, double> play = delegate(double seconds, double amp)
        {
            sum = 0; n = 0; peak = 0; xb = 0; var d = new float[960];
            for (int b = 0; b < seconds * 100; b++) { for (int i = 0; i < 480; i++) d[i * 2] = d[i * 2 + 1] = (float)(amp * Math.Sin(2 * Math.PI * 60 * (b * 480 + i) / 48000.0)); p.Process(d, 480); }
            return n == 0 ? 0 : Math.Sqrt(sum / n);
        };
        double first = play(1, 0.3); play(40, 0.3); double tired = play(1, 0.3); double motor = xb;
        Check("protección: baja poco a poco y nunca a menos de la mitad", tired < 0.85 * first && tired > 0.45 * first);
        Check("protección: también en los motores de Xbox", motor < 0.85 && motor > 0.45);
        play(0.3, 0); play(0.05, 0.9); Check("protección: un golpe corto sale entero", peak > 120);
        play(30, 0); Check("protección: se recupera al descansar", play(1, 0.3) > 0.97 * first);
        bool any = play(10, 0) != 0 || n == 0; play(0.2, 0.3); Check("vuelve a vibrar después de un silencio largo", any && peak > 100);
    }

    static void Gaps()
    {
        var q = new FrameQueue(4); int cut = 0, longest = 0, jump = 0, last = 0, peaks = 0; double owed = 0;
        for (int b = 0; b < 1000; b++)
        {
            var s = new sbyte[64]; bool hit = b % 20 == 10;
            for (int i = 0; i < 32; i++) s[i * 2] = s[i * 2 + 1] = (sbyte)((hit ? 120 : 30) * Math.Sin(Math.PI * i / 32));
            if (q.Add(s)) cut++;
            longest = Math.Max(longest, q.Count); owed += 0.9;
            while (owed >= 1 && q.Count > 0) { owed--; bool top = false; foreach (sbyte x in q.Take()) { jump = Math.Max(jump, Math.Abs(x - last)); last = x; top |= x > 110; } if (top) peaks++; }
        }
        Check("Bluetooth lento: no acumula retraso (" + longest + " bloques)", longest <= 4 && cut > 50);
        Check("Bluetooth lento: llegan todos los golpes (" + peaks + " de 50)", peaks >= 49);
        Check("Bluetooth lento: sin saltos (" + jump + ")", jump < 25);
        q.Clear(); bool noticed = false; for (int i = 0; i < 10; i++) noticed |= q.Add(new sbyte[64]);
        Check("lo mudo se acorta sin contar como corte", !noticed && q.Count <= 2);
    }

    static void Delays()
    {
        foreach (int delay in new[] { 0, 10, 180, 400 })
        {
            var line = new DelayLine(); var sent = new System.Collections.Generic.List<HapticFrame>(); int got = 0, most = 0; bool order = true, punctual = true; HapticFrame f;
            for (int now = 0; now < 1500; now += now < 1000 ? 10 : 20)
            {
                if (now < 1000) { f = new HapticFrame { Low = now }; sent.Add(f); line.Add(f, now); }
                int together = 0;
                while ((f = line.Take(now, delay)) != null) { order &= got < sent.Count && f == sent[got]; got++; together++; punctual &= Math.Abs(now - f.Low - delay) <= 15; }
                most = Math.Max(most, together);
            }
            Check("retraso de " + delay + " ms: sale todo y a su hora", got == 100 && order && punctual && most <= 2);
        }
        var l = new DelayLine(); for (int now = 0; now < 400; now += 10) l.Add(new HapticFrame(), now);
        int n = 0; while (l.Take(400, 0) != null) n++;
        Check("retraso: al bajarlo no suelta de golpe lo viejo", n <= 4);
    }

    static void Beat()
    {
        foreach (bool arc in new[] { false, true })
        {
            int block = 0, hits = 0, since = 99, peak = 0; double late = 0;
            var p = new Processor(new Settings { Arc = arc }, delegate(HapticFrame f)
            {
                int top = 0; foreach (sbyte x in f.Samples) top = Math.Max(top, Math.Abs((int)x));
                double at = ++block * DualSense.Frames / (double)Processor.OutputRate; peak = Math.Max(peak, top);
                if (top > 40 && since > 30) { hits++; late = Math.Max(late, at % 1 - 0.3); }
                since = top > 40 ? 0 : since + 1;
            });
            var d = new float[960];
            for (long n = 0; n < 4 * 48000; ) { for (int i = 0; i < 480; i++) d[i * 2] = d[i * 2 + 1] = (float)Metronome.Sample(n++); p.Process(d, 480); }
            Check("calibrar: un golpe claro por segundo" + (arc ? " (ARC)" : ""), hits == 4 && peak > 90 && late > 0 && late < 0.025);
        }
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

        Protection();
        Gaps();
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
        q = Settings.Parse("gain=6\ngate=0.03\ncutoff=200\ndetail=2\nprofile=arc");
        q.Switch(false); bool both = q.Gain == 6 && q.Cutoff == 200; q.Gain = 9; q.Switch(true); both &= q.Gain == 6; q.Tune(Settings.Default);
        q = Settings.Parse(q.ToString()); both &= q.Arc && q.Gain == 4 && q.Detail == 1; q.Switch(false);
        Check("ajustes: cada perfil recuerda sus barras", both && !q.Arc && q.Gain == 9 && q.Gate == 0.03f && q.Detail == 2);
        q.Ignore = "Discord"; Check("ajustes: programa ignorado", Settings.Parse(q.ToString()).Ignore == "Discord" && Settings.Parse("gain=4").Ignore == "");

        var apps = new System.Collections.Generic.Dictionary<uint, AppAudio.App>();
        apps[5] = new AppAudio.App { Parent = 1, Name = "Discord" }; apps[6] = new AppAudio.App { Parent = 5, Name = "Discord" }; apps[7] = new AppAudio.App { Parent = 5, Name = "discord" }; apps[3] = new AppAudio.App { Parent = 1, Name = "Discord" };
        Check("encuentra el proceso principal de un programa", AppAudio.Root(apps, "discord", 0) == 5 && AppAudio.Root(apps, "Spotify", 5) == 0);
        Check("ignorar: con dos copias abiertas no salta de una a otra", AppAudio.Root(apps, "Discord", 3) == 3 && AppAudio.Root(apps, "Discord", 6) == 5 && AppAudio.Root(apps, "Discord", 99) == 5);
        apps[10] = new AppAudio.App { Parent = 1, Name = "steam" }; apps[11] = new AppAudio.App { Parent = 10, Name = "Juego" }; apps[12] = new AppAudio.App { Parent = 10, Name = "steamwebhelper" };
        apps[20] = new AppAudio.App { Parent = 1, Name = "ms-teams" }; apps[21] = new AppAudio.App { Parent = 20, Name = "msedgewebview2" }; apps[22] = new AppAudio.App { Parent = 21, Name = "msedgewebview2" }; apps[23] = new AppAudio.App { Parent = 99, Name = "msedgewebview2" };
        Check("ignorar: no ofrece lo que abre juegos", AppAudio.Owner(apps, 10) == null && AppAudio.Owner(apps, 11) == "Juego" && AppAudio.Root("steam", 0) == 0 && AppAudio.Root("explorer", 0) == 0);
        Check("ignorar: el sonido de una ventana web es de su aplicación", AppAudio.Owner(apps, 22) == "ms-teams" && AppAudio.Owner(apps, 23) == null);
        Check("ignorar: nombres normales", AppAudio.Show("msedge") == "Microsoft Edge" && AppAudio.Show("otro") == "otro");
        Check("la prueba va de izquierda a derecha", Engine.Side(0) == 0 && Engine.Side(699) == 0 && Engine.Side(750) == 1 && Engine.Side(800) == 2 && Engine.Side(Engine.TestMs) == 2);
        string dir = Path.Combine(Path.GetTempPath(), "vibraider-" + Guid.NewGuid().ToString("N")), set = Path.Combine(dir, "ajustes.txt");
        Directory.CreateDirectory(dir);
        try
        {
            new Settings { Gain = 3 }.Save(set); new Settings { Gain = 8 }.Save(set);
            Check("ajustes: se guardan sin dejar restos", Settings.Load(set).Gain == 8 && Directory.GetFiles(dir).Length == 1);
            Check("ajustes: avisa si no se pueden guardar", new Settings().Save(set) && !new Settings().Save(Path.Combine(dir, "no-existe", "ajustes.txt")) && !new Settings().Save(dir));
        }
        finally { Directory.Delete(dir, true); }
        Check("lista los programas abiertos", AppAudio.Running().Count > 5);

        var busy = new Congestion(); bool early = false; long ms = 0;
        for (int i = 0; i < 500; i++) { early |= busy.Active(ms); busy.Add(i % 20 == 0, ms += 10); }
        bool on = busy.Active(ms); for (int i = 0; i < 500; i++) busy.Add(i % 50 == 0, ms += 10); bool stays = busy.Active(ms); for (int i = 0; i < 500; i++) busy.Add(i == 9, ms += 10);
        bool off = !busy.Active(ms); for (int i = 0; i < 500; i++) busy.Add(i % 50 == 0, ms += 10);
        Check("avisa si hay cortes, sin parpadear", !early && on && stays && off && !busy.Active(ms));
        for (int i = 0; i < 500; i++) busy.Add(i % 20 == 0, ms += 10);
        bool lit = busy.Active(ms + 4000), gone = !busy.Active(ms + 5000); busy.Add(false, ms += 6000);
        Check("el aviso de cortes se quita en silencio", lit && gone && !busy.Active(ms));

        Delays();
        Beat();
        Check("explica los fallos de sonido", Loopback.Explain(new System.Runtime.InteropServices.COMException("x", unchecked((int)0x80070490))) == L.T("no hay ninguna salida de sonido", "no sound output found")
            && Loopback.Explain(new System.Runtime.InteropServices.COMException("x", unchecked((int)0x88890008))).Contains("0x88890008"));
        Check("ajustes: retraso", Settings.Parse(new Settings { Delay = 180 }.ToString()).Delay == 180 && Settings.Parse("gain=4").Delay == 0 && Settings.Parse("delay=9999").Delay == 400 && Settings.Parse("delay=-5").Delay == 0);

        q = Settings.Parse("gain=abc\ncutoff=99999\nbasura\ngate=NaN");
        Check("ajustes: archivo dañado", q.Gain == 4f && q.Cutoff == 400 && q.Gate == 0.02f);

        log.AppendLine(failed == 0 ? "TODO OK" : failed + " FALLOS");
        File.WriteAllText(file, log.ToString());
        return failed == 0 ? 0 : 1;
    }
}
