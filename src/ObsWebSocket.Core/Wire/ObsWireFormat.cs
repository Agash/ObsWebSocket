using System.Net.WebSockets;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using MessagePack;
using ObsWebSocket.Core.Protocol;

namespace ObsWebSocket.Core.Wire;

/// <summary>One of the two encodings of the protocol: how messages are written and values are read.</summary>
/// <remarks>
/// A message is taken apart into slices of its own bytes. The structure of the messages is known here only; a format
/// finds the fields and reads single values.
/// </remarks>
internal closed class ObsWireFormat
{
    private static readonly byte[][] _messageFields =
    [
        [.. "op"u8],
        [.. "d"u8],
    ];
    private static readonly byte[][] _identifiedFields =
    [
        [.. "negotiatedRpcVersion"u8],
    ];
    private static readonly byte[][] _eventFields =
    [
        [.. "eventType"u8],
        [.. "eventData"u8],
    ];
    private static readonly byte[][] _batchFields =
    [
        [.. "requestId"u8],
        [.. "results"u8],
    ];
    private static readonly byte[][] _responseFields =
    [
        [.. "requestType"u8],
        [.. "requestId"u8],
        [.. "requestStatus"u8],
        [.. "responseData"u8],
    ];

    /// <summary>Gets the name the connection is opened with.</summary>
    public abstract string SubProtocol { get; }

    /// <summary>Gets the kind of WebSocket message this format is sent as.</summary>
    public abstract WebSocketMessageType MessageType { get; }

    public static ObsWireFormat Of(SerializationFormat format) =>
        format switch
        {
            SerializationFormat.Json => JsonWireFormat.Instance,
            SerializationFormat.MsgPack => MessagePackWireFormat.Instance,
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unknown format."),
        };

    /// <summary>Whether an exception says that bytes are damaged or have another shape than the type.</summary>
    public static bool IsUnreadable(Exception exception) =>
        exception
            is JsonException
                or MessagePackSerializationException
                // The types refuse null for what has to be there, which MessagePack hands them unchecked.
                or ArgumentNullException
                or InvalidOperationException
                or NotSupportedException
                or FormatException
                or OverflowException;

    /// <summary>Takes a message from OBS apart. The parts point into <paramref name="message"/>.</summary>
    /// <exception cref="ObsWebSocketSerializationException">The message is damaged.</exception>
    public ServerMessage Read(ReadOnlyMemory<byte> message)
    {
        try
        {
            Span<ReadOnlyMemory<byte>> fields = [default, default];
            ReadFields(message, _messageFields, fields);
            var opCode = (WebSocketOpCode)ReadInt32(Require(fields[0], "op"));
            return opCode switch
            {
                WebSocketOpCode.Hello => new HelloMessage(
                    Read<HelloPayload>(Require(fields[1], "d"))
                        ?? throw new JsonException("The greeting is empty.")
                ),
                WebSocketOpCode.Identified => ReadIdentified(Require(fields[1], "d")),
                WebSocketOpCode.Event => ReadEvent(Require(fields[1], "d")),
                WebSocketOpCode.RequestResponse => new ResponseMessage(
                    ReadResult(Require(fields[1], "d"))
                ),
                WebSocketOpCode.RequestBatchResponse => ReadBatch(Require(fields[1], "d")),
                _ => new UnknownMessage(opCode),
            };
        }
        catch (Exception exception) when (IsUnreadable(exception))
        {
            throw new ObsWebSocketSerializationException(
                $"Could not read a message of {message.Length} bytes: {exception.Message}",
                exception
            );
        }
    }

    /// <summary>Encodes a message to OBS.</summary>
    public abstract ReadOnlyMemory<byte> Write(ClientMessage message);

    public abstract T? Read<T>(ReadOnlyMemory<byte> raw)
        where T : class;

    public abstract T? Read<T>(ReadOnlyMemory<byte> raw, JsonTypeInfo<T> typeInfo);

    public abstract JsonElement ToJson(ReadOnlyMemory<byte> raw);

    public abstract bool IsNull(ReadOnlyMemory<byte> raw);

    /// <summary>Whether a value has one of these fields, no fields at all, or is no object.</summary>
    public abstract bool HasAnyField(ReadOnlyMemory<byte> raw, string[] names);

    protected static int IndexOf(ReadOnlySpan<byte[]> names, scoped ReadOnlySpan<byte> name)
    {
        for (int index = 0; index < names.Length; index++)
        {
            if (name.SequenceEqual(names[index]))
            {
                return index;
            }
        }

        return -1;
    }

    protected abstract string? ReadString(ReadOnlyMemory<byte> raw);

    protected abstract int ReadInt32(ReadOnlyMemory<byte> raw);

    /// <summary>Finds the values of the named fields; one that is missing keeps its empty slice.</summary>
    protected abstract void ReadFields(
        ReadOnlyMemory<byte> raw,
        ReadOnlySpan<byte[]> names,
        Span<ReadOnlyMemory<byte>> values
    );

    protected abstract IReadOnlyList<ReadOnlyMemory<byte>> ReadItems(ReadOnlyMemory<byte> raw);

    private static ReadOnlyMemory<byte> Require(ReadOnlyMemory<byte> value, string field) =>
        value.IsEmpty ? throw new JsonException($"The field '{field}' is missing.") : value;

    private IdentifiedMessage ReadIdentified(ReadOnlyMemory<byte> raw)
    {
        Span<ReadOnlyMemory<byte>> fields = [default];
        ReadFields(raw, _identifiedFields, fields);
        return new(ReadInt32(Require(fields[0], "negotiatedRpcVersion")));
    }

    private EventMessage ReadEvent(ReadOnlyMemory<byte> raw)
    {
        Span<ReadOnlyMemory<byte>> fields = [default, default];
        ReadFields(raw, _eventFields, fields);
        return new(RequireString(fields[0], "eventType"), PayloadOf(fields[1]));
    }

    private BatchResponseMessage ReadBatch(ReadOnlyMemory<byte> raw)
    {
        Span<ReadOnlyMemory<byte>> fields = [default, default];
        ReadFields(raw, _batchFields, fields);
        IReadOnlyList<ReadOnlyMemory<byte>> items =
            fields[1].IsEmpty || IsNull(fields[1]) ? [] : ReadItems(fields[1]);
        return new(RequireString(fields[0], "requestId"), [.. items.Select(ReadResult)]);
    }

    private ObsRequestResult ReadResult(ReadOnlyMemory<byte> raw)
    {
        Span<ReadOnlyMemory<byte>> fields = [default, default, default, default];
        ReadFields(raw, _responseFields, fields);

        // A request without an ID inside a batch comes back without one.
        string requestId = fields[1].IsEmpty ? string.Empty : ReadString(fields[1]) ?? string.Empty;
        return new(
            RequireString(fields[0], "requestType"),
            requestId,
            Read<RequestStatus>(Require(fields[2], "requestStatus"))
                ?? throw new JsonException("The field 'requestStatus' is empty."),
            PayloadOf(fields[3])
        );
    }

    private string RequireString(ReadOnlyMemory<byte> raw, string field) =>
        ReadString(Require(raw, field))
        ?? throw new JsonException($"The field '{field}' is empty.");

    private ObsPayload PayloadOf(ReadOnlyMemory<byte> raw) =>
        raw.IsEmpty ? ObsPayload.Empty : new(this, raw);
}
