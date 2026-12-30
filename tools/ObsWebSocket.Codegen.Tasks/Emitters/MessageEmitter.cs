using ObsWebSocket.Codegen.Tasks.Model;
using ObsWebSocket.Codegen.Tasks.Protocol;

namespace ObsWebSocket.Codegen.Tasks.Emitters;

/// <summary>Writes the records of requests, answers and events.</summary>
/// <param name="output">Takes the files.</param>
internal sealed class MessageEmitter(SourceWriter output)
{
    /// <summary>Writes the attribute of something that should not be used.</summary>
    /// <param name="reason">Why, or <see langword="null"/> when it can be used.</param>
    /// <param name="indent">What stands before the line.</param>
    /// <returns>The line, or nothing.</returns>
    public static string Obsolete(string? reason, string indent) =>
        reason is null ? string.Empty : $"{indent}[Obsolete(\"{reason}\")]\n";

    /// <summary>Writes a record.</summary>
    /// <param name="message">The record.</param>
    public void Emit(Message message)
    {
        // What OBS sends has readers for the fields whose shape only the caller knows.
        IEnumerable<string> readers = message.IsSent
            ? []
            : message
                .Fields.Where(field => field.Type is FieldTypes.FreeForm)
                .SelectMany(field => Readers(message, field));
        output.Add(
            message.Namespace,
            message.Name,
            $$"""
            /// <summary>{{message.Summary}}</summary>
            {{Obsolete(
                message.Obsolete,
                string.Empty
            )}}[MessagePackObject(OmitWritingMembers = OmitWritingMembersPolicy.Null)]
            {{SourceWriter.Generated}}
            public sealed partial record {{message.Name}}
            {
            {{string.Join(
                "\n\n",
                [Constructors(message), .. message.Fields.Select(Property), .. readers]
            )}}
            }
            """
        );
    }

    private static string Constructors(Message message)
    {
        MessageField[] ordered =
        [
            .. message.Fields.Where(field => field.IsRequired),
            .. message.Fields.Where(field => !field.IsRequired),
        ];
        string parameters = string.Join(
            '\n',
            ordered.Select(field => $"    /// <param name=\"{field.Key}\">{Summary(field)}</param>")
        );
        // A lone parameter has no default: leaving it out calls the constructor without parameters.
        string sets = ordered is [{ IsRequired: true }, ..]
            ? "    [SetsRequiredMembers]\n"
            : string.Empty;
        return $$"""
                /// <summary>Initializes a new instance of the <see cref="{{message.Name}}"/> class.</summary>
                [JsonConstructor]
                public {{message.Name}}() { }

                /// <summary>Initializes a new instance of the <see cref="{{message.Name}}"/> class with its values.</summary>
            {{parameters}}
            {{sets}}    public {{message.Name}}({{string.Join(
                ", ",
                ordered.Select(field => ordered.Length > 1 ? field.OptionalParameter : field.Parameter)
            )}})
                {
            {{string.Join('\n', ordered.Select(field => $"        {field.Name} = {field.Key};"))}}
                }
            """;
    }

    private static string Property(MessageField field)
    {
        Documentation documentation = new(field.Definition.ValueDescription);
        foreach (string remark in Remarks(field.Definition))
        {
            documentation = documentation.With(remark);
        }

        return $$"""
                /// <summary>{{documentation.Summary}}</summary>{{documentation.RemarksElement(
                "    "
            )}}
                [JsonPropertyName("{{field.Key}}")]
                [Key("{{field.Key}}")]
                public {{(
                field.IsRequired ? "required " : string.Empty
            )}}{{field.PropertyType}} {{field.Name}} { get; {{(
                field.RefusesNull
                    ? "init => field = value ?? throw new ArgumentNullException(nameof(value));"
                    : "init;"
            )}} }
            """;
    }

    private static IEnumerable<string> Remarks(FieldDefinition field)
    {
        if (field.ValueRestrictions is { } restrictions and not "None")
        {
            yield return $"Allowed: {Documentation.Line(restrictions)}.";
        }

        if (
            field is
            {
                ValueOptional: true,
                ValueOptionalBehavior: { } behavior and not ("" or "None" or "N/A" or "Unknown")
            }
        )
        {
            yield return $"When left out: {Documentation.Line(behavior)}.";
        }
    }

    private static string Summary(MessageField field) =>
        new Documentation(field.Definition.ValueDescription).Summary;

    private static IEnumerable<string> Readers(Message message, MessageField field)
    {
        string arguments = $"\"{field.Key}\", \"{message.Name}\"";
        yield return $"""
                /// <summary>Reads <see cref="{field.Name}"/> as a type of your own.</summary>
                /// <typeparam name="T">The type.</typeparam>
                /// <param name="typeInfo">Its metadata, usually from your own <c>JsonSerializerContext</c>.</param>
                /// <returns>The value, or the default of <typeparamref name="T"/> when OBS sent none.</returns>
                /// <exception cref="ObsWebSocketSerializationException">The value has another shape.</exception>
                public T? Get{field.Name}<T>(JsonTypeInfo<T> typeInfo) =>
                    ObsFreeForm.Read({field.Name}, typeInfo, {arguments});
            """;
        if (field.Name.EndsWith("Settings", StringComparison.Ordinal))
        {
            yield return $"""
                    /// <summary>Reads <see cref="{field.Name}"/> as a settings type.</summary>
                    /// <typeparam name="T">The type, of the library or your own.</typeparam>
                    /// <returns>The settings, or <see langword="null"/> when OBS sent none.</returns>
                    /// <exception cref="ObsWebSocketSerializationException">The settings have another shape.</exception>
                    public T? Get{field.Name}<T>()
                        where T : class, IObsSettings<T> =>
                        ObsFreeForm.Read({field.Name}, T.TypeInfo, {arguments});
                """;
        }
    }
}
