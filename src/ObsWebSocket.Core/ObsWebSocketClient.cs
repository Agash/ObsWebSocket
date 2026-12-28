using System.Diagnostics.CodeAnalysis;
using System.Net.WebSockets;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ObsWebSocket.Core.Connection;
using ObsWebSocket.Core.Events;
using ObsWebSocket.Core.Protocol.Generated;
using ObsWebSocket.Core.Requests;
using ObsWebSocket.Core.Wire;
using Polly;

namespace ObsWebSocket.Core;

/// <summary>A client of OBS Studio's WebSocket API, protocol version 5.</summary>
/// <remarks>
/// Connect with <see cref="ConnectAsync"/>, send requests through the groups such as <c>client.Scenes</c>, subscribe to
/// the events, and dispose the client at the end. Everything may be used from several threads at once. The handlers of
/// events run one after another, in the order OBS sent the events, and hold up the next message while they run.
/// </remarks>
public sealed partial class ObsWebSocketClient : IAsyncDisposable, IConnectionObserver
{
    private readonly IOptions<ObsWebSocketClientOptions> _options;
    private readonly ConnectionServices _services;
    private readonly RequestSender _requests;
    private readonly ObsEventDispatcher _events;
    private readonly Lock _gate = new();
    private volatile ConnectionLoop? _loop;
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="ObsWebSocketClient"/> class.</summary>
    /// <param name="options">Where OBS is and how to connect to it.</param>
    /// <param name="logger">The logger, or none.</param>
    public ObsWebSocketClient(
        ObsWebSocketClientOptions options,
        ILogger<ObsWebSocketClient>? logger = null
    )
        : this(Options.Create(options), logger, timeProvider: TimeProvider.System) { }

