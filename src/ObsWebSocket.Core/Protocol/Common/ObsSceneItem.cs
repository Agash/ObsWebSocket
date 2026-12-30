using System.Text.Json.Serialization;
using MessagePack;

namespace ObsWebSocket.Core.Protocol.Common;

/// <summary>A scene item, as the lists of scene items carry it.</summary>
[MessagePackObject(AllowPrivate = true, OmitWritingMembers = OmitWritingMembersPolicy.Null)]
public sealed partial class ObsSceneItem : ObsObject
{
    /// <summary>Gets or initializes the ID, which is unique within the scene.</summary>
    [JsonPropertyName("sceneItemId")]
    [Key("sceneItemId")]
    public required long SceneItemId { get; init; }

    /// <summary>Gets or initializes the position among the items, counted from the bottom.</summary>
    [JsonPropertyName("sceneItemIndex")]
    [Key("sceneItemIndex")]
    public required int SceneItemIndex { get; init; }

    /// <summary>Gets or initializes the name of the source it shows.</summary>
    [JsonPropertyName("sourceName")]
    [Key("sourceName")]
    public required string SourceName
    {
        get;
        init => field = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>Gets or initializes the UUID of the source it shows.</summary>
    [JsonPropertyName("sourceUuid")]
    [Key("sourceUuid")]
    public required string SourceUuid
    {
        get;
        init => field = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>Gets or initializes a value indicating whether the item is visible.</summary>
    [JsonPropertyName("sceneItemEnabled")]
    [Key("sceneItemEnabled")]
    public required bool SceneItemEnabled { get; init; }

    /// <summary>Gets or initializes a value indicating whether the scene item is locked.</summary>
    [JsonPropertyName("sceneItemLocked")]
    [Key("sceneItemLocked")]
    public required bool SceneItemLocked { get; init; }

    /// <summary>
    /// Gets or initializes the kind of the input it shows, or <see langword="null"/> when it shows a scene or a
    /// group.
    /// </summary>
    [JsonPropertyName("inputKind")]
    [Key("inputKind")]
    public string? InputKind { get; init; }

    /// <summary>Gets or initializes the type of the source it shows.</summary>
    [JsonPropertyName("sourceType")]
    [Key("sourceType")]
    public SourceType? SourceType { get; init; }

    /// <summary>
    /// Gets or initializes a value indicating whether the source is a group, or <see langword="null"/> when the item
    /// shows an input.
    /// </summary>
    /// <remarks>
    /// OBS answers this only for items that could be a group. An input gets null rather than
    /// false, so a null here means "not applicable", not "unknown".
    /// </remarks>
    [JsonPropertyName("isGroup")]
    [Key("isGroup")]
    public bool? IsGroup { get; init; }

    /// <summary>Gets or initializes the blend mode.</summary>
    [JsonPropertyName("sceneItemBlendMode")]
    [Key("sceneItemBlendMode")]
    public BlendMode? SceneItemBlendMode { get; init; }

    /// <summary>Gets or initializes the blend method.</summary>
    /// <remarks>
    /// Nullable because it is newer than the rest: OBS 32.2.2 does not send it, so requiring it
    /// would make the scene item list unreadable on every build that predates the field.
    /// </remarks>
    [JsonPropertyName("sceneItemBlendMethod")]
    [Key("sceneItemBlendMethod")]
    public BlendMethod? SceneItemBlendMethod { get; init; }

    /// <summary>Gets or initializes where and how large it is shown.</summary>
    [JsonPropertyName("sceneItemTransform")]
    [Key("sceneItemTransform")]
    public required ObsSceneItemTransform SceneItemTransform
    {
        get;
        init => field = value ?? throw new ArgumentNullException(nameof(value));
    }
}
