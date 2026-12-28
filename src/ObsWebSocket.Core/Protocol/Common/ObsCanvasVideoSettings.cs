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
    /// <summary>Gets or initializes the numerator of the frame rate.</summary>
    [JsonPropertyName("fpsNumerator")]
    [Key("fpsNumerator")]
    public int? FpsNumerator { get; init; }

    /// <summary>Gets or initializes the denominator of the frame rate.</summary>
    [JsonPropertyName("fpsDenominator")]
    [Key("fpsDenominator")]
    public int? FpsDenominator { get; init; }

    /// <summary>Gets or initializes the width of the canvas in pixels.</summary>
    [JsonPropertyName("baseWidth")]
    [Key("baseWidth")]
    public int? BaseWidth { get; init; }

    /// <summary>Gets or initializes the height of the canvas in pixels.</summary>
    [JsonPropertyName("baseHeight")]
    [Key("baseHeight")]
    public int? BaseHeight { get; init; }

    /// <summary>Gets or initializes the width after scaling, in pixels.</summary>
    [JsonPropertyName("outputWidth")]
    [Key("outputWidth")]
    public int? OutputWidth { get; init; }

    /// <summary>Gets or initializes the height after scaling, in pixels.</summary>
    [JsonPropertyName("outputHeight")]
    [Key("outputHeight")]
    public int? OutputHeight { get; init; }
}
