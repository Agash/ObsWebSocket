using System.Globalization;
using System.Text.Json;
using ObsWebSocket.Codegen.Tasks.Settings;

namespace ObsWebSocket.SourceAudit;

/// <summary>Compares <c>obs-settings.json</c> with the plug-ins of OBS.</summary>
/// <param name="schema">The settings.</param>
/// <param name="obsStudio">A clone of OBS with its submodules.</param>
/// <param name="report">Where the differences go.</param>
internal sealed class SettingsAudit(SettingsSchema schema, string obsStudio, AuditReport report)
{
    private static readonly string[] _extensions = [".c", ".cpp", ".m", ".mm"];

    private readonly Dictionary<string, ObsSourceFile> _files = [with(StringComparer.Ordinal)];
    private readonly List<string> _missing = [];
    private readonly List<string> _unknown = [];
    private readonly List<string> _types = [];
    private readonly List<string> _defaults = [];
    private readonly List<string> _ranges = [];

    /// <summary>Compares the two.</summary>
    /// <returns>A task that ends when both have been compared.</returns>
    public async Task RunAsync()
    {
        SettingsType[] ofObs =
        [
            .. schema.Settings.Where(settings =>
                settings.Sources.All(source => source.Contains('/', StringComparison.Ordinal))
            ),
        ];
        foreach (SettingsType settings in ofObs)
        {
            List<ObsSourceFile> sources = [];
            foreach (string source in settings.Sources)
            {
                sources.Add(await FileOfAsync(source));
            }

            foreach (SettingsProperty property in settings.Properties)
            {
                await CompareAsync(settings, property, sources);
            }
        }

        CompareKeys(ofObs);
        report.Add("Settings OBS uses that the schema does not have", _missing);
        report.Add("Settings the schema has that OBS does not use", _unknown);
        report.Add("Settings with another type in OBS", _types);
        report.Add("Settings with another default in OBS", _defaults);
        report.Add("Settings with another range in OBS", _ranges);
        await CompareKindsAsync(ofObs);
    }

    private static string TypeInObs(SettingsProperty property, SettingsValueType? values) =>
        values?.Kind switch
        {
            SettingsValueKind.Text => "string",
            SettingsValueKind.Number => "int",
            _ => property.Type switch
            {
                SettingsPropertyTypes.Flag => "bool",
                SettingsPropertyTypes.Double => "double",
                SettingsPropertyTypes.Text => "string",
                SettingsPropertyTypes.Font => "obj",
                SettingsPropertyTypes.Files => "array",
                SettingsPropertyTypes.FrameRate => "frames_per_second",
                _ => "int",
            },
        };

    private static string Stored(JsonElement value, SettingsValueType? values)
    {
        string text = value.ToString();
        JsonElement stored = values?.Values.FirstOrDefault(known => known.Name == text)?.Value
            ?? value;
        return stored.ValueKind switch
        {
            JsonValueKind.Number => stored.GetDouble().ToString(CultureInfo.InvariantCulture),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            _ => stored.ToString(),
        };
    }

    private async Task<ObsSourceFile> FileOfAsync(string source)
    {
        if (!_files.TryGetValue(source, out ObsSourceFile? file))
        {
            _files[source] = file = await ObsSourceFile.ReadAsync(
                Path.Combine(obsStudio, "plugins", source)
            );
        }

        return file;
    }

    private async Task CompareAsync(
        SettingsType settings,
        SettingsProperty property,
        List<ObsSourceFile> sources
    )
    {
        string name = $"{settings.Name}.{property.Name} ({property.Key})";
        SettingsValueType? values = schema.ValuesOf(property);
        ObsSourceFile[] readers = property.Source is { } elsewhere
            ? [await ObsSourceFile.ReadAsync(Path.Combine(obsStudio, elsewhere))]
            : [.. sources.Where(source => source.Keys.ContainsKey(property.Key))];
        if (readers.Length == 0)
        {
            if (!sources.Exists(source => source.Composes(property.Key)))
            {
                _unknown.Add(name);
            }

            return;
        }

        HashSet<string> types =
        [
            with(StringComparer.Ordinal),
            .. readers.SelectMany(reader => reader.Keys[property.Key]),
        ];
        string expected = TypeInObs(property, values);
        if (
            !types.Contains(expected)
            && !(expected is "int" && types.Contains("uint32"))
            && !(expected is "double" && types.Contains("int") && types.Contains("double"))
        )
        {
            _types.Add($"{name}: {expected}, but OBS reads {string.Join('/', types)}");
        }

        CompareDefault(settings, name, property, values, readers);
        CompareRange(name, property, readers);
    }

