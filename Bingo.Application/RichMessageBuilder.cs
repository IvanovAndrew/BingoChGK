namespace Bingo.Application;

using System.Text;
using System.Text.RegularExpressions;

public enum ColumnAlign { Left, Center, Right }

public sealed record TableColumn(string Header, ColumnAlign Align = ColumnAlign.Left);

/// <summary>
/// Fluent builder for Telegram Rich Messages (Bot API 10.1+) in "Rich Markdown" (GitHub Flavored Markdown).
/// All plain-text input is escaped, so station names with '|', '_', '*' etc. cannot break the layout.
/// Use <see cref="Raw"/> only for markdown you composed yourself (see <see cref="Bold"/>, <see cref="Italic"/>, <see cref="Link"/>).
/// </summary>
public sealed class RichMessageBuilder
{
    /// <summary>Bot API limit for the rich message text (UTF-8 characters).</summary>
    public const int MaxLength = 32768;

    private readonly StringBuilder _sb = new();

    // ---------- inline helpers: return ready-to-embed markdown ----------

    private static readonly Regex SpecialChars = new(@"([\\`*_\[\]<>|~#+\-&])", RegexOptions.Compiled);
    private static readonly Regex LeadingOrderedList = new(@"^(\s*\d+)([.)])(?=\s)", RegexOptions.Compiled | RegexOptions.Multiline);

    public static string Escape(string? text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        var escaped = SpecialChars.Replace(text, @"\$1");
        // "1. text" at the start of a line would turn into a list (needs a space after the marker, so "18.2" is untouched)
        return LeadingOrderedList.Replace(escaped, @"$1\$2");
    }

    public static string Bold(string text) => $"**{Escape(text)}**";
    public static string Italic(string text) => $"_{Escape(text)}_";
    
    public static string Link(string text, string url) => $"[{Escape(text)}]({url.Replace(")", "%29").Replace(" ", "%20")})";

    // ---------- blocks ----------

    public RichMessageBuilder Heading(string text, int level = 1)
    {
        level = Math.Clamp(level, 1, 6);
        return Block($"{new string('#', level)} {Escape(text)}");
    }

    /// <summary>Plain text paragraph (escaped). Single '\n' inside is kept as a line break.</summary>
    public RichMessageBuilder Paragraph(string text)
        => Block(Escape(text).Replace("\n", "  \n"));

    /// <summary>Paragraph made of already composed markdown (Bold/Italic/Link/Escape results).</summary>
    public RichMessageBuilder Raw(string markdown) => Block(markdown);

    public RichMessageBuilder Quote(string text)
        => Block(string.Join("\n", Escape(text).Split('\n').Select(l => $"> {l}")));
    // ---------- inline helpers ----------

    public static string Code(string? text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        text = text.Replace("\n", " ");
        var fence = text.Contains('`') ? "``" : "`";
        var pad = text.StartsWith('`') || text.EndsWith('`') ? " " : string.Empty;
        return $"{fence}{pad}{text}{pad}{fence}";
    }

    public static string SpoilerText(string text) => $"||{Escape(text)}||";

// ---------- blocks ----------

    /// <summary>Quote from already composed markdown (Bold/Italic/Code/Escape results). Blank lines are kept as paragraph breaks.</summary>
    public RichMessageBuilder QuoteRaw(string markdown)
        => Block(string.Join("\n", markdown.Split('\n').Select(l => l.Length == 0 ? ">" : $"> {l}")));

    public RichMessageBuilder Divider() => Block("---");

    /// <summary>
    /// Picture from <c>InputRichMessage.media</c> (Bot API 10.2+): the id must match <see cref="RichPhoto.Id"/>
    /// sent together with the message. Written as a markdown image with the tg://photo?id= link.
    /// </summary>
    public RichMessageBuilder Image(string mediaId, string? caption = null)
    {
        if (!Regex.IsMatch(mediaId, "^[A-Za-z0-9_-]{1,64}$"))
            throw new ArgumentException("Media id must be 1-64 chars of A-Z a-z 0-9 _ -", nameof(mediaId));

        var title = string.IsNullOrWhiteSpace(caption) ? string.Empty : $" \"{Escape(caption).Replace("\"", "'")}\"";
        return Block($"![](tg://photo?id={mediaId}{title})");
    }

    /// <summary>GFM table. Cells are plain text and get escaped.</summary>
    public RichMessageBuilder Table(IReadOnlyList<TableColumn> columns, IEnumerable<IReadOnlyList<string>> rows)
    {
        var table = new StringBuilder();
        table.Append("| ").AppendJoin(" | ", columns.Select(c => Escape(c.Header))).Append(" |\n");
        table.Append("| ").AppendJoin(" | ", columns.Select(c => c.Align switch
        {
            ColumnAlign.Right => "--:",
            ColumnAlign.Center => ":-:",
            _ => ":--"
        })).Append(" |");

        foreach (var row in rows)
        {
            if (row.Count != columns.Count)
                throw new ArgumentException($"Row has {row.Count} cells, table has {columns.Count} columns.");

            table.Append("\n| ").AppendJoin(" | ", row.Select(Escape)).Append(" |");
        }

        return Block(table.ToString());
    }

    /// <summary>
    /// Collapsible block. Uses the HTML &lt;details&gt; tag inside rich markdown.
    /// NOTE: not verified against the live API yet - test on a real client before relying on it.
    /// </summary>
    public RichMessageBuilder Details(string summary, Action<RichMessageBuilder> body)
    {
        var inner = new RichMessageBuilder();
        body(inner);
        return Block($"<details>\n<summary>{Escape(summary)}</summary>\n\n{inner.Build()}\n\n</details>");
    }

    public int Length => _sb.Length;

    public string Build()
    {
        var text = _sb.ToString();
        if (text.Length > MaxLength)
            throw new InvalidOperationException($"Rich message is {text.Length} chars, limit is {MaxLength}.");
        return text;
    }

    private RichMessageBuilder Block(string markdown)
    {
        if (_sb.Length > 0) _sb.Append("\n\n");
        _sb.Append(markdown);
        return this;
    }
}
