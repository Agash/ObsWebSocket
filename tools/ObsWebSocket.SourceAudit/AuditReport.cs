namespace ObsWebSocket.SourceAudit;

/// <summary>What an audit found, by section.</summary>
internal sealed class AuditReport
{
    private readonly List<(string Title, IReadOnlyList<string> Entries, bool Fails)> _sections = [];

    /// <summary>Gets a value indicating whether anything has to be corrected.</summary>
    public bool Failed => _sections.Exists(section => section.Fails && section.Entries.Count > 0);

    /// <summary>Adds a section.</summary>
    /// <param name="title">What its entries have in common.</param>
    /// <param name="entries">The entries.</param>
    /// <param name="fails">Whether an entry has to be corrected.</param>
    public void Add(string title, IEnumerable<string> entries, bool fails = true) =>
        _sections.Add((title, [.. entries.Order(StringComparer.Ordinal)], fails));

    /// <summary>Writes the sections.</summary>
    /// <param name="writer">Where to.</param>
    public void Write(TextWriter writer)
    {
        foreach ((string title, IReadOnlyList<string> entries, _) in _sections)
        {
            writer.WriteLine($"## {title}: {entries.Count}");
            foreach (string entry in entries)
            {
                writer.WriteLine($"  {entry}");
            }

            writer.WriteLine();
        }
    }
}
