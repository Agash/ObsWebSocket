using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using ObsWebSocket.Core.Protocol.Common;

namespace ObsWebSocket.SourceAudit;

/// <summary>
/// Compares the hand-written types of the protocol, which <c>protocol.json</c> only calls objects, with what
/// obs-websocket writes into them.
/// </summary>
internal static partial class ProtocolTypesAudit
{
    private const string Reflection =
        "The audit is about the library's public types, which only reflection can list. It is never trimmed.";

    private static readonly string[] _sources =
    [
        "src/utils/Obs_ArrayHelper.cpp",
        "src/utils/Obs_ObjectHelper.cpp",
        "src/utils/Obs_VolumeMeter.cpp",
        "src/requesthandler/RequestHandler_Canvases.cpp",
        "src/requesthandler/RequestHandler_Ui.cpp",
    ];

    [GeneratedRegex(
        """\w+\s*\[\s*"(?<field>[A-Za-z0-9_]+)"\s*\]\s*=\s*(?<value>[^;]+);""",
        RegexOptions.None,
        matchTimeoutMilliseconds: 10_000
    )]
    private static partial Regex Assignment { get; }

    [GeneratedRegex(
        @"EXPORT\s+(?<type>[A-Za-z_][A-Za-z0-9_ \*]*?)\s+(?<name>obs_[A-Za-z0-9_]+)\s*\(",
        RegexOptions.None,
        matchTimeoutMilliseconds: 10_000
    )]
    private static partial Regex Export { get; }

    [GeneratedRegex(
        @"\b(?<name>obs_[A-Za-z0-9_]+)\s*\(",
        RegexOptions.None,
        matchTimeoutMilliseconds: 10_000
    )]
    private static partial Regex Accessor { get; }

    /// <summary>Compares the two.</summary>
    /// <param name="obsWebSocket">A clone of obs-websocket.</param>
    /// <param name="obsStudio">A clone of OBS.</param>
    /// <param name="report">Where the differences go.</param>
    /// <returns>A task that ends when both have been compared.</returns>
    public static async Task RunAsync(string obsWebSocket, string obsStudio, AuditReport report)
    {
        Dictionary<string, string> written = await FieldsWrittenAsync(obsWebSocket);
        Dictionary<string, string> accessors = await AccessorTypesAsync(obsStudio);
        Dictionary<string, PropertyInfo> ours = FieldsOf(type =>
            type.Namespace == typeof(ObsScene).Namespace
        );
        // A response carries fields of the same helpers, so one it has is not missing from our types.
        Dictionary<string, PropertyInfo> declared = FieldsOf(type =>
            type.Namespace?.EndsWith(".Responses", StringComparison.Ordinal) == true
        );
        foreach ((string field, PropertyInfo property) in ours)
        {
            declared[field] = property;
        }

        report.Add(
            "Fields obs-websocket writes that our types do not have",
            written
                .Where(field => !declared.ContainsKey(field.Key))
                .Select(field => $"{field.Key} <- {field.Value}")
        );
        report.Add(
            "Fields our types have that obs-websocket never writes",
            ours.Where(field => !written.ContainsKey(field.Key))
                .Select(field => $"{field.Value.DeclaringType?.Name}.{field.Key}"),
            fails: false
        );
        report.Add(
            "Numbers our types cannot hold",
            written
                .Where(field => declared.ContainsKey(field.Key))
                .Select(field => TooNarrow(declared[field.Key], field.Key, field.Value, accessors))
                .OfType<string>()
        );
    }

    private static async Task<Dictionary<string, string>> FieldsWrittenAsync(string obsWebSocket)
    {
        Dictionary<string, string> written = [with(StringComparer.Ordinal)];
        foreach (string source in _sources)
        {
            string code = await File.ReadAllTextAsync(Path.Combine(obsWebSocket, source));
            foreach (Match match in Assignment.Matches(code))
            {
                string field = match.Groups["field"].Value;
                if (!field.StartsWith("OBS_", StringComparison.Ordinal))
                {
                    written[field] = match.Groups["value"].Value.Trim();
                }
            }
        }

        return written;
    }

    private static async Task<Dictionary<string, string>> AccessorTypesAsync(string obsStudio)
    {
        Dictionary<string, string> types = [with(StringComparer.Ordinal)];
        foreach (
            string header in Directory.EnumerateFiles(
                Path.Combine(obsStudio, "libobs"),
                "*.h",
                SearchOption.AllDirectories
            )
        )
        {
            foreach (Match match in Export.Matches(await File.ReadAllTextAsync(header)))
            {
                _ = types.TryAdd(match.Groups["name"].Value, match.Groups["type"].Value.Trim());
            }
        }

        return types;
    }

    [SuppressMessage("ApiDesign", "RS0030", Justification = Reflection)]
    [SuppressMessage("Trimming", "IL2026", Justification = Reflection)]
    [SuppressMessage("Trimming", "IL2070", Justification = Reflection)]
    private static Dictionary<string, PropertyInfo> FieldsOf(Func<Type, bool> types) =>
        typeof(ObsScene)
            .Assembly.GetExportedTypes()
            .Where(types)
            .SelectMany(type => type.GetProperties())
            .Where(property => !Attribute.IsDefined(property, typeof(JsonExtensionDataAttribute)))
            .SelectMany(property =>
                property
                    .GetCustomAttributes<JsonPropertyNameAttribute>()
                    .Select(name => (name.Name, Property: property))
            )
            .GroupBy(field => field.Name, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.Last().Property,
                StringComparer.Ordinal
            );

    private static string? TooNarrow(
        PropertyInfo property,
        string field,
        string value,
        Dictionary<string, string> accessors
    )
    {
        // After a cast or a calculation the type of the accessor is not what is written.
        if (
            value.Contains("(double)", StringComparison.Ordinal)
            || value.Contains('/', StringComparison.Ordinal)
            || Accessor.Match(value) is not { Success: true } accessor
            || !accessors.TryGetValue(accessor.Groups["name"].Value, out string? written)
        )
        {
            return null;
        }

        bool fits = Type.GetTypeCode(
            Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType
        ) switch
        {
            TypeCode.Int32 => written
                is not ("int64_t" or "uint64_t" or "long long" or "uint32_t" or "size_t"),
            TypeCode.UInt32 => written is not ("int64_t" or "uint64_t" or "long long" or "size_t"),
            TypeCode.Int64 => written is not ("uint64_t" or "size_t"),
            _ => true,
        };
        return fits
            ? null
            : $"{property.DeclaringType?.Name}.{field}: {written} from {accessor.Groups["name"].Value}";
    }
}
