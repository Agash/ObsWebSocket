using ObsWebSocket.Core.Events;
using ObsWebSocket.Core.Protocol.Generated;

namespace ObsWebSocket.Core.Groups;

/// <summary>Turns an output of OBS on or off and waits until it is.</summary>
internal static class OutputSwitch
{
    private static readonly TimeSpan _defaultTimeout = TimeSpan.FromSeconds(10);

    /// <summary>Turns the output on or off.</summary>
    /// <typeparam name="TEventArgs">The event OBS reports the output's states with.</typeparam>
    /// <param name="client">The client.</param>
    /// <param name="activate">Whether the output is to be on.</param>
    /// <param name="isActive">Whether it is on now.</param>
    /// <param name="send">Sends the request.</param>
    /// <param name="stateOf">Reads the state from an event.</param>
    /// <param name="timeout">How long to wait.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// The state it ended in. After turning it on, <see cref="OutputState.Stopped"/> says that it failed to start.
    /// </returns>
    public static async Task<OutputState> SetAsync<TEventArgs>(
        ObsWebSocketClient client,
        bool activate,
        bool isActive,
        Func<CancellationToken, Task> send,
        Func<TEventArgs, OutputState> stateOf,
        TimeSpan? timeout,
        CancellationToken cancellationToken
    )
        where TEventArgs : ObsEventArgs
    {
        if (activate == isActive)
        {
            // OBS would refuse the request.
            return activate ? OutputState.Started : OutputState.Stopped;
        }

        TEventArgs confirmation = await client
            .SendAndWaitForEventAsync<TEventArgs>(
                send,
                changed =>
                    stateOf(changed) is OutputState.Stopped
                    || (activate && stateOf(changed) is OutputState.Started),
                timeout ?? _defaultTimeout,
                cancellationToken
            )
            .ConfigureAwait(false);
        return stateOf(confirmation);
    }
}
