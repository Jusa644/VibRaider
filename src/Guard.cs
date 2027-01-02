using System;

// Cuida los motores: si la vibración es muy fuerte durante mucho rato seguido, la baja poco a
// poco, como mucho a la mitad. No hay un límite publicado por los fabricantes; este es prudente.
sealed class Guard
{
    const double Seconds = 8, Lowest = 0.5;
    readonly double limit;
    double load;
    public double Factor { get; private set; }

    // limit: potencia media (0..1) que se permite sin límite de tiempo.
    public Guard(double limit) { this.limit = limit; Factor = 1; }

    // power: potencia que se pediría sin protección durante ese tiempo.
    public void Add(double power, double seconds)
    {
        load += (power - load) * (1 - Math.Exp(-seconds / Seconds));
        Factor = load <= limit ? 1 : Math.Max(Lowest, Math.Sqrt(limit / load));
    }

    // Un golpe corto sale entero aunque la protección esté actuando.
    public double For(double hit) { return Factor + (1 - Factor) * hit; }
}
