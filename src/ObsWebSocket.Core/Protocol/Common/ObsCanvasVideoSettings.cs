using System.Text.Json.Serialization;
using MessagePack;

namespace ObsWebSocket.Core.Protocol.Common;

/// <summary>
/// Video settings for a canvas.
/// </summary>
/// <remarks>
/// Every field is nullable because OBS sends the whole object as nulls when it cannot read the
/// canvas video info, rather than omitting it.
/// </remarks>
[MessagePackObject(AllowPrivate = true, OmitWritingMembers = OmitWritingMembersPolicy.Null)]
public sealed partial class ObsCanvasVideoSettings : ObsObject
{
    /// <summary>Numerator of the frame rate.</summary>
    [JsonPropertyName("fpsNumerator")]
    [Key("fpsNumerator")]
    public int? FpsNumerator { get; init; }

    /// <summary>Denominator of the frame rate.</summary>
    [JsonPropertyName("fpsDenominator")]
    [Key("fpsDenominator")]
    public int? FpsDenominator { get; init; }

    /// <summary>Base (canvas) width, in pixels.</summary>
    [JsonPropertyName("baseWidth")]
    [Key("baseWidth")]
    public int? BaseWidth { get; init; }

    /// <summary>Base (canvas) height, in pixels.</summary>
    [JsonPropertyName("baseHeight")]
    [Key("baseHeight")]
    public int? BaseHeight { get; init; }

    /// <summary>Output (scaled) width, in pixels.</summary>
    [JsonPropertyName("outputWidth")]
    [Key("outputWidth")]
    public int? OutputWidth { get; init; }

    /// <summary>Output (scaled) height, in pixels.</summary>
    [JsonPropertyName("outputHeight")]
    [Key("outputHeight")]
    public int? OutputHeight { get; init; }
}