    /// <summary>Tells whether the defaults belong to another kind the same file registers.</summary>
    private bool IsDefaultOfAnotherKind(
        SettingsType settings,
        SettingsProperty property,
        HashSet<string> defaults
    ) =>
        schema
            .Settings.Where(other =>
                other != settings && other.Sources.Any(settings.Sources.Contains)
            )
            .SelectMany(other => other.Properties)
            .Any(other =>
                other.Key == property.Key
                && other.Default is { } value
                && defaults.Contains(Stored(value, schema.ValuesOf(other)))
            );

    private void CompareDefault(
        SettingsType settings,
        string name,
        SettingsProperty property,
        SettingsValueType? values,
        ObsSourceFile[] readers
    )
    {
        HashSet<string> defaults =
        [
            with(StringComparer.Ordinal),
            .. readers
                .Where(reader => reader.Defaults.ContainsKey(property.Key))
                .SelectMany(reader => reader.Defaults[property.Key])
                .Where(value => value.Length > 0),
        ];
        if (property.Type is SettingsPropertyTypes.Flag)
        {
            defaults =
            [
                with(StringComparer.Ordinal),
                .. defaults.Select(value =>
                    value switch
                    {
                        "1" => "true",
                        "0" => "false",
                        _ => value,
                    }
                ),
            ];
        }

        if (property.FormerDefault is { } former)
        {
            _ = defaults.Remove(Stored(former, values));
        }

        string? stated = property.Default is { } value ? Stored(value, values) : null;
        if (
            defaults.Count > 0
            && (stated is null || !defaults.Contains(stated))
            && !IsDefaultOfAnotherKind(settings, property, defaults)
        )
        {
            _defaults.Add(
                $"{name}: {stated ?? "none"}, but OBS has {string.Join(" or ", defaults)}"
            );
        }
    }

    private void CompareRange(string name, SettingsProperty property, ObsSourceFile[] readers)
    {
        HashSet<(double Minimum, double Maximum)> ranges =
        [
            .. readers.SelectMany(reader => reader.Ranges.GetValueOrDefault(property.Key) ?? []),
        ];
        if (
            ranges.Count > 0
            && !ranges.Contains((property.Minimum ?? double.NaN, property.Maximum ?? double.NaN))
        )
        {
            _ranges.Add(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"{name}: {property.Minimum}..{property.Maximum}, but OBS offers "
                )
                    + string.Join(
                        " or ",
                        ranges.Select(range =>
                            string.Create(
                                CultureInfo.InvariantCulture,
                                $"{range.Minimum}..{range.Maximum}"
                            )
                        )
                    )
            );
        }
    }

    private void CompareKeys(SettingsType[] ofObs)
    {
        foreach ((string source, ObsSourceFile file) in _files)
        {
            HashSet<string> known =
            [
                with(StringComparer.Ordinal),
                .. ofObs
                    .Where(settings => settings.Sources.Contains(source, StringComparer.Ordinal))
                    .SelectMany(settings => settings.Properties)
                    .Select(property => property.Key),
                .. schema
                    .Ignored.Where(ignored => ignored.Source == source)
                    .SelectMany(ignored => ignored.Keys),
            ];
            _missing.AddRange(
                file.Keys.Where(key => !known.Contains(key.Key))
                    .Select(key => $"{source}: {key.Key} ({string.Join('/', key.Value)})")
            );
        }
    }

    private async Task CompareKindsAsync(SettingsType[] ofObs)
    {
        HashSet<string> registered = [with(StringComparer.Ordinal)];
        foreach (
            string path in Directory
                .EnumerateFiles(
                    Path.Combine(obsStudio, "plugins"),
                    "*",
                    SearchOption.AllDirectories
                )
                .Where(path => _extensions.Contains(Path.GetExtension(path)))
        )
        {
            registered.UnionWith((await ObsSourceFile.ReadAsync(path)).Kinds);
        }

        HashSet<string> known =
        [
            with(StringComparer.Ordinal),
            .. ofObs
                .Where(settings => settings.Category is not SettingsCategory.Output)
                .SelectMany(settings => settings.Kinds),
        ];
        report.Add(
            "Kinds OBS registers that the schema does not have",
            registered
                .Except(known, StringComparer.Ordinal)
                .Except(
                    schema.Unmodeled.Select(unmodeled => unmodeled.Kind),
                    StringComparer.Ordinal
                )
        );
        report.Add(
            "Kinds the schema has that OBS does not register",
            known.Except(registered, StringComparer.Ordinal)
        );
    }
}
