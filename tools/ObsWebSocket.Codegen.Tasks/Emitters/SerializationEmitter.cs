using ObsWebSocket.Codegen.Tasks.Model;

namespace ObsWebSocket.Codegen.Tasks.Emitters;

/// <summary>Writes what reading and writing the records needs besides the records.</summary>
/// <param name="output">Takes the files.</param>
internal sealed class SerializationEmitter(SourceWriter output)
{
    private const string Namespace = $"{SourceWriter.Root}.Serialization";

    /// <summary>Writes the JSON metadata and the fields of the answers.</summary>
    /// <param name="messages">The records.</param>
    public void Emit(IReadOnlyList<Message> messages)
    {
        IEnumerable<string> types = messages
            .Select(message => $"{message.Namespace}.{message.Name}")
            .Prepend("RequestStatus")
            .Prepend("HelloPayload")
            .Select(type => $"[JsonSerializable(typeof({type}))]");
        output.Add(
            Namespace,
            "ObsWebSocketJsonContext",
            $$"""
            /// <summary>Reads and writes the types of the protocol. Those inside of them follow.</summary>
            #pragma warning disable CS0618 // Deprecated requests are read and written too.
            {{string.Join('\n', types)}}
            #pragma warning restore CS0618
            [JsonSourceGenerationOptions(
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
                AllowDuplicateProperties = false,
                RespectNullableAnnotations = true,
                RespectRequiredConstructorParameters = true,
                PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase
            )]
            internal sealed partial class ObsWebSocketJsonContext : JsonSerializerContext;
            """
        );

        IEnumerable<string> answers = messages
            .Where(message => message.Namespace is Message.Responses)
            .Select(message =>
                $"        [typeof({message.Name})] = [{string.Join(", ", message.Fields.Select(field => $"\"{field.Key}\""))}],"
            );
        output.Add(
            Namespace,
            "ResponseFields",
            $$"""
            /// <summary>Knows the fields of the answers, to tell when data belongs to another request.</summary>
            internal static class ResponseFields
            {
            #pragma warning disable CS0618 // Deprecated requests are answered too.
                private static readonly Dictionary<Type, string[]> _byType = new()
                {
            {{string.Join('\n', answers)}}
                };
            #pragma warning restore CS0618

                /// <summary>Gets the names of the fields of an answer.</summary>
                /// <param name="type">Its type.</param>
                /// <returns>The names, or none when the type is no answer of the protocol.</returns>
                public static string[] Of(Type type) => _byType.GetValueOrDefault(type, []);
            }
            """
        );
    }
}
