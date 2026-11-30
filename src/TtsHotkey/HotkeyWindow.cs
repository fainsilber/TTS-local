using System.Runtime.InteropServices;

namespace TtsHotkey;

/// <summary>Hidden message-only window that receives WM_HOTKEY from RegisterHotKey.</summary>
internal sealed class HotkeyWindow : NativeWindow, IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private const uint MOD_ALT = 0x1, MOD_CONTROL = 0x2, MOD_SHIFT = 0x4, MOD_WIN = 0x8, MOD_NOREPEAT = 0x4000;
    private static readonly IntPtr HWND_MESSAGE = new(-3);

    private readonly Dictionary<int, Action> _handlers = new();
    private int _nextId = 1;

    public HotkeyWindow() => CreateHandle(new CreateParams { Parent = HWND_MESSAGE });

    /// <summary>Registers e.g. "Ctrl+Alt+S". Returns false if another app already owns it.</summary>
    public bool Register(string hotkey, Action handler)
    {
        var (mods, key) = Parse(hotkey);
        int id = _nextId++;
        if (!RegisterHotKey(Handle, id, mods | MOD_NOREPEAT, (uint)key)) return false;
        _handlers[id] = handler;
        return true;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY && _handlers.TryGetValue(m.WParam.ToInt32(), out var handler))
            handler();
        base.WndProc(ref m);
    }

    private static (uint mods, Keys key) Parse(string hotkey)
    {
        uint mods = 0;
        Keys key = Keys.None;
        foreach (var part in hotkey.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            switch (part.ToLowerInvariant())
            {
                case "ctrl" or "control": mods |= MOD_CONTROL; break;
                case "alt": mods |= MOD_ALT; break;
                case "shift": mods |= MOD_SHIFT; break;
                case "win": mods |= MOD_WIN; break;
                default: key = Enum.Parse<Keys>(part, ignoreCase: true); break;
            }
        }
        if (key == Keys.None) throw new FormatException($"No key in hotkey '{hotkey}'");
        return (mods, key);
    }

    public void Dispose()
    {
        foreach (var id in _handlers.Keys) UnregisterHotKey(Handle, id);
        DestroyHandle();
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
