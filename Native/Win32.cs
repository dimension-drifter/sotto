using System.Runtime.InteropServices;
using System.Text;

namespace Sotto.Native;

internal static class Win32
{
    public const int GwlStyle = -16;
    public const int GwlExStyle = -20;
    public const int WsPopup = unchecked((int)0x80000000);
    public const int WsExTopmost = 0x00000008;
    public const int WsExToolwindow = 0x00000080;
    public const int WsExNoactivate = 0x08000000;
    public const int WsExLayered = 0x00080000;

    public const int HwndTopmost = -1;
    public const int HwndNotopmost = -2;
    public const uint SwpNoactivate = 0x0010;
    public const uint SwpShowwindow = 0x0040;
    public const uint SwpNomove = 0x0002;
    public const uint SwpNosize = 0x0001;
    public const uint SwpNozorder = 0x0004;

    public const int WmMouseactivate = 0x0021;
    public const int MaNoactivate = 3;
    public const int WmActivate = 0x0006;
    public const int WmNcactivate = 0x0086;
    public const int WmWindowposchanging = 0x0046;
    public const int WmHotkey = 0x0312;
    public const int WmDisplaychange = 0x007E;
    public const int WmDpichanged = 0x02E0;
    public const int WmWtsSessionChange = 0x02B1;
    public const int WtsSessionUnlock = 0x8;
    public const int WmMousewheel = 0x020A;
    public const int WmMousehwheel = 0x020E;

    public const uint ModAlt = 0x0001;
    public const uint ModControl = 0x0002;
    public const uint ModShift = 0x0004;
    public const uint ModWin = 0x0008;
    public const uint ModNorepeat = 0x4000;

    public const uint WdaNone = 0x00000000;
    public const uint WdaMonitor = 0x00000001;
    public const uint WdaExcludefromcapture = 0x00000011;

    public const int DwmwaUseImmersiveDarkMode = 20;
    public const int DwmwaWindowCornerPreference = 33;
    public const int DwmwaBorderColor = 34;
    public const int DwmwaCaptionColor = 35;
    public const int DwmwcpDonotround = 1;
    public const int DwmwcpRound = 2;
    public const int DwmwaNcRenderingPolicy = 2;
    public const int DwmncrpDisabled = 1;

    public static int ColorRef(byte r, byte g, byte b) => r | (g << 8) | (b << 16);

    public const int MonitorDefaulttonearest = 2;

