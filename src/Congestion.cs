sealed class Congestion
{
    const int Window = 500;
    int total, cut;
    public bool Active { get; private set; }

    public void Add(bool shortened)
    {
        total++; if (shortened) cut++;
        if (total < Window) return;
        Active = cut >= Window * (Active ? 0.01 : 0.03);
        total = cut = 0;
    }

    public void Reset() { total = cut = 0; Active = false; }
}
