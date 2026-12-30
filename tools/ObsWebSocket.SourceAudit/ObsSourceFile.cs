using System.Globalization;
using System.Text.RegularExpressions;

namespace ObsWebSocket.SourceAudit;

/// <summary>The settings one source file of a plug-in reads, with their defaults and ranges.</summary>
internal sealed partial class ObsSourceFile
{
    private readonly Dictionary<string, string> _constants = [with(StringComparer.Ordinal)];
    private readonly string _code;

    private ObsSourceFile(string code) => _code = code;

    /// <summary>Gets the keys the file uses, each with the types it reads or defaults it as.</summary>
    public Dictionary<string, HashSet<string>> Keys { get; } = [with(StringComparer.Ordinal)];

    /// <summary>Gets the defaults that could be read, by key.</summary>
    public Dictionary<string, HashSet<string>> Defaults { get; } = [with(StringComparer.Ordinal)];

    /// <summary>Gets the ranges the settings window offers, by key.</summary>
    public Dictionary<string, HashSet<(double Minimum, double Maximum)>> Ranges { get; } =
    [with(StringComparer.Ordinal)];

    /// <summary>Gets the kinds the file registers.</summary>
    public HashSet<string> Kinds { get; } = [with(StringComparer.Ordinal)];

    [GeneratedRegex(
        @"/\*.*?\*/|(?<![:""])//[^\n]*",
        RegexOptions.Singleline,
        matchTimeoutMilliseconds: 10_000
    )]
    private static partial Regex Comment { get; }

    [GeneratedRegex(
        """(?:\#define\s+(?<name>\w+)[ \t]+(?<value>"[^"]*"|\w[\w.]*|-[\d.]+f?)[ \t]*(?:\r?\n|$))|(?:const(?:expr)?\s+(?:char|auto)\s*\*?\s*(?<name>\w+)(?:\[\])?\s*=\s*(?<value>"[^"]*"))""",
        RegexOptions.None,
        matchTimeoutMilliseconds: 10_000
    )]
    private static partial Regex Constant { get; }

    [GeneratedRegex(
        """UIProperty\s+(?<name>\w+)\s*=\s*\{\s*(?<value>"[^"]*")""",
        RegexOptions.None,
        matchTimeoutMilliseconds: 10_000
    )]
    private static partial Regex AjaProperty { get; }

    [GeneratedRegex(
        """obs_data_(?<verb>get|set_default)_(?<type>\w+)\(\s*[\w.>-]+\s*,\s*(?<key>"[^"]*"|[\w.]+)\s*(?:,\s*(?<value>"[^"]*"|[^;]*?)\s*)?\)""",
        RegexOptions.None,
        matchTimeoutMilliseconds: 10_000
    )]
    private static partial Regex Access { get; }

    [GeneratedRegex(
        """(?:withSetting:@|copy_string_from_json_if_available\(\w+, settings, )"(?<key>\w+)""",
        RegexOptions.None,
        matchTimeoutMilliseconds: 10_000
    )]
    private static partial Regex TextAccess { get; }

    [GeneratedRegex(
        """obs_properties_add_(?:int|float)(?:_slider)?\(\s*\w+\s*,\s*(?<key>"[^"]*"|[\w.]+)\s*,\s*(?:[^,()]|\([^()]*\))+,\s*(?<minimum>[^,]+),\s*(?<maximum>[^,]+),""",
        RegexOptions.None,
        matchTimeoutMilliseconds: 10_000
    )]
    private static partial Regex Range { get; }

    [GeneratedRegex(
        @"obs_(?:source|service)_info\s+\w+\s*=\s*\{(?<body>.*?)\};",
        RegexOptions.Singleline,
        matchTimeoutMilliseconds: 10_000
    )]
    private static partial Regex StaticSource { get; }

    [GeneratedRegex(
        """\.id\s*=\s*(?<id>"[^"]*"|\w+)""",
        RegexOptions.None,
        matchTimeoutMilliseconds: 10_000
    )]
    private static partial Regex Id { get; }

    [GeneratedRegex(
        @"\.version\s*=\s*(?<version>\d+)",
        RegexOptions.None,
        matchTimeoutMilliseconds: 10_000
    )]
    private static partial Regex Version { get; }

    [GeneratedRegex(
        """obs_(?:source|service)_info\s+(?<variable>\w+)\s*(?:=\s*\{\s*\})?;(?:(?!obs_(?:source|service)_info).)*?\k<variable>\.id\s*=\s*(?<id>"[^"]*"|[\w.]+)\s*;""",
        RegexOptions.Singleline,
        matchTimeoutMilliseconds: 10_000
    )]
    private static partial Regex VariableId { get; }

    [GeneratedRegex(
        @"(?<variable>\w+)\.version\s*=\s*(?<version>\d+)\s*;",
        RegexOptions.None,
        matchTimeoutMilliseconds: 10_000
    )]
    private static partial Regex VariableVersion { get; }

    [GeneratedRegex(
        @"obs_source_info\s+(?<variable>\w+)\s*=\s*(?<from>\w+)\s*;(?=.*?\k<variable>\.version\s*=\s*(?<version>\d+))",
        RegexOptions.Singleline,
        matchTimeoutMilliseconds: 10_000
    )]
    private static partial Regex VariableCopy { get; }

