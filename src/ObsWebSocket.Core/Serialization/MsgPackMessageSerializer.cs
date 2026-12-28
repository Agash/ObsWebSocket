using System.Text.Json.Serialization.Metadata;
using MessagePack;
using Microsoft.Extensions.Logging;
using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Core.Protocol.Generated;

namespace ObsWebSocket.Core.Serialization;

/// <summary>
/// Serializes and deserializes WebSocket messages using MessagePack-CSharp.
/// </summary>
/// <param name="logger">The logger instance.</param>
public class MsgPackMessageSerializer(ILogger<MsgPackMessageSerializer> logger)
    : IWebSocketMessageSerializer
{
    private readonly ILogger _logger = logger;

    // The AOT chain serves only what the source generator built, so the library behaves the same
    // trimmed as on the JIT.
    internal static readonly MessagePackFormatterFactory s_formatters =
        MessagePackFormatterFactory.Combine(
            MsgPackFormatterFactory.Instance,
            MessagePackFormatterFactory.DefaultAot
        );

    // Nullable annotations are not enforced on read, as on the JSON transport
    // (RespectNullableAnnotations is off there): OBS sends nil for fields its protocol definition
    // does not mark optional, and one such field must not lose the whole message.
    internal static readonly MessagePackSerializerOptions s_msgPackOptions = new(
        new MessagePackFormatterResolver(s_formatters) { ValidateNullableAnnotations = false }
    );

    /// <inheritdoc/>
    public string ProtocolSubProtocol => "obswebsocket.msgpack";

    /// <inheritdoc/>
    public Task<byte[]> SerializeAsync<T>(
        OutgoingMessage<T> message,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(message);
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            byte[] serializedData = SerializeOutgoingEnvelope(message);
            return Task.FromResult(serializedData);
        }
        catch (MessagePackSerializationException ex)
        {
            _logger.LogMessagepackSerializationFailedForMessageWithOpcode(ex, message.Op);
            throw new ObsWebSocketSerializationException("MessagePack serialization error", ex);
        }
        catch (Exception ex)
        {
            _logger.LogUnexpectedErrorDuringMessagepackSerializationForOpcode(ex, message.Op);
            throw new ObsWebSocketSerializationException("Unexpected serialization error", ex);
        }
    }

    /// <inheritdoc/>
    public async Task<object?> DeserializeAsync(
        Stream messageStream,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(messageStream);
        if (!messageStream.CanRead)
        {
            throw new ArgumentException("Stream must be readable.", nameof(messageStream));
        }

        // No Length check: a Stream need not be seekable, and this is copied out in full anyway.
        await using MemoryStream buffer = new();
        await messageStream.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
        return await DeserializeAsync(buffer.ToArray(), cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public ValueTask<object?> DeserializeAsync(
        ReadOnlyMemory<byte> message,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (message.IsEmpty)
        {
            _logger.LogAttemptedToDeserializeAnEmptyMessageStream();
            return ValueTask.FromResult<object?>(null);
        }

        try
        {
            // MessagePack reads from memory, so no stream round trip is needed.
            IncomingMessage<ReadOnlyMemory<byte>> envelope = DeserializeIncomingEnvelope(message);

            if (_logger.IsEnabled(LogLevel.Trace))
            {
                _logger.LogDeserializedMessagepackMessageOp(envelope.Op);
            }

            return ValueTask.FromResult<object?>(envelope);
        }
        catch (MessagePackSerializationException ex)
        {
            _logger.LogMessagepackDeserializationFailed(ex);
            return ValueTask.FromResult<object?>(null);
        }
        catch (Exception ex)
        {
            _logger.LogFailedToDeserializeMessageFromStream(ex);
            return ValueTask.FromResult<object?>(null);
        }
    }

    /// <inheritdoc/>
    /// <remarks>MessagePack resolves its own contracts, so <paramref name="typeInfo"/> is unused.</remarks>
    public TPayload? DeserializePayload<TPayload>(
        object? rawPayloadData,
        JsonTypeInfo<TPayload>? typeInfo = null
    )
        where TPayload : class => DeserializePayloadCore<TPayload>(rawPayloadData);

    /// <inheritdoc/>
    public bool TryDeserializePayload<TPayload>(object? rawPayloadData, out TPayload? payload)
        where TPayload : class
    {
        try
        {
            payload = DeserializePayloadCore<TPayload>(rawPayloadData);
            return payload is not null;
        }
        catch (ObsWebSocketSerializationException ex)
        {
            _logger.LogMessagepackFailedToDeserializePayloadObjectTo(
                ex,
                typeof(TPayload).Name,
                rawPayloadData?.GetType().Name ?? "null"
            );
            payload = default;
            return false;
        }
    }

    private TPayload? DeserializePayloadCore<TPayload>(object? rawPayloadData)
        where TPayload : class
    {
        if (rawPayloadData is not ReadOnlyMemory<byte> raw)
        {
            return default;
        }

        try
        {
            if (typeof(TPayload) == typeof(EventPayloadBase<object>))
            {
                return (TPayload)(object)DeserializeEventPayloadBase(raw);
            }

            if (typeof(TPayload) == typeof(RequestResponsePayload<object>))
            {
                return (TPayload)(object)DeserializeRequestResponsePayload(raw);
            }

            return typeof(TPayload) == typeof(RequestBatchResponsePayload<object>)
                ? (TPayload)(object)DeserializeRequestBatchResponsePayload(raw)
                : MessagePackSerializer.Deserialize<TPayload>(raw.Span, s_msgPackOptions);
        }
        catch (Exception ex) when (ex is not ObsWebSocketSerializationException)
        {
            throw new ObsWebSocketSerializationException(FailureMessage<TPayload>(raw), ex);
        }
    }

    /// <inheritdoc/>
    /// <remarks>MessagePack resolves its own contracts, so <paramref name="typeInfo"/> is unused.</remarks>
    public TPayload? DeserializeValuePayload<TPayload>(
        object? rawPayloadData,
        JsonTypeInfo<TPayload>? typeInfo = null
    )
        where TPayload : struct => DeserializeValuePayloadCore<TPayload>(rawPayloadData);

    /// <inheritdoc/>
    public bool TryDeserializeValuePayload<TPayload>(object? rawPayloadData, out TPayload? payload)
        where TPayload : struct
    {
        try
        {
            payload = DeserializeValuePayloadCore<TPayload>(rawPayloadData);
            return payload.HasValue;
        }
        catch (ObsWebSocketSerializationException ex)
        {
            _logger.LogMessagepackFailedToDeserializePayloadObjectTo2(
                ex,
                typeof(TPayload).Name,
                rawPayloadData?.GetType().Name ?? "null"
            );
            payload = default;
            return false;
        }
    }

    private TPayload? DeserializeValuePayloadCore<TPayload>(object? rawPayloadData)
        where TPayload : struct
    {
        if (rawPayloadData is not ReadOnlyMemory<byte> raw)
        {
            return default;
        }

        try
        {
            return MessagePackSerializer.Deserialize<TPayload>(raw.Span, s_msgPackOptions);
        }
        catch (Exception ex) when (ex is not ObsWebSocketSerializationException)
        {
            throw new ObsWebSocketSerializationException(FailureMessage<TPayload>(raw), ex);
        }
    }

    /// <summary>
    /// Builds the message for a payload that could not be read. MessagePack is binary, so the
    /// byte count is the useful detail; a hex dump of a scene list would not be.
    /// </summary>
    private static string FailureMessage<TPayload>(ReadOnlyMemory<byte> raw) =>
        $"Failed to deserialize the payload as '{typeof(TPayload).Name}' "
        + $"from {raw.Length} byte(s) of MessagePack.";

    private static IncomingMessage<ReadOnlyMemory<byte>> DeserializeIncomingEnvelope(
        ReadOnlyMemory<byte> payload
    )
    {
        using MessagePackReader reader = new(payload);
        int count = reader.ReadMapHeader();
        WebSocketOpCode op = default;
        ReadOnlyMemory<byte> data = default;

        for (int i = 0; i < count; i++)
        {
            string? key = reader.ReadString();
            if (key == "op")
            {
                op = (WebSocketOpCode)reader.ReadInt32();
                continue;
            }

            if (key == "d")
            {
                data = reader.ReadRaw();
                continue;
            }

            reader.Skip();
        }

        return new IncomingMessage<ReadOnlyMemory<byte>>(op, data);
    }

    private static byte[] SerializeOutgoingEnvelope<T>(OutgoingMessage<T> message)
    {
        MessagePackWriter writer = new();
        try
        {
            return SerializeOutgoingEnvelope(ref writer, message);
        }
        finally
        {
            writer.Dispose();
        }
    }

    private static byte[] SerializeOutgoingEnvelope<T>(
        ref MessagePackWriter writer,
        OutgoingMessage<T> message
    )
    {
        writer.WriteMapHeader(2);
        writer.WriteString("op");
        writer.WriteInt32((int)message.Op);
        writer.WriteString("d");
        if (message.D is RequestBatchPayload batchPayload)
        {
            SerializeRequestBatchPayload(ref writer, batchPayload);
        }
        else
        {
            writer.Serialize(message.D, s_msgPackOptions);
        }

        return writer.ToArray();
    }

    private static EventPayloadBase<object> DeserializeEventPayloadBase(ReadOnlyMemory<byte> raw)
    {
        using MessagePackReader reader = new(raw);
        int count = reader.ReadMapHeader();

        string? eventType = null;
        int eventIntent = 0;
        object? eventData = null;

        for (int i = 0; i < count; i++)
        {
            string? key = reader.ReadString();
            switch (key)
            {
                case "eventType":
                    eventType = reader.ReadString();
                    break;
                case "eventIntent":
                    eventIntent = reader.ReadInt32();
                    break;
                case "eventData":
                    eventData = (ReadOnlyMemory<byte>)reader.ReadRaw();
                    break;
                default:
                    reader.Skip();
                    break;
            }
        }

        return new EventPayloadBase<object>(eventType ?? string.Empty, eventIntent, eventData);
    }

    private static RequestBatchResponsePayload<object> DeserializeRequestBatchResponsePayload(
        ReadOnlyMemory<byte> raw
    )
    {
        using MessagePackReader reader = new(raw);
        int count = reader.ReadMapHeader();

        string? requestId = null;
        List<RequestResponsePayload<object>> results = [];

        for (int i = 0; i < count; i++)
        {
            string? key = reader.ReadString();
            switch (key)
            {
                case "requestId":
                    requestId = reader.ReadString();
                    break;
                case "results":
                {
                    int resultCount = reader.ReadArrayHeader();
                    for (int r = 0; r < resultCount; r++)
                    {
                        // Each result is sliced out and parsed on its own reader. Reading them
                        // from the shared reader let one result's payload slice run on into the
                        // next, which paired every response with the following request.
                        results.Add(DeserializeRequestResponsePayload(reader.ReadRaw()));
                    }

                    break;
                }
                default:
                    reader.Skip();
                    break;
            }
        }

        return new RequestBatchResponsePayload<object>(requestId ?? string.Empty, results);
    }

    private static void SerializeRequestBatchPayload(
        ref MessagePackWriter writer,
        RequestBatchPayload payload
    )
    {
        writer.WriteMapHeader(4);
        writer.WriteString("requestId");
        writer.WriteString(payload.RequestId);
        writer.WriteString("haltOnFailure");
        if (payload.HaltOnFailure.HasValue)
        {
            writer.WriteBoolean(payload.HaltOnFailure.Value);
        }
        else
        {
            writer.WriteNil();
        }

        writer.WriteString("executionType");
        if (payload.ExecutionType.HasValue)
        {
            writer.WriteInt32((int)payload.ExecutionType.Value);
        }
        else
        {
            writer.WriteNil();
        }

        writer.WriteString("requests");
        writer.WriteArrayHeader(payload.Requests.Count);
        foreach (RequestPayload request in payload.Requests)
        {
            SerializeRequestPayload(ref writer, request);
        }
    }

    private static void SerializeRequestPayload(
        ref MessagePackWriter writer,
        RequestPayload request
    )
    {
        writer.WriteMapHeader(3);
        writer.WriteString("requestType");
        writer.WriteString(request.RequestType);
        writer.WriteString("requestId");
        writer.WriteString(request.RequestId);
        writer.WriteString("requestData");
        if (request.RequestData.HasValue)
        {
            writer.Serialize(request.RequestData.Value, s_msgPackOptions);
        }
        else
        {
            writer.WriteNil();
        }
    }

    private static RequestResponsePayload<object> DeserializeRequestResponsePayload(
        ReadOnlyMemory<byte> raw
    )
    {
        using MessagePackReader reader = new(raw);
        int count = reader.ReadMapHeader();

        string? requestType = null;
        string? requestId = null;
        Protocol.RequestStatus requestStatus = new(false, 0, "Missing requestStatus");
        object? responseData = null;

        for (int i = 0; i < count; i++)
        {
            string? key = reader.ReadString();
            switch (key)
            {
                case "requestType":
                    requestType = reader.ReadString();
                    break;
                case "requestId":
                    requestId = reader.ReadString();
                    break;
                case "requestStatus":
                    requestStatus = reader.Deserialize<Protocol.RequestStatus>(s_msgPackOptions);
                    break;
                case "responseData":
                    responseData = (ReadOnlyMemory<byte>)reader.ReadRaw();
                    break;
                default:
                    reader.Skip();
                    break;
            }
        }

        return new RequestResponsePayload<object>(
            requestType ?? string.Empty,
            requestId ?? string.Empty,
            requestStatus,
            responseData
        );
    }
}
