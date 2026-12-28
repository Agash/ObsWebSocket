using System.Text.Json.Serialization;
using MessagePack;

namespace ObsWebSocket.Core.Protocol.Common;

/// <summary>A scene, as the lists of scenes carry it.</summary>
[MessagePackObject(AllowPrivate = true, OmitWritingMembers = OmitWritingMembersPolicy.Null)]
public sealed partial class ObsScene : ObsObject
{
    /// <summary>Scene name.</summary>
    [JsonPropertyName("sceneName")]
    [Key("sceneName")]
    public required string SceneName { get; init; }

    /// <summary>Scene UUID.</summary>
    [JsonPropertyName("sceneUuid")]
    [Key("sceneUuid")]
    public required string SceneUuid { get; init; }

    /// <summary>Scene index position.</summary>
    /// <remarks>
    /// Nullable because OBS sends null, not because the protocol says so. The main scene list
    /// numbers its entries, but GetCanvasSceneList enumerates through a callback that has no index
    /// to report and writes null in its place. As a non-nullable int that failed the whole
    /// response rather than the one field.
    /// </remarks>
    [JsonPropertyName("sceneIndex")]
    [Key("sceneIndex")]
    public int? SceneIndex { get; init; }
}
