using System.Text.Json;
using MessagePack;

namespace ObsWebSocket.Core.Serialization;

/// <summary>Reads and writes a <see cref="JsonElement"/> as the MessagePack value it stands for.</summary>
internal sealed partial class JsonElementFormatter<TWriteBuffer, TReadBuffer>
    : IMessagePackFormatter<TWriteBuffer, TReadBuffer, JsonElement>
{
    public void Initialize(MessagePackFormatterResolver resolver) { }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, JsonElement value) =>
        MsgPackJson.Write(ref buffer, value);

    public void Deserialize(
        ref TReadBuffer buffer,
        ref DeserializeState state,
        ref JsonElement value
    )
    {
        if (buffer.TryReadNil())
        {
            value = default;
            return;
        }

        value = MsgPackJson.ReadElement(ref buffer, ref state);
    }
}
