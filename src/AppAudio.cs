using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

[ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioSessionManager2
{
    void GetAudioSessionControl(IntPtr id, int flags, out IntPtr c);
    void GetSimpleAudioVolume(IntPtr id, int flags, out IntPtr v);
    void GetSessionEnumerator(out IAudioSessionEnumerator e);
}

[ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioSessionEnumerator
{
    void GetCount(out int n);
    void GetSession(int i, [MarshalAs(UnmanagedType.IUnknown)] out object session);
}

[ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioSessionControl2
{
    void GetState(out int s);
    void GetDisplayName(out IntPtr s);
    void SetDisplayName(IntPtr s, IntPtr g);
    void GetIconPath(out IntPtr s);
    void SetIconPath(IntPtr s, IntPtr g);
    void GetGroupingParam(out Guid g);
    void SetGroupingParam(IntPtr g, IntPtr c);
    void RegisterAudioSessionNotification(IntPtr n);
    void UnregisterAudioSessionNotification(IntPtr n);
    void GetSessionIdentifier(out IntPtr s);
    void GetSessionInstanceIdentifier(out IntPtr s);
    void GetProcessId(out uint pid);
}

[ComImport, Guid("72A22D78-CDE4-431D-B8CC-843A71199B6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IActivateAudioInterfaceAsyncOperation { void GetActivateResult(out int hr, [MarshalAs(UnmanagedType.IUnknown)] out object o); }

[ComImport, Guid("41D949AB-9862-444A-80F6-C261334DA5EB"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IActivateAudioInterfaceCompletionHandler { void ActivateCompleted(IActivateAudioInterfaceAsyncOperation op); }

[ComImport, Guid("94EA2B94-E9CC-49E0-C0FF-EE64CA8F5B90"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAgileObject { }

static class AppAudio
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Entry
    {
        public int Size; public uint Usage, Id; public IntPtr Heap; public uint Module, Threads, Parent; public int Priority; public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string File;
    }

    public struct App { public uint Parent; public string Name; }

    [DllImport("kernel32.dll")] static extern IntPtr CreateToolhelp32Snapshot(uint flags, uint pid);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool Process32FirstW(IntPtr h, ref Entry e);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool Process32NextW(IntPtr h, ref Entry e);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("mmdevapi.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    static extern void ActivateAudioInterfaceAsync(string path, ref Guid iid, IntPtr options, IActivateAudioInterfaceCompletionHandler done, out IActivateAudioInterfaceAsyncOperation op);

    static readonly string[] Usual = { "Discord", "Spotify", "chrome", "msedge", "firefox", "brave", "opera", "TeamSpeak", "ts3client_win64", "Telegram", "WhatsApp" };

    public static Dictionary<uint, App> Running()
    {
        var all = new Dictionary<uint, App>(); IntPtr h = CreateToolhelp32Snapshot(2, 0);
        if (h == new IntPtr(-1)) return all;
        try
        {
            var e = new Entry(); e.Size = Marshal.SizeOf(e);
            for (bool ok = Process32FirstW(h, ref e); ok; ok = Process32NextW(h, ref e))
                all[e.Id] = new App { Parent = e.Parent, Name = e.File.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? e.File.Substring(0, e.File.Length - 4) : e.File };
        }
        finally { CloseHandle(h); }
        return all;
    }

    static bool Same(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }

    static bool IsRoot(Dictionary<uint, App> all, uint pid, string name)
    {
        App a, up; return all.TryGetValue(pid, out a) && Same(a.Name, name) && !(all.TryGetValue(a.Parent, out up) && Same(up.Name, name));
    }

    public static uint Root(Dictionary<uint, App> all, string name, uint keep)
    {
        if (IsRoot(all, keep, name)) return keep;
        uint best = 0; int most = -1;
        foreach (var p in all)
        {
            if (!IsRoot(all, p.Key, name)) continue;
            int children = 0; foreach (var c in all) if (c.Value.Parent == p.Key) children++;
            if (children > most || (children == most && p.Key < best)) { most = children; best = p.Key; }
        }
        return best;
    }

    static readonly string[] Openers = { "steam", "EpicGamesLauncher", "XboxPcApp", "GalaxyClient", "EADesktop", "EALauncher", "upc", "UbisoftConnect", "Battle.net", "RiotClientServices", "Playnite.DesktopApp", "explorer", "svchost", "services", "sihost", "RuntimeBroker", "ApplicationFrameHost", "System" };
    static bool In(string[] list, string name) { return Array.Exists(list, delegate(string x) { return Same(x, name); }); }

    public static uint Root(string name, uint keep) { return name == "" || In(Openers, name) ? 0 : Root(Running(), name, keep); }

    public static string Owner(Dictionary<uint, App> all, uint pid)
    {
        App a;
        for (int i = 0; i < 8 && all.TryGetValue(pid, out a); i++)
        {
            if (!Same(a.Name, "msedgewebview2")) return In(Openers, a.Name) || a.Name.StartsWith("VibRaider", StringComparison.OrdinalIgnoreCase) ? null : a.Name;
            pid = a.Parent;
        }
        return null;
    }

    public static List<string> Names()
    {
        var all = Running(); var names = new SortedDictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in all) foreach (string u in Usual) if (Same(u, p.Value.Name)) names[u] = true;
        foreach (uint pid in Loopback.Sounding()) { string a = pid == 0 ? null : Owner(all, pid); if (a != null) names[a] = true; }
        return new List<string>(names.Keys);
    }

    static readonly string[] Friendly =
    {
        "chrome", "Google Chrome", "msedge", "Microsoft Edge", "firefox", "Mozilla Firefox", "brave", "Brave", "opera", "Opera", "vivaldi", "Vivaldi",
        "Discord", "Discord", "Spotify", "Spotify", "ms-teams", "Microsoft Teams", "Zoom", "Zoom", "ts3client_win64", "TeamSpeak 3", "TeamSpeak", "TeamSpeak",
        "WhatsApp", "WhatsApp", "WhatsApp.Root", "WhatsApp", "Telegram", "Telegram", "vlc", "VLC", "obs64", "OBS Studio", "steamwebhelper", "Steam (chat)",
        "Microsoft.Media.Player", "Windows Media Player", "AppleMusic", "Apple Music", "iTunes", "iTunes"
    };
    public static string Show(string name)
    {
        for (int i = 0; i < Friendly.Length; i += 2) if (Same(Friendly[i], name)) return Friendly[i + 1];
        return name;
    }

    sealed class Handler : IActivateAudioInterfaceCompletionHandler, IAgileObject
    {
        public readonly ManualResetEvent Done = new ManualResetEvent(false);
        public void ActivateCompleted(IActivateAudioInterfaceAsyncOperation op) { Done.Set(); }
    }

    public static IAudioClient Without(uint pid)
    {
        IntPtr p = Marshal.AllocHGlobal(12), v = Marshal.AllocHGlobal(24);
        try
        {
            Marshal.WriteInt32(p, 0, 1); Marshal.WriteInt32(p, 4, (int)pid); Marshal.WriteInt32(p, 8, 1);
            for (int i = 0; i < 24; i += 8) Marshal.WriteInt64(v, i, 0);
            Marshal.WriteInt16(v, 0, 65); Marshal.WriteInt32(v, 8, 12); Marshal.WriteIntPtr(v, 16, p);
            var done = new Handler(); Guid iid = typeof(IAudioClient).GUID; IActivateAudioInterfaceAsyncOperation op;
            ActivateAudioInterfaceAsync(@"VAD\Process_Loopback", ref iid, v, done, out op);
            if (!done.Done.WaitOne(3000)) throw new TimeoutException();
            int hr; object o; op.GetActivateResult(out hr, out o); Marshal.ThrowExceptionForHR(hr);
            return (IAudioClient)o;
        }
        finally { Marshal.FreeHGlobal(p); Marshal.FreeHGlobal(v); }
    }
}
