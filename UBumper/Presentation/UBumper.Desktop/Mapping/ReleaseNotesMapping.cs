using System.Text.RegularExpressions;
using UBumper.Desktop.ViewModels.ReleaseNotes;

namespace UBumper.Desktop.Mapping;

/// <summary>
/// Maps release notes written in Markdown to the parts the window shows. It reads what a changelog uses:
/// headings, lists and paragraphs. Links, emphasis and code are kept as their plain text.
/// </summary>
internal static partial class ReleaseNotesMapping
{
    /// <summary>
    /// Maps Markdown release notes.
    /// </summary>
    /// <param name="notes">The notes.</param>
    /// <returns>The headings, list items and paragraphs, in order.</returns>
    public static IReadOnlyList<ReleaseNoteBlock> MapToReleaseNoteBlocks(this string notes)
    {
        List<ReleaseNoteBlock> blocks = [];
        bool open = false;
        foreach (string line in HtmlComment().Replace(notes, string.Empty).ReplaceLineEndings("\n").Split('\n'))
        {
            string text = line.Trim();
            if (text.Length == 0 || text.StartsWith("```", StringComparison.Ordinal) || LinkDefinition().IsMatch(text))
            {
                open = false;
                continue;
            }

            Match heading = Heading().Match(text);
            Match bullet = Bullet().Match(line);
            if (heading.Success)
            {
                blocks.Add(new ReleaseNoteBlock(ReleaseNoteBlockKind.Heading, heading.Groups[1].Value));
                open = false;
            }
            else if (bullet.Success)
            {
                bool nested = bullet.Groups[1].Length >= 2;
                blocks.Add(new ReleaseNoteBlock(ReleaseNoteBlockKind.Bullet, bullet.Groups[2].Value.Trim(), nested));
                open = true;
            }
            else if (open)
            {
                // A wrapped line carries on the item or paragraph above it.
                blocks[^1] = blocks[^1] with { Text = blocks[^1].Text + " " + text };
            }
            else
            {
                blocks.Add(new ReleaseNoteBlock(ReleaseNoteBlockKind.Paragraph, text));
                open = true;
            }
        }

        // Inline marks are removed last, as a link or an emphasis may wrap across lines.
        return [.. blocks.Select(block => block with { Text = ToPlainText(block.Text) })];
    }

    private static string ToPlainText(string markdown)
    {
        string text = Link().Replace(markdown, "$1");
        text = AutoLink().Replace(text, "$1");
        text = Bold().Replace(text, "$1");
        return text.Replace("`", string.Empty, StringComparison.Ordinal);
    }

    [GeneratedRegex("<!--.*?-->", RegexOptions.Singleline)]
    private static partial Regex HtmlComment();

    [GeneratedRegex(@"^\[[^\]]+\]:\s")]
    private static partial Regex LinkDefinition();

    [GeneratedRegex(@"^#{1,6}\s+(.+?)\s*#*$")]
    private static partial Regex Heading();

    [GeneratedRegex(@"^(\s*)[-*+]\s+(.*)$")]
    private static partial Regex Bullet();

    [GeneratedRegex(@"!?\[([^\]]*)\]\([^)]*\)")]
    private static partial Regex Link();

    [GeneratedRegex(@"<(https?://[^>]+)>")]
    private static partial Regex AutoLink();

    [GeneratedRegex(@"\*\*(.+?)\*\*")]
    private static partial Regex Bold();
}
