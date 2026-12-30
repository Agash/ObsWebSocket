using System.Globalization;
using System.Text.Json;
using ObsWebSocket.Codegen.Tasks.Settings;

namespace ObsWebSocket.Codegen.Tasks.Emitters;

/// <summary>Writes the settings types of <c>obs-settings.json</c>, their known values and their JSON registration.</summary>
/// <param name="output">Takes the files.</param>
/// <param name="schema">The settings.</param>
internal sealed class SettingsEmitter(SourceWriter output, SettingsSchema schema)
{
    private const string Namespace = $"{SourceWriter.Root}.Settings";

    /// <summary>Writes the sources.</summary>
    public void Emit()
    {
        foreach (SettingsValueType values in schema.Values)
        {
            Add(
                values.Name,
                values.Kind is SettingsValueKind.Number ? NumberValues(values) : TextValues(values)
            );
        }

        foreach (SettingsType settings in schema.Settings)
        {
            Add(settings.Name, Settings(settings));
        }

        AddJsonContext();
    }

    private static string NumberValues(SettingsValueType values)
    {
        IEnumerable<string> members = values.Values.Select(value => $"""
                /// <summary>{Xml(value.Description)}</summary>
                {value.Name} = {value.Value.GetInt32().ToString(CultureInfo.InvariantCulture)},
            """
        );
        return $$"""
            /// <summary>{{Xml(values.Description)}}</summary>
            /// <remarks>OBS stores the number. One that has no name here is kept.</remarks>
            {{SourceWriter.GeneratedEnum}}
            [JsonConverter(typeof(ObsNumberValueConverter<{{values.Name}}>))]
            public enum {{values.Name}}
            {
            {{Join(members)}}
            }
            """;
    }

    private static string TextValues(SettingsValueType values)
    {
        IEnumerable<string> members = values.Values.Select(value => $"""
                /// <summary>{Xml(value.Description)}</summary>
                public static {values.Name} {value.Name} => new("{value.Value.GetString()}");
            """
        );
        return $$"""
            /// <summary>{{Xml(values.Description)}}</summary>
            /// <remarks>OBS stores the text. One that has no name here is kept.</remarks>
            {{SourceWriter.GeneratedEnum}}
            [JsonConverter(typeof(ObsTextValueConverter<{{values.Name}}>))]
            public readonly record struct {{values.Name}} : IObsTextValue<{{values.Name}}>
            {
                private readonly string? _value;

                /// <summary>Makes a value from the text OBS stores.</summary>
                /// <param name="value">The text.</param>
                public {{values.Name}}(string value)
                {
                    ArgumentNullException.ThrowIfNull(value);
                    _value = value;
                }

            {{Join(members)}}

                /// <inheritdoc/>
                public string Value => _value ?? string.Empty;

                /// <inheritdoc/>
                static {{values.Name}} IObsTextValue<{{values.Name}}>.FromValue(string value) => new(value);

                /// <inheritdoc/>
                public override string ToString() => Value;
            }
            """;
    }

    private static string InterfaceOf(SettingsCategory category) =>
        category switch
        {
            SettingsCategory.Input => "IObsInputSettings",
            SettingsCategory.Filter => "IObsFilterSettings",
            SettingsCategory.Transition => "IObsTransitionSettings",
            SettingsCategory.StreamService => "IObsStreamServiceSettings",
            _ => "IObsOutputSettings",
        };

    private static string TypeOf(SettingsProperty property) =>
        property.Type switch
        {
            SettingsPropertyTypes.Flag => "bool",
            SettingsPropertyTypes.Integer => "int",
            SettingsPropertyTypes.Long => "long",
            SettingsPropertyTypes.Double => "double",
            SettingsPropertyTypes.Text => "string",
            SettingsPropertyTypes.Color => "ObsColor",
            SettingsPropertyTypes.Font => "ObsFontSettings",
            SettingsPropertyTypes.FrameRate => "ObsFrameRate",
            SettingsPropertyTypes.Files => "IReadOnlyList<ObsListFile>",
            _ => property.Type,
        };

    private static string Join(IEnumerable<string> members) => string.Join("\n\n", members);

    private static string Xml(string text) => Documentation.Xml(text);

    private static string Number(double number) => number.ToString(CultureInfo.InvariantCulture);

