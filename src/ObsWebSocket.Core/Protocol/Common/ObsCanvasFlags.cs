using System.Text.Json.Serialization;
using MessagePack;

namespace ObsWebSocket.Core.Protocol.Common;

/// <summary>
/// The capability flags reported for a canvas.
/// </summary>
[MessagePackObject(AllowPrivate = true, OmitWritingMembers = OmitWritingMembersPolicy.Null)]
public sealed partial class ObsCanvasFlags : ObsObject
{
    /// <summary>The main canvas, the one every request addresses when <c>canvasUuid</c> is omitted.</summary>
    [JsonPropertyName("MAIN")]
    [Key("MAIN")]
    public required bool Main { get; init; }

    /// <summary>Sources on this canvas are activated.</summary>
    [JsonPropertyName("ACTIVATE")]
    [Key("ACTIVATE")]
    public required bool Activate { get; init; }

    /// <summary>Audio from this canvas is mixed into the main output.</summary>
    [JsonPropertyName("MIX_AUDIO")]
    [Key("MIX_AUDIO")]
    public required bool MixAudio { get; init; }

    /// <summary>The canvas holds references to its scenes.</summary>
    [JsonPropertyName("SCENE_REF")]
    [Key("SCENE_REF")]
    public required bool SceneRef { get; init; }

    /// <summary>The canvas is not saved with the scene collection.</summary>
    [JsonPropertyName("EPHEMERAL")]
    [Key("EPHEMERAL")]
    public required bool Ephemeral { get; init; }
}
