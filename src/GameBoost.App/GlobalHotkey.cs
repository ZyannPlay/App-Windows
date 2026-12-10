using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;

namespace GameBoost.App;

/// <summary>Atajo de teclado global (funciona aunque el juego tenga el foco).</summary>
public sealed class GlobalHotkey : IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private const uint MOD_ALT = 0x1, MOD_CONTROL = 0x2, MOD_SHIFT = 0x4, MOD_WIN = 0x8, MOD_NOREPEAT = 0x4000;

    [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private readonly HwndSource _source;
    private readonly int _id;
    private readonly Action _callback;
    public bool IsRegistered { get; }

    public GlobalHotkey(IntPtr hwnd, string gesture, Action callback, int id = 0xB00)
    {
        _source = HwndSource.FromHwnd(hwnd);
        _id = id;
        _callback = callback;
        var (mods, vk) = Parse(gesture);
        IsRegistered = RegisterHotKey(hwnd, id, mods | MOD_NOREPEAT, vk);
        if (IsRegistered) _source.AddHook(WndProc);
    }

    public static (uint Mods, uint Vk) Parse(string gesture)
    {
        uint mods = 0;
        Key key = Key.None;
        foreach (var part in gesture.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            switch (part.ToLowerInvariant())
            {
                case "ctrl": case "control": mods |= MOD_CONTROL; break;
                case "alt": mods |= MOD_ALT; break;
                case "shift": mods |= MOD_SHIFT; break;
                case "win": mods |= MOD_WIN; break;
                default: key = (Key)Enum.Parse(typeof(Key), part, ignoreCase: true); break;
            }
        }
        return (mods, (uint)KeyInterop.VirtualKeyFromKey(key));
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_HOTKEY && wParam.ToInt32() == _id)
        {
            _callback();
            handled = true;
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (!IsRegistered) return;
        _source.RemoveHook(WndProc);
        UnregisterHotKey(_source.Handle, _id);
    }
}
