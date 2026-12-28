using System.Text.Json.Serialization;
using MessagePack;

namespace ObsWebSocket.Core.Protocol.Common;

/// <summary>Where and how large a scene item is drawn, as OBS reports it.</summary>
[MessagePackObject(AllowPrivate = true, OmitWritingMembers = OmitWritingMembersPolicy.Null)]
public sealed partial class ObsSceneItemTransform : ObsObject
{
    /// <summary>Position X value.</summary>
    [JsonPropertyName("positionX")]
    [Key("positionX")]
    public required double PositionX { get; init; }

    /// <summary>Position Y value.</summary>
    [JsonPropertyName("positionY")]
    [Key("positionY")]
    public required double PositionY { get; init; }

    /// <summary>Rotation value.</summary>
    [JsonPropertyName("rotation")]
    [Key("rotation")]
    public required double Rotation { get; init; }

    /// <summary>Scale X value.</summary>
    [JsonPropertyName("scaleX")]
    [Key("scaleX")]
    public required double ScaleX { get; init; }

    /// <summary>Scale Y value.</summary>
    [JsonPropertyName("scaleY")]
    [Key("scaleY")]
    public required double ScaleY { get; init; }

    /// <summary>Width value.</summary>
    [JsonPropertyName("width")]
    [Key("width")]
    public required double Width { get; init; }

    /// <summary>Height value.</summary>
    [JsonPropertyName("height")]
    [Key("height")]
    public required double Height { get; init; }

    /// <summary>Source width value.</summary>
    [JsonPropertyName("sourceWidth")]
    [Key("sourceWidth")]
    public required double SourceWidth { get; init; }

    /// <summary>Source height value.</summary>
    [JsonPropertyName("sourceHeight")]
    [Key("sourceHeight")]
    public required double SourceHeight { get; init; }

    /// <summary>Alignment of the scene item, as an <c>OBS_ALIGN_*</c> bit mask.</summary>
    /// <remarks>
    /// A mask, not a count, and OBS treats it as the full width of one: the field is
    /// <c>uint32_t</c> in <c>obs_transform_info</c>, and obs-websocket validates writes to
    /// <c>0 .. uint32_t max</c> rather than to the flags it defines. A value past
    /// <see cref="int.MaxValue"/> is accepted on the way in and handed back on the way out.
    /// </remarks>
    [JsonPropertyName("alignment")]
    [Key("alignment")]
    public required long Alignment { get; init; }

    /// <summary>Bounds type value.</summary>
    [JsonPropertyName("boundsType")]
    [Key("boundsType")]
    public required string BoundsType { get; init; }

    /// <summary>
    /// Alignment of the bounding box, as an <c>OBS_ALIGN_*</c> bit mask. See
    /// <see cref="Alignment"/> for why this is 64 bits wide.
    /// </summary>
    [JsonPropertyName("boundsAlignment")]
    [Key("boundsAlignment")]
    public required long BoundsAlignment { get; init; }

    /// <summary>Bounds width value.</summary>
    [JsonPropertyName("boundsWidth")]
    [Key("boundsWidth")]
    public required double BoundsWidth { get; init; }

    /// <summary>Bounds height value.</summary>
    [JsonPropertyName("boundsHeight")]
    [Key("boundsHeight")]
    public required double BoundsHeight { get; init; }

    /// <summary>Crop left value.</summary>
    [JsonPropertyName("cropLeft")]
    [Key("cropLeft")]
    public required int CropLeft { get; init; }

    /// <summary>Crop top value.</summary>
    [JsonPropertyName("cropTop")]
    [Key("cropTop")]
    public required int CropTop { get; init; }

    /// <summary>Crop right value.</summary>
    [JsonPropertyName("cropRight")]
    [Key("cropRight")]
    public required int CropRight { get; init; }

    /// <summary>Crop bottom value.</summary>
    [JsonPropertyName("cropBottom")]
    [Key("cropBottom")]
    public required int CropBottom { get; init; }

    /// <summary>Whether the crop is applied relative to the bounding box.</summary>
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
            ExtensionData = ExtensionData is null ? null : new(ExtensionData),
        };

    // An item without bounds reports a size of 0, and OBS refuses to be sent one below 1.
    private static double? SettableBounds(double size) => size >= 1 ? size : null;
}
