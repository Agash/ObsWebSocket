using System.Text.Json.Serialization;
using MessagePack;

namespace ObsWebSocket.Core.Protocol.Common;

/// <summary>A scene transition, as the list of transitions carries it.</summary>
[MessagePackObject(AllowPrivate = true, OmitWritingMembers = OmitWritingMembersPolicy.Null)]
public sealed partial class ObsTransition : ObsObject
{
    /// <summary>Transition name.</summary>
    [JsonPropertyName("transitionName")]
    [Key("transitionName")]
    public required string TransitionName { get; init; }

    /// <summary>Transition UUID.</summary>
    [JsonPropertyName("transitionUuid")]
    [Key("transitionUuid")]
    public required string TransitionUuid { get; init; }

    /// <summary>Transition kind.</summary>
    [JsonPropertyName("transitionKind")]
    [Key("transitionKind")]
    public required string TransitionKind { get; init; }

    /// <summary>Whether the transition is configurable.</summary>
    [JsonPropertyName("transitionConfigurable")]
    [Key("transitionConfigurable")]
    public required bool TransitionConfigurable { get; init; }

    /// <summary>Whether the transition duration is fixed.</summary>
    [JsonPropertyName("transitionFixed")]
    [Key("transitionFixed")]
    public required bool TransitionFixed { get; init; }
}
