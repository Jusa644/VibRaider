using System.Collections.Generic;

sealed class DelayLine
{
    const int Early = 5, Late = 40;
    readonly Queue<KeyValuePair<long, HapticFrame>> waiting = new Queue<KeyValuePair<long, HapticFrame>>();

    public void Add(HapticFrame f, long now) { waiting.Enqueue(new KeyValuePair<long, HapticFrame>(now, f)); }

    public HapticFrame Take(long now, int delay)
    {
        while (waiting.Count > 0)
        {
            long age = now - waiting.Peek().Key;
            if (age < delay - Early) return null;
            var f = waiting.Dequeue().Value;
            if (age <= delay + Late || waiting.Count == 0) return f;
        }
        return null;
    }
}
