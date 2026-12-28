using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ObsWebSocket.Core.Connection;

namespace ObsWebSocket.Tests.Fakes;

/// <summary>
/// An OBS that answers on the wire, in memory. It speaks the format the client
/// asks for, so a test drives the real handshake, receive loop and request correlation without
/// a running OBS.
/// </summary>
/// <remarks>
/// Requests are answered by handlers registered with <see cref="OnRequest"/>; anything else gets
/// an empty success. A handler is free to raise events before it returns, which is how the helpers
/// that send a request and then wait for an event are exercised.
/// </remarks>
internal sealed class FakeObsServer : IObsConnector
{
    private readonly Dictionary<string, Func<JsonElement?, RequestOutcome>> _handlers =
    [
        with(StringComparer.Ordinal),
    ];
    private readonly List<string> _requests = [];
    private readonly List<Uri> _connectedTo = [];
    private readonly List<Uri> _refusedTo = [];
    private readonly Lock _gate = new();
    private readonly List<(int OpCode, JsonElement Data)> _messages = [];

    /// <summary>Gets or initializes the password the identify payload has to authenticate against, if any.</summary>
    public string? Password { get; init; }

    /// <summary>
    /// Gets or initializes the close code sent instead of Identified, when the handshake is meant to fail.
    /// </summary>
    public int? RejectIdentifyWith { get; init; }

    /// <summary>Gets or sets a value indicating whether a re-identify stays unanswered, as a stalled OBS would.</summary>
    public bool IgnoreReidentify { get; set; }

    /// <summary>Gets or sets a value indicating whether requests without a handler are refused.</summary>
    public bool RefuseRequests { get; set; }