    /// <summary>Reads a file.</summary>
    /// <param name="path">Its path.</param>
    /// <returns>What it says about settings.</returns>
    public static async Task<ObsSourceFile> ReadAsync(string path)
    {
        ObsSourceFile file = new(WithoutComments(await File.ReadAllTextAsync(path)));
        foreach (
            string header in Directory.EnumerateFiles(Path.GetDirectoryName(path) ?? ".", "*.h*")
        )
        {
            file.ReadConstants(WithoutComments(await File.ReadAllTextAsync(header)));
        }

        file.ReadConstants(
            file._code.Replace("\\\r\n", string.Empty, StringComparison.Ordinal)
                .Replace("\\\n", string.Empty, StringComparison.Ordinal)
        );
        file.ReadKeys();
        file.ReadRanges();
        file.ReadKinds();
        return file;
    }

    /// <summary>Tells whether the file puts a key together that starts like this one, as <c>"crop." #x</c> does.</summary>
    /// <param name="key">The key.</param>
    /// <returns>Whether it does.</returns>
    public bool Composes(string key) =>
        key.Split('.') is [string first, _, ..]
        && _code.Contains($"\"{first}", StringComparison.Ordinal);

    private static string WithoutComments(string code) => Comment.Replace(code, " ");

    private static void Add<T>(Dictionary<string, HashSet<T>> to, string key, T value)
    {
        if (!to.TryGetValue(key, out HashSet<T>? values))
        {
            to[key] = values = [];
        }

        _ = values.Add(value);
    }

    private void ReadConstants(string code)
    {
        foreach (Match match in Constant.Matches(code))
        {
            _constants[match.Groups["name"].Value] = match.Groups["value"].Value.Trim();
        }

        foreach (Match match in AjaProperty.Matches(code))
        {
            _constants[$"{match.Groups["name"].Value}.id"] = match.Groups["value"].Value;
        }
    }

    private void ReadKeys()
    {
        foreach (Match match in Access.Matches(_code))
        {
            if (Text(match.Groups["key"].Value) is not { } key)
            {
                continue;
            }

            Add(
                Keys,
                key,
                match
                    .Groups["type"]
                    .Value.Replace("autoselect_", string.Empty, StringComparison.Ordinal)
            );
            if (
                match.Groups["verb"].Value == "set_default"
                && Literal(match.Groups["value"].Value) is { } value
            )
            {
                Add(Defaults, key, value);
            }
        }

        foreach (Match match in TextAccess.Matches(_code))
        {
            Add(Keys, match.Groups["key"].Value, "string");
        }
    }

    private void ReadRanges()
    {
        foreach (Match match in Range.Matches(_code))
        {
            if (
                Text(match.Groups["key"].Value) is { } key
                && Number(match.Groups["minimum"].Value) is { } minimum
                && Number(match.Groups["maximum"].Value) is { } maximum
            )
            {
                Add(Ranges, key, (minimum, maximum));
            }
        }
    }

    private void ReadKinds()
    {
        foreach (Match match in StaticSource.Matches(_code))
        {
            string body = match.Groups["body"].Value;
            if (Id.Match(body) is { Success: true } id && Text(id.Groups["id"].Value) is { } kind)
            {
                AddKind(kind, Version.Match(body).Groups["version"].Value);
            }
        }

        Dictionary<string, string> variables = [with(StringComparer.Ordinal)];
        foreach (Match match in VariableId.Matches(_code))
        {
            if (Text(match.Groups["id"].Value) is { } kind)
            {
                variables[match.Groups["variable"].Value] = kind;
                AddKind(kind, string.Empty);
            }
        }

        foreach (Match match in VariableVersion.Matches(_code))
        {
            if (variables.TryGetValue(match.Groups["variable"].Value, out string? kind))
            {
                AddKind(kind, match.Groups["version"].Value);
            }
        }

        foreach (Match match in VariableCopy.Matches(_code))
        {
            if (variables.TryGetValue(match.Groups["from"].Value, out string? kind))
            {
                variables[match.Groups["variable"].Value] = kind;
                AddKind(kind, match.Groups["version"].Value);
            }
        }
    }

    private void AddKind(string kind, string version) =>
        _ = Kinds.Add(version is "" or "1" ? kind : $"{kind}_v{version}");

    private string? Text(string expression) =>
        Resolve(expression) is ['"', .. string text, '"'] ? text : null;

    private double? Number(string expression) =>
        double.TryParse(
            Resolve(expression).TrimEnd('f', 'L', 'l'),
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out double number
        )
            ? number
            : null;

    private string? Literal(string expression)
    {
        string resolved = Resolve(expression);
        return resolved switch
        {
            "true" or "false" => resolved,
            ['"', .. string text, '"'] => text,
            ['0', 'x', .. string hexadecimal]
                when long.TryParse(
                    hexadecimal,
                    NumberStyles.HexNumber,
                    CultureInfo.InvariantCulture,
                    out long number
                ) => number.ToString(CultureInfo.InvariantCulture),
            _ => Number(resolved)?.ToString(CultureInfo.InvariantCulture),
        };
    }

    private string Resolve(string expression)
    {
        string value = expression.Trim();
        for (int depth = 0; depth < 4 && _constants.TryGetValue(value, out string? next); depth++)
        {
            value = next;
        }

        return value;
    }
}
