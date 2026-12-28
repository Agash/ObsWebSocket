using System.Text.Json;
using System.Text.Json.Serialization;
using MessagePack;

namespace ObsWebSocket.Core.Protocol.Common;

/// <summary>A choice of an input property that is a list.</summary>
[MessagePackObject(AllowPrivate = true, OmitWritingMembers = OmitWritingMembersPolicy.Null)]
public sealed partial class ObsPropertyItem : ObsObject
{
    /// <summary>Gets or initializes the name.</summary>
    [JsonPropertyName("itemName")]
    [Key("itemName")]
    public string? ItemName { get; init; }

    /// <summary>Gets or initializes the value the setting takes for this item.</summary>
    [JsonPropertyName("itemValue")]
    [Key("itemValue")]
    public JsonElement? ItemValue { get; init; }

    /// <summary>Gets or initializes a value indicating whether the item is enabled.</summary>
    [JsonPropertyName("itemEnabled")]
    [Key("itemEnabled")]
    public bool? ItemEnabled { get; init; }
}
