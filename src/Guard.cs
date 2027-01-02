using System;

sealed class Guard
{
    const double Seconds = 8, Lowest = 0.5;
    readonly double limit;
    double load;
    public double Factor { get; private set; }

    public Guard(double limit) { this.limit = limit; Factor = 1; }

    public void Add(double power, double seconds)
    {
        load += (power - load) * (1 - Math.Exp(-seconds / Seconds));
        Factor = load <= limit ? 1 : Math.Max(Lowest, Math.Sqrt(limit / load));
    }

    public double For(double hit) { return Factor + (1 - Factor) * hit; }
}
