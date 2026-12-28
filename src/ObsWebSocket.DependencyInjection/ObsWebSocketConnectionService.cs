using System.Diagnostics.CodeAnalysis;
using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ObsWebSocket.Core;

namespace ObsWebSocket.DependencyInjection;

/// <summary>
/// Keeps a client connected while the host runs, and moves it when its connection settings change. The host does not wait
/// for OBS to start.
/// </summary>
internal sealed class ObsWebSocketConnectionService(
    ObsWebSocketClient client,
    IOptionsMonitor<ObsWebSocketClientOptions> options,
    ILogger<ObsWebSocketConnectionService> logger,
    string optionsName
) : BackgroundService
{
    private readonly Channel<ConnectionTarget> _changes = Channel.CreateBounded<ConnectionTarget>(
        new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropOldest }
    );

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken).ConfigureAwait(false);
        await client.DisconnectAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using IDisposable? watch = options.OnChange(
            (changed, name) =>
            {
                if (
                    string.Equals(
                        name ?? Options.DefaultName,
                        optionsName,
                        StringComparison.Ordinal
                    )
                )
                {
                    _ = _changes.Writer.TryWrite(ConnectionTarget.Of(changed));
                }
            }
        );

        var target = ConnectionTarget.Of(options.Get(optionsName));
        while (true)
        {
            using var outdated = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            Task connecting = ConnectAsync(outdated.Token);
            target = await NextAfterAsync(target, stoppingToken).ConfigureAwait(false);
            logger.LogConnectionSettingsChanged(target.ServerUri);
            await outdated.CancelAsync().ConfigureAwait(false);
            await connecting.ConfigureAwait(false);
            await client.DisconnectAsync(cancellationToken: stoppingToken).ConfigureAwait(false);
        }
    }

    private async Task<ConnectionTarget> NextAfterAsync(
        ConnectionTarget current,
        CancellationToken stoppingToken
    )
    {
        ConnectionTarget next;
        do
        {
            next = await _changes.Reader.ReadAsync(stoppingToken).ConfigureAwait(false);
        } while (next == current);

        return next;
    }

    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "An application goes on without OBS, whatever the reason."
    )]
    private async Task ConnectAsync(CancellationToken cancellationToken)
    {
        try
        {
            await client.ConnectAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Deliberately not logged: the host stops, or newer settings take over.
        }
        catch (Exception exception)
        {
            logger.LogConnectingFailed(exception);
        }
    }
}
