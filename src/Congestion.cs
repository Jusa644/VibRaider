// Avisa de que hay cortes (Bluetooth lento, sonido a trompicones o PC muy cargado): mira qué parte de la vibración hubo que acortar.
sealed class Congestion
{
    const int Window = 500; // bloques: unos 5 s de vibración
    int total, cut;
    public bool Active { get; private set; }

    public void Add(bool shortened)
    {
        total++; if (shortened) cut++;
        if (total < Window) return;
        // Se enciende con un 3 % y no se apaga hasta bajar del 1 %, para que no parpadee.
        Active = cut >= Window * (Active ? 0.01 : 0.03);
        total = cut = 0;
    }

    public void Reset() { total = cut = 0; Active = false; }
}
