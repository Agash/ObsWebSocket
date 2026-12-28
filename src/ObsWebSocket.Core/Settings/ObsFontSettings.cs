using System.Text.Json.Serialization;

namespace ObsWebSocket.Core.Settings;

/// <summary>The font of a text source.</summary>
/// <remarks>OBS takes the font as a whole, so set every property.</remarks>
public sealed record ObsFontSettings
{
    /// <summary>Gets the font family.</summary>
    [JsonPropertyName("face")]
    public string? Face { get; init; }

    /// <summary>Gets the style of the family, such as <c>Regular</c>.</summary>
    [JsonPropertyName("style")]
    public string? Style { get; init; }

    /// <summary>Gets the size.</summary>
    [JsonPropertyName("size")]
    public int? Size { get; init; }

    /// <summary>Gets the effects.</summary>
    [JsonPropertyName("flags")]
    public ObsFontEffects? Effects { get; init; }
}
