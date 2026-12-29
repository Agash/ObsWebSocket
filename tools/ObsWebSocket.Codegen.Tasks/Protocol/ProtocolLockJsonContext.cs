using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ObsWebSocket.Codegen.Tasks.Protocol;

/// <summary>Reads and writes <see cref="ProtocolLock"/>.</summary>
[JsonSourceGenerationOptions(
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true
)]
[JsonSerializable(typeof(ProtocolLock))]
internal sealed partial class ProtocolLockJsonContext : JsonSerializerContext
{
    /// <summary>Gets the context that writes the file as people read it, with characters such as <c>&lt;</c>.</summary>
    public static ProtocolLockJsonContext Instance { get; } =
        new(
            new JsonSerializerOptions(JsonSerializerDefaults.Strict)
            {
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = true,
            }
        );
}
