using System.Text.Json;
using System.Text.Json.Serialization;

namespace ObsWebSocket.Codegen.Tasks.Protocol;

/// <summary>Reads <see cref="ProtocolDefinition"/>, and refuses a key it does not know, so a refresh cannot lose one.</summary>
/// <remarks>obs-websocket writes a version as a number for a deprecated item and as text for the others.</remarks>
[JsonSourceGenerationOptions(
    JsonSerializerDefaults.Strict,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    NumberHandling = JsonNumberHandling.AllowReadingFromString
)]
[JsonSerializable(typeof(ProtocolDefinition))]
internal sealed partial class ProtocolJsonContext : JsonSerializerContext;
