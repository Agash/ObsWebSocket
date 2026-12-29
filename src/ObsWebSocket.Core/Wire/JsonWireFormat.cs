using System.Buffers;
using System.Net.WebSockets;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using ObsWebSocket.Core.Serialization;

namespace ObsWebSocket.Core.Wire;

/// <summary>The protocol as JSON text.</summary>
internal sealed class JsonWireFormat : ObsWireFormat
{
    private static readonly JsonDocumentOptions _strict = new()
    {
        AllowDuplicateProperties = false,
    };

    private JsonWireFormat() { }

    public static JsonWireFormat Instance { get; } = new();

    public override string SubProtocol => "obswebsocket.json";

    public override WebSocketMessageType MessageType => WebSocketMessageType.Text;

    /// <summary>Gets the metadata of a type of the protocol.</summary>
    /// <exception cref="NotSupportedException">The type is not part of the protocol.</exception>
    public static JsonTypeInfo<T> TypeInfoOf<T>() =>
        // The generic lookup is .NET 11's; this one is the same on both frameworks, and gives null for a foreign type.
        ObsWebSocketJsonContext.Default.GetTypeInfo(typeof(T)) as JsonTypeInfo<T>
        ?? throw new NotSupportedException(
            $"{typeof(T).Name} is not a type of the OBS protocol. Pass its JsonTypeInfo<T> from your own JsonSerializerContext."
        );

    public override ReadOnlyMemory<byte> Write(ClientMessage message)
    {
        ArrayBufferWriter<byte> buffer = new();
        using (Utf8JsonWriter writer = new(buffer))
        {
            writer.WriteStartObject();
            writer.WriteNumber("op"u8, (int)message.OpCode);
            writer.WriteStartObject("d"u8);
            WriteFields(writer, message);
            writer.WriteEndObject();
            writer.WriteEndObject();
        }

        return buffer.WrittenMemory;
    }

    public override T? Read<T>(ReadOnlyMemory<byte> raw)
        where T : class => JsonSerializer.Deserialize(raw.Span, TypeInfoOf<T>());

    public override T? Read<T>(ReadOnlyMemory<byte> raw, JsonTypeInfo<T> typeInfo)
        where T : default => JsonSerializer.Deserialize(raw.Span, typeInfo);

    public override JsonElement ToJson(ReadOnlyMemory<byte> raw) =>
        JsonElement.Parse(raw.Span, _strict);

    public override bool IsNull(ReadOnlyMemory<byte> raw) => raw.Span.SequenceEqual("null"u8);

    public override bool HasAnyField(ReadOnlyMemory<byte> raw, string[] names)
    {
        Utf8JsonReader reader = new(raw.Span);
        if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
        {
            return true;
        }

        bool any = false;
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            any = true;
            foreach (string name in names)
            {
                if (reader.ValueTextEquals(name))
                {
                    return true;
                }
            }

            reader.Skip();
        }

        return !any;
    }

    protected override string? ReadString(ReadOnlyMemory<byte> raw)
    {
        Utf8JsonReader reader = new(raw.Span);
        _ = reader.Read();
        return reader.GetString();
    }

    protected override int ReadInt32(ReadOnlyMemory<byte> raw)
    {
        Utf8JsonReader reader = new(raw.Span);
        _ = reader.Read();
        return reader.GetInt32();
    }

    protected override void ReadFields(
        ReadOnlyMemory<byte> raw,
        ReadOnlySpan<byte[]> names,
        Span<ReadOnlyMemory<byte>> values
    )
    {
        Utf8JsonReader reader = new(raw.Span);
        if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException("Expected an object.");
        }

        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName)
        {
            int index = -1;
            for (int name = 0; name < names.Length && index < 0; name++)
            {
                index = reader.ValueTextEquals(names[name]) ? name : -1;
            }

            ReadOnlyMemory<byte> value = Slice(ref reader, raw);
            if (index < 0)
            {
                continue;
            }

            if (!values[index].IsEmpty)
            {
                throw new JsonException("A field is there twice.");
            }

            values[index] = value;
        }
    }

    protected override IReadOnlyList<ReadOnlyMemory<byte>> ReadItems(ReadOnlyMemory<byte> raw)
    {
        Utf8JsonReader reader = new(raw.Span);
        if (!reader.Read() || reader.TokenType != JsonTokenType.StartArray)
        {
            throw new JsonException("Expected an array.");
        }

        List<ReadOnlyMemory<byte>> items = [];
        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            int start = (int)reader.TokenStartIndex;
            reader.Skip();
            items.Add(raw[start..(int)reader.BytesConsumed]);
        }

        return items;
    }

    /// <summary>Moves over the value after a property name and returns its bytes.</summary>
    private static ReadOnlyMemory<byte> Slice(ref Utf8JsonReader reader, ReadOnlyMemory<byte> raw)
    {
        _ = reader.Read();
        int start = (int)reader.TokenStartIndex;
        reader.Skip();
        return raw[start..(int)reader.BytesConsumed];
    }

    private static void WriteFields(Utf8JsonWriter writer, ClientMessage message)
    {
        switch (message)
        {
            case IdentifyMessage identify:
                writer.WriteNumber("rpcVersion"u8, identify.RpcVersion);
                if (identify.Authentication is { } authentication)
                {
                    writer.WriteString("authentication"u8, authentication);
                }

                writer.WriteNumber("eventSubscriptions"u8, (uint)identify.EventSubscriptions);
                break;
            case ReidentifyMessage { EventSubscriptions: { } subscriptions }:
                writer.WriteNumber("eventSubscriptions"u8, (uint)subscriptions);
                break;
            case ReidentifyMessage:
                break;
            case RequestMessage request:
                WriteRequest(writer, request);
                break;
            case BatchMessage batch:
                WriteBatch(writer, batch);
                break;
        }
    }

    private static void WriteRequest(Utf8JsonWriter writer, RequestMessage request)
    {
        writer.WriteString("requestType"u8, request.Request.RequestType);
        writer.WriteString("requestId"u8, request.RequestId);
        if (request.Request.Data is { } data)
        {
            writer.WritePropertyName("requestData"u8);
            data.Write(writer);
        }
    }

    private static void WriteBatch(Utf8JsonWriter writer, BatchMessage batch)
    {
        writer.WriteString("requestId"u8, batch.BatchId);
        if (batch.HaltOnFailure is { } halt)
        {
            writer.WriteBoolean("haltOnFailure"u8, halt);
        }

        if (batch.ExecutionType is { } executionType)
        {
            writer.WriteNumber("executionType"u8, (int)executionType);
        }

        writer.WriteStartArray("requests"u8);
        foreach (RequestMessage request in batch.Requests)
        {
            writer.WriteStartObject();
            WriteRequest(writer, request);
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }
}
