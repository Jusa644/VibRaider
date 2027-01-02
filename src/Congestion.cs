sealed class Congestion
{
    const int Window = 500;
    const int Forget = 5000;
    int total, cut;
    long last;
    bool on;

    public bool Active(long now) { return on && now - last < Forget; }

    public void Add(bool shortened, long now)
    {
        if (now - last >= Forget) Reset();
        last = now;
        total++; if (shortened) cut++;
        if (total < Window) return;
        on = cut >= Window * (on ? 0.01 : 0.03);
        total = cut = 0;
    }

    public void Reset() { total = cut = 0; on = false; }
}
