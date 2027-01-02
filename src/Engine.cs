using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

// Un hilo escucha el audio y otros dos, uno por tipo de mando, envían la vibración.
// Así un mando lento o desconectado no frena al otro.
sealed class Engine
{
    [DllImport("winmm.dll")] static extern int timeBeginPeriod(int ms);
    [DllImport("winmm.dll")] static extern int timeEndPeriod(int ms);

    // Prioridad de audio de Windows: evita tirones cuando el juego ocupa toda la CPU.
    [DllImport("avrt.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr AvSetMmThreadCharacteristics(string task, ref int index);
    static void AudioPriority() { int i = 0; AvSetMmThreadCharacteristics("Pro Audio", ref i); }

    const int MaxQueue = 4, XboxRiseMs = 8, XboxFallMs = 20;
    public const int TestMs = 1500;
    const int PresentMs = 2000, QuietFrames = 10, StaleMs = 60, RefreshMs = 250, KickMs = 90, PressedAt = 90;

    readonly Settings cfg;
    readonly Stopwatch time = Stopwatch.StartNew();
    readonly object gate = new object();
    readonly FrameQueue queue = new FrameQueue(MaxQueue);
    readonly Congestion congestion = new Congestion(); // protegido por gate
    float low, high;              // protegidos por gate
    long frameAt = -1000;         // protegido por gate
    int frameCount;               // protegido por gate
    long testUntil;
    float kick;                   // protegido por gate
    long kickAt = -1000;          // protegido por gate
    volatile bool stop;
    Thread[] threads;
    Timer watch;
    volatile uint ignoredApp;     // proceso principal del programa ignorado; 0 = ninguno

    public volatile string DualSenseStatus = "...", XboxStatus = "...", AudioStatus = "...";
    public volatile string TriggerFeedback = "";
    public volatile int TriggerWrites;
    public volatile float Level;
    public volatile bool DualSenseOn, XboxOn, AudioOn;
    public volatile float SlowestSend, LongestGap; // diagnóstico, en ms: envío más lento y mayor espera entre bloques de audio
    public volatile int DualSenseSent, DualSenseFailed, DualSenseDropped, XboxSent, XboxFailed;

    public bool Congested { get { lock (gate) return congestion.Active; } }

    public Engine(Settings s) { cfg = s; }

    public void Start()
    {
        timeBeginPeriod(1);
        // Buscar un programa tarda unos ms: se hace aparte para no frenar el audio.
        watch = new Timer(delegate { string name = cfg.Ignore; if (name != "") ignoredApp = AppAudio.Root(name); }, null, 2000, 2000);
        threads = new[] { new Thread(AudioLoop), new Thread(DualSenseLoop), new Thread(XboxLoop) };
        foreach (var t in threads)
        {
            t.IsBackground = true;
            t.Priority = ThreadPriority.AboveNormal;
            t.SetApartmentState(ApartmentState.MTA);
            t.Start();
        }
    }

    public void Stop()
    {
        stop = true; watch.Dispose();
        lock (gate) Monitor.PulseAll(gate);
        foreach (var t in threads) t.Join(1000);
        timeEndPeriod(1);
    }

    public void Test() { Interlocked.Exchange(ref testUntil, time.ElapsedMilliseconds + TestMs); }
    // La prueba va por partes: 0 = izquierda, 1 = pausa, 2 = derecha.
    public static int Side(long elapsed) { return elapsed < 700 ? 0 : elapsed < 800 ? 1 : 2; }
    int SideNow { get { return Side(time.ElapsedMilliseconds - Interlocked.Read(ref testUntil) + TestMs); } }
    public int TestSide { get { return Testing ? SideNow : -1; } } // -1 = no hay prueba en marcha
    bool Testing { get { return time.ElapsedMilliseconds < Interlocked.Read(ref testUntil); } }

    void AudioLoop()
    {
        AudioPriority();
        while (!stop)
        {
            try { Listen(); }
            catch (Exception e) // sin dispositivo, dispositivo desconectado, etc.
            {
                AudioOn = false;
                AudioStatus = L.T("reintentando: ", "retrying: ") + e.Message.Trim();
                Level = 0;
                Thread.Sleep(1000);
            }
        }
    }

    void Listen()
    {
        string wanted = cfg.Audio, ignored = cfg.Ignore;
        uint app = ignoredApp = AppAudio.Root(ignored);
        bool without = app != 0;
        using (var source = Open(wanted, app, ref without))
        {
            AudioStatus = without ? L.T("todo menos ", "everything except ") + AppAudio.Show(ignored) + L.T(" (vibra 40 ms más tarde)", " (40 ms later)")
                : app != 0 ? L.T("este Windows no permite ignorar programas", "this Windows cannot ignore apps")
                : wanted == "" ? L.T("escuchando la salida de Windows", "listening to the Windows output")
                : source.DeviceId == wanted ? L.T("escuchando la salida elegida", "listening to the selected output")
                : L.T("la salida elegida no está; escuchando la de Windows", "selected output not found; using the Windows output");
            AudioOn = true;
            int quiet = QuietFrames;
            var processor = new Processor(cfg, delegate(HapticFrame f)
            {
                Level = Math.Max(f.Low, f.High);
                quiet = f.Audible ? 0 : quiet + 1;
                lock (gate)
                {
                    if (quiet == 0 && frameAt > 0) LongestGap = Math.Max(LongestGap, time.ElapsedMilliseconds - frameAt);
                    low = f.Low; high = f.High; frameAt = time.ElapsedMilliseconds; frameCount++;
                    if (f.Kick > 0.4f) { kick = f.Kick; kickAt = frameAt; }
                    Monitor.PulseAll(gate);
                    // En silencio se deja de transmitir para no gastar batería.
                    if (!cfg.DualSense || quiet >= QuietFrames) return;
                    bool cut = queue.Add(f.Samples); // mejor acortar un trozo que acumular retraso
                    if (cut) DualSenseDropped++;
                    congestion.Add(cut);
                }
            });
            long check = time.ElapsedMilliseconds;
            while (!stop)
            {
                if (time.ElapsedMilliseconds - check > 1000)
                {
                    check = time.ElapsedMilliseconds;
                    if (cfg.Audio != wanted || cfg.Ignore != ignored || ignoredApp != app) return; // cambió algo: reabrir
                    if (!without && Loopback.Choose(wanted) != source.DeviceId) return;
                }
                float[] d;
                int n = source.Read(out d);
                if (n > 0) processor.Process(d, n);
                else { Level *= 0.98f; source.Wait(); }
            }
        }
    }

    static Loopback Open(string wanted, uint app, ref bool without)
    {
        if (without)
            try { return new Loopback(app); }
            catch (Exception) { without = false; } // Windows antiguo: mejor escucharlo todo que nada
        return new Loopback(Loopback.Choose(wanted));
    }

    void DualSenseLoop()
    {
        AudioPriority();
        DualSense pad = null;
        double phase = 0;
        bool wasTesting = false;
        long presentAt = 0;
        int triggers = 0;
        while (!stop)
        {
            DualSenseOn = pad != null && cfg.DualSense;
            if (!cfg.DualSense)
            {
                if (pad != null) { Release(pad, triggers); pad = null; triggers = 0; }
                DualSenseStatus = L.T("desactivado", "disabled");
                Thread.Sleep(100); continue;
            }
            if (pad == null)
            {
                string st; pad = DualSense.Open(out st); DualSenseStatus = st;
                lock (gate) { queue.Clear(); congestion.Reset(); }
                if (pad == null) { Thread.Sleep(1000); continue; }
                triggers = 0;
            }
            if (cfg.Triggers) pad.StartReading(); else pad.StopReading();
            UpdateTriggers(pad, ref triggers);

            long begin = time.ElapsedMilliseconds;
            bool testing = Testing;
            sbyte[] s = null;
            if (testing)
            {
                s = new sbyte[DualSense.Frames * 2]; int side = SideNow;
                for (int i = 0; i < DualSense.Frames; i++)
                {
                    phase += 2 * Math.PI * 80 / Processor.OutputRate;
                    if (side != 1) s[i * 2 + side / 2] = (sbyte)(Math.Sin(phase) * 100);
                }
            }
            else if (wasTesting) s = new sbyte[DualSense.Frames * 2];
            else lock (gate)
            {
                if (queue.Count == 0) Monitor.Wait(gate, 50);
                if (queue.Count > 0) s = queue.Take();
            }
            wasTesting = testing;
            if (s == null)
            {
                // En silencio no se envía nada, así que hay que mirar si el mando se apagó.
                if (time.ElapsedMilliseconds - presentAt < PresentMs) continue;
                presentAt = time.ElapsedMilliseconds;
                if (!pad.Present) { pad.Dispose(); pad = null; }
                continue;
            }

            double before = time.Elapsed.TotalMilliseconds;
            bool sent = pad.Send(s);
            SlowestSend = Math.Max(SlowestSend, (float)(time.Elapsed.TotalMilliseconds - before));
            if (sent) DualSenseSent++;
            else
            {
                DualSenseFailed++;
                DualSenseStatus = L.T("conexión perdida, error ", "connection lost, error ") + pad.LastError;
                pad.Dispose(); pad = null;
                Thread.Sleep(500); continue;
            }
            if (testing)
            {
                int left = 11 - (int)(time.ElapsedMilliseconds - begin);
                if (left > 0) Thread.Sleep(left);
            }
        }
        if (pad != null) Release(pad, triggers);
    }

    static void Release(DualSense pad, int triggers)
    {
        pad.Send(new sbyte[DualSense.Frames * 2]);
        if (triggers != 0) pad.SendTriggers(DualSense.TriggerOff(), DualSense.TriggerOff());
        pad.Dispose();
    }

    // Estados: 0 = sin tocar, 1 = resistencia en reposo, 2..9 = retroceso de fuerza 1..8.
    // El retroceso exige gatillo apretado Y golpe en el sonido: una explosión lejana no lo activa.
    void UpdateTriggers(DualSense pad, ref int state)
    {
        int want = 0;
        if (cfg.Triggers)
        {
            want = 1;
            if (Testing) want = 7;
            else lock (gate)
            {
                bool recent = time.ElapsedMilliseconds - kickAt < KickMs;
                if (recent && pad.R2 > PressedAt) want = state > 1 ? state : 2 + (int)Math.Round(3 + kick * 4);
            }
        }
        if (want == state) return;
        byte[] l2 = want == 0 ? DualSense.TriggerOff() : DualSense.TriggerFeedback(2, 2);
        byte[] r2 = want == 0 ? DualSense.TriggerOff()
            : want == 1 ? DualSense.TriggerWeapon(2, 5, 5)
            : DualSense.TriggerVibration(2, want - 1, 30);
        if (pad.SendTriggers(l2, r2)) { state = want; TriggerWrites++; }
        TriggerFeedback = "L2=" + pad.L2Feedback.ToString("X2") + " R2=" + pad.R2Feedback.ToString("X2");
    }

    void XboxLoop()
    {
        var kind = new Xbox.Kind[4];
        float lastLow = 0, lastHigh = 0;
        long probeAt = 0, sentAt = 0, decayAt = 0;
        int seen = 0;
        AudioPriority();
        while (!stop)
        {
            long now = time.ElapsedMilliseconds;
            if (!cfg.Xbox)
            {
                if (lastLow > 0 || lastHigh > 0) { SetAll(kind, 0, 0); lastLow = lastHigh = 0; }
                XboxStatus = L.T("desactivado", "disabled"); XboxOn = false;
                probeAt = 0;
                Thread.Sleep(100); continue;
            }
            if (now >= probeAt) // consultar ranuras vacías es lento: solo cada 2 s
            {
                probeAt = now + 2000;
                int real = 0, fake = 0;
                for (int i = 0; i < 4; i++)
                {
                    kind[i] = Xbox.Probe(i);
                    if (kind[i] == Xbox.Kind.Real) real++;
                    if (kind[i] == Xbox.Kind.Virtual) fake++;
                }
                XboxOn = real > 0;
                XboxStatus = real > 0 ? L.T("conectado", "connected") + (real > 1 ? " (" + real + ")" : "")
                    : fake > 0 ? L.T("mando virtual o de Xbox 360: se ignora", "virtual or Xbox 360 pad: ignored")
                    : L.T("no conectado", "not connected");
            }

            float l, h;
            if (Testing) { int side = SideNow; l = side == 0 ? 0.7f : 0; h = side == 2 ? 0.7f : 0; Thread.Sleep(XboxFallMs); }
            else lock (gate)
            {
                // Despierta en cuanto hay sonido nuevo, en vez de mirar cada 20 ms.
                if (frameCount == seen) Monitor.Wait(gate, XboxFallMs);
                seen = frameCount;
                now = time.ElapsedMilliseconds;
                bool fresh = now - frameAt < StaleMs;
                // Caída suave: a los motores les sienta mal encenderse y apagarse cada 10 ms.
                float decay = (float)Math.Pow(0.75, (now - decayAt) / 20.0);
                l = Math.Max(fresh ? low : 0, lastLow * decay);
                h = Math.Max(fresh ? high : 0, lastHigh * decay);
            }
            if (l < 0.02f) l = 0;
            if (h < 0.02f) h = 0;

            bool active = l > 0 || h > 0;
            bool changed = Math.Abs(l - lastLow) > 0.03f || Math.Abs(h - lastHigh) > 0.03f || (!active && (lastLow > 0 || lastHigh > 0));
            // Sin vibración propia no se escribe nada, para no apagar la del juego.
            // Un golpe sale enseguida; las bajadas esperan, para no saturar el Bluetooth.
            bool rise = l > lastLow + 0.03f || h > lastHigh + 0.03f;
            if (changed && now - sentAt < (rise ? XboxRiseMs : XboxFallMs)) changed = false;
            if (changed || (active && now - sentAt > RefreshMs))
            {
                SetAll(kind, l, h);
                lastLow = l; lastHigh = h; sentAt = decayAt = now;
            }
        }
        if (lastLow > 0 || lastHigh > 0) SetAll(kind, 0, 0);
    }

    void SetAll(Xbox.Kind[] kind, float l, float h)
    {
        for (int i = 0; i < 4; i++)
        {
            if (kind[i] != Xbox.Kind.Real) continue;
            if (Xbox.Set(i, l, h)) XboxSent++;
            else { XboxFailed++; kind[i] = Xbox.Kind.None; }
        }
    }
}
