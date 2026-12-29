using ObsWebSocket.Core.Events;
using ObsWebSocket.Core.Protocol;

namespace ObsWebSocket.Core.Groups;

/// <summary>Turns an output of OBS on or off and waits until it is.</summary>
internal static class OutputSwitch
{
    private static readonly TimeSpan _defaultTimeout = TimeSpan.FromSeconds(10);

    // How long OBS may take to say that it does something about an output that is still finishing.
    private static readonly TimeSpan _reactionTime = TimeSpan.FromMilliseconds(100);

    /// <summary>Turns the output on or off.</summary>
    /// <typeparam name="TEventArgs">The event OBS reports the output's states with.</typeparam>
    /// <param name="client">The client.</param>
    /// <param name="activate">Whether the output is to be on.</param>
    /// <param name="isActive">Asks OBS whether the output is on.</param>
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
        Func<CancellationToken, Task<bool>> isActive,
        Func<CancellationToken, Task> send,
        Func<TEventArgs, OutputState> stateOf,
        TimeSpan? timeout,
        CancellationToken cancellationToken
    )
        where TEventArgs : ObsEventArgs
    {
        TaskCompletionSource reacted = new(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            TEventArgs confirmation = await client
                .SendAndWaitForEventAsync<TEventArgs>(
                    activate ? StartAsync : send,
                    changed =>
                    {
                        _ = reacted.TrySetResult();
                        return stateOf(changed) is OutputState.Stopped
                            || (activate && stateOf(changed) is OutputState.Started);
                    },
                    timeout ?? _defaultTimeout,
                    cancellationToken
                )
                .ConfigureAwait(false);
            return stateOf(confirmation);
        }
        catch (ObsWebSocketRequestException refusal)
            when (refusal.StatusCode
                == (activate ? RequestStatusCode.OutputRunning : RequestStatusCode.OutputNotRunning)
            )
        {
            return activate ? OutputState.Started : OutputState.Stopped;
        }

        // OBS says that an output has stopped shortly before it is done with it. Until then it calls the output active,
        // and accepts a start that it then ignores. An output that runs is told apart by the refusal.
        async Task StartAsync(CancellationToken token)
        {
            while (await isActive(token).ConfigureAwait(false))
            {
                await send(token).ConfigureAwait(false);
                var pause = Task.Delay(_reactionTime, client.TimeProvider, token);
                if (await Task.WhenAny(reacted.Task, pause).ConfigureAwait(false) == reacted.Task)
                {
                    return;
                }
            }

            await send(token).ConfigureAwait(false);
        }
    }
}