    /// <summary>Gets or sets a value indicating whether batches stay unanswered.</summary>
    public bool IgnoreBatches { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the results of a batch come out of order, as OBS does under parallel execution.
    /// </summary>
    public bool ShuffleBatches { get; set; }

    /// <summary>Gets or sets a value indicating whether connections are refused, as when OBS is not running.</summary>
    public bool RefuseConnections { get; set; }

    /// <summary>Gets the endpoints a connection was refused to, in order.</summary>
    public IReadOnlyList<Uri> RefusedTo
    {
        get
        {
            using (_gate.EnterScope())
            {
                return [.. _refusedTo];
            }
        }
    }

    /// <summary>Gets the endpoints connected to, in order.</summary>
    public IReadOnlyList<Uri> ConnectedTo
    {
        get
        {
            using (_gate.EnterScope())
            {
                return [.. _connectedTo];
            }
        }
    }

    /// <summary>Gets the request types received, in order.</summary>
    public IReadOnlyList<string> Requests
    {
        get
        {
            using (_gate.EnterScope())
            {
                return [.. _requests];
            }
        }
    }

    /// <summary>Gets what arrived, in order: the kind of message and its content.</summary>
    public IReadOnlyList<(int OpCode, JsonElement Data)> Messages
    {
        get
        {
            using (_gate.EnterScope())
            {
                return [.. _messages];
            }
        }
    }

    /// <summary>The data of the last request of a type.</summary>
    public JsonElement DataOf(string requestType) =>
        Messages
            .Last(m =>
                m.OpCode == 6 && m.Data.GetProperty("requestType").GetString() == requestType
            )
            .Data.GetProperty("requestData");

    /// <summary>Gets the connection of now, or the last one.</summary>
    public FakeObsSocket Socket { get; private set; } = new("obswebsocket.json", _ => { });

    /// <summary>
    /// Gets or sets a value indicating whether a connection is accepted and then nothing is said, as something else than OBS would.
    /// </summary>
    public bool StaySilent { get; set; }

    /// <summary>Answers <paramref name="requestType"/> with <paramref name="handler"/>.</summary>
    /// <param name="requestType">The OBS request type to answer.</param>
    /// <param name="handler">Reads the request data and returns the response.</param>
    public FakeObsServer OnRequest(string requestType, Func<JsonElement?, RequestOutcome> handler)
    {
        using (_gate.EnterScope())
        {
            _handlers[requestType] = handler;
        }

        return this;
    }

    /// <summary>Answers <paramref name="requestType"/> with a fixed success payload.</summary>
    /// <param name="requestType">The OBS request type to answer.</param>
    /// <param name="responseJson">The <c>responseData</c> object, as JSON.</param>
    public FakeObsServer Returns(string requestType, string responseJson) =>
        OnRequest(requestType, _ => RequestOutcome.Success(responseJson));

    /// <summary>Answers <paramref name="requestType"/> with a failure status.</summary>
    /// <param name="requestType">The OBS request type to answer.</param>
    /// <param name="code">The request status code OBS would report.</param>
    public FakeObsServer Fails(string requestType, int code) =>
        OnRequest(requestType, _ => RequestOutcome.Failure(code));

    /// <summary>Pushes a frame to the client exactly as written.</summary>
    /// <param name="message">The frame body.</param>
    public void PushRaw(string message) => Push(message);

    /// <summary>Pushes an event to the client.</summary>
    /// <param name="eventType">The OBS event type.</param>
    /// <param name="eventDataJson">The <c>eventData</c> object, as JSON.</param>
    public void RaiseEvent(string eventType, string eventDataJson = "{}") =>
        Push(
            "{\"op\":5,\"d\":{\"eventType\":\""
                + eventType
                + "\",\"eventIntent\":0,\"eventData\":"
                + eventDataJson
                + "}}"
        );

    /// <summary>Closes the connection from the server side.</summary>
    /// <param name="code">The close code to report.</param>
    /// <param name="description">The close reason to report.</param>
    public void CloseFromServer(int code, string description = "closed by the server") =>
        Socket.CloseFromServer((WebSocketCloseStatus)code, description);

    /// <inheritdoc/>
    public Task<WebSocket> ConnectAsync(
        Uri serverUri,
        string subProtocol,
        CancellationToken cancellationToken
    )
    {
        using (_gate.EnterScope())
        {
            (RefuseConnections ? _refusedTo : _connectedTo).Add(serverUri);
        }

        if (RefuseConnections)
        {
            throw new WebSocketException(WebSocketError.Faulted, "Connection refused.");
        }

        Socket = new FakeObsSocket(subProtocol, Receive);
        if (!StaySilent)
        {
            string authentication = Password is null
                ? string.Empty
                : ""","authentication":{"challenge":"challenge","salt":"salt"}""";
            Push(
                $$$"""{"op":0,"d":{"obsWebSocketVersion":"5.7.0","rpcVersion":1{{{authentication}}}}}"""
            );
        }

        return Task.FromResult<WebSocket>(Socket);
    }

    private void Receive(string message)
    {
        var root = JsonElement.Parse(message);
        int op = root.GetProperty("op").GetInt32();
        JsonElement data = root.GetProperty("d");
        using (_gate.EnterScope())
        {
            _messages.Add((op, data));
        }

        switch (op)
        {
            case 1 when RejectIdentifyWith is { } rejection:
                CloseFromServer(rejection, "Authentication failed.");
                break;

            case 1 when Password is not null && !IsAuthentic(data):
                CloseFromServer(4009, "Authentication failed.");
                break;

            case 3 when IgnoreReidentify:
                break;

            case 1
            or 3: // Identify and Reidentify
                Push("""{"op":2,"d":{"negotiatedRpcVersion":1}}""");
                break;

            case 6:
                Respond(data);
                break;

            case 8 when IgnoreBatches:
                break;

            case 8:
                RespondToBatch(data);
                break;

            default:
                break;
        }
    }

    private bool IsAuthentic(JsonElement identify) =>
        identify.TryGetProperty("authentication", out JsonElement answer)
        && answer.GetString() == Hash(Hash(Password + "salt") + "challenge");

    private static string Hash(string text) =>
        Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    private void Respond(JsonElement data)
    {
        string requestType = data.GetProperty("requestType").GetString()!;
        string requestId = data.GetProperty("requestId").GetString()!;
        // Cloned: the document this element points into is gone by the time a handler reads it.
        JsonElement? requestData = data.TryGetProperty("requestData", out JsonElement payload)
            ? payload.Clone()
            : null;

        Func<JsonElement?, RequestOutcome>? handler;
        using (_gate.EnterScope())
        {
            _requests.Add(requestType);
            _ = _handlers.TryGetValue(requestType, out handler);
        }

        RequestOutcome outcome = handler?.Invoke(requestData)
            ?? (RefuseRequests ? RequestOutcome.Failure(600) : RequestOutcome.Success("{}"));
        if (outcome == RequestOutcome.NoReply)
        {
            return;
        }

        Push($$"""{"op":7,"d":{{Result(requestType, requestId, outcome)}}}""");
    }

    private void RespondToBatch(JsonElement data)
    {
        string batchId = data.GetProperty("requestId").GetString()!;
        List<string> results = [];

        foreach (JsonElement item in data.GetProperty("requests").EnumerateArray())
        {
            string requestType = item.GetProperty("requestType").GetString()!;
            string requestId = item.TryGetProperty("requestId", out JsonElement id)
                ? id.GetString()!
                : batchId;
            JsonElement? requestData = item.TryGetProperty("requestData", out JsonElement payload)
                ? payload.Clone()
                : null;

            Func<JsonElement?, RequestOutcome>? handler;
            using (_gate.EnterScope())
            {
                _requests.Add(requestType);
                _ = _handlers.TryGetValue(requestType, out handler);
            }

            RequestOutcome outcome = handler?.Invoke(requestData)
                ?? (RefuseRequests ? RequestOutcome.Failure(600) : RequestOutcome.Success("{}"));
            results.Add(Result(requestType, requestId, outcome));
            if (
                outcome.Code != 100
                && data.TryGetProperty("haltOnFailure", out JsonElement halt)
                && halt.GetBoolean()
            )
            {
                break;
            }
        }

        if (ShuffleBatches)
        {
            results.Reverse();
        }

        Push(
            "{\"op\":9,\"d\":{\"requestId\":\""
                + batchId
                + "\",\"results\":["
                + string.Join(",", results)
                + "]}}"
        );
    }

    private static string Result(string requestType, string requestId, RequestOutcome outcome)
    {
        string status =
            $$"""{"result":{{(outcome.Code == 100 ? "true" : "false")}},"code":{{outcome.Code}}}""";
        string responseData = outcome.ResponseJson is null
            ? ""
            : $""","responseData":{outcome.ResponseJson}""";

        return $$"""{"requestType":"{{requestType}}","requestId":"{{requestId}}","requestStatus":{{status}}{{responseData}}}""";
    }

    private void Push(string message) => Socket.Push(message);

    /// <summary>What the server answers one request with.</summary>
    /// <param name="Code">The OBS request status code.</param>
    /// <param name="ResponseJson">The response data as JSON, or null for none.</param>
    internal readonly record struct RequestOutcome(int Code, string? ResponseJson)
    {
        /// <summary>A successful response carrying <paramref name="responseJson"/>.</summary>
        /// <param name="responseJson">The response data as JSON.</param>
        public static RequestOutcome Success(string? responseJson = "{}") => new(100, responseJson);

        /// <summary>Gets the outcome without any response, as when OBS goes quiet mid-request.</summary>
        public static RequestOutcome NoReply { get; } = new(0, ResponseJson: null);

        /// <summary>A failed response carrying <paramref name="code"/>.</summary>
        /// <param name="code">The OBS request status code.</param>
        public static RequestOutcome Failure(int code) => new(code, ResponseJson: null);
    }
}
