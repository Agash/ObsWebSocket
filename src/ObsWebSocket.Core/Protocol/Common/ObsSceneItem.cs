using System.Text.Json.Serialization;
using MessagePack;

namespace ObsWebSocket.Core.Protocol.Common;

/// <summary>A scene item, as the lists of scene items carry it.</summary>
[MessagePackObject(AllowPrivate = true, OmitWritingMembers = OmitWritingMembersPolicy.Null)]
public sealed partial class ObsSceneItem : ObsObject
{
    /// <summary>Scene item ID.</summary>
    [JsonPropertyName("sceneItemId")]
    [Key("sceneItemId")]
    public required long SceneItemId { get; init; }

    /// <summary>Scene item index position.</summary>
    [JsonPropertyName("sceneItemIndex")]
    [Key("sceneItemIndex")]
    public required int SceneItemIndex { get; init; }

    /// <summary>Name of the source associated with the scene item.</summary>
    [JsonPropertyName("sourceName")]
    [Key("sourceName")]
    public required string SourceName { get; init; }

    /// <summary>UUID of the source associated with the scene item.</summary>
    [JsonPropertyName("sourceUuid")]
    [Key("sourceUuid")]
    public required string SourceUuid { get; init; }

    /// <summary>Whether the scene item is enabled (visible).</summary>
    [JsonPropertyName("sceneItemEnabled")]
    [Key("sceneItemEnabled")]
    public required bool SceneItemEnabled { get; init; }

    /// <summary>Whether the scene item is locked.</summary>
    [JsonPropertyName("sceneItemLocked")]
    [Key("sceneItemLocked")]
    public required bool SceneItemLocked { get; init; }

    /// <summary>
    /// Kind of the input the item shows, or <see langword="null"/> when the item is a scene or a
    /// group rather than an input.
    /// </summary>
    [JsonPropertyName("inputKind")]
    [Key("inputKind")]
    public string? InputKind { get; init; }

    /// <summary>Type of the source the item shows, as an <c>OBS_SOURCE_TYPE_*</c> value.</summary>
    [JsonPropertyName("sourceType")]
    [Key("sourceType")]
    public string? SourceType { get; init; }

    /// <summary>Whether the source is a group, or <see langword="null"/> when the item shows an input.</summary>
    /// <remarks>
    /// OBS answers this only for items that could be a group. An input gets null rather than
    /// false, so a null here means "not applicable", not "unknown".
    /// </remarks>
    [JsonPropertyName("isGroup")]
    [Key("isGroup")]
    public bool? IsGroup { get; init; }

    /// <summary>Blend mode of the scene item, as an <c>OBS_BLEND_*</c> value.</summary>
    [JsonPropertyName("sceneItemBlendMode")]
    [Key("sceneItemBlendMode")]
    public string? SceneItemBlendMode { get; init; }

    /// <summary>Blend method of the scene item, as an <c>OBS_BLEND_METHOD_*</c> value.</summary>
    /// <remarks>
    /// Nullable because it is newer than the rest: OBS 32.2.2 does not send it, so requiring it
    /// would make the scene item list unreadable on every build that predates the field.
    /// </remarks>
    [JsonPropertyName("sceneItemBlendMethod")]
    [Key("sceneItemBlendMethod")]
    public string? SceneItemBlendMethod { get; init; }

    /// <summary>Transform data for the scene item.</summary>
    [JsonPropertyName("sceneItemTransform")]
    [Key("sceneItemTransform")]
    public required ObsSceneItemTransform SceneItemTransform { get; init; }
}
