using System.Text.RegularExpressions;

namespace TtsHotkey;

/// <summary>Light cleanup so copied Jira/GitHub/Confluence/Word text reads naturally.</summary>
internal static partial class TextCleaner
{
    public static string Clean(string text)
    {
        text = CodeFence().Replace(text, " (code block) ");     // ```...```
        text = MarkdownLink().Replace(text, "$1");               // [label](url) -> label
        text = BareUrl().Replace(text, " link ");                // https://... -> "link"
        text = MarkdownNoise().Replace(text, " ");               // #, *, _, `, >, |
        text = BlankLines().Replace(text, ".\n");                // paragraph breaks become pauses
        text = Spaces().Replace(text, " ");
        return text.Trim();
    }

    [GeneratedRegex(@"```[\s\S]*?```")] private static partial Regex CodeFence();
    [GeneratedRegex(@"\[([^\]]+)\]\([^)]+\)")] private static partial Regex MarkdownLink();
    [GeneratedRegex(@"https?://\S+")] private static partial Regex BareUrl();
    [GeneratedRegex(@"[#*_`>|]+")] private static partial Regex MarkdownNoise();
    [GeneratedRegex(@"(?<![.!?:])\s*\n\s*\n\s*")] private static partial Regex BlankLines();
    [GeneratedRegex(@"[ \t]+")] private static partial Regex Spaces();
}
