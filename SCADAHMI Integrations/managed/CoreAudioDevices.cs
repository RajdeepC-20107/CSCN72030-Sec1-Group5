using System.Runtime.InteropServices;
using System.Text;

public sealed record DetectedAudio(AudioIo Io, AudioDevice Playback, AudioDevice Capture);

public static class DeviceSelection
{
    public static readonly int[] CandidateRates = { 44100, 48000, 88200, 96000, 176400, 192000 };
    private static readonly int[] PreferredOrder = { 48000, 44100, 96000, 88200, 192000, 176400 };

    /// <summary>
    /// Decides which device is the real output.
    /// Once the system output has been switched to the loopback device, "current default"
    /// is the loopback itself and tells us nothing, so a saved UID is the fallback.
    /// </summary>
    public static DetectedAudio Choose(
        IReadOnlyList<AudioDevice> outputs,
        AudioDevice? currentDefault,
        string? savedPlaybackUid,
        string captureName = "BlackHole 2ch")
    {
        var capture = outputs.FirstOrDefault(d => d.Name == captureName)
            ?? throw new InvalidOperationException(
                $"'{captureName}' not found. Is BlackHole installed (and coreaudiod restarted / Mac rebooted)?");

        AudioDevice? playback = null;

        if (currentDefault != null && currentDefault.Uid != capture.Uid && !IsLoopback(currentDefault))
            playback = currentDefault;

        if (playback == null && savedPlaybackUid != null)
            playback = outputs.FirstOrDefault(d => d.Uid == savedPlaybackUid && !IsLoopback(d));

        if (playback == null)
            throw new InvalidOperationException(
                "No real output device known: the default output is the loopback device and nothing was saved. " +
                "Ask the user to pick one.");

        int rate = PickRate(playback);
        var io = new AudioIo(captureName, playback.Name, rate);
        return new DetectedAudio(io, playback, capture);
    }

    public static int PickRate(AudioDevice d)
    {
        int current = (int)Math.Round(d.NominalRate);
        if (d.SupportedRates.Count == 0) return current > 0 ? current : 48000;
        if (d.SupportedRates.Contains(current)) return current;
        foreach (var r in PreferredOrder)
            if (d.SupportedRates.Contains(r)) return r;
        return d.SupportedRates[0];
    }

    public static bool IsLoopback(AudioDevice d) =>
        d.Name.StartsWith("BlackHole", StringComparison.OrdinalIgnoreCase);
}

public static class CoreAudioDevices
{
    private const string CoreAudioLib = "/System/Library/Frameworks/CoreAudio.framework/CoreAudio";
    private const string CoreFoundationLib = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    private const uint Utf8 = 0x08000100;
    private const uint SystemObject = 1;

    // Four-char codes from <CoreAudio/AudioHardware.h>
    private static uint Fcc(string s) => (uint)(s[0] << 24 | s[1] << 16 | s[2] << 8 | s[3]);
    private static readonly uint Global = Fcc("glob"), OutputScope = Fcc("outp");
    private static readonly uint SelDevices = Fcc("dev#"), SelDefaultOut = Fcc("dOut"),
        SelDefaultSysOut = Fcc("sOut"), SelName = Fcc("lnam"), SelUid = Fcc("uid "),
        SelRate = Fcc("nsrt"), SelRates = Fcc("nsr#"), SelStreamCfg = Fcc("slay");

    [StructLayout(LayoutKind.Sequential)]
    private struct PropertyAddress { public uint Selector, Scope, Element; }

    [StructLayout(LayoutKind.Sequential)]
    private struct ValueRange { public double Min, Max; }

    [DllImport(CoreAudioLib)]
    private static extern int AudioObjectGetPropertyDataSize(
        uint obj, ref PropertyAddress addr, uint qualSize, IntPtr qual, out uint size);

    [DllImport(CoreAudioLib)]
    private static extern int AudioObjectGetPropertyData(
        uint obj, ref PropertyAddress addr, uint qualSize, IntPtr qual, ref uint size, IntPtr data);

    [DllImport(CoreAudioLib)]
    private static extern int AudioObjectSetPropertyData(
        uint obj, ref PropertyAddress addr, uint qualSize, IntPtr qual, uint size, IntPtr data);

    [DllImport(CoreFoundationLib)] private static extern nint CFStringGetLength(IntPtr s);
    [DllImport(CoreFoundationLib)] private static extern nint CFStringGetMaximumSizeForEncoding(nint length, uint enc);
    [DllImport(CoreFoundationLib)]
    [return: MarshalAs(UnmanagedType.U1)]
    private static extern bool CFStringGetCString(IntPtr s, byte[] buf, nint bufSize, uint enc);
    [DllImport(CoreFoundationLib)] private static extern void CFRelease(IntPtr cf);

    public static IReadOnlyList<AudioDevice> ListOutputs()
    {
        RequireMac();
        return GetArray<uint>(SystemObject, SelDevices, Global)
            .Select(Describe)
            .Where(d => d.OutputChannels > 0)
            .ToList();
    }

    public static AudioDevice? DefaultOutput()
    {
        RequireMac();
        uint id = GetValue<uint>(SystemObject, SelDefaultOut, Global);
        return id == 0 ? null : Describe(id);
    }

    /// <summary>Changes the system default output (and the "sound effects" output, like System Settings does).</summary>
    public static void SetDefaultOutput(AudioDevice d)
    {
        RequireMac();
        SetValue(SystemObject, SelDefaultOut, Global, d.Id);
        SetValue(SystemObject, SelDefaultSysOut, Global, d.Id);
    }

    public static void SetNominalRate(AudioDevice d, int rate)
    {
        RequireMac();
        SetValue(d.Id, SelRate, Global, (double)rate);
    }

    // ------------------------------------------------------------ internals

