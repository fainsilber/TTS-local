namespace TtsHotkey;

/// <summary>A parsed global hotkey: Win32 MOD_* flags plus a virtual-key code.</summary>
public readonly record struct Hotkey(uint Modifiers, uint VirtualKey);

/// <summary>Parses strings like "Ctrl+Alt+S" or "Ctrl+Shift+F9" into Win32 RegisterHotKey arguments.</summary>
public static class HotkeyParser
{
    public const uint MOD_ALT = 0x1, MOD_CONTROL = 0x2, MOD_SHIFT = 0x4, MOD_WIN = 0x8;

    private static readonly Dictionary<string, uint> NamedKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Space"] = 0x20, ["Enter"] = 0x0D, ["Tab"] = 0x09, ["Escape"] = 0x1B, ["Esc"] = 0x1B,
        ["Insert"] = 0x2D, ["Delete"] = 0x2E, ["Home"] = 0x24, ["End"] = 0x23,
        ["PageUp"] = 0x21, ["PageDown"] = 0x22, ["Pause"] = 0x13,
    };

    public static Hotkey Parse(string hotkey)
    {
        if (string.IsNullOrWhiteSpace(hotkey)) throw new FormatException("Hotkey is empty.");

        var parts = hotkey.Split('+', StringSplitOptions.TrimEntries);
        uint mods = 0;
        uint? key = null;

        foreach (var part in parts)
        {
            if (part.Length == 0) throw new FormatException($"Hotkey '{hotkey}' has an empty part.");

            uint mod = part.ToLowerInvariant() switch
            {
                "ctrl" or "control" => MOD_CONTROL,
                "alt" => MOD_ALT,
                "shift" => MOD_SHIFT,
                "win" => MOD_WIN,
                _ => 0,
            };
            if (mod != 0) { mods |= mod; continue; }

            if (key is not null) throw new FormatException($"Hotkey '{hotkey}' has more than one key.");
            key = ParseKey(part) ?? throw new FormatException($"Unknown key '{part}' in hotkey '{hotkey}'.");
        }

        if (key is null) throw new FormatException($"Hotkey '{hotkey}' has no key, only modifiers.");
        if (mods == 0) throw new FormatException($"Hotkey '{hotkey}' needs at least one modifier (Ctrl, Alt, Shift, Win).");
        return new Hotkey(mods, key.Value);
    }

    private static uint? ParseKey(string part)
    {
        if (part.Length == 1)
        {
            char c = char.ToUpperInvariant(part[0]);
            if (c is >= 'A' and <= 'Z' or >= '0' and <= '9') return c; // VK code == ASCII for these
        }
        if ((part[0] is 'F' or 'f') && int.TryParse(part.AsSpan(1), out int f) && f is >= 1 and <= 24)
            return (uint)(0x70 + f - 1); // VK_F1 = 0x70
        return NamedKeys.TryGetValue(part, out uint vk) ? vk : null;
    }
}
