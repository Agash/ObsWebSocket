using ObsWebSocket.Core.Events;
using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Core.Protocol.Generated;

namespace ObsWebSocket.Core;

/// <summary>
/// The client level conveniences: waiting for an event, and sending a batch. Neither belongs to
/// one protocol category, so both stay on the client rather than on a category group.
/// </summary>
public static partial class ObsWebSocketClientOperations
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
                    .Task.WaitAsync(timeout, client._timeProvider, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (TimeoutException exception)
            {
                throw new ObsWebSocketTimeoutException(
                    $"No matching {typeof(TEventArgs).Name} arrived within {timeout.TotalSeconds:0.#} s.",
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
                catch (Exception exception)
                {
                    // Deliberately not logged: whoever waits gets the failure of its predicate.
                    _ = occurrence.TrySetException(exception);
                }
            }
        }
    }
}
