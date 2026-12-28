using ObsWebSocket.Core.Events.Generated;
using ObsWebSocket.Core.Groups;
using ObsWebSocket.Core.Protocol.Generated;
using ObsWebSocket.Core.Protocol.Responses;

namespace ObsWebSocket.Core;

/// <summary>Conveniences for the <c>Record</c> category, alongside its generated requests.</summary>
public readonly partial struct RecordGroup
{
    /// <summary>Tells whether OBS is recording.</summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>Whether it is.</returns>
    public async Task<bool> IsRecordActiveAsync(CancellationToken cancellationToken = default)
    {
        GetRecordStatusResponseData status = await client
            .Record.GetRecordStatusAsync(cancellationToken)
            .ConfigureAwait(false);
        return status.OutputActive;
    }

    /// <summary>Starts or stops the recording and waits until OBS has.</summary>
    /// <param name="activate">Whether OBS is to be recording.</param>
    /// <param name="timeout">How long to wait, 10 seconds by default.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// The state it ended in. After turning it on, <see cref="OutputState.Stopped"/> says that it failed to start.
    /// </returns>
    /// <exception cref="ObsWebSocketTimeoutException">OBS did not confirm it in time.</exception>
    public async Task<OutputState> SetRecordActiveAndWaitAsync(
        bool activate,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default
    )
    {
        RecordGroup group = this;
        return await OutputSwitch
            .SetAsync<RecordStateChangedEventArgs>(
                client,
                activate,
                await IsRecordActiveAsync(cancellationToken).ConfigureAwait(false),
                token => activate ? group.StartRecordAsync(token) : group.StopRecordAsync(token),
                static changed => changed.EventData.OutputState,
                timeout,
                cancellationToken
            )
            .ConfigureAwait(false);
    }
}