    private static AudioDevice Describe(uint id) => new(
        id,
        GetString(id, SelName),
        GetString(id, SelUid),
        OutputChannelCount(id),
        GetValue<double>(id, SelRate, Global),
        SupportedRates(id));

    private static IReadOnlyList<int> SupportedRates(uint dev)
    {
        try
        {
            var ranges = GetArray<ValueRange>(dev, SelRates, Global);
            return DeviceSelection.CandidateRates
                .Where(r => ranges.Any(x => r >= x.Min - 0.5 && r <= x.Max + 0.5))
                .ToArray();
        }
        catch (InvalidOperationException) { return Array.Empty<int>(); }
    }

    // AudioBufferList on 64-bit: UInt32 count, 4 bytes padding, then {UInt32 channels, UInt32 bytes, void* data} x count
    private static int OutputChannelCount(uint dev)
    {
        var addr = Addr(SelStreamCfg, OutputScope);
        if (AudioObjectGetPropertyDataSize(dev, ref addr, 0, IntPtr.Zero, out uint size) != 0 || size < 8) return 0;
        var p = Marshal.AllocHGlobal((int)size);
        try
        {
            if (AudioObjectGetPropertyData(dev, ref addr, 0, IntPtr.Zero, ref size, p) != 0) return 0;
            int buffers = Marshal.ReadInt32(p);
            int channels = 0;
            for (int i = 0; i < buffers; i++) channels += Marshal.ReadInt32(p, 8 + i * 16);
            return channels;
        }
        finally { Marshal.FreeHGlobal(p); }
    }

    private static PropertyAddress Addr(uint selector, uint scope) =>
        new() { Selector = selector, Scope = scope, Element = 0 /* kAudioObjectPropertyElementMain */ };

    private static T GetValue<T>(uint obj, uint sel, uint scope) where T : unmanaged
    {
        var addr = Addr(sel, scope);
        uint size = (uint)Marshal.SizeOf<T>();
        var p = Marshal.AllocHGlobal((int)size);
        try
        {
            Check(AudioObjectGetPropertyData(obj, ref addr, 0, IntPtr.Zero, ref size, p), sel);
            return Marshal.PtrToStructure<T>(p);
        }
        finally { Marshal.FreeHGlobal(p); }
    }

    private static T[] GetArray<T>(uint obj, uint sel, uint scope) where T : unmanaged
    {
        var addr = Addr(sel, scope);
        Check(AudioObjectGetPropertyDataSize(obj, ref addr, 0, IntPtr.Zero, out uint size), sel);
        if (size == 0) return Array.Empty<T>();
        var p = Marshal.AllocHGlobal((int)size);
        try
        {
            Check(AudioObjectGetPropertyData(obj, ref addr, 0, IntPtr.Zero, ref size, p), sel);
            int each = Marshal.SizeOf<T>();
            var result = new T[size / each];
            for (int i = 0; i < result.Length; i++)
                result[i] = Marshal.PtrToStructure<T>(p + i * each);
            return result;
        }
        finally { Marshal.FreeHGlobal(p); }
    }

    private static void SetValue<T>(uint obj, uint sel, uint scope, T value) where T : unmanaged
    {
        var addr = Addr(sel, scope);
        int size = Marshal.SizeOf<T>();
        var p = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(value, p, false);
            Check(AudioObjectSetPropertyData(obj, ref addr, 0, IntPtr.Zero, (uint)size, p), sel);
        }
        finally { Marshal.FreeHGlobal(p); }
    }

    private static string GetString(uint obj, uint sel)
    {
        IntPtr cf = GetValue<IntPtr>(obj, sel, Global);   // CFStringRef, we own it (+1)
        if (cf == IntPtr.Zero) return "";
        try
        {
            nint len = CFStringGetLength(cf);
            nint max = CFStringGetMaximumSizeForEncoding(len, Utf8) + 1;
            var buf = new byte[max];
            if (!CFStringGetCString(cf, buf, max, Utf8)) return "";
            int end = Array.IndexOf(buf, (byte)0);
            return Encoding.UTF8.GetString(buf, 0, end < 0 ? buf.Length : end);
        }
        finally { CFRelease(cf); }
    }

    private static void Check(int status, uint selector)
    {
        if (status == 0) return;
        var tag = new string(new[] { (char)(selector >> 24), (char)((selector >> 16) & 0xFF),
                                     (char)((selector >> 8) & 0xFF), (char)(selector & 0xFF) });
        throw new InvalidOperationException($"Core Audio call failed (OSStatus {status}, property '{tag}').");
    }

    private static void RequireMac()
    {
        if (!OperatingSystem.IsMacOS()) throw new PlatformNotSupportedException("Core Audio is macOS-only.");
    }
}

// ---------------------------------------------------------------- system routing

public static class SystemRouting
{
    /// <summary>
    /// Aligns the loopback device's rate with the playback rate, then makes it the system output.
    /// ONLY call this once CamillaDSP is Running: until then, everything you play goes into a dead pipe.
    /// </summary>
    public static void Engage(DetectedAudio d)
    {
        if (Math.Abs(d.Capture.NominalRate - d.Io.SampleRate) > 0.5)
            CoreAudioDevices.SetNominalRate(d.Capture, d.Io.SampleRate);
        CoreAudioDevices.SetDefaultOutput(d.Capture);
    }

    /// <summary>Puts the user's real output back. Call on shutdown and at next startup after a crash.</summary>
    public static void Release(DetectedAudio d)
    {
        var fresh = CoreAudioDevices.ListOutputs().FirstOrDefault(x => x.Uid == d.Playback.Uid) ?? d.Playback;
        CoreAudioDevices.SetDefaultOutput(fresh);   // re-resolved by UID: the numeric id may have changed
    }
}