    /// <summary>Writes a color as a style sheet does, with its alpha when that is not opaque.</summary>
    private static string Color(uint abgr)
    {
        uint alpha = abgr >> 24;
        string color = $"#{abgr & 0xFF:X2}{(abgr >> 8) & 0xFF:X2}{(abgr >> 16) & 0xFF:X2}";
        return alpha is 0xFF ? color : $"{color}{alpha:X2}";
    }

    private string Settings(SettingsType settings)
    {
        string category = InterfaceOf(settings.Category);
        string remarks = string.Join(
            ' ',
            new[]
            {
                $"The kind is <c>{settings.Kinds[0]}</c>.",
                settings.Kinds.Count > 1
                    ? $"Also for {string.Join(" and ", settings.Kinds.Skip(1).Select(kind => $"<c>{kind}</c>"))}."
                    : null,
                settings.Remarks is null ? null : Xml(settings.Remarks),
            }.OfType<string>()
        );
        string members = Join([
            $"""
                /// <inheritdoc/>
                public static string Kind => "{settings.Kinds[0]}";
            """,
            $"""
                /// <inheritdoc/>
                static JsonTypeInfo<{settings.Name}> IObsSettings<{settings.Name}>.TypeInfo =>
                    ObsWebSocketSettingsJsonContext.Default.{settings.Name};
            """,
            .. settings.Properties.Select(Property),
        ]);
        return $$"""
            /// <summary>The settings of {{Xml(settings.Description)}}.</summary>
            /// <remarks>{{remarks}}</remarks>
            {{SourceWriter.GeneratedEnum}}
            public sealed record {{settings.Name}} : ObsSettings, {{category}}<{{settings.Name}}>
            {
            {{members}}
            }
            """;
    }

    private string Property(SettingsProperty property)
    {
        string remarks = Remarks(property) is { Length: > 0 } text
            ? $"\n    /// <remarks>{text}</remarks>"
            : string.Empty;
        return $$"""
                /// <summary>{{Xml(property.Description)}}</summary>{{remarks}}
                [JsonPropertyName("{{property.Key}}")]
                public {{TypeOf(property)}}? {{property.Name}} { get; init; }
            """;
    }

    private string Remarks(SettingsProperty property)
    {
        List<string> parts = [];
        string unit = property.Unit is null ? string.Empty : $" {property.Unit}";
        if (property is { Minimum: { } minimum, Maximum: { } maximum })
        {
            parts.Add($"From {Number(minimum)} to {Number(maximum)}{unit}.");
        }
        else if (property.Unit is not null)
        {
            parts.Add($"In {property.Unit}.");
        }

        if (property.Default is { } value)
        {
            parts.Add($"OBS starts with {DefaultText(property, value)}.");
        }

        return string.Join(' ', parts);
    }

    private string DefaultText(SettingsProperty property, JsonElement value)
    {
        if (property.Type is SettingsPropertyTypes.Color)
        {
            return $"<c>{Color((uint)value.GetInt64())}</c>";
        }

        if (schema.ValuesOf(property) is { } values)
        {
            return $"<see cref=\"{values.Name}.{value.GetString()}\"/>";
        }

        return value.ValueKind switch
        {
            JsonValueKind.True => "<see langword=\"true\"/>",
            JsonValueKind.False => "<see langword=\"false\"/>",
            JsonValueKind.String => $"<c>{Xml(value.ToString())}</c>",
            _ => value.ToString(),
        };
    }

    private void Add(string name, string source) => output.Add(Namespace, name, source);

    private void AddJsonContext()
    {
        IEnumerable<string> types = schema.Settings.Select(settings =>
            $"[JsonSerializable(typeof({settings.Name}))]"
        );
        output.Add(
            $"{SourceWriter.Root}.Serialization",
            "ObsWebSocketSettingsJsonContext",
            $$"""
            /// <summary>Reads and writes the settings types of the library.</summary>
            {{string.Join('\n', types)}}
            [JsonSourceGenerationOptions(
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
                AllowDuplicateProperties = false,
                RespectNullableAnnotations = true,
                RespectRequiredConstructorParameters = true,
                Converters = [typeof(ObsInt32Converter), typeof(ObsInt64Converter)]
            )]
            internal sealed partial class ObsWebSocketSettingsJsonContext : JsonSerializerContext;
            """
        );
    }
}
