using System;

sealed class Biquad
{
    readonly double b0, b1, b2, a1, a2;
    double z1, z2;

    public Biquad(bool highPass, double fc, double q)
    {
        double w = 2 * Math.PI * fc / Processor.InputRate, al = Math.Sin(w) / (2 * q), c = Math.Cos(w), a0 = 1 + al;
        double k = highPass ? 1 + c : 1 - c;
        b0 = b2 = k / 2 / a0; b1 = (highPass ? -k : k) / a0;
        a1 = -2 * c / a0; a2 = (1 - al) / a0;
    }

    public double Run(double x)
    {
        double y = b0 * x + z1;
        z1 = b1 * x - a1 * y + z2; z2 = b2 * x - a2 * y;
        return y;
    }
}

// Detecta ataques: sonidos que suben muy por encima de su nivel medio reciente.
// Un zumbido o una voz sostenida da 0; un disparo o un golpe, cerca de 1.
sealed class Attack
{
    static readonly double FastDecay = Math.Exp(-1 / (0.015 * Processor.InputRate));
    static readonly double SlowRate = 1 - Math.Exp(-1 / (0.150 * Processor.InputRate));
    double fast, slow;

    public double Run(double x, double gate)
    {
        x = Math.Abs(x);
        fast = Math.Max(x, fast * FastDecay);
        slow += (x - slow) * SlowRate;
        return Math.Max(0, Math.Min(1, fast / (slow * 3 + gate) - 1));
    }
}

// Detector del perfil ARC Raiders. El fondo alcanza al sonido en unos 30 ms: un paso o un
// disparo llega de golpe y cuenta; una sílaba, el viento o un motor suben despacio y no.
sealed class Impact
{
    static readonly double FastDecay = Math.Exp(-1 / (0.020 * Processor.InputRate));
    static readonly double Rise = 1 - Math.Exp(-1 / (0.030 * Processor.InputRate));
    static readonly double Fall = 1 - Math.Exp(-1 / (0.040 * Processor.InputRate));
    double fast, slow;
    public double Level { get { return fast; } }

    public double Run(double x, double gate)
    {
        fast = Math.Max(x, fast * FastDecay);
        slow += (fast - slow) * (fast > slow ? Rise : Fall);
        return Math.Max(0, Math.Min(1, fast / (slow * 2 + gate) - 1));
    }
}

// Butterworth de 4.º orden
sealed class Filter4
{
    readonly Biquad a, b;
    public Filter4(bool highPass, double fc) { a = new Biquad(highPass, fc, 0.541); b = new Biquad(highPass, fc, 1.307); }
    public double Run(double x) { return b.Run(a.Run(x)); }
}

sealed class HapticFrame
{
    public sbyte[] Samples = new sbyte[DualSense.Frames * 2]; // para el DualSense
    public bool Audible;
    public float Low, High;                                  // 0..1, para los motores de Xbox
    public float Kick;                                       // 0..1, golpe para el gatillo
}

// Convierte audio (float estéreo, 48 kHz) en vibración. No depende del hardware.
sealed class Processor
{
    public const int InputRate = 48000, OutputRate = 3000;
    const int Step = InputRate / OutputRate;
    const double HighLimit = 800, PadLimit = 0.25, XboxLimit = 0.5; // potencia sostenida que permite la protección
    const int RestAfter = 2 * InputRate;
    const double RumbleHz = 65, RumbleBand = 60;
    static readonly double RumbleRate = 1 - Math.Exp(-1 / (0.080 * InputRate));
    static readonly double HoldDecay = Math.Exp(-1 / (0.060 * InputRate));

    readonly Settings cfg;
    readonly Action<HapticFrame> output;
    Filter4 lowL, lowR, highLpL, highHpL, highLpR, highHpR;
    Attack attack; Impact impact; Filter4 sub;
    readonly Guard padGuard = new Guard(PadLimit), xboxGuard = new Guard(XboxLimit);
    double rumble, rumblePhase, hold, peakDetail;
    double power, hardest;
    int cutoff, phase, filled, silence;
    double env, peakHigh;
    HapticFrame frame = new HapticFrame();

    public Processor(Settings s, Action<HapticFrame> onFrame) { cfg = s; output = onFrame; }

