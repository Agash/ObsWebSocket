using System.Text.Json.Serialization;
using MessagePack;

namespace ObsWebSocket.Core.Protocol.Common;

/// <summary>An output, as <c>GetOutputList</c> returns it.</summary>
[MessagePackObject(AllowPrivate = true, OmitWritingMembers = OmitWritingMembersPolicy.Null)]
public sealed partial class ObsOutput : ObsObject
{
    /// <summary>Gets or initializes the name.</summary>
    [JsonPropertyName("outputName")]
    [Key("outputName")]
    public required string OutputName
    {
        get;
        init => field = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>Gets or initializes the kind.</summary>
    [JsonPropertyName("outputKind")]
    [Key("outputKind")]
    public required string OutputKind
    {
        get;
        init => field = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>Gets or initializes a value indicating whether the output is active.</summary>
    [JsonPropertyName("outputActive")]
    [Key("outputActive")]
    public required bool OutputActive { get; init; }

    /// <summary>Gets or initializes the width in pixels. An output that never started may report garbage.</summary>
    /// <remarks>
    /// Wider than a pixel count needs to be, because the wire value is wider. OBS fills this from
    /// <c>obs_output_get_width</c>, which returns <c>uint32_t</c> and is passed through unclamped,
    /// and an idle output can report a value above <see cref="int.MaxValue"/>. A live OBS 32.2.2
    /// sent 2586032160 for an inactive virtual camera. As an <see cref="int"/> that made the whole
    /// <c>GetOutputList</c> response unreadable, intermittently, and only for whoever happened to
    /// have such an output installed. Treat a value over 4096 as "not meaningful", not as a size.
    /// </remarks>
    [JsonPropertyName("outputWidth")]
    [Key("outputWidth")]
    public required long OutputWidth { get; init; }

    /// <summary>
    /// Gets or initializes the height in pixels. An output that never started may report garbage. <see
    /// cref="OutputWidth"/> says why it has 64 bits.
    /// </summary>
    [JsonPropertyName("outputHeight")]
    [Key("outputHeight")]
    public required long OutputHeight { get; init; }

    /// <summary>Gets or initializes what the output can do, by the name of the <c>OBS_OUTPUT_*</c> flag.</summary>
    /// <remarks>
    /// The settings come from <c>GetOutputSettings</c>, one output at a time.
    /// </remarks>
    [JsonPropertyName("outputFlags")]
    [Key("outputFlags")]
    public IReadOnlyDictionary<string, bool>? OutputFlags { get; init; }
}
