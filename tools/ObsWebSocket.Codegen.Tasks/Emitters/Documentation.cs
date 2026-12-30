using System.Text.RegularExpressions;

namespace ObsWebSocket.Codegen.Tasks.Emitters;

/// <summary>A description of the protocol as documentation XML.</summary>
/// <remarks>The descriptions are Markdown: paragraphs, lists, and names between backticks.</remarks>
internal sealed partial class Documentation
{
    private readonly string _text;

    /// <summary>Initializes a new instance of the <see cref="Documentation"/> class.</summary>
    /// <param name="markdown">The description.</param>
    public Documentation(string markdown)
        : this(markdown, []) { }

    private Documentation(string markdown, IReadOnlyList<string> additions)
    {
        _text = markdown;
        string[] blocks = markdown
            .ReplaceLineEndings("\n")
            .Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Summary = blocks is [var first, ..] ? Block(first) : "Not described by the protocol.";
        Remarks = [.. blocks.Skip(1).Select(Block), .. additions];
    }

    /// <summary>Gets the first paragraph.</summary>
    public string Summary { get; }

    /// <summary>Gets the other paragraphs and lists.</summary>
    public IReadOnlyList<string> Remarks { get; }

    /// <summary>Gets what the description says about its deprecation, as the text of an attribute.</summary>
    public string Deprecation =>
        _text
            .Split('\n')
            .FirstOrDefault(line => line.Contains("deprecated", StringComparison.OrdinalIgnoreCase))
            ?.Replace("Note: ", string.Empty, StringComparison.Ordinal)
            .Replace("`", string.Empty, StringComparison.Ordinal)
        ?? "OBS deprecated this.";

    [GeneratedRegex(
        "`(?<name>[^`]+)`",
        RegexOptions.ExplicitCapture | RegexOptions.NonBacktracking
    )]
    private static partial Regex Code { get; }

    /// <summary>Writes text so that it can stand in documentation.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The text as XML.</returns>
    public static string Xml(string text) =>
        text.Replace("&", "&amp;", StringComparison.Ordinal)
            .Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal);

    /// <summary>Writes one line of Markdown as XML.</summary>
    /// <param name="markdown">The line.</param>
    /// <returns>The XML.</returns>
    public static string Line(string markdown) =>
        Code.Replace(Xml(markdown), match => Element(match.Groups["name"].Value)).Trim();

    /// <summary>Adds a paragraph to the remarks.</summary>
    /// <param name="xml">The paragraph.</param>
    /// <returns>The documentation with it.</returns>
    public Documentation With(string xml) => new(_text, [.. Remarks.Skip(Count(_text)), xml]);

    /// <summary>Writes the remarks as an element.</summary>
    /// <param name="indent">What stands before each line.</param>
    /// <returns>The element with a line break before it, or nothing when there are none.</returns>
    public string RemarksElement(string indent) =>
        Remarks switch
        {
            [] => string.Empty,
            [var only] when !only.Contains('\n', StringComparison.Ordinal) =>
                $"\n{indent}/// <remarks>{only}</remarks>",
            _ => $"\n{indent}/// <remarks>\n{Lines(indent, Remarks)}\n{indent}/// </remarks>",
        };

    private static int Count(string markdown) => new Documentation(markdown).Remarks.Count;

    private static string Lines(string indent, IEnumerable<string> blocks) =>
        string.Join(
            '\n',
            blocks
                .SelectMany(block =>
                    block.StartsWith("<list", StringComparison.Ordinal)
                        ? block.Split('\n')
                        : ["<para>", .. block.Split('\n'), "</para>"]
                )
                .Select(line => $"{indent}/// {line}")
        );

    /// <summary>Writes a paragraph or a list.</summary>
    private static string Block(string markdown)
    {
        string[] lines = markdown.Split('\n', StringSplitOptions.TrimEntries);
        return lines.All(line => line.StartsWith("- ", StringComparison.Ordinal))
            ? string.Join(
                '\n',
                [
                    "<list type=\"bullet\">",
                    .. lines.Select(line =>
                        $"<item><description>{Line(line[2..])}</description></item>"
                    ),
                    "</list>",
                ]
            )
            : Sentence(string.Join('\n', lines.Select(Line)));
    }

    /// <summary>Ends a paragraph with a period where the protocol leaves it out.</summary>
    private static string Sentence(string xml) =>
        xml is [.., '.' or ':' or '!' or '?'] ? xml : $"{xml}.";

    private static string Element(string code) =>
        code is "null" or "true" or "false" ? $"<see langword=\"{code}\"/>" : $"<c>{code}</c>";
}
