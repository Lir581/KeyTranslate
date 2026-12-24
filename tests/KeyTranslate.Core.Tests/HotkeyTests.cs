using KeyTranslate.Core;

namespace KeyTranslate.Core.Tests;

public class HotkeyTests
{
    [Theory]
    [InlineData("F8", HotkeyModifiers.None, "F8")]
    [InlineData("f12", HotkeyModifiers.None, "F12")]
    [InlineData("Ctrl+Alt+T", HotkeyModifiers.Ctrl | HotkeyModifiers.Alt, "T")]
    [InlineData(" control + shift + 1 ", HotkeyModifiers.Ctrl | HotkeyModifiers.Shift, "1")]
    [InlineData("Win+space", HotkeyModifiers.Win, "Space")]
    [InlineData("Alt+PgDn", HotkeyModifiers.Alt, "PageDown")]
    public void Parses_valid_hotkeys(string text, HotkeyModifiers modifiers, string key)
    {
        var hotkey = Hotkey.Parse(text);
        Assert.Equal(modifiers, hotkey.Modifiers);
        Assert.Equal(key, hotkey.Key);
    }

    [Theory]
    [InlineData("")]
    [InlineData("A")]
    [InlineData("Space")]
    [InlineData(".")]
    [InlineData("Ctrl+")]
    [InlineData("Hyper+A")]
    [InlineData("Ctrl+Ctrl+A")]
    [InlineData("F25")]
    public void Rejects_invalid_hotkeys(string text)
    {
        Assert.Throws<UserFacingException>(() => Hotkey.Parse(text));
    }

    [Fact]
    public void ToString_is_canonical()
    {
        Assert.Equal("Ctrl+Alt+Shift+Win+K", Hotkey.Parse("win+shift+alt+ctrl+k").ToString());
    }
}
