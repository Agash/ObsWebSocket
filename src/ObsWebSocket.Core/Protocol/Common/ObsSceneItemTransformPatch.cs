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
    /// <summary>Gets or initializes the horizontal position in pixels, of the point <c>alignment</c> names.</summary>
    [JsonPropertyName("positionX")]
    [Key("positionX")]
    public double? PositionX { get; init; }

    /// <summary>Gets or initializes the vertical position in pixels, of the point <c>alignment</c> names.</summary>
    [JsonPropertyName("positionY")]
    [Key("positionY")]
    public double? PositionY { get; init; }

    /// <summary>Gets or initializes the rotation in degrees, clockwise.</summary>
    [JsonPropertyName("rotation")]
    [Key("rotation")]
    public double? Rotation { get; init; }

    /// <summary>Gets or initializes the horizontal scale; 1 is the size of the source.</summary>
    [JsonPropertyName("scaleX")]
    [Key("scaleX")]
    public double? ScaleX { get; init; }

    /// <summary>Gets or initializes the vertical scale; 1 is the size of the source.</summary>
    [JsonPropertyName("scaleY")]
    [Key("scaleY")]
    public double? ScaleY { get; init; }

    /// <summary>
    /// Gets or initializes the point of the item that the position is about, as a bit mask of <c>OBS_ALIGN_*</c>.
    /// </summary>
    [JsonPropertyName("alignment")]
    [Key("alignment")]
    public long? Alignment { get; init; }

    /// <summary>Gets or initializes how the item fills its bounding box, one of <c>OBS_BOUNDS_*</c>.</summary>
    [JsonPropertyName("boundsType")]
    [Key("boundsType")]
    public string? BoundsType { get; init; }

    /// <summary>
    /// Gets or initializes where the item sits in its bounding box, as a bit mask of <c>OBS_ALIGN_*</c>.
    /// </summary>
    [JsonPropertyName("boundsAlignment")]
    [Key("boundsAlignment")]
    public long? BoundsAlignment { get; init; }

    /// <summary>Gets or initializes the width of the bounding box in pixels, at least 1.</summary>
    [JsonPropertyName("boundsWidth")]
    [Key("boundsWidth")]
    public double? BoundsWidth { get; init; }

    /// <summary>Gets or initializes the height of the bounding box in pixels, at least 1.</summary>
    [JsonPropertyName("boundsHeight")]
    [Key("boundsHeight")]
    public double? BoundsHeight { get; init; }

    /// <summary>Gets or initializes the pixels cut off on the left.</summary>
    [JsonPropertyName("cropLeft")]
    [Key("cropLeft")]
    public int? CropLeft { get; init; }

    /// <summary>Gets or initializes the pixels cut off at the top.</summary>
    [JsonPropertyName("cropTop")]
    [Key("cropTop")]
    public int? CropTop { get; init; }

    /// <summary>Gets or initializes the pixels cut off on the right.</summary>
    [JsonPropertyName("cropRight")]
    [Key("cropRight")]
    public int? CropRight { get; init; }

    /// <summary>Gets or initializes the pixels cut off at the bottom.</summary>
    [JsonPropertyName("cropBottom")]
    [Key("cropBottom")]
    public int? CropBottom { get; init; }

    /// <summary>
    /// Gets or initializes a value indicating whether what sticks out of the bounding box is cut off.
    /// </summary>
    [JsonPropertyName("cropToBounds")]
    [Key("cropToBounds")]
    public bool? CropToBounds { get; init; }
}