    /// <summary>Initializes a new instance of the <see cref="ObsWebSocketClient"/> class.</summary>
    /// <param name="options">Where OBS is and how to connect to it. They are read anew for every connect.</param>
    /// <param name="logger">The logger, or none.</param>
    /// <param name="connector">Opens the WebSocket. By default a network connection.</param>
    /// <param name="timeProvider">The clock of timeouts and waits. By default the system's.</param>
    /// <param name="metrics">The instruments to record to. By default <see cref="ObsWebSocketMetrics.Shared"/>.</param>
    /// <param name="requestPipeline">What requests go through. By default the retry of <see cref="ObsWebSocketClientOptions.NotReadyRetry"/>.</param>
    /// <param name="reconnectDelays">The waits between attempts. By default they come from the options.</param>
    public ObsWebSocketClient(
        IOptions<ObsWebSocketClientOptions> options,
        ILogger<ObsWebSocketClient>? logger = null,
        IObsConnector? connector = null,
        TimeProvider? timeProvider = null,
        ObsWebSocketMetrics? metrics = null,
        ResiliencePipeline? requestPipeline = null,
        IObsReconnectDelays? reconnectDelays = null
    )
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options;
        _services = new(
            connector ?? new ClientWebSocketConnector(),
            reconnectDelays,
            timeProvider ?? TimeProvider.System,
            metrics ?? ObsWebSocketMetrics.Shared,
            logger ?? NullLogger<ObsWebSocketClient>.Instance
        );
        _requests = new(RequireConnection, options, requestPipeline, _services);
        _events = new(this, _services);
    }

    /// <summary>Occurs before each attempt to connect.</summary>
    public event EventHandler<ConnectingEventArgs>? Connecting;

    /// <summary>Occurs when OBS has accepted the client, also after a reconnect.</summary>
    public event EventHandler? Connected;

    /// <summary>
    /// Occurs when the connection has ended, and when the client gives up connecting.
    /// <see cref="DisconnectedEventArgs.WillReconnect"/> says whether it tries again.
    /// </summary>
    public event EventHandler<DisconnectedEventArgs>? Disconnected;

    /// <summary>Occurs when an attempt to connect failed.</summary>
    public event EventHandler<ConnectionFailedEventArgs>? ConnectionFailed;

    /// <summary>Occurs when OBS refused the password. The client does not try again.</summary>
    public event EventHandler<AuthenticationFailureEventArgs>? AuthenticationFailure;

    /// <summary>Occurs for every event of OBS, after the event of its own type.</summary>
    public event EventHandler<ObsEventReceivedEventArgs>? EventReceived;

    /// <summary>Gets a value indicating whether the client is connected and accepted by OBS.</summary>
    public bool IsConnected => _loop?.Connection is { IsOpen: true };

    /// <summary>Gets the version of the remote procedure calls agreed with OBS, while connected.</summary>
    public int? NegotiatedRpcVersion => _loop?.Connection?.NegotiatedRpcVersion;

    /// <summary>Gets the events OBS sends to this client, while connected.</summary>
    public EventSubscription? CurrentEventSubscriptions => _loop?.Connection?.EventSubscriptions;

    /// <summary>Gets the instruments this client records to.</summary>
    internal ObsWebSocketMetrics Metrics => _services.Metrics;

    internal ILogger Logger => _services.Logger;

    internal TimeProvider TimeProvider => _services.TimeProvider;

    internal TimeSpan RequestTimeout => _options.Value.RequestTimeout;

    /// <summary>Connects to OBS and stays connected as the options say.</summary>
    /// <param name="cancellationToken">Ends the wait and the attempts. It has no effect on an existing connection.</param>
    /// <returns>A task that completes with the first connection.</returns>
    /// <remarks>
    /// With <see cref="ObsWebSocketClientOptions.AutoReconnectEnabled"/> this waits through
    /// <see cref="ObsWebSocketClientOptions.MaxReconnectAttempts"/> attempts, or without an end if they are unlimited.
    /// </remarks>
    /// <exception cref="AuthenticationFailureException">OBS wants a password, or another one.</exception>
    /// <exception cref="ConnectionAttemptFailedException">No attempt is left.</exception>
    /// <exception cref="OptionsValidationException">The options are not valid.</exception>
    /// <exception cref="InvalidOperationException">The client is already connected or connecting.</exception>
    public async Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var settings = ObsConnectionSettings.Capture(_options.Value);
        ConnectionLoop loop;
        using (_gate.EnterScope())
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_loop is not null)
            {
                throw new InvalidOperationException(
                    "The client is already connected or connecting."
                );
            }

            loop = new ConnectionLoop(settings, _services, this);
            _loop = loop;
        }

        await loop.StartAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Changes which events OBS sends, without a new connection.</summary>
    /// <param name="eventSubscriptions">The events, or <see langword="null"/> to leave them as they are.</param>
    /// <param name="timeout">How long to wait for OBS. By default <see cref="ObsWebSocketClientOptions.RequestTimeout"/>.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>A task that completes when OBS has accepted the change.</returns>
    /// <remarks>A reconnect starts again with <see cref="ObsWebSocketClientOptions.EventSubscriptions"/>.</remarks>
    /// <exception cref="ObsWebSocketNotConnectedException">There is no connection, or it ended.</exception>
    /// <exception cref="ObsWebSocketTimeoutException">OBS did not answer in time.</exception>
    public Task ReidentifyAsync(
        EventSubscription? eventSubscriptions = null,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default
    ) =>
        RequireConnection()
            .ReidentifyAsync(eventSubscriptions, timeout ?? RequestTimeout, cancellationToken);

    /// <summary>Sends a request and waits for the answer of OBS.</summary>
    /// <param name="request">The request.</param>
    /// <param name="timeout">How long to wait. By default <see cref="ObsWebSocketClientOptions.RequestTimeout"/>.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>The response data, which is empty for requests that return none.</returns>
    /// <exception cref="ObsWebSocketRequestException">OBS reported a failure.</exception>
    /// <exception cref="ObsWebSocketNotConnectedException">There is no connection, or it ended.</exception>
    /// <exception cref="ObsWebSocketTimeoutException">OBS did not answer in time.</exception>
    public Task<ObsPayload> CallAsync(
        ObsRequest request,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(request);
        return _requests.SendAsync(request, timeout, cancellationToken);
    }

    /// <summary>Sends a request that returns data and reads it as a type of the protocol.</summary>
    /// <typeparam name="TResponse">The response data type.</typeparam>
    /// <param name="request">The request.</param>
    /// <param name="timeout">How long to wait. By default <see cref="ObsWebSocketClientOptions.RequestTimeout"/>.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>The response data.</returns>
    /// <exception cref="ObsWebSocketRequestException">OBS reported a failure.</exception>
    /// <exception cref="ObsWebSocketNotConnectedException">There is no connection, or it ended.</exception>
    /// <exception cref="ObsWebSocketSerializationException">OBS sent no data, or data of another shape.</exception>
    /// <exception cref="ObsWebSocketTimeoutException">OBS did not answer in time.</exception>
    public async Task<TResponse> CallAsync<TResponse>(
        ObsRequest request,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default
    )
        where TResponse : class
    {
        ObsPayload data = await CallAsync(request, timeout, cancellationToken)
            .ConfigureAwait(false);
        return data.Read<TResponse>()
            ?? throw new ObsWebSocketSerializationException(
                $"OBS reported success for '{request.RequestType}' but sent no {typeof(TResponse).Name}."
            );
    }

    /// <summary>Sends several requests in one message.</summary>
    /// <param name="requests">The requests.</param>
    /// <param name="executionType">How OBS carries them out. By default one after another, as fast as it can.</param>
    /// <param name="haltOnFailure">Whether OBS stops at the first failure.</param>
    /// <param name="timeout">How long to wait. By default the request timeout, extended with the number of requests.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>The results in the order of the requests. A failed request is a result, not an exception.</returns>
    /// <exception cref="ObsWebSocketNotConnectedException">There is no connection, or it ended.</exception>
    /// <exception cref="ObsWebSocketTimeoutException">OBS did not answer in time.</exception>
    public Task<BatchResults> CallBatchAsync(
        IEnumerable<ObsRequest> requests,
        RequestBatchExecutionType? executionType = null,
        bool? haltOnFailure = null,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(requests);
        _ = RequireConnection();
        return _requests.SendBatchAsync(
            [.. requests],
            executionType,
            haltOnFailure,
            timeout,
            cancellationToken
        );
    }

    /// <summary>Sends the requests a callback adds, in one message.</summary>
    /// <param name="build">Adds the requests and keeps the references to their results.</param>
    /// <param name="executionType">How OBS carries them out. By default one after another, as fast as it can.</param>
    /// <param name="haltOnFailure">Whether OBS stops at the first failure.</param>
    /// <param name="timeout">How long to wait. By default the request timeout, extended with the number of requests.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>The results in the order of the requests. A failed request is a result, not an exception.</returns>
    /// <exception cref="ObsWebSocketNotConnectedException">There is no connection, or it ended.</exception>
    /// <exception cref="ObsWebSocketTimeoutException">OBS did not answer in time.</exception>
    public Task<BatchResults> CallBatchAsync(
        Action<ObsBatchBuilder> build,
        RequestBatchExecutionType? executionType = null,
        bool? haltOnFailure = null,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(build);
        ObsBatchBuilder batch = [];
        build(batch);
        return CallBatchAsync(batch, executionType, haltOnFailure, timeout, cancellationToken);
    }

    /// <summary>Disconnects from OBS and stops reconnecting. Without a connection it does nothing.</summary>
    /// <param name="closeStatus">The status OBS is told.</param>
    /// <param name="statusDescription">The reason OBS is told.</param>
    /// <param name="cancellationToken">Ends the wait; the client disconnects all the same.</param>
    /// <returns>A task that completes when the client is disconnected.</returns>
    public Task DisconnectAsync(
        WebSocketCloseStatus closeStatus = WebSocketCloseStatus.NormalClosure,
        string statusDescription = "Client requested disconnect",
        CancellationToken cancellationToken = default
    ) => _loop?.StopAsync(closeStatus, statusDescription, cancellationToken) ?? Task.CompletedTask;

    /// <summary>Disconnects and ends the use of this client.</summary>
    /// <returns>A task that completes when the client is disconnected.</returns>
    public async ValueTask DisposeAsync()
    {
        using (_gate.EnterScope())
        {
            _disposed = true;
        }

        await DisconnectAsync(statusDescription: "Client disposing").ConfigureAwait(false);
    }

    internal void EnsureConnected() => _ = RequireConnection();

    void IConnectionObserver.OnConnecting(Uri serverUri, int attempt) =>
        Raise(nameof(Connecting), () => Connecting?.Invoke(this, new(serverUri, attempt)));

    void IConnectionObserver.OnConnected() =>
        Raise(nameof(Connected), () => Connected?.Invoke(this, EventArgs.Empty));

    void IConnectionObserver.OnAttemptFailed(Uri serverUri, int attempt, Exception failure) =>
        Raise(nameof(ConnectionFailed), () =>
            ConnectionFailed?.Invoke(this, new(serverUri, attempt, failure))
        );

    void IConnectionObserver.OnAuthenticationFailed(
        Uri serverUri,
        int attempt,
        Exception failure
    ) =>
        Raise(nameof(AuthenticationFailure), () =>
            AuthenticationFailure?.Invoke(this, new(serverUri, attempt, failure))
        );

    void IConnectionObserver.OnDisconnected(
        ConnectionLoop loop,
        Exception? reason,
        bool willReconnect
    )
    {
        // Before the event, so that a handler can connect again.
        if (!willReconnect && ReferenceEquals(_loop, loop))
        {
            _loop = null;
        }

        Raise(nameof(Disconnected), () => Disconnected?.Invoke(this, new(reason, willReconnect)));
    }

    void IConnectionObserver.OnEvent(EventMessage message) => _events.Dispatch(message);

    private ObsConnection RequireConnection() =>
        _loop?.Connection is { IsOpen: true } connection
            ? connection
            : throw new ObsWebSocketNotConnectedException();

    private void OnEventReceived(string eventType, ObsEventArgs e) =>
        EventReceived?.Invoke(this, new ObsEventReceivedEventArgs(eventType, e));

    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "A handler of the application that throws must not end the connection."
    )]
    private void Raise(string eventName, Action raise)
    {
        try
        {
            raise();
        }
        catch (Exception exception)
        {
            Logger.LogEventHandlerFailed(exception, eventName);
        }
    }
}
