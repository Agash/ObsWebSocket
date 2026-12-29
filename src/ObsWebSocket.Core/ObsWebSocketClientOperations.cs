using ObsWebSocket.Core.Events;

namespace ObsWebSocket.Core;

/// <summary>
/// The client level conveniences: waiting for an event, alone or together with the request that causes it. That
/// belongs to no protocol category, so it is on the client.
/// </summary>
public static class ObsWebSocketClientOperations
{
    extension(ObsWebSocketClient client)
    {
        /// <summary>
        /// Waits for the next occurrence of a typed OBS event, with no timeout. The wait ends only
        /// when the event arrives or <paramref name="cancellationToken"/> fires.
        /// </summary>
        /// <typeparam name="TEventArgs">The event args type to wait for.</typeparam>
        /// <param name="cancellationToken">A token to cancel the wait.</param>
        /// <returns>The event args.</returns>
        public Task<TEventArgs> WaitForEventAsync<TEventArgs>(
            CancellationToken cancellationToken = default
        )
            where TEventArgs : ObsEventArgs =>
            client.WaitForEventAsync<TEventArgs>(
                static _ => true,
                Timeout.InfiniteTimeSpan,
                cancellationToken
            );

        /// <summary>
        /// Waits for the next occurrence of a typed OBS event, giving up after <paramref name="timeout"/>.
        /// </summary>
        /// <typeparam name="TEventArgs">The event args type to wait for.</typeparam>
        /// <param name="timeout">How long to wait before giving up.</param>
        /// <param name="cancellationToken">A token to cancel the wait.</param>
        /// <returns>The event args.</returns>
        /// <exception cref="ObsWebSocketTimeoutException">Thrown if the timeout elapses first.</exception>
        public Task<TEventArgs> WaitForEventAsync<TEventArgs>(
            TimeSpan timeout,
            CancellationToken cancellationToken = default
        )
            where TEventArgs : ObsEventArgs =>
            client.WaitForEventAsync<TEventArgs>(static _ => true, timeout, cancellationToken);

        /// <summary>
        /// Waits for the next matching occurrence of a typed OBS event, with no timeout.
        /// </summary>
        /// <typeparam name="TEventArgs">The event args type to wait for.</typeparam>
        /// <param name="predicate">Returns <see langword="true"/> for the event to stop on.</param>
        /// <param name="cancellationToken">A token to cancel the wait.</param>
        /// <returns>The matching event args.</returns>
        public Task<TEventArgs> WaitForEventAsync<TEventArgs>(
            Func<TEventArgs, bool> predicate,
            CancellationToken cancellationToken = default
        )
            where TEventArgs : ObsEventArgs =>
            client.WaitForEventAsync(predicate, Timeout.InfiniteTimeSpan, cancellationToken);

        /// <summary>Sends a request and waits for the event that tells of its effect.</summary>
        /// <typeparam name="TEventArgs">The event args type to wait for.</typeparam>
        /// <param name="send">Sends the request.</param>
        /// <param name="predicate">Tells the event from others of its type.</param>
        /// <param name="timeout">How long to wait, the request included.</param>
        /// <param name="cancellationToken">A token to cancel the request and the wait.</param>
        /// <returns>The event args.</returns>
        /// <remarks>The wait starts before the request is sent, so an event that comes right away is not missed.</remarks>
        /// <exception cref="ObsWebSocketTimeoutException">The event did not come in time.</exception>
        public async Task<TEventArgs> SendAndWaitForEventAsync<TEventArgs>(
            Func<CancellationToken, Task> send,
            Func<TEventArgs, bool> predicate,
            TimeSpan timeout,
            CancellationToken cancellationToken = default
        )
            where TEventArgs : ObsEventArgs
        {
            ArgumentNullException.ThrowIfNull(send);
            using var waiting = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            Task<TEventArgs> occurrence = client.WaitForEventAsync(
                predicate,
                timeout,
                waiting.Token
            );
            Task sending = Task.CompletedTask;
            try
            {
                sending = send(waiting.Token);
                if (
                    await Task.WhenAny(sending, occurrence).ConfigureAwait(false) == sending
                    || occurrence.IsCompletedSuccessfully
                )
                {
                    await sending.ConfigureAwait(false);
                }

                return await occurrence.ConfigureAwait(false);
            }
            finally
            {
                // Whichever of the two failed leaves the other behind.
                await waiting.CancelAsync().ConfigureAwait(false);
                await sending.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                await ((Task)occurrence).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }

        /// <summary>
        /// Waits for the next matching occurrence of a typed OBS event, giving up after <paramref name="timeout"/>.
        /// </summary>
        /// <typeparam name="TEventArgs">The event args type to wait for.</typeparam>
        /// <param name="predicate">Returns <see langword="true"/> for the event to stop on.</param>
        /// <param name="timeout">How long to wait before giving up.</param>
        /// <param name="cancellationToken">A token to cancel the wait.</param>
        /// <returns>The matching event args.</returns>
        /// <remarks>
        /// The client listens from this call on, so an event that a request causes is not missed when the request is sent
        /// before the task is awaited.
        /// </remarks>
        /// <exception cref="ObsWebSocketNotConnectedException">There is no connection.</exception>
        /// <exception cref="ObsWebSocketTimeoutException">Thrown if the timeout elapses first.</exception>
        public async Task<TEventArgs> WaitForEventAsync<TEventArgs>(
            Func<TEventArgs, bool> predicate,
            TimeSpan timeout,
            CancellationToken cancellationToken = default
        )
            where TEventArgs : ObsEventArgs
        {
            ArgumentNullException.ThrowIfNull(predicate);
            client.EnsureConnected();
            TaskCompletionSource<TEventArgs> occurrence = new(
                TaskCreationOptions.RunContinuationsAsynchronously
            );
            client.EventReceived += OnEvent;
            try
            {
                return await occurrence
                    .Task.WaitAsync(timeout, client.TimeProvider, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (TimeoutException exception)
            {
                throw new ObsWebSocketTimeoutException(
                    $"No matching {typeof(TEventArgs).Name} arrived within {timeout.InSeconds()}.",
                    exception
                );
            }
            finally
            {
                client.EventReceived -= OnEvent;
            }

            void OnEvent(object? sender, ObsEventReceivedEventArgs e)
            {
                try
                {
                    if (e.EventArgs is TEventArgs args && predicate(args))
                    {
                        _ = occurrence.TrySetResult(args);
                    }
                }
#pragma warning disable CA1031 // Whoever waits gets the failure of its predicate, whatever it is.
                catch (Exception exception)
#pragma warning restore CA1031
                {
                    // Deliberately not logged: whoever waits gets the failure of its predicate.
                    _ = occurrence.TrySetException(exception);
                }
            }
        }
    }
}
