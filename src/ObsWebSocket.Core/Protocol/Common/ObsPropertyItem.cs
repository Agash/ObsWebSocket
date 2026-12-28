using System.Text.Json;
using System.Text.Json.Serialization;
using MessagePack;

namespace ObsWebSocket.Core.Protocol.Common;

/// <summary>A choice of an input property that is a list.</summary>
[MessagePackObject(AllowPrivate = true, OmitWritingMembers = OmitWritingMembersPolicy.Null)]
public sealed partial class ObsPropertyItem : ObsObject
{
    /// <summary>Item name.</summary>
    [JsonPropertyName("itemName")]
    [Key("itemName")]
    public string? ItemName { get; init; }

    /// <summary>Item value (can be any JSON type).</summary>
    [JsonPropertyName("itemValue")]
    [Key("itemValue")]
    public JsonElement? ItemValue { get; init; }

    /// <summary>Whether the item is enabled.</summary>
    [JsonPropertyName("itemEnabled")]
    [Key("itemEnabled")]
    public bool? ItemEnabled { get; init; }
}
