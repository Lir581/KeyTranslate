namespace KeyTranslate.Core;

[Flags]
public enum HotkeyModifiers
{
    None = 0,
    Alt = 1,
    Ctrl = 2,
    Shift = 4,
    Win = 8,
}

public readonly record struct Hotkey(HotkeyModifiers Modifiers, string Key)
{
    private static readonly string[] NamedKeys = ["Space", "Insert", "Delete", "Home", "End", "PageUp", "PageDown", "Pause"];

    public static Hotkey Parse(string? value)
    {
        var parts = (value ?? "").Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
            throw new UserFacingException("Enter a key such as F8, or a combination such as Ctrl+Alt+T.");

        var modifiers = HotkeyModifiers.None;
        foreach (var part in parts[..^1])
        {
            var modifier = part.ToUpperInvariant() switch
            {
                "CTRL" or "CONTROL" => HotkeyModifiers.Ctrl,
                "ALT" => HotkeyModifiers.Alt,
                "SHIFT" => HotkeyModifiers.Shift,
                "WIN" => HotkeyModifiers.Win,
                _ => throw new UserFacingException($"Unknown modifier \"{part}\". Use Ctrl, Alt, Shift or Win."),
            };
            if (modifiers.HasFlag(modifier)) throw new UserFacingException($"Modifier \"{part}\" is repeated.");
            modifiers |= modifier;
        }

        var key = NormalizeKey(parts[^1])
            ?? throw new UserFacingException($"Unsupported key \"{parts[^1]}\". Use a letter, digit, F1–F24, Space, Insert, Delete, Home, End, PageUp, PageDown or Pause.");

        if (modifiers == HotkeyModifiers.None && (key.Length == 1 || key == "Space"))
            throw new UserFacingException($"\"{key}\" needs a modifier (Ctrl, Alt, Shift or Win), otherwise you could not type it.");

        return new Hotkey(modifiers, key);
    }

    public static bool TryParse(string? value, out Hotkey hotkey, out string? error)
    {
        try { hotkey = Parse(value); error = null; return true; }
        catch (UserFacingException e) { hotkey = default; error = e.Message; return false; }
    }

    private static string? NormalizeKey(string raw)
    {
        var upper = raw.ToUpperInvariant();
        if (upper.Length == 1 && (upper[0] is >= 'A' and <= 'Z' or >= '0' and <= '9')) return upper;
        if (upper.Length is 2 or 3 && upper[0] == 'F' && int.TryParse(upper[1..], out var n) && n is >= 1 and <= 24) return $"F{n}";
        if (upper is "PGUP") return "PageUp";
        if (upper is "PGDN") return "PageDown";
        if (upper is "DEL") return "Delete";
        if (upper is "INS") return "Insert";
        return NamedKeys.FirstOrDefault(k => string.Equals(k, raw, StringComparison.OrdinalIgnoreCase));
    }

    public override string ToString()
    {
        var parts = new List<string>(5);
        if (Modifiers.HasFlag(HotkeyModifiers.Ctrl)) parts.Add("Ctrl");
        if (Modifiers.HasFlag(HotkeyModifiers.Alt)) parts.Add("Alt");
        if (Modifiers.HasFlag(HotkeyModifiers.Shift)) parts.Add("Shift");
        if (Modifiers.HasFlag(HotkeyModifiers.Win)) parts.Add("Win");
        parts.Add(Key);
        return string.Join('+', parts);
    }
}
