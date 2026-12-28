using System.Diagnostics.CodeAnalysis;
using System.Net.WebSockets;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using MessagePack;
using ObsWebSocket.Core.Serialization;

namespace ObsWebSocket.Core.Wire;

/// <summary>The protocol as MessagePack.</summary>
internal sealed class MessagePackWireFormat : ObsWireFormat
{
    private MessagePackWireFormat() { }

    public static MessagePackWireFormat Instance { get; } = new();

    /// <summary>Gets the formatters of this library before the ones of MessagePack that need no reflection.</summary>
    public static MessagePackFormatterFactory Formatters { get; } =
        MessagePackFormatterFactory.Combine(
            MsgPackFormatterFactory.Instance,
            MessagePackFormatterFactory.DefaultAot
        );

    /// <summary>
    /// Gets the options every value is read and written with. OBS sends null for fields the protocol declares as
    /// always present, so the nullable annotations are not enforced.
    /// </summary>
    public static MessagePackSerializerOptions Options { get; } =
        new(new MessagePackFormatterResolver(Formatters) { ValidateNullableAnnotations = false });

    public override string SubProtocol => "obswebsocket.msgpack";

    public override WebSocketMessageType MessageType => WebSocketMessageType.Binary;

    [SuppressMessage(
        "StyleCop.CSharp.ReadabilityRules",
        "SA1129:Do not use default value type constructor",
        Justification = "The constructor rents the buffer."
    )]
    public override ReadOnlyMemory<byte> Write(ClientMessage message)
    {
        MessagePackWriter writer = new();
        try
        {
            writer.WriteMapHeader(2);
            writer.WriteString("op");
            writer.WriteInt32((int)message.OpCode);
            writer.WriteString("d");
            WriteFields(ref writer, message);
            return writer.ToArray();
        }
        finally
        {
            writer.Dispose();
        }
    }

    public override T? Read<T>(ReadOnlyMemory<byte> raw)
        where T : class => MessagePackSerializer.Deserialize<T>(raw.Span, Options);

    public override T? Read<T>(ReadOnlyMemory<byte> raw, JsonTypeInfo<T> typeInfo)
        where T : default => ToJson(raw).Deserialize(typeInfo);

    public override JsonElement ToJson(ReadOnlyMemory<byte> raw) =>
        MessagePackSerializer.Deserialize<JsonElement>(raw.Span, Options);

    public override bool IsNull(ReadOnlyMemory<byte> raw) => raw.Span[0] == MessagePackCode.Nil;

    public override bool HasAnyField(ReadOnlyMemory<byte> raw, string[] names)
    {
        using MessagePackReader reader = new(raw);
        if (reader.NextMessagePackType != MessagePackType.Map)
        {
            return true;
        }

        int count = reader.ReadMapHeader();
        for (int field = 0; field < count; field++)
        {
            if (names.Contains(reader.ReadString()))
            {
                return true;
            }

            reader.Skip();
        }

        return count == 0;
    }

    protected override string? ReadString(ReadOnlyMemory<byte> raw)
    {
        using MessagePackReader reader = new(raw);
        return reader.ReadString();
    }

    protected override int ReadInt32(ReadOnlyMemory<byte> raw)
    {
        using MessagePackReader reader = new(raw);
        return reader.ReadInt32();
    }

    protected override void ReadFields(
        ReadOnlyMemory<byte> raw,
        ReadOnlySpan<byte[]> names,
        Span<ReadOnlyMemory<byte>> values
    )
    {
        using MessagePackReader reader = new(raw);
        int count = reader.ReadMapHeader();
        Span<byte> name = stackalloc byte[32];
        for (int field = 0; field < count; field++)
        {
            int length = reader.ReadStringHeader();
            int index = -1;
            if (length <= name.Length)
            {
                reader.ReadRaw(name[..length]);
                index = IndexOf(names, name[..length]);
            }
            else
            {
                _ = reader.ReadRaw(length);
            }

            int start = (int)reader.BytesConsumed;
            reader.Skip();
            if (index < 0)
            {
                continue;
            }

            if (!values[index].IsEmpty)
            {
                throw new MessagePackSerializationException("A field is there twice.");
            }

            values[index] = raw[start..(int)reader.BytesConsumed];
        }
    }

    protected override IReadOnlyList<ReadOnlyMemory<byte>> ReadItems(ReadOnlyMemory<byte> raw)
    {
        using MessagePackReader reader = new(raw);
        int count = reader.ReadArrayHeader();
        List<ReadOnlyMemory<byte>> items = [];
        for (int item = 0; item < count; item++)
        {
            int start = (int)reader.BytesConsumed;
            reader.Skip();
            items.Add(raw[start..(int)reader.BytesConsumed]);
        }

        return items;
    }

    private static void WriteFields(ref MessagePackWriter writer, ClientMessage message)
    {
        switch (message)
        {
            case IdentifyMessage identify:
                writer.WriteMapHeader(identify.Authentication is null ? 2 : 3);
                writer.WriteString("rpcVersion");
                writer.WriteInt32(identify.RpcVersion);
                if (identify.Authentication is { } authentication)
                {
                    writer.WriteString("authentication");
                    writer.WriteString(authentication);
                }

                writer.WriteString("eventSubscriptions");
                writer.WriteUInt32((uint)identify.EventSubscriptions);
                break;
            case ReidentifyMessage { EventSubscriptions: { } subscriptions }:
                writer.WriteMapHeader(1);
                writer.WriteString("eventSubscriptions");
                writer.WriteUInt32((uint)subscriptions);
                break;
            case ReidentifyMessage:
                writer.WriteMapHeader(0);
                break;
            case RequestMessage request:
                WriteRequest(ref writer, request);
                break;
            case BatchMessage batch:
                WriteBatch(ref writer, batch);
                break;
        }
    }

    private static void WriteRequest(ref MessagePackWriter writer, RequestMessage request)
    {
        writer.WriteMapHeader(request.Request.Data is null ? 2 : 3);
        writer.WriteString("requestType");
        writer.WriteString(request.Request.RequestType);
        writer.WriteString("requestId");
        writer.WriteString(request.RequestId);
        if (request.Request.Data is { } data)
        {
            writer.WriteString("requestData");
            data.Write(ref writer);
        }
    }

    private static void WriteBatch(ref MessagePackWriter writer, BatchMessage batch)
    {
        writer.WriteMapHeader(
            2 + (batch.HaltOnFailure is null ? 0 : 1) + (batch.ExecutionType is null ? 0 : 1)
        );
        writer.WriteString("requestId");
        writer.WriteString(batch.BatchId);
        if (batch.HaltOnFailure is { } halt)
        {
            writer.WriteString("haltOnFailure");
            writer.WriteBoolean(halt);
        }

        if (batch.ExecutionType is { } executionType)
        {
            writer.WriteString("executionType");
            writer.WriteInt32((int)executionType);
        }

        writer.WriteString("requests");
        writer.WriteArrayHeader(batch.Requests.Count);
        foreach (RequestMessage request in batch.Requests)
        {
            WriteRequest(ref writer, request);
        }
    }
}
