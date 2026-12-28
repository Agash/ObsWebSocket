using System.Text.Json;
using MessagePack;

namespace ObsWebSocket.Core.Serialization;

/// <summary>Reads and writes a <see cref="JsonElement"/> that may be absent, as nil.</summary>
internal sealed partial class NullableJsonElementFormatter<TWriteBuffer, TReadBuffer>
    : IMessagePackFormatter<TWriteBuffer, TReadBuffer, JsonElement?>
{
    public void Initialize(MessagePackFormatterResolver resolver) { }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, JsonElement? value)
    {
        if (value is not { } element)
        {
            buffer.WriteNil();
            return;
        }

        MsgPackJson.Write(ref buffer, element);
    }

    public void Deserialize(
        ref TReadBuffer buffer,
        ref DeserializeState state,
        ref JsonElement? value
    ) => value = buffer.TryReadNil() ? null : MsgPackJson.ReadElement(ref buffer, ref state);
}
