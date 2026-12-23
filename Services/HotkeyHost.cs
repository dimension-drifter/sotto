using System.Windows.Input;
using System.Windows.Interop;
using Sotto.Model;
using Sotto.Native;

namespace Sotto.Services;

internal sealed class HotkeyHost : IDisposable
{
    public const int PlayId = 1;
    public const int HideId = 2;
    public const int SlowerId = 3;
    public const int FasterId = 4;
    public const int UpId = 5;
    public const int DownId = 6;
    public const int NextSectionId = 7;
    public const int PreviousSectionId = 8;
    public const int QuickScriptId = 9;

    private readonly HwndSource _source;
    private readonly HashSet<int> _registered = new();

    public event Action<int>? Pressed;
    public IReadOnlyCollection<int> FailedIds => _failed;
    private readonly List<int> _failed = new();

    public IntPtr Handle => _source.Handle;

    public HotkeyHost()
    {
        var parameters = new HwndSourceParameters("SottoHotkeys")
        {
            Width = 0,
            Height = 0,
            WindowStyle = 0,
            ExtendedWindowStyle = Win32.WsExToolwindow
        };
        _source = new HwndSource(parameters);
        _source.AddHook(WndProc);
    }

    public bool Register(ShortcutMap map)
    {
        UnregisterAll();
        _failed.Clear();
        TryRegister(PlayId, map.Play);
        TryRegister(HideId, map.Hide);
        TryRegister(SlowerId, map.Slower);
        TryRegister(FasterId, map.Faster);
        TryRegister(UpId, map.Up);
        TryRegister(DownId, map.Down);
        TryRegister(NextSectionId, map.NextSection);
        TryRegister(PreviousSectionId, map.PreviousSection);
        TryRegister(QuickScriptId, map.QuickScript);
        return _failed.Count == 0;
    }

    public void UnregisterAll()
    {
        foreach (var id in _registered)
            Win32.UnregisterHotKey(_source.Handle, id);
        _registered.Clear();
    }

    public void Dispose()
    {
        UnregisterAll();
        _source.Dispose();
    }

    public static uint VirtualKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return 0;
        if (key.Length == 1)
        {
            char c = char.ToUpperInvariant(key[0]);
            if (c is >= 'A' and <= 'Z' or >= '0' and <= '9')
                return c;
        }

        return key switch
        {
            "Left" => 0x25,
            "Up" => 0x26,
            "Right" => 0x27,
            "Down" => 0x28,
            "PageUp" => 0x21,
            "PageDown" => 0x22,
            "Space" => 0x20,
            "OemComma" => 0xBC,
            "OemPeriod" => 0xBE,
            _ => KeyFromName(key)
        };
    }

    public static string? KeyName(Key key)
    {
        if (key is >= Key.A and <= Key.Z)
            return key.ToString();
        if (key is >= Key.D0 and <= Key.D9)
            return ((char)('0' + (key - Key.D0))).ToString();
        return key switch
        {
            Key.Left => "Left",
            Key.Right => "Right",
            Key.Up => "Up",
            Key.Down => "Down",
            Key.PageUp => "PageUp",
            Key.PageDown => "PageDown",
            Key.Space => "Space",
            Key.OemComma => "OemComma",
            Key.OemPeriod => "OemPeriod",
            _ => null
        };
    }

    private static uint KeyFromName(string key)
    {
        if (Enum.TryParse<Key>(key, true, out var parsed))
            return (uint)KeyInterop.VirtualKeyFromKey(parsed);
        return 0;
    }

    private void TryRegister(int id, ShortcutChord chord)
    {
        uint vk = VirtualKey(chord.Key);
        uint mods = Win32.ModNorepeat;
        if (chord.Control) mods |= Win32.ModControl;
        if (chord.Shift) mods |= Win32.ModShift;
        if (chord.Alt) mods |= Win32.ModAlt;
        if (chord.Win) mods |= Win32.ModWin;
        if (vk == 0 || Win32.RegisterHotKey(_source.Handle, id, mods, vk) == false)
            _failed.Add(id);
        else
            _registered.Add(id);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == Win32.WmHotkey)
        {
            Pressed?.Invoke(wParam.ToInt32());
            handled = true;
        }
        return IntPtr.Zero;
    }
}
