using System.Text.Json;
using MessagePack;
using ObsWebSocket.Core.Protocol.Common;
using SerializerFoundation;

namespace ObsWebSocket.Core.Serialization;

/// <summary>
/// Serves the formatters of <see cref="JsonElement"/>, which carries the protocol's untyped fields. Every other type is
/// read and written by its generated formatter.
/// </summary>
internal sealed partial class MsgPackFormatterFactory : MessagePackFormatterFactory
{
    public static readonly MsgPackFormatterFactory Instance = new();

    private MsgPackFormatterFactory() { }

    /// <inheritdoc/>
    public override object? CreateFormatter<TWriteBuffer, TReadBuffer>(Type type) =>
        type == typeof(JsonElement) ? new JsonElementFormatter<TWriteBuffer, TReadBuffer>()
        : type == typeof(JsonElement?)
            ? new NullableJsonElementFormatter<TWriteBuffer, TReadBuffer>()
        : null;
}

/// <summary>
/// A collection the protocol hands over whole, outside any generated record, so the source
/// generator would not otherwise build its formatter for the AOT chain.
/// </summary>
[MessagePackSerializable(typeof(Dictionary<string, JsonElement>))]
[MessagePackSerializable(typeof(List<JsonElement>))]
internal sealed partial class MsgPackRoots;
