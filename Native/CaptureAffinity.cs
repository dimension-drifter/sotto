using System.Runtime.InteropServices;

namespace NotchPrompter.Native;

internal readonly struct CaptureStatus
{
    public bool Requested { get; init; }
    public bool Applied { get; init; }
    public uint Affinity { get; init; }
    public int Error { get; init; }
    public bool ModernBuild { get; init; }
}

internal static class CaptureAffinity
{
    public static CaptureStatus Apply(IntPtr hwnd, bool hide)
    {
        bool modern = Environment.OSVersion.Version.Build >= 19041;
        if (hwnd == IntPtr.Zero)
            return new CaptureStatus { Requested = hide, ModernBuild = modern };

        uint want = hide ? Win32.WdaExcludefromcapture : Win32.WdaNone;
        bool set = Win32.SetWindowDisplayAffinity(hwnd, want);
        int error = set ? 0 : Marshal.GetLastWin32Error();
        uint got = 0;
        bool read = Win32.GetWindowDisplayAffinity(hwnd, out got);
        bool applied = hide
            ? set && (!read || got == Win32.WdaExcludefromcapture || (!modern && got == Win32.WdaMonitor))
            : set;
        return new CaptureStatus
        {
            Requested = hide,
            Applied = applied,
            Affinity = read ? got : want,
            Error = error,
            ModernBuild = modern
        };
    }

    public static void Cycle(IntPtr hwnd, bool hide)
    {
        if (hwnd == IntPtr.Zero)
            return;
        if (hide)
            Win32.SetWindowDisplayAffinity(hwnd, Win32.WdaNone);
        Apply(hwnd, hide);
    }

    public static string Describe(bool hide, CaptureStatus status)
    {
        if (!hide)
            return "Capture hiding is off. The overlay and Settings can appear in screenshots and screen shares.";
        if (!status.Applied)
            return "Windows rejected capture hiding (error " + status.Error + "). The overlay may be visible in screen shares.";
        if (!status.ModernBuild)
            return "Older Windows build detected: captures may show a black box instead of hiding the window.";
        return "Active for overlay and Settings. Still visible to hardware capture, cameras, and some Zoom or driver modes. Test before a live call.";
    }
}
