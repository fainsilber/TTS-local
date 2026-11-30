namespace TtsHotkey.Tests;

public class TextCleanerTests
{
    [Theory]
    [InlineData("See [the docs](https://example.com/docs) here", "See the docs here")]
    [InlineData("Open https://github.com/org/repo/pull/12 now", "Open link now")]
    [InlineData("**Bold** and _italic_ and `code`", "Bold and italic and code")]
    [InlineData("## Heading", "Heading")]
    [InlineData("> quoted text", "quoted text")]
    [InlineData("a   b\t\tc", "a b c")]
    [InlineData("   ", "")]
    public void Clean_removes_markup(string input, string expected) =>
        Assert.Equal(expected, TextCleaner.Clean(input));

    [Fact]
    public void Clean_replaces_code_blocks()
    {
        var input = "Before\n```csharp\nvar x = 1;\n```\nAfter";
        var result = TextCleaner.Clean(input);

        Assert.DoesNotContain("var x", result);
        Assert.Contains("(code block)", result);
        Assert.StartsWith("Before", result);
        Assert.EndsWith("After", result);
    }

    [Fact]
    public void Clean_turns_paragraph_breaks_into_sentence_pauses()
    {
        Assert.Equal("First paragraph.\nSecond", TextCleaner.Clean("First paragraph\n\nSecond"));
    }

    [Fact]
    public void Clean_does_not_double_punctuate_paragraphs()
    {
        Assert.Equal("Done.\nNext", TextCleaner.Clean("Done.\r\n\r\nNext"));
    }
}
