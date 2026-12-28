using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using MessagePack;
using ObsWebSocket.Core.Wire;

namespace ObsWebSocket.Core.Protocol.Common;

/// <summary>An object of the protocol that keeps the fields this version of the library does not know.</summary>
public abstract class ObsObject
{
    /// <summary>
    /// Gets or sets the fields OBS sent that this type does not declare, by name. They are sent back with the object.
    /// </summary>
    [SuppressMessage(
        "Usage",
        "CA2227:Collection properties should be read only",
        Justification = "The serializers set it."
    )]
    [IgnoreMember]
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; set; }

    /// <summary>
    /// Gets or sets the same fields for the MessagePack formatters, which read and write them through this member.
    /// </summary>
    [JsonIgnore]
    internal MessagePackUnknownMembers? UnknownMembers
    {
        get =>
            ExtensionData is { Count: > 0 } data
                ? Convert<Dictionary<string, JsonElement>, UnknownMemberMap>(
                    new(data, StringComparer.Ordinal)
                ).Members
                : null;
        set =>
            ExtensionData = value is { Count: > 0 }
                ? Convert<UnknownMemberMap, Dictionary<string, JsonElement>>(
                    new() { Members = value }
                )
                : null;
    }

    private static TTo Convert<TFrom, TTo>(TFrom value) =>
        MessagePackSerializer.Deserialize<TTo>(
            MessagePackSerializer.Serialize(value, MessagePackWireFormat.Options),
            MessagePackWireFormat.Options
        );
}
