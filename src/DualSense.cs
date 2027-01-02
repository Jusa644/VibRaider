using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

// DualSense / DualSense Edge por Bluetooth: informe HID 0x32 con audio háptico
// de 8 bits con signo, estéreo, a 3000 Hz.
// Formato documentado por SAxense (Sdore): https://github.com/egormanga/SAxense
sealed class DualSense : IDisposable
{
    public const int Frames = 32;          // muestras estéreo por informe (10,67 ms)
    public const int ReportLength = 142;   // id + 137 bytes + CRC32

    [StructLayout(LayoutKind.Sequential)]
    struct InterfaceData { public int Size; public Guid Class; public int Flags; public IntPtr Reserved; }

    [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid g);
    [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr p);
    [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr p);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr p, [Out] ushort[] caps);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SetupDiGetClassDevs(ref Guid g, string e, IntPtr w, int flags);
    [DllImport("setupapi.dll")]
    static extern bool SetupDiEnumDeviceInterfaces(IntPtr s, IntPtr d, ref Guid g, int i, ref InterfaceData data);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
    static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr s, ref InterfaceData d, IntPtr buf, int size, out int needed, IntPtr info);
    [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr s);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFile(string n, uint access, uint share, IntPtr sec, uint disp, uint flags, IntPtr t);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool WriteFile(SafeFileHandle h, byte[] b, int n, out int written, IntPtr ov);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool ReadFile(SafeFileHandle h, byte[] b, int n, out int read, IntPtr ov);
    [DllImport("kernel32.dll")] static extern bool CancelIoEx(SafeFileHandle h, IntPtr ov);

    readonly SafeFileHandle handle;
    readonly string path;
    readonly int writeLength;
    byte counter, sequence;
    SafeFileHandle reader;
    Thread readThread;
    volatile bool closing;
    public int LastError;
    public volatile int L2, R2;                        // recorrido de cada gatillo, 0..255
    public volatile int L2Feedback, R2Feedback;        // estado que devuelve el mando (diagnóstico)

    DualSense(SafeFileHandle h, string p, int length) { handle = h; path = p; writeLength = length; }

    public static DualSense Open(out string status)
    {
        status = L.T("no conectado", "not connected");
        foreach (string path in Paths())
        {
            if (!IsDualSense(path)) continue;

            // Solo escritura: sin gatillos, el programa no puede leer lo que pulsas.
            var h = CreateFile(path, 0x40000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
            if (h.IsInvalid)
            {
                status = L.T("bloqueado por otro programa, error ", "locked by another program, error ") + Marshal.GetLastWin32Error();
                h.Dispose(); continue;
            }
            int length = ReportLengthOf(h, 3);
            if (length >= ReportLength) // por USB el informe de salida es mucho más corto
            {
                status = L.T("conectado por Bluetooth", "connected over Bluetooth");
                return new DualSense(h, path, length);
            }
            if (length > 0) status = L.T("por cable (el juego ya usa su háptica)", "wired (the game uses its own haptics)");
            h.Dispose();
        }
        return null;
    }

    // Dispositivos HID conectados ahora mismo.
    public static List<string> Paths()
    {
        var list = new List<string>();
        Guid g; HidD_GetHidGuid(out g);
        IntPtr set = SetupDiGetClassDevs(ref g, null, IntPtr.Zero, 0x12); // PRESENT | DEVICEINTERFACE
        if (set == new IntPtr(-1)) return list;
        try
        {
            for (int i = 0; ; i++)
            {
                var d = new InterfaceData(); d.Size = Marshal.SizeOf(d);
                if (!SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref g, i, ref d)) return list;
                string path = PathOf(set, ref d);
                if (path != null) list.Add(path);
            }
        }
        finally { SetupDiDestroyDeviceInfoList(set); }
    }

    // ¿Sigue conectado? Solo mira la lista de Windows: no lee el mando ni le envía nada.
    public bool Present { get { return Paths().Contains(path); } }

    static bool IsDualSense(string path)
    {
        string p = path.ToLowerInvariant();
        return p.Contains("054c") && (p.Contains("pid&0ce6") || p.Contains("pid_0ce6") || p.Contains("pid&0df2") || p.Contains("pid_0df2"));
    }

    static string PathOf(IntPtr set, ref InterfaceData d)
    {
        int need;
        SetupDiGetDeviceInterfaceDetail(set, ref d, IntPtr.Zero, 0, out need, IntPtr.Zero);
        if (need <= 0) return null;
        IntPtr buf = Marshal.AllocHGlobal(need);
        try
        {
            Marshal.WriteInt32(buf, IntPtr.Size == 8 ? 8 : 6);
            if (!SetupDiGetDeviceInterfaceDetail(set, ref d, buf, need, out need, IntPtr.Zero)) return null;
            return Marshal.PtrToStringUni(buf + 4);
        }
        finally { Marshal.FreeHGlobal(buf); }
    }

    static int ReportLengthOf(SafeFileHandle h, int field)
    {
        IntPtr p;
        if (!HidD_GetPreparsedData(h, out p)) return 0;
        try
        {
            var caps = new ushort[64]; // HIDP_CAPS; [2] = entrada, [3] = salida
            HidP_GetCaps(p, caps);
            return caps[field];
        }
        finally { HidD_FreePreparsedData(p); }
    }

    public static byte[] BuildReport(sbyte[] samples, byte counter, int length)
    {
        var r = new byte[length];
        r[0] = 0x32;
        r[2] = 0x11 | 0x80; r[3] = 7;                    // bloque de control
        r[4] = 0xFE; r[9] = 0xFF; r[10] = counter;
        r[11] = 0x12 | 0x80; r[12] = Frames * 2;         // bloque de muestras
        Buffer.BlockCopy(samples, 0, r, 13, Frames * 2);
        Sign(r, ReportLength);
        return r;
    }

    static void Sign(byte[] r, int length)
    {
        uint crc = Crc(r, length - 4);
        for (int i = 0; i < 4; i++) r[length - 4 + i] = (byte)(crc >> (8 * i));
    }

    // Informe 0x31 que solo toca los gatillos: ni luces, ni volumen, ni vibración.
    // Estructura: hid-playstation.c de Linux. Efectos: TriggerEffectGenerator de Nielk1.
    public static byte[] BuildTriggerReport(byte[] l2, byte[] r2, byte sequence, int length)
    {
        var r = new byte[length];
        r[0] = 0x31; r[1] = (byte)(sequence << 4); r[2] = 0x10;
        r[3] = 0x04 | 0x08;                              // aplicar R2 y L2
        Buffer.BlockCopy(r2, 0, r, 13, 11);
        Buffer.BlockCopy(l2, 0, r, 24, 11);
        Sign(r, 78);
        return r;
    }

    public static byte[] TriggerOff() { var e = new byte[11]; e[0] = 0x05; return e; }

    // Resistencia constante desde una posición (0-9) con fuerza 1-8.
    public static byte[] TriggerFeedback(int position, int strength) { return Zones(0x21, position, strength); }

    // Vibración del gatillo desde una posición (0-9) con amplitud 1-8.
    public static byte[] TriggerVibration(int position, int amplitude, byte hz)
    {
        var e = Zones(0x26, position, amplitude); e[9] = hz; return e;
    }

    // Gatillo de arma: resistencia con un punto de disparo entre start (2-7) y end (hasta 8).
    public static byte[] TriggerWeapon(int start, int end, int strength)
    {
        var e = new byte[11];
        int zones = (1 << start) | (1 << end);
        e[0] = 0x25; e[1] = (byte)zones; e[2] = (byte)(zones >> 8); e[3] = (byte)(strength - 1);
        return e;
    }

    static byte[] Zones(byte mode, int position, int strength)
    {
        int active = 0; uint force = 0;
        for (int i = position; i < 10; i++) { active |= 1 << i; force |= (uint)(strength - 1) << (3 * i); }
        var e = new byte[11];
        e[0] = mode; e[1] = (byte)active; e[2] = (byte)(active >> 8);
        for (int i = 0; i < 4; i++) e[3 + i] = (byte)(force >> (8 * i));
        return e;
    }

    public bool SendTriggers(byte[] l2, byte[] r2)
    {
        return Write(BuildTriggerReport(l2, r2, (byte)(sequence++ & 15), writeLength));
    }

    // Lee la posición de los gatillos. Usa su propio manejador para no frenar la escritura.
    public void StartReading()
    {
        if (readThread != null) return;
        reader = CreateFile(path, 0x80000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
        if (reader.IsInvalid) { reader.Dispose(); reader = null; return; }
        var b = new byte[Math.Max(78, ReportLengthOf(reader, 2))];
        readThread = new Thread(delegate()
        {
            int n;
            while (!closing && ReadFile(reader, b, b.Length, out n, IntPtr.Zero))
            {
                if (b[0] == 0x31 && n >= 78) { L2 = b[6]; R2 = b[7]; R2Feedback = b[43]; L2Feedback = b[44]; }
                else if (b[0] == 0x01 && n >= 10) { L2 = b[8]; R2 = b[9]; } // modo Bluetooth simple
            }
            L2 = R2 = 0;
        });
        readThread.IsBackground = true;
        readThread.Start();
    }

    // CRC32 estándar con el byte 0xA2 (cabecera HID de Bluetooth) antepuesto.
    public static uint Crc(byte[] d, int n)
    {
        uint c = CrcStep(0xFFFFFFFFu, 0xA2);
        for (int i = 0; i < n; i++) c = CrcStep(c, d[i]);
        return ~c;
    }

    public static uint CrcStep(uint c, byte b)
    {
        c ^= b;
        for (int i = 0; i < 8; i++) c = (c >> 1) ^ ((c & 1) != 0 ? 0xEDB88320u : 0u);
        return c;
    }

    public bool Send(sbyte[] samples)
    {
        return Write(BuildReport(samples, counter++, writeLength));
    }

    bool Write(byte[] r)
    {
        int w;
        if (WriteFile(handle, r, r.Length, out w, IntPtr.Zero)) return true;
        LastError = Marshal.GetLastWin32Error();
        return false;
    }

    public void Dispose()
    {
        StopReading();
        handle.Dispose();
    }

    public void StopReading()
    {
        if (readThread == null) return;
        closing = true;
        // La lectura puede empezar justo después de cancelar: se insiste hasta que salga.
        for (int i = 0; i < 20 && !readThread.Join(25); i++) CancelIoEx(reader, IntPtr.Zero);
        reader.Dispose();
        reader = null; readThread = null; closing = false;
    }
}
