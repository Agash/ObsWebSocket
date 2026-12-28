using System.Text.Json.Serialization;
using MessagePack;

namespace ObsWebSocket.Core.Protocol;

[MessagePackObject]
internal sealed record AuthenticationData(
    [property: JsonPropertyName("challenge"), Key("challenge")] string Challenge,
    [property: JsonPropertyName("salt"), Key("salt")] string Salt
);
