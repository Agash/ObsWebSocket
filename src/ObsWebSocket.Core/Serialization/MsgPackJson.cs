using System.Buffers;
using System.Text.Json;
using MessagePack;
using SerializerFoundation;

namespace ObsWebSocket.Core.Serialization;

/// <summary>
/// Transcodes between JSON and MessagePack in the buffer being serialized, so a JSON value never
/// leaves the resolver, the buffer or the depth tracking of the message it is part of.
/// </summary>
internal static class MsgPackJson
{
    private static readonly JsonDocumentOptions _strict = new()
    {
        AllowDuplicateProperties = false,
    };

    public static void Write<TWriteBuffer>(ref TWriteBuffer buffer, JsonElement value)
        where TWriteBuffer : struct, IWriteBuffer, allows ref struct
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                buffer.WriteMapHeader(value.GetPropertyCount());
                foreach (JsonProperty property in value.EnumerateObject())
                {
                    buffer.WriteString(property.Name);
                    Write(ref buffer, property.Value);
                }

                break;
            case JsonValueKind.Array:
                buffer.WriteArrayHeader(value.GetArrayLength());
                foreach (JsonElement item in value.EnumerateArray())
                {
                    Write(ref buffer, item);
                }

                break;
            case JsonValueKind.String:
                buffer.WriteString(value.GetString());
                break;
            case JsonValueKind.Number when value.TryGetInt64(out long signed):
                buffer.WriteInt64(signed);
                break;
            case JsonValueKind.Number when value.TryGetUInt64(out ulong unsigned):
                buffer.WriteUInt64(unsigned);
                break;
            case JsonValueKind.Number:
                buffer.WriteDouble(value.GetDouble());
                break;
            case JsonValueKind.True:
                buffer.WriteBoolean(value: true);
                break;
            case JsonValueKind.False:
                buffer.WriteBoolean(value: false);
                break;
            default:
                buffer.WriteNil();
                break;
        }
    }

    public static JsonElement ReadElement<TReadBuffer>(
        ref TReadBuffer buffer,
        ref DeserializeState state
    )
        where TReadBuffer : struct, IReadBuffer, allows ref struct
    {
        ArrayBufferWriter<byte> json = new();
        Read(ref buffer, ref state, json);
        return JsonElement.Parse(json.WrittenSpan, _strict);
    }

    public static void Read<TReadBuffer>(
        ref TReadBuffer buffer,
        ref DeserializeState state,
        IBufferWriter<byte> output
    )
        where TReadBuffer : struct, IReadBuffer, allows ref struct
    {
        using Utf8JsonWriter writer = new(output);
        Read(ref buffer, ref state, writer);
    }

    private static void Read<TReadBuffer>(
        ref TReadBuffer buffer,
        ref DeserializeState state,
        Utf8JsonWriter writer
    )
        where TReadBuffer : struct, IReadBuffer, allows ref struct
    {
        if (!buffer.TryPeek(out byte code))
        {
            throw new MessagePackSerializationException("The value ends before it starts.");
        }

        switch (MessagePackCode.ToMessagePackType(code))
        {
            case MessagePackType.Map:
            {
                int count = buffer.ReadMapHeader(ref state);
                state.Enter();
                writer.WriteStartObject();
                for (int i = 0; i < count; i++)
                {
                    writer.WritePropertyName(
                        buffer.ReadString()
                            ?? throw new MessagePackSerializationException("A field has no name.")
                    );
                    Read(ref buffer, ref state, writer);
                }

                writer.WriteEndObject();
                state.Exit();
                break;
            }
            case MessagePackType.Array:
            {
                int count = buffer.ReadArrayHeader(ref state);
                state.Enter();
                writer.WriteStartArray();
                for (int i = 0; i < count; i++)
                {
                    Read(ref buffer, ref state, writer);
                }

                writer.WriteEndArray();
                state.Exit();
                break;
            }
            case MessagePackType.String:
                writer.WriteStringValue(buffer.ReadString());
                break;
            case MessagePackType.Integer when code == MessagePackCode.UInt64:
                writer.WriteNumberValue(buffer.ReadUInt64());
                break;
            case MessagePackType.Integer:
                writer.WriteNumberValue(buffer.ReadInt64());
                break;
            case MessagePackType.Float:
                writer.WriteNumberValue(buffer.ReadDouble());
                break;
            case MessagePackType.Boolean:
                writer.WriteBooleanValue(buffer.ReadBoolean());
                break;
            case MessagePackType.Nil:
                _ = buffer.TryReadNil();
                writer.WriteNullValue();
                break;
            case MessagePackType.Binary:
                writer.WriteBase64StringValue(buffer.ReadBinary());
                break;
            default:
                throw new MessagePackSerializationException(
                    $"MessagePack {MessagePackCode.ToFormatName(code)} has no JSON form."
                );
        }
    }
}
