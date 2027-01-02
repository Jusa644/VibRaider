using System;
using System.Collections.Generic;

// Bloques pendientes de enviar al DualSense. Si el Bluetooth no da abasto hay que acortar:
// en vez de tirar un trozo, funde los dos bloques vecinos más flojos, sin salto ni hueco.
sealed class FrameQueue
{
    const int Quiet = 2;
    readonly int max;
    readonly List<sbyte[]> list = new List<sbyte[]>();
    public int Count { get { return list.Count; } }
    public FrameQueue(int max) { this.max = max; }

    public void Clear() { list.Clear(); }
    public sbyte[] Take() { var b = list[0]; list.RemoveAt(0); return b; }

    // Devuelve true si tuvo que acortar algo que se nota.
    public bool Add(sbyte[] block)
    {
        list.Add(block);
        if (list.Count < 3) return false;
        int at = 0; double least = double.MaxValue;
        for (int i = 0; i + 1 < list.Count; i++)
        {
            double e = Energy(list[i]) + Energy(list[i + 1]);
            if (e < least) { least = e; at = i; }
        }
        bool silent = least <= 2 * Quiet * Quiet;
        if (!silent && list.Count <= max) return false; // los trozos mudos se acortan antes, para recuperar retraso
        list[at] = Blend(list[at], list[at + 1]);
        list.RemoveAt(at + 1);
        return !silent;
    }

    static double Energy(sbyte[] b) { double s = 0; foreach (sbyte x in b) s += x * x; return s / b.Length; }

    static sbyte[] Blend(sbyte[] a, sbyte[] b)
    {
        int frames = a.Length / 2; var r = new sbyte[a.Length];
        for (int i = 0; i < frames; i++)
        {
            double k = i / (double)(frames - 1);
            for (int c = 0; c < 2; c++) r[i * 2 + c] = (sbyte)Math.Round(a[i * 2 + c] * (1 - k) + b[i * 2 + c] * k);
        }
        return r;
    }
}
