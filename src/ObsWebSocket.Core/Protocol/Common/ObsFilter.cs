using System.Text.Json;
using System.Text.Json.Serialization;
using MessagePack;

namespace ObsWebSocket.Core.Protocol.Common;

/// <summary>A filter of a source, as the lists of filters carry it.</summary>
[MessagePackObject(AllowPrivate = true, OmitWritingMembers = OmitWritingMembersPolicy.Null)]
public sealed partial class ObsFilter : ObsObject
{
    /// <summary>Gets or initializes the name.</summary>
    [JsonPropertyName("filterName")]
    [Key("filterName")]
    public required string FilterName { get; init; }

    /// <summary>Gets or initializes the kind.</summary>
    [JsonPropertyName("filterKind")]
    [Key("filterKind")]
    public required string FilterKind { get; init; }

    /// <summary>Gets or initializes the position among the filters of the source.</summary>
    [JsonPropertyName("filterIndex")]
    [Key("filterIndex")]
    public required int FilterIndex { get; init; }

    /// <summary>Gets or initializes a value indicating whether the filter is enabled.</summary>
    [JsonPropertyName("filterEnabled")]
    [Key("filterEnabled")]
    public required bool FilterEnabled { get; init; }

    /// <summary>Gets or initializes the settings.</summary>
    [JsonPropertyName("filterSettings")]
    [Key("filterSettings")]
    public JsonElement? FilterSettings { get; init; }
}
