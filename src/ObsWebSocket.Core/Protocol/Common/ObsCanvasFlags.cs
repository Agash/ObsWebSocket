using System.Text.Json.Serialization;
using MessagePack;

namespace ObsWebSocket.Core.Protocol.Common;

/// <summary>
/// The capability flags reported for a canvas.
/// </summary>
[MessagePackObject(AllowPrivate = true, OmitWritingMembers = OmitWritingMembersPolicy.Null)]
public sealed partial class ObsCanvasFlags : ObsObject
{
    /// <summary>
    /// Gets or initializes a value indicating whether it is the main canvas, which requests use when they name none.
    /// </summary>
    [JsonPropertyName("MAIN")]
    [Key("MAIN")]
    public required bool Main { get; init; }

    /// <summary>Gets or initializes a value indicating whether sources on it are activated.</summary>
    [JsonPropertyName("ACTIVATE")]
    [Key("ACTIVATE")]
    public required bool Activate { get; init; }

    /// <summary>Gets or initializes a value indicating whether its audio is mixed into the main output.</summary>
    [JsonPropertyName("MIX_AUDIO")]
    [Key("MIX_AUDIO")]
    public required bool MixAudio { get; init; }

    /// <summary>Gets or initializes a value indicating whether it holds references to its scenes.</summary>
    [JsonPropertyName("SCENE_REF")]
    [Key("SCENE_REF")]
    public required bool SceneRef { get; init; }

    /// <summary>Gets or initializes a value indicating whether the scene collection is saved without it.</summary>
    [JsonPropertyName("EPHEMERAL")]
    [Key("EPHEMERAL")]
    public required bool Ephemeral { get; init; }
}
