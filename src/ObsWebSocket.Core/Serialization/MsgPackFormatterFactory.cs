using System.Text.Json;
using MessagePack;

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
    public override object? CreateFormatter<TWriteBuffer, TReadBuffer>(Type type)
    {
        if (type == typeof(JsonElement))
        {
            return new JsonElementFormatter<TWriteBuffer, TReadBuffer>();
        }

        return type == typeof(JsonElement?)
            ? new NullableJsonElementFormatter<TWriteBuffer, TReadBuffer>()
            : null;
    }
}
