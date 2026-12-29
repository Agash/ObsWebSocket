using System.Text.Json.Serialization;

namespace ObsWebSocket.Tests.Samples;

/// <summary>A payload shape a consumer would define.</summary>
/// <param name="Name">What the cue is called.</param>
/// <param name="Css">Styling to apply.</param>
internal sealed record OverlayCue(
    [property: JsonPropertyName("name")] string? Name = null,
    [property: JsonPropertyName("css")] string? Css = null
);
