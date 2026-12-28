using System.Runtime.InteropServices;
using System.Text.Json.Serialization;

namespace ObsWebSocket.Core.Settings;

/// <summary>A frame rate, as a fraction.</summary>
/// <param name="Numerator">The frames.</param>
/// <param name="Denominator">The seconds they take.</param>
[StructLayout(LayoutKind.Auto)]
public readonly record struct ObsFrameRate(
    [property: JsonPropertyName("numerator")]
    [property: JsonConverter(typeof(ObsInt64Converter))]
        long Numerator,
    [property: JsonPropertyName("denominator")]
    [property: JsonConverter(typeof(ObsInt64Converter))]
        long Denominator = 1
)
{
    /// <summary>Gets the frames in one second.</summary>
    [JsonIgnore]
    public double FramesPerSecond => Denominator is 0 ? 0 : (double)Numerator / Denominator;
}
