using System.Text.Json;
using System.Text.Json.Serialization;
using MessagePack;
using ObsWebSocket.Core.Serialization;

namespace ObsWebSocket.Core.Protocol.Common;

/// <summary>An object of the protocol that keeps the fields this version of the library does not know.</summary>
public abstract partial class ObsObject
{
    /// <summary>
    /// Fields OBS sent that this type does not declare, by name. They are written back when the object is sent.
    /// </summary>
    [IgnoreMember]
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; set; }

    /// <summary>The same fields for the MessagePack formatters, which read and write them through this member.</summary>
    [JsonIgnore]
    internal MessagePackUnknownMembers? UnknownMembers
    {
        get =>
            ExtensionData is { Count: > 0 } data
                ? Convert<Dictionary<string, JsonElement>, UnknownMemberMap>(data).Members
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
            MessagePackSerializer.Serialize(value, MsgPackMessageSerializer.s_msgPackOptions),
            MsgPackMessageSerializer.s_msgPackOptions
        );
}
