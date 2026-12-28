using System.Text.Json;
using System.Text.Json.Serialization;
using MessagePack;

namespace ObsWebSocket.Core.Protocol.Common;

/// <summary>Where and how large a scene item is drawn, as OBS reports it.</summary>
[MessagePackObject(AllowPrivate = true, OmitWritingMembers = OmitWritingMembersPolicy.Null)]
public sealed partial class ObsSceneItemTransform : ObsObject
{
    /// <summary>Gets or initializes the horizontal position in pixels, of the point <c>alignment</c> names.</summary>
    [JsonPropertyName("positionX")]
    [Key("positionX")]
    public required double PositionX { get; init; }

    /// <summary>Gets or initializes the vertical position in pixels, of the point <c>alignment</c> names.</summary>
    [JsonPropertyName("positionY")]
    [Key("positionY")]
    public required double PositionY { get; init; }

    /// <summary>Gets or initializes the rotation in degrees, clockwise.</summary>
    [JsonPropertyName("rotation")]
    [Key("rotation")]
    public required double Rotation { get; init; }

    /// <summary>Gets or initializes the horizontal scale; 1 is the size of the source.</summary>
    [JsonPropertyName("scaleX")]
    [Key("scaleX")]
    public required double ScaleX { get; init; }

    /// <summary>Gets or initializes the vertical scale; 1 is the size of the source.</summary>
    [JsonPropertyName("scaleY")]
    [Key("scaleY")]
    public required double ScaleY { get; init; }

    /// <summary>Gets or initializes the width as shown, in pixels.</summary>
    [JsonPropertyName("width")]
    [Key("width")]
    public required double Width { get; init; }

    /// <summary>Gets or initializes the height as shown, in pixels.</summary>
    [JsonPropertyName("height")]
    [Key("height")]
    public required double Height { get; init; }

    /// <summary>Gets or initializes the width of the source, in pixels.</summary>
    [JsonPropertyName("sourceWidth")]
    [Key("sourceWidth")]
    public required double SourceWidth { get; init; }

    /// <summary>Gets or initializes the height of the source, in pixels.</summary>
    [JsonPropertyName("sourceHeight")]
    [Key("sourceHeight")]
    public required double SourceHeight { get; init; }

    /// <summary>
    /// Gets or initializes the point of the item that the position is about, as a bit mask of <c>OBS_ALIGN_*</c>.
    /// </summary>
    /// <remarks>
    /// A mask, not a count, and OBS treats it as the full width of one: the field is
    /// <c>uint32_t</c> in <c>obs_transform_info</c>, and obs-websocket validates writes to
    /// <c>0 .. uint32_t max</c> rather than to the flags it defines. A value past
    /// <see cref="int.MaxValue"/> is accepted on the way in and handed back on the way out.
    /// </remarks>
    [JsonPropertyName("alignment")]
    [Key("alignment")]
    public required long Alignment { get; init; }

    /// <summary>Gets or initializes how the item fills its bounding box, one of <c>OBS_BOUNDS_*</c>.</summary>
    [JsonPropertyName("boundsType")]
    [Key("boundsType")]
    public required string BoundsType { get; init; }

    /// <summary>
    /// Gets or initializes where the item sits in its bounding box, as a bit mask of <c>OBS_ALIGN_*</c>. <see
    /// cref="Alignment"/> says why it has 64 bits.
    /// </summary>
    [JsonPropertyName("boundsAlignment")]
    [Key("boundsAlignment")]
    public required long BoundsAlignment { get; init; }

    /// <summary>Gets or initializes the width of the bounding box in pixels.</summary>
    [JsonPropertyName("boundsWidth")]
    [Key("boundsWidth")]
    public required double BoundsWidth { get; init; }

    /// <summary>Gets or initializes the height of the bounding box in pixels.</summary>
    [JsonPropertyName("boundsHeight")]
    [Key("boundsHeight")]
    public required double BoundsHeight { get; init; }

    /// <summary>Gets or initializes the pixels cut off on the left.</summary>
    [JsonPropertyName("cropLeft")]
    [Key("cropLeft")]
    public required int CropLeft { get; init; }

    /// <summary>Gets or initializes the pixels cut off at the top.</summary>
    [JsonPropertyName("cropTop")]
    [Key("cropTop")]
    public required int CropTop { get; init; }

    /// <summary>Gets or initializes the pixels cut off on the right.</summary>
    [JsonPropertyName("cropRight")]
    [Key("cropRight")]
    public required int CropRight { get; init; }

    /// <summary>Gets or initializes the pixels cut off at the bottom.</summary>
    [JsonPropertyName("cropBottom")]
    [Key("cropBottom")]
    public required int CropBottom { get; init; }

    /// <summary>
    /// Gets or initializes a value indicating whether what sticks out of the bounding box is cut off.
    /// </summary>
    [JsonPropertyName("cropToBounds")]
    [Key("cropToBounds")]
    public bool? CropToBounds { get; init; }

    /// <summary>
    /// Returns the part of this transform that can be set, to give it to another scene item or to restore it later.
    /// </summary>
    public ObsSceneItemTransformPatch ToPatch() =>
        new()
        {
            PositionX = PositionX,
            PositionY = PositionY,
            Rotation = Rotation,
            ScaleX = ScaleX,
            ScaleY = ScaleY,
            Alignment = Alignment,
            BoundsType = BoundsType,
            BoundsAlignment = BoundsAlignment,
            BoundsWidth = SettableBounds(BoundsWidth),
            BoundsHeight = SettableBounds(BoundsHeight),
            CropLeft = CropLeft,
            CropTop = CropTop,
            CropRight = CropRight,
            CropBottom = CropBottom,
            CropToBounds = CropToBounds,
            ExtensionData = ExtensionData is null
                ? null
                : new Dictionary<string, JsonElement>(ExtensionData, StringComparer.Ordinal),
        };

    // An item without bounds reports a size of 0, and OBS refuses to be sent one below 1.
    private static double? SettableBounds(double size) => size >= 1 ? size : null;
}
