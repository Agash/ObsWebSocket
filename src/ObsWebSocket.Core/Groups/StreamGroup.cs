using ObsWebSocket.Core.Events.Generated;
using ObsWebSocket.Core.Groups;
using ObsWebSocket.Core.Protocol.Generated;
using ObsWebSocket.Core.Protocol.Responses;

namespace ObsWebSocket.Core;

/// <summary>Conveniences for the <c>Stream</c> category, alongside its generated requests.</summary>
public readonly partial struct StreamGroup
{
    /// <summary>Tells whether OBS is streaming.</summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>Whether it is.</returns>
    public async Task<bool> IsStreamActiveAsync(CancellationToken cancellationToken = default)
    {
        GetStreamStatusResponseData status = await client
            .Stream.GetStreamStatusAsync(cancellationToken)
            .ConfigureAwait(false);
        return status.OutputActive;
    }

    /// <summary>Starts or stops the stream and waits until OBS has.</summary>
    /// <param name="activate">Whether OBS is to be streaming.</param>
    /// <param name="timeout">How long to wait, 10 seconds by default.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// The state it ended in. After turning it on, <see cref="OutputState.Stopped"/> says that it failed to start.
    /// </returns>
    /// <exception cref="ObsWebSocketTimeoutException">OBS did not confirm it in time.</exception>
    public async Task<OutputState> SetStreamActiveAndWaitAsync(
        bool activate,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default
    )
    {
        StreamGroup group = this;
        return await OutputSwitch
            .SetAsync<StreamStateChangedEventArgs>(
                client,
                activate,
                await IsStreamActiveAsync(cancellationToken).ConfigureAwait(false),
                token => activate ? group.StartStreamAsync(token) : group.StopStreamAsync(token),
                static changed => changed.EventData.OutputState,
                timeout,
                cancellationToken
            )
            .ConfigureAwait(false);
    }
}
