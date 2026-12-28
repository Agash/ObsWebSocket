using System.Text.Json.Serialization;
using MessagePack;

namespace ObsWebSocket.Core.Protocol.Common;

/// <summary>An input, as the lists of inputs carry it.</summary>
[MessagePackObject(AllowPrivate = true, OmitWritingMembers = OmitWritingMembersPolicy.Null)]
public sealed partial class ObsInput : ObsObject
{
    /// <summary>Input name.</summary>
    [JsonPropertyName("inputName")]
    [Key("inputName")]
    public required string InputName { get; init; }

    /// <summary>Input UUID.</summary>
    [JsonPropertyName("inputUuid")]
    [Key("inputUuid")]
    public required string InputUuid { get; init; }

    /// <summary>Input kind.</summary>
    [JsonPropertyName("inputKind")]
    [Key("inputKind")]
    public required string InputKind { get; init; }

    /// <summary>Unversioned input kind.</summary>
    [JsonPropertyName("unversionedInputKind")]
    [Key("unversionedInputKind")]
    public required string UnversionedInputKind { get; init; }

    /// <summary>Capability flags for the input's kind, as an <c>OBS_SOURCE_*</c> bit mask.</summary>
    /// <remarks>
    /// 64 bits wide because the wire value is: OBS fills it from
    /// <c>obs_source_get_output_flags</c>, which returns <c>uint32_t</c> and is not clamped.
    /// </remarks>
    [JsonPropertyName("inputKindCaps")]
    [Key("inputKindCaps")]
    public long? InputKindCaps { get; init; }
}
