using System.Text.Json.Serialization;
using MessagePack;

namespace ObsWebSocket.Core.Protocol.Common;

/// <summary>
/// A scene item's identity and position, as carried by the <c>SceneItemListReindexed</c> event.
/// </summary>
/// <remarks>
/// Not a <see cref="ObsSceneItem"/>: the reindex event asks OBS for the list in its basic form,
/// which carries only the id and the index. Reading it as a full scene item fails on the source
/// and transform fields it never sends.
/// </remarks>
[MessagePackObject(AllowPrivate = true, OmitWritingMembers = OmitWritingMembersPolicy.Null)]
public sealed partial class ObsSceneItemOrder : ObsObject
{
    /// <summary>Gets or initializes the ID of the scene item.</summary>
    [JsonPropertyName("sceneItemId")]
    [Key("sceneItemId")]
    public required long SceneItemId { get; init; }

    /// <summary>Gets or initializes its position, counted from the bottom.</summary>
    [JsonPropertyName("sceneItemIndex")]
    [Key("sceneItemIndex")]
    public required int SceneItemIndex { get; init; }
}
