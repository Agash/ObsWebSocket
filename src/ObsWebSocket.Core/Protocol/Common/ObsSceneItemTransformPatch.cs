using System.Text.Json.Serialization;
using MessagePack;

namespace ObsWebSocket.Core.Protocol.Common;

/// <summary>
/// The fields of a scene item transform a caller wants to change.
/// </summary>
/// <remarks>
/// <c>SetSceneItemTransform</c> changes the fields that are present and leaves the others as they are. The sizes OBS
/// computes itself, such as <see cref="ObsSceneItemTransform.SourceWidth"/>, cannot be set.
/// </remarks>
[MessagePackObject(AllowPrivate = true, OmitWritingMembers = OmitWritingMembersPolicy.Null)]
public sealed partial class ObsSceneItemTransformPatch : ObsObject
{
    /// <summary>Position X value.</summary>
    [JsonPropertyName("positionX")]
    [Key("positionX")]
    public double? PositionX { get; init; }

    /// <summary>Position Y value.</summary>
    [JsonPropertyName("positionY")]
    [Key("positionY")]
    public double? PositionY { get; init; }

    /// <summary>Rotation value.</summary>
    [JsonPropertyName("rotation")]
    [Key("rotation")]
    public double? Rotation { get; init; }

    /// <summary>Scale X value.</summary>
    [JsonPropertyName("scaleX")]
    [Key("scaleX")]
    public double? ScaleX { get; init; }

    /// <summary>Scale Y value.</summary>
    [JsonPropertyName("scaleY")]
    [Key("scaleY")]
    public double? ScaleY { get; init; }

    /// <summary>Alignment of the scene item, as an <c>OBS_ALIGN_*</c> bit mask.</summary>
    [JsonPropertyName("alignment")]
    [Key("alignment")]
    public long? Alignment { get; init; }

    /// <summary>Bounds type value.</summary>
    [JsonPropertyName("boundsType")]
    [Key("boundsType")]
    public string? BoundsType { get; init; }

    /// <summary>Alignment of the bounding box, as an <c>OBS_ALIGN_*</c> bit mask.</summary>
    [JsonPropertyName("boundsAlignment")]
    [Key("boundsAlignment")]
    public long? BoundsAlignment { get; init; }

    /// <summary>Bounds width value, at least 1. OBS refuses anything smaller.</summary>
    [JsonPropertyName("boundsWidth")]
    [Key("boundsWidth")]
    public double? BoundsWidth { get; init; }

    /// <summary>Bounds height value, at least 1. OBS refuses anything smaller.</summary>
    [JsonPropertyName("boundsHeight")]
    [Key("boundsHeight")]
    public double? BoundsHeight { get; init; }

    /// <summary>Crop left value.</summary>
    [JsonPropertyName("cropLeft")]
    [Key("cropLeft")]
    public int? CropLeft { get; init; }

    /// <summary>Crop top value.</summary>
    [JsonPropertyName("cropTop")]
    [Key("cropTop")]
    public int? CropTop { get; init; }

    /// <summary>Crop right value.</summary>
    [JsonPropertyName("cropRight")]
    [Key("cropRight")]
    public int? CropRight { get; init; }

    /// <summary>Crop bottom value.</summary>
    [JsonPropertyName("cropBottom")]
    [Key("cropBottom")]
    public int? CropBottom { get; init; }

    /// <summary>Whether the crop is applied relative to the bounding box.</summary>
    [JsonPropertyName("cropToBounds")]
    [Key("cropToBounds")]
    public bool? CropToBounds { get; init; }
}
