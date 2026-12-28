using System.Text.Json.Serialization;
using MessagePack;

namespace ObsWebSocket.Core.Protocol;

/// <summary>
/// Represents the status of an individual request processed by the OBS WebSocket server.
/// </summary>
/// <param name="Result">Indicates whether the request succeeded.</param>
/// <param name="Code">The OBS WebSocket status code (<see cref="RequestStatus"/> enum). </param>
/// <param name="Comment">Optional comment provided by OBS for context, especially on failure.</param>
[MessagePackObject]
public sealed record RequestStatus(
    [property: JsonPropertyName("result"), Key("result")] bool Result,
    [property: JsonPropertyName("code"), Key("code")] int Code,
    [property:
        JsonPropertyName("comment"),
        Key("comment"),
        JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)
    ]
        string? Comment = null
);
