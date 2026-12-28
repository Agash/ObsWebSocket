using System.Text.Json.Serialization;
using MessagePack;

namespace ObsWebSocket.Core.Protocol;

// --- Handshake Payloads (Internal) ---
// Hello (OpCode 0) carries authentication only when the server requires it.
[MessagePackObject]
internal sealed record HelloPayload(
    [property: JsonPropertyName("obsWebSocketVersion"), Key("obsWebSocketVersion")]
        string ObsWebSocketVersion,
    [property: JsonPropertyName("rpcVersion"), Key("rpcVersion")] int RpcVersion,
    [property: JsonPropertyName("authentication"), Key("authentication")]
        AuthenticationData? Authentication = null
);
