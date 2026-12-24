using KeyTranslate.Core;

namespace KeyTranslate.Platform.Windows;

internal static class VirtualKeys
{
    public const ushort Backspace = 0x08, Tab = 0x09, Enter = 0x0D, Shift = 0x10, Control = 0x11, Menu = 0x12, Escape = 0x1B, Space = 0x20;
    public const ushort Left = 0x25, Up = 0x26, Right = 0x27, Down = 0x28, Delete = 0x2E;
    public const ushort C = 0x43, V = 0x56;
    public const ushort LWin = 0x5B, RWin = 0x5C;

    public static uint FromKeyName(string key) => key switch
    {
        { Length: 1 } when char.IsAsciiLetterUpper(key[0]) || char.IsAsciiDigit(key[0]) => key[0],
        ['F', ..] when int.TryParse(key[1..], out var n) && n is >= 1 and <= 24 => (uint)(0x70 + n - 1),
        "Space" => Space,
        "Insert" => 0x2D,
        "Delete" => Delete,
        "Home" => 0x24,
        "End" => 0x23,
        "PageUp" => 0x21,
        "PageDown" => 0x22,
        "Pause" => 0x13,
        _ => throw new UserFacingException($"Key \"{key}\" is not supported on Windows."),
    };

    public static uint FromModifiers(HotkeyModifiers modifiers)
    {
        uint result = 0;
        if (modifiers.HasFlag(HotkeyModifiers.Alt)) result |= 0x0001;
        if (modifiers.HasFlag(HotkeyModifiers.Ctrl)) result |= 0x0002;
        if (modifiers.HasFlag(HotkeyModifiers.Shift)) result |= 0x0004;
        if (modifiers.HasFlag(HotkeyModifiers.Win)) result |= 0x0008;
        return result;
    }

    public static bool IsExtended(ushort vk) => vk is Left or Up or Right or Down or 0x2D or Delete or 0x24 or 0x23 or 0x21 or 0x22;

    public static bool IsTypingKey(uint vk) =>
        vk is >= 0x30 and <= 0x5A or >= 0x60 and <= 0x6F or >= 0xBA and <= 0xE2 or Backspace or Delete or Space;

    public static bool IsCommitOrCancelKey(uint vk) => vk is Enter or Escape;
}