    public void Process(float[] d, int frames)
    {
        // Tras un rato en silencio total no hay nada que calcular; los filtros empiezan de cero.
        if (Silent(d, frames))
        {
            if (silence >= RestAfter) { Rest(frames / (double)InputRate); return; }
            silence += frames;
        }
        else silence = 0;
        if (attack == null) { attack = new Attack(); impact = new Impact(); sub = new Filter4(false, RumbleBand); }
        if (cutoff != cfg.Cutoff)
        {
            cutoff = cfg.Cutoff;
            lowL = new Filter4(false, cutoff); lowR = new Filter4(false, cutoff);
            highLpL = new Filter4(false, HighLimit); highHpL = new Filter4(true, cutoff);
            highLpR = new Filter4(false, HighLimit); highHpR = new Filter4(true, cutoff);
        }
        for (int i = 0; i < frames; i++)
        {
            double inL = Clean(d[i * 2]), inR = Clean(d[i * 2 + 1]);
            double l = lowL.Run(inL), r = lowR.Run(inR);
            double hl = highHpL.Run(highLpL.Run(inL)), hr = highHpR.Run(highLpR.Run(inR));
            double hpk = Math.Max(Math.Abs(hl), Math.Abs(hr));
            double kick = attack.Run(hpk, cfg.Gate);
            peakHigh = Math.Max(peakHigh, hpk);
            frame.Kick = Math.Max(frame.Kick, (float)kick);
            double pk = Math.Max(Math.Abs(l), Math.Abs(r));
            env = pk > env ? pk : env * 0.9998; // baja a un tercio en ~100 ms
            double hit = impact.Run(Math.Max(pk, hpk), cfg.Gate * 0.25);
            hold = Math.Max(hit, hold * HoldDecay);
            rumble += (Math.Abs(sub.Run((inL + inR) / 2)) - rumble) * RumbleRate;
            if (++phase < Step) continue;
            phase = 0;

            // Umbral suave: el ambiente de fondo no hace vibrar el mando.
            // Del resto del sonido solo pasan los ataques: dan el golpe seco sin zumbido.
            double open = Open(env), detail = kick * cfg.Detail, gain = cfg.Gain, extra = 0;
            bool arc = cfg.Arc;
            if (arc)
            {
                // Pasos: lo flojo sube un poco y lo fuerte baja, para que no suenen todos igual.
                gain *= Math.Max(0.6, Math.Min(3.5, Math.Pow(Math.Max(impact.Level, 1e-4) / 0.25, -0.4)));
                detail = hit * cfg.Detail;
                // Voces y motores: sin golpes ni graves profundos, solo queda una parte.
                double deep = Math.Min(1, rumble / 0.05);
                open = Math.Max(open * (0.15 + 0.85 * Math.Max(hold, deep)), hit);
                // Explosiones: lo más grave casi no se nota en el mando, así que se refuerza a 65 Hz.
                rumblePhase += 2 * Math.PI * RumbleHz / OutputRate;
                if (rumblePhase > 2 * Math.PI) rumblePhase -= 2 * Math.PI;
                extra = Math.Sin(rumblePhase) * Math.Max(0, rumble - 0.04) * cfg.Gain * 1.5;
            }
            double outL = l * open * gain + extra, outR = r * open * gain + extra;
            double detL = hl * detail * gain, detR = hr * detail * gain;
            peakDetail = Math.Max(peakDetail, Math.Max(Math.Abs(detL), Math.Abs(detR)));
            double strike = Math.Max(kick, hold), left = Math.Tanh(outL + detL), right = Math.Tanh(outR + detR);
            power += (left * left + right * right) / 2; hardest = Math.Max(hardest, strike);
            double safe = padGuard.For(strike) * 127;
            sbyte ql = (sbyte)Math.Round(left * safe), qr = (sbyte)Math.Round(right * safe);
            frame.Samples[filled * 2] = ql;
            frame.Samples[filled * 2 + 1] = qr;
            frame.Low = Math.Max(frame.Low, (float)Math.Tanh(Math.Max(Math.Abs(outL), Math.Abs(outR))));
            frame.Audible |= ql != 0 || qr != 0;
            if (++filled < DualSense.Frames) continue;

            filled = 0;
            frame.High = (float)Math.Tanh(cfg.Arc ? peakDetail : peakHigh * Open(peakHigh) * cfg.Gain);
            const double Time = DualSense.Frames / (double)OutputRate;
            double motor = Math.Max(frame.Low, frame.High); float ease = (float)xboxGuard.For(hardest);
            padGuard.Add(power / DualSense.Frames, Time); xboxGuard.Add(motor * motor, Time);
            frame.Low *= ease; frame.High *= ease;
            peakHigh = peakDetail = power = hardest = 0;
            var done = frame;
            frame = new HapticFrame();
            output(done);
        }
    }

    static bool Silent(float[] d, int frames)
    {
        for (int i = 0; i < frames * 2; i++) if (d[i] != 0) return false;
        return true;
    }

    void Rest(double seconds)
    {
        if (attack != null)
        {
            attack = null; impact = null; sub = null; cutoff = 0;
            env = hold = rumble = peakHigh = peakDetail = power = hardest = 0; phase = filled = 0; frame = new HapticFrame();
        }
        padGuard.Add(0, seconds); xboxGuard.Add(0, seconds);
    }

    double Open(double level) { return Math.Max(0, Math.Min(1, level / cfg.Gate - 1)); }

    // Un solo NaN envenenaría los filtros para siempre.
    static double Clean(float x) { return float.IsNaN(x) || float.IsInfinity(x) ? 0 : x; }

    public static sbyte Quantize(double x) { return (sbyte)Math.Round(Math.Tanh(x) * 127); }
}