    [DllImport("user32.dll", SetLastError = true)]
    public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint dwAffinity);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool GetWindowDisplayAffinity(IntPtr hWnd, out uint dwAffinity);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll")]
    public static extern bool GetCursorPos(out Point pt);

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    public static extern uint GetDpiForWindow(IntPtr hwnd);

    [DllImport("user32.dll")]
    public static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc callback, IntPtr data);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern bool GetMonitorInfo(IntPtr hMonitor, ref MonitorInfoEx info);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern bool EnumDisplayDevices(string? lpDevice, uint iDevNum, ref DisplayDevice lpDisplayDevice, uint dwFlags);

    [DllImport("user32.dll")]
    public static extern IntPtr MonitorFromWindow(IntPtr hwnd, int flags);

    [DllImport("gdi32.dll")]
    public static extern IntPtr CreateRoundRectRgn(int left, int top, int right, int bottom, int ellipseWidth, int ellipseHeight);

    [DllImport("gdi32.dll")]
    public static extern IntPtr CreateRectRgn(int left, int top, int right, int bottom);

    [DllImport("gdi32.dll")]
    public static extern int CombineRgn(IntPtr dest, IntPtr src1, IntPtr src2, int mode);

    [DllImport("gdi32.dll")]
    public static extern bool DeleteObject(IntPtr ho);

    [DllImport("user32.dll")]
    public static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, bool redraw);

    [DllImport("dwmapi.dll")]
    public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    [DllImport("user32.dll")]
    public static extern bool DestroyIcon(IntPtr handle);

    public const int RgnOr = 2;

    public delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdcMonitor, ref Rect lprcMonitor, IntPtr dwData);

    [StructLayout(LayoutKind.Sequential)]
    public struct WindowPos
    {
        public IntPtr Hwnd;
        public IntPtr HwndInsertAfter;
        public int X;
        public int Y;
        public int Cx;
        public int Cy;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Point
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
        public int Width => Right - Left;
        public int Height => Bottom - Top;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct MonitorInfo
    {
        public int Size;
        public Rect Monitor;
        public Rect Work;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct MonitorInfoEx
    {
        public int Size;
        public Rect Monitor;
        public Rect Work;
        public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string DeviceName;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct DisplayDevice
    {
        public int Size;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceString;
        public uint StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceId;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string DeviceKey;
    }

    public static void ApplyOverlayStyles(IntPtr hwnd)
    {
        int ex = GetWindowLong(hwnd, GwlExStyle);
        ex |= WsExToolwindow | WsExNoactivate | WsExTopmost;
        SetWindowLong(hwnd, GwlExStyle, ex);

        int corner = DwmwcpDonotround;
        DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference, ref corner, sizeof(int));
        int nc = DwmncrpDisabled;
        DwmSetWindowAttribute(hwnd, DwmwaNcRenderingPolicy, ref nc, sizeof(int));
        KeepTopmost(hwnd);
    }

    public static void KeepTopmost(IntPtr hwnd, bool show = true)
    {
        if (hwnd == IntPtr.Zero)
            return;
        uint flags = SwpNomove | SwpNosize | SwpNoactivate;
        if (show)
            flags |= SwpShowwindow;
        SetWindowPos(
            hwnd,
            new IntPtr(HwndTopmost),
            0, 0, 0, 0,
            flags);
    }

    public static void ShapeOverlay(IntPtr hwnd, int widthPx, int heightPx, int radiusPx, bool floating)
    {
        int diameter = Math.Max(2, radiusPx * 2);
        IntPtr round = CreateRoundRectRgn(0, 0, widthPx + 1, heightPx + 1, diameter, diameter);
        if (floating)
        {
            SetWindowRgn(hwnd, round, true);
            return;
        }

        IntPtr top = CreateRectRgn(0, 0, widthPx + 1, Math.Max(radiusPx, heightPx / 2));
        IntPtr combined = CreateRectRgn(0, 0, 0, 0);
        CombineRgn(combined, round, top, RgnOr);
        SetWindowRgn(hwnd, combined, true);
        DeleteObject(round);
        DeleteObject(top);
    }

    public static List<DisplayInfo> EnumerateDisplays()
    {
        var list = new List<DisplayInfo>();
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr hMonitor, IntPtr hdc, ref Rect rect, IntPtr data) =>
        {
            var info = new MonitorInfoEx { Size = Marshal.SizeOf<MonitorInfoEx>(), DeviceName = "" };
            if (GetMonitorInfo(hMonitor, ref info))
            {
                string device = info.DeviceName ?? "";
                list.Add(new DisplayInfo
                {
                    Handle = hMonitor,
                    Bounds = info.Monitor,
                    Work = info.Work,
                    Primary = (info.Flags & 1) != 0,
                    Id = device,
                    Name = FriendlyMonitorName(device, list.Count + 1)
                });
            }
            return true;
        }, IntPtr.Zero);

        if (list.Count == 0)
        {
            list.Add(new DisplayInfo
            {
                Bounds = new Rect { Left = 0, Top = 0, Right = 1024, Bottom = 768 },
                Work = new Rect { Left = 0, Top = 0, Right = 1024, Bottom = 728 },
                Primary = true,
                Id = @"\\.\DISPLAY1",
                Name = "Display 1"
            });
        }

        return list;
    }

    public static DisplayInfo ResolveDisplay(IReadOnlyList<DisplayInfo> displays, string? id, int index)
    {
        if (!string.IsNullOrWhiteSpace(id))
        {
            foreach (var display in displays)
            {
                if (string.Equals(display.Id, id, StringComparison.OrdinalIgnoreCase))
                    return display;
            }
        }

        if (index >= 0 && index < displays.Count)
            return displays[index];
        return displays.FirstOrDefault(d => d.Primary) ?? displays[0];
    }

    public static void ClampFloating(ref int x, ref int y, int w, int h, IReadOnlyList<DisplayInfo> displays)
    {
        foreach (var display in displays)
        {
            bool overlaps = x < display.Work.Right && x + w > display.Work.Left && y < display.Work.Bottom && y + h > display.Work.Top;
            if (!overlaps)
                continue;
            x = Math.Clamp(x, display.Work.Left, Math.Max(display.Work.Left, display.Work.Right - w));
            y = Math.Clamp(y, display.Work.Top, Math.Max(display.Work.Top, display.Work.Bottom - h));
            return;
        }

        var nearest = displays[0];
        int best = int.MaxValue;
        int cx = x + w / 2;
        int cy = y + h / 2;
        foreach (var display in displays)
        {
            int dx = cx - (display.Work.Left + display.Work.Width / 2);
            int dy = cy - (display.Work.Top + display.Work.Height / 2);
            int dist = dx * dx + dy * dy;
            if (dist < best)
            {
                best = dist;
                nearest = display;
            }
        }

        x = nearest.Work.Left + Math.Max(0, (nearest.Work.Width - w) / 2);
        y = nearest.Work.Top + Math.Max(0, (nearest.Work.Height - h) / 3);
    }

    private static string FriendlyMonitorName(string device, int number)
    {
        if (!string.IsNullOrWhiteSpace(device))
        {
            var monitor = new DisplayDevice { Size = Marshal.SizeOf<DisplayDevice>() };
            if (EnumDisplayDevices(device, 0, ref monitor, 0) && !string.IsNullOrWhiteSpace(monitor.DeviceString))
                return monitor.DeviceString + " (" + number + ")";
        }
        return "Display " + number;
    }
}

internal sealed class DisplayInfo
{
    public IntPtr Handle { get; init; }
    public Win32.Rect Bounds { get; init; }
    public Win32.Rect Work { get; init; }
    public bool Primary { get; init; }
    public string Id { get; init; } = "";
    public string Name { get; init; } = "Display";
}
