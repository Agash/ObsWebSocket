using System.Text.Json.Serialization;
using MessagePack;

namespace ObsWebSocket.Core.Protocol.Common;

/// <summary>An input, as the lists of inputs carry it.</summary>
[MessagePackObject(AllowPrivate = true, OmitWritingMembers = OmitWritingMembersPolicy.Null)]
public sealed partial class ObsInput : ObsObject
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

    /// <summary>Gets or initializes the kind.</summary>
    [JsonPropertyName("inputKind")]
    [Key("inputKind")]
    public required string InputKind
    {
        get;
        init => field = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>
    /// Gets or initializes the kind without its version, such as <c>text_gdiplus</c> for <c>text_gdiplus_v3</c>.
    /// </summary>
    [JsonPropertyName("unversionedInputKind")]
    [Key("unversionedInputKind")]
    public required string UnversionedInputKind
    {
        get;
        init => field = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>Gets or initializes what the kind can do, as a bit mask of <c>OBS_SOURCE_*</c>.</summary>
    /// <remarks>
    /// 64 bits wide because the wire value is: OBS fills it from
    /// <c>obs_source_get_output_flags</c>, which returns <c>uint32_t</c> and is not clamped.
    /// </remarks>
    [JsonPropertyName("inputKindCaps")]
    [Key("inputKindCaps")]
    public long? InputKindCaps { get; init; }
}
