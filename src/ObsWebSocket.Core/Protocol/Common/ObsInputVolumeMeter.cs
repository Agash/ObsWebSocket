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
    /// <summary>Input name.</summary>
    [JsonPropertyName("inputName")]
    [Key("inputName")]
    public required string InputName { get; init; }

    /// <summary>Input UUID.</summary>
    [JsonPropertyName("inputUuid")]
    [Key("inputUuid")]
    public required string InputUuid { get; init; }

    /// <summary>Per channel levels as multipliers, each entry being magnitude, peak and input peak.</summary>
    [JsonPropertyName("inputLevelsMul")]
    [Key("inputLevelsMul")]
    public required List<List<double>> InputLevelsMul { get; init; }
}
