using System.Text.Json.Serialization;
using MessagePack;

namespace ObsWebSocket.Core.Protocol.Common;

/// <summary>A scene transition, as the list of transitions carries it.</summary>
[MessagePackObject(AllowPrivate = true, OmitWritingMembers = OmitWritingMembersPolicy.Null)]
public sealed partial class ObsTransition : ObsObject
{
    /// <summary>Gets or initializes the name.</summary>
    [JsonPropertyName("transitionName")]
    [Key("transitionName")]
    public required string TransitionName
    {
        get;
        init => field = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>Gets or initializes the UUID.</summary>
    [JsonPropertyName("transitionUuid")]
    [Key("transitionUuid")]
    public required string TransitionUuid
    {
        get;
        init => field = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>Gets or initializes the kind.</summary>
    [JsonPropertyName("transitionKind")]
    [Key("transitionKind")]
    public required string TransitionKind
    {
        get;
        init => field = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>Gets or initializes a value indicating whether the transition has settings.</summary>
    [JsonPropertyName("transitionConfigurable")]
    [Key("transitionConfigurable")]
    public required bool TransitionConfigurable { get; init; }

    /// <summary>Gets or initializes a value indicating whether the transition sets its duration itself.</summary>
    [JsonPropertyName("transitionFixed")]
    [Key("transitionFixed")]
    public required bool TransitionFixed { get; init; }
}
