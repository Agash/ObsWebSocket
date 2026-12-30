using System.Text.Json.Serialization;
using MessagePack;

namespace ObsWebSocket.Core.Protocol.Common;

/// <summary>
/// One input's audio levels, as carried by the <c>InputVolumeMeters</c> event.
/// </summary>
/// <remarks>
/// Not an <see cref="ObsInput"/>: the meter payload carries only the name, the uuid and the
/// levels, so reading it as one fails on the input kind it never sends.
/// </remarks>
[MessagePackObject(AllowPrivate = true, OmitWritingMembers = OmitWritingMembersPolicy.Null)]
public sealed partial class ObsInputVolumeMeter : ObsObject
{
    /// <summary>Gets or initializes the name.</summary>
    [JsonPropertyName("inputName")]
    [Key("inputName")]
    public required string InputName
    {
        get;
        init => field = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>Gets or initializes the UUID.</summary>
    [JsonPropertyName("inputUuid")]
    [Key("inputUuid")]
    public required string InputUuid
    {
        get;
        init => field = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>
    /// Gets or initializes the levels of each channel as multipliers: magnitude, peak and input peak.
    /// </summary>
    [JsonPropertyName("inputLevelsMul")]
    [Key("inputLevelsMul")]
    public required IReadOnlyList<IReadOnlyList<double>> InputLevelsMul { get; init; }
}
