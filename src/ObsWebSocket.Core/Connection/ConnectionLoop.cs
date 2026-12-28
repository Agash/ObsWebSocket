using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Net.WebSockets;
using Microsoft.Extensions.Logging;

namespace ObsWebSocket.Core.Connection;

/// <summary>Keeps a client connected from one connect call until it is stopped or gives up.</summary>
[SuppressMessage(
    "Design",
    "CA1001:Types that own disposable fields should be disposable",
    Justification = "The source has no timer and no wait handle, so there is nothing to release."
)]
internal sealed class ConnectionLoop
{
    private readonly ObsConnectionSettings _settings;
    private readonly ConnectionServices _services;
    private readonly IObsReconnectDelays _delays;
    private readonly IConnectionObserver _observer;
    private readonly ILogger _logger;
    private readonly CancellationTokenSource _stop = new();
    private readonly TaskCompletionSource _connected = new(
        TaskCreationOptions.RunContinuationsAsynchronously
    );
    private readonly Lazy<Task> _running;
    private volatile ObsConnection? _connection;
    private WebSocketCloseStatus _closeStatus = WebSocketCloseStatus.NormalClosure;
    private string _closeDescription = string.Empty;

    public ConnectionLoop(
        ObsConnectionSettings settings,
        ConnectionServices services,
        IConnectionObserver observer
    )
    {
        _settings = settings;
        _services = services;
        _delays = services.ReconnectDelays ?? new ReconnectDelays(settings);
        _observer = observer;
        _logger = services.Logger;
        _running = new(() => Task.Run(RunAsync));
    }

    /// <summary>Gets the connection, or <see langword="null"/> while there is none.</summary>
    public ObsConnection? Connection => _connection;

    /// <summary>Starts connecting and waits for the first connection.</summary>
    /// <remarks>Cancelling the wait stops the loop. Afterwards the token has no meaning for the connection.</remarks>
    /// <exception cref="ObsWebSocketException">The attempts are used up, or OBS refused the password.</exception>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _ = _running.Value;
        try
        {
            await _connected.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await StopAsync(
                    WebSocketCloseStatus.NormalClosure,
                    "Connecting was cancelled",
                    CancellationToken.None
                )
                .ConfigureAwait(false);
            throw;
        }
    }

    /// <summary>Ends the connection and every further attempt.</summary>
    public async Task StopAsync(
        WebSocketCloseStatus status,
        string description,
        CancellationToken cancellationToken
    )
    {
        _closeStatus = status;
        _closeDescription = description;
        await _stop.CancelAsync().ConfigureAwait(false);
        await _running.Value.WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "Whoever waits for the connection gets the failure, whatever it is."
    )]
    private async Task RunAsync()
    {
        Exception? reason;
        try
        {
            reason = await KeepConnectedAsync(_stop.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (_stop.IsCancellationRequested)
        {
            // Deliberately not logged as a failure: the client was told to disconnect.
            reason = null;
        }
        catch (Exception exception)
        {
            _logger.LogConnectionLoopFailed(exception);
            reason = exception;
        }

        _logger.LogDisconnected(reason?.Message ?? "requested");
        _observer.OnDisconnected(this, reason, willReconnect: false);

        // After the event, so that whoever waits for the connection finds the client disconnected.
        if (reason is null)
        {
            _ = _connected.TrySetCanceled(_stop.Token);
        }
        else
        {
            _ = _connected.TrySetException(reason);

            // Nobody has to be waiting, and an exception nobody read would count as unobserved.
            _ = _connected.Task.Exception;
        }
    }

    /// <summary>Connects and reconnects until there is a reason to stop, and returns it.</summary>
    private async Task<Exception?> KeepConnectedAsync(CancellationToken stop)
    {
        while (true)
        {
            (ObsConnection? connection, Exception? failure) = await ConnectAsync(stop)
                .ConfigureAwait(false);
            if (connection is null)
            {
                return failure;
            }

            Exception? lost;
            try
            {
                _connection = connection;
                _logger.LogConnected(_settings.ServerUri, connection.NegotiatedRpcVersion);
                _observer.OnConnected();
                _ = _connected.TrySetResult();
                lost = await connection.Completion.WaitAsync(stop).ConfigureAwait(false);
            }
            finally
            {
                _connection = null;
                await connection.CloseAsync(_closeStatus, _closeDescription).ConfigureAwait(false);
            }

            if (lost is null or AuthenticationFailureException || !CanRetryAfter(0))
            {
                return lost;
            }

            _logger.LogConnectionLost(lost.Message);
            _observer.OnDisconnected(this, lost, willReconnect: true);
        }
    }

    /// <summary>Tries until there is a connection or no attempt is left.</summary>
    private async Task<(ObsConnection? Connection, Exception? Failure)> ConnectAsync(
        CancellationToken stop
    )
    {
        for (int attempt = 1; ; attempt++)
        {
            if (attempt > 1)
            {
                await WaitBeforeAsync(attempt, stop).ConfigureAwait(false);
            }

            _observer.OnConnecting(_settings.ServerUri, attempt);
            try
            {
                ObsConnection connection = await ObsConnection
                    .OpenAsync(_settings, _services, _observer.OnEvent, stop)
                    .ConfigureAwait(false);
                return (connection, null);
            }
            catch (AuthenticationFailureException exception)
            {
                _logger.LogAuthenticationFailed(exception, attempt);
                _observer.OnAuthenticationFailed(_settings.ServerUri, attempt, exception);
                return (null, exception);
            }
            catch (ConnectionAttemptFailedException exception)
            {
                bool retry = CanRetryAfter(attempt);
                if (retry)
                {
                    _logger.LogAttemptFailedRetrying(attempt, exception.Message);
                }
                else
                {
                    _logger.LogAttemptFailed(exception, attempt);
                }

                _observer.OnAttemptFailed(_settings.ServerUri, attempt, exception);
                if (!retry)
                {
                    return (
                        null,
                        attempt == 1
                            ? exception
                            : new ConnectionAttemptFailedException(
                                string.Create(
                                    CultureInfo.InvariantCulture,
                                    $"Could not connect to OBS in {attempt} attempts: {exception.Message}"
                                ),
                                exception
                            )
                    );
                }
            }
        }
    }

    private async Task WaitBeforeAsync(int attempt, CancellationToken stop)
    {
        TimeSpan delay = await _delays.GetDelayAsync(attempt - 2, stop).ConfigureAwait(false);
        string limit =
            _settings.MaxReconnectAttempts < 0
                ? "unlimited"
                : _settings.MaxReconnectAttempts.ToString(CultureInfo.InvariantCulture);
        _logger.LogReconnecting(attempt, limit, delay);
        _services.Metrics.Reconnects.Add(1);
        await Task.Delay(delay, _services.TimeProvider, stop).ConfigureAwait(false);
    }

    private bool CanRetryAfter(int attempts) =>
        _settings.AutoReconnectEnabled
        && (_settings.MaxReconnectAttempts < 0 || attempts < _settings.MaxReconnectAttempts);
}
