using System.Text.Json.Serialization;

namespace ObsWebSocket.Tests.Samples;

internal sealed record OverlaySettings(
    [property: JsonPropertyName("url")] string? Url = null,
    [property: JsonPropertyName("css")] string? Css = null
);
