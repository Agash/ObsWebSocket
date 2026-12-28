using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ObsWebSocket.Core.Connection;

namespace ObsWebSocket.Core;

/// <summary>
/// Keeps a client connected while the host runs, and moves it when its connection settings change. The host does not wait
/// for OBS to start.
/// </summary>
internal sealed class ObsWebSocketConnectionService(
    ObsWebSocketClient client,
    IOptionsMonitor<ObsWebSocketClientOptions> options,
    ILogger<ObsWebSocketConnectionService> logger,
    string? name = null
) : BackgroundService
{
    private readonly Channel<ObsConnectionSettings> _changes =
        Channel.CreateBounded<ObsConnectionSettings>(
            new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropOldest }
        );

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken).ConfigureAwait(false);
        await client.DisconnectAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        string ownName = name ?? Options.DefaultName;
        using IDisposable? watch = options.OnChange(
            (changed, changedName) =>
            {
                if (
                    string.Equals(
                        changedName ?? Options.DefaultName,
                        ownName,
                        StringComparison.Ordinal
                    )
                )
                {
                    _ = _changes.Writer.TryWrite(ObsConnectionSettings.Capture(changed));
                }
            }
        );

        ObsConnectionSettings settings = ObsConnectionSettings.Capture(options.Get(ownName));
        while (true)
        {
            using CancellationTokenSource outdated =
                CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            Task connecting = ConnectAsync(outdated.Token);
            settings = await NextAfterAsync(settings, stoppingToken).ConfigureAwait(false);
            logger.LogConnectionSettingsChanged(settings.ServerUri);
            await outdated.CancelAsync().ConfigureAwait(false);
            await connecting.ConfigureAwait(false);
            await client.DisconnectAsync(cancellationToken: stoppingToken).ConfigureAwait(false);
        }
    }

    /// <summary>Waits for settings that a connection made with the current ones does not have.</summary>
    private async Task<ObsConnectionSettings> NextAfterAsync(
        ObsConnectionSettings current,
        CancellationToken stoppingToken
    )
    {
        ObsConnectionSettings next;
        do
        {
            next = await _changes.Reader.ReadAsync(stoppingToken).ConfigureAwait(false);
        } while (!current.RequiresNewConnection(next));

        return next;
    }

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
            logger.LogObsUnreachableAtStartup(exception);
        }
    }
}
