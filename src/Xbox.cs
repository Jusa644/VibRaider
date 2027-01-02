using System;
using System.Runtime.InteropServices;

static class Xbox
{
    [StructLayout(LayoutKind.Sequential)]
    struct Vibration { public ushort Left, Right; }

    [DllImport("xinput1_4.dll")] static extern int XInputSetState(int user, ref Vibration v);
    [DllImport("xinput1_4.dll", EntryPoint = "#108")]
    static extern int XInputGetCapabilitiesEx(int one, int user, int flags, [Out] byte[] caps);

    public enum Kind { None, Virtual, Real }

    public static Kind Probe(int user)
    {
        var c = new byte[64];
        if (XInputGetCapabilitiesEx(1, user, 0, c) != 0) return Kind.None;
        return Classify(BitConverter.ToUInt16(c, 20), BitConverter.ToUInt16(c, 22));
    }

    public static Kind Classify(ushort vid, ushort pid)
    {
        return vid == 0x28DE || (vid == 0x045E && pid == 0x028E) ? Kind.Virtual : Kind.Real;
    }

    public static bool Set(int user, float low, float high)
    {
        var v = new Vibration { Left = Motor(low), Right = Motor(high) };
        return XInputSetState(user, ref v) == 0;
    }

    public static ushort Motor(float x) { return (ushort)(Math.Max(0f, Math.Min(1f, x)) * 65535f); }
}
