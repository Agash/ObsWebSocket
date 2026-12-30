using ObsWebSocket.Codegen.Tasks.Model;

namespace ObsWebSocket.Codegen.Tasks.Emitters;

/// <summary>Writes the enums that are texts on the wire, and what reads and writes them in both formats.</summary>
/// <param name="output">Takes the files.</param>
internal sealed class TextEnumEmitter(SourceWriter output)
{
    private const string Namespace = $"{SourceWriter.Root}.Protocol";

    /// <summary>Writes an enum.</summary>
    /// <param name="definition">The enum.</param>
    public void Emit(TextEnum definition)
    {
        string name = definition.Name;
        output.Add(Namespace, name, Enum(definition));
        output.Add(Namespace, $"{name}Extensions", Extensions(definition));
        output.Add(Namespace, $"{name}JsonConverter", JsonConverter(definition));
        output.Add(Namespace, $"{name}MessagePackFormatter", MessagePackFormatter(definition));
    }

    private static string Enum(TextEnum definition) => $$"""
        /// <summary>The values of <c>{{definition.Name}}</c> in the protocol.</summary>
        /// <remarks>
        /// A value that is not known reads as <see cref="{{definition.Members[0].Name}}"/>.
        /// <see cref="{{definition.Name}}Extensions"/> has the text OBS uses.
        /// </remarks>
        {{SourceWriter.GeneratedEnum}}
        [JsonConverter(typeof({{definition.Name}}JsonConverter))]
        [MessagePackFormatter(typeof({{definition.Name}}MessagePackFormatter<,>))]
        public enum {{definition.Name}}
        {
        {{string.Join("\n\n", definition.Members.Select(Member))}}
        }
        """;

    private static string Member(TextEnumMember member)
    {
        string text = $"<c>{member.Text}</c>";
        string documentation = member.Description is null
            ? $"/// <summary>{text}.</summary>"
            : $"/// <summary>{new Documentation(member.Description).Summary}</summary>\n    /// <remarks>{text}.</remarks>";
        return $"""
                {documentation}
                [JsonStringEnumMemberName("{member.Text}")]
                {member.Name},
            """;
    }

    private static string Extensions(TextEnum definition)
    {
        string name = definition.Name;
        IEnumerable<string> texts = definition.Members.Select(member =>
            $"            {name}.{member.Name} => \"{member.Text}\","
        );
        IEnumerable<string> values = definition.Members.Select(member =>
            $"            \"{member.Text}\" => {name}.{member.Name},"
        );
        return $$"""
            /// <summary>Converts <see cref="{{name}}"/> to and from the text OBS uses.</summary>
            {{SourceWriter.Generated}}
            public static class {{name}}Extensions
            {
                /// <summary>Gets the text OBS uses for a value.</summary>
                /// <param name="value">The value.</param>
                /// <returns>The text.</returns>
                /// <exception cref="ArgumentOutOfRangeException">The value is none of the enum.</exception>
                public static string ToWireValue(this {{name}} value) =>
                    value switch
                    {
            {{string.Join('\n', texts)}}
                        _ => throw new ArgumentOutOfRangeException(nameof(value), value, message: null),
                    };

                /// <summary>Finds the value for a text of OBS.</summary>
                /// <param name="value">The text.</param>
                /// <returns>The value, or <see langword="null"/> when the text is not known.</returns>
                public static {{name}}? FromWireValue(string? value) =>
                    value switch
                    {
            {{string.Join('\n', values)}}
                        _ => null,
                    };
            }
            """;
    }

    private static string JsonConverter(TextEnum definition)
    {
        string name = definition.Name;
        return $$"""
            /// <summary>Reads and writes <see cref="{{name}}"/> as the text OBS uses, in JSON.</summary>
            {{SourceWriter.Generated}}
            public sealed class {{name}}JsonConverter : JsonConverter<{{name}}>
            {
                /// <inheritdoc/>
                public override {{name}} Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
                    {{name}}Extensions.FromWireValue(reader.GetString()) ?? {{name}}.{{definition.Members[
                0
            ].Name}};

                /// <inheritdoc/>
                public override void Write(Utf8JsonWriter writer, {{name}} value, JsonSerializerOptions options)
                {
                    ArgumentNullException.ThrowIfNull(writer);
                    writer.WriteStringValue(value.ToWireValue());
                }
            }
            """;
    }

    private static string MessagePackFormatter(TextEnum definition)
    {
        string name = definition.Name;
        return $$"""
            /// <summary>Reads and writes <see cref="{{name}}"/> as the text OBS uses, in MessagePack.</summary>
            /// <typeparam name="TWriteBuffer">What is written to.</typeparam>
            /// <typeparam name="TReadBuffer">What is read from.</typeparam>
            {{SourceWriter.Generated}}
            public sealed partial class {{name}}MessagePackFormatter<TWriteBuffer, TReadBuffer>
                : IMessagePackFormatter<TWriteBuffer, TReadBuffer, {{name}}>
            {
                private IMessagePackFormatter<TWriteBuffer, TReadBuffer, string?> _text = null!;

                /// <inheritdoc/>
                public void Initialize(MessagePackFormatterResolver resolver)
                {
                    ArgumentNullException.ThrowIfNull(resolver);
                    _text = resolver.GetFormatter<TWriteBuffer, TReadBuffer, string?>();
                }

                /// <inheritdoc/>
                public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, {{name}} value) =>
                    _text.Serialize(ref buffer, ref state, value.ToWireValue());

                /// <inheritdoc/>
                public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref {{name}} value)
                {
                    string? text = null;
                    _text.Deserialize(ref buffer, ref state, ref text);
                    value = {{name}}Extensions.FromWireValue(text) ?? {{name}}.{{definition.Members[
                0
            ].Name}};
                }
            }
            """;
    }
}
