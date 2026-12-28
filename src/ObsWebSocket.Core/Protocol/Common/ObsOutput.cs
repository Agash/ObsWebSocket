using System.Text.Json.Serialization;
using MessagePack;

namespace ObsWebSocket.Core.Protocol.Common;

/// <summary>An output, as <c>GetOutputList</c> returns it.</summary>
[MessagePackObject(AllowPrivate = true, OmitWritingMembers = OmitWritingMembersPolicy.Null)]
public sealed partial class ObsOutput : ObsObject
{
    /// <summary>Output name.</summary>
    [JsonPropertyName("outputName")]
    [Key("outputName")]
    public required string OutputName { get; init; }

    /// <summary>Output kind.</summary>
    [JsonPropertyName("outputKind")]
    [Key("outputKind")]
    public required string OutputKind { get; init; }

    /// <summary>Whether the output is active.</summary>
    [JsonPropertyName("outputActive")]
    [Key("outputActive")]
    public required bool OutputActive { get; init; }

    /// <summary>Output width in pixels, which an output that has never started may report as garbage.</summary>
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
    /// Output height in pixels, which an output that has never started may report as garbage. See
    /// <see cref="OutputWidth"/> for why this is 64 bits wide.
    /// </summary>
    [JsonPropertyName("outputHeight")]
    [Key("outputHeight")]
    public required long OutputHeight { get; init; }

    /// <summary>Capability flags for the output, keyed by <c>OBS_OUTPUT_*</c> name.</summary>
    /// <remarks>
    /// The settings come from <c>GetOutputSettings</c>, one output at a time.
    /// </remarks>
    [JsonPropertyName("outputFlags")]
    [Key("outputFlags")]
    public Dictionary<string, bool>? OutputFlags { get; init; }
}
