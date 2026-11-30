namespace TtsHotkey.Tests;

public class HotkeyParserTests
{
    [Theory]
    [InlineData("Ctrl+Alt+S", HotkeyParser.MOD_CONTROL | HotkeyParser.MOD_ALT, (uint)'S')]
    [InlineData("ctrl + alt + x", HotkeyParser.MOD_CONTROL | HotkeyParser.MOD_ALT, (uint)'X')]
    [InlineData("Control+Shift+7", HotkeyParser.MOD_CONTROL | HotkeyParser.MOD_SHIFT, (uint)'7')]
    [InlineData("Win+F9", HotkeyParser.MOD_WIN, 0x78u)]
    [InlineData("Alt+F24", HotkeyParser.MOD_ALT, 0x87u)]
    [InlineData("Ctrl+Space", HotkeyParser.MOD_CONTROL, 0x20u)]
    [InlineData("Ctrl+PageDown", HotkeyParser.MOD_CONTROL, 0x22u)]
    public void Parse_valid(string input, uint mods, uint vk) =>
        Assert.Equal(new Hotkey(mods, vk), HotkeyParser.Parse(input));

    [Theory]
    [InlineData("")]
    [InlineData("Ctrl+")]
    [InlineData("Ctrl+Alt")]       // no key
    [InlineData("S")]              // no modifier
    [InlineData("Ctrl+S+T")]       // two keys
    [InlineData("Ctrl+F25")]
    [InlineData("Ctrl+Banana")]
    public void Parse_invalid_throws(string input) =>
        Assert.Throws<FormatException>(() => HotkeyParser.Parse(input));
}
