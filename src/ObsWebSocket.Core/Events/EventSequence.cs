using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace ObsWebSocket.Core.Events;

/// <summary>Turns an event of the client into a sequence for <c>await foreach</c>.</summary>
/// <remarks>Several streams may run over the same event at once, next to its handlers.</remarks>
internal static class EventSequence
{
    /// <summary>
    /// Default number of events buffered per stream before the oldest is dropped.
    /// </summary>
    public const int DefaultCapacity = 64;

    /// <summary>
    /// Subscribes to an event for the lifetime of the enumeration and yields each occurrence.
    /// </summary>
    /// <typeparam name="TEventArgs">The event args type carried by the event.</typeparam>
    /// <param name="eventType">The name OBS gives the event.</param>
    /// <param name="subscribe">Attaches the supplied handler to the event.</param>
    /// <param name="unsubscribe">Detaches the supplied handler from the event.</param>
    /// <param name="capacity">
    /// How many events to buffer when the consumer falls behind. Once full, the oldest buffered
    /// event is dropped so a slow consumer cannot stall the receive loop.
    /// </param>
    /// <param name="metrics">The instruments drops are counted on.</param>
    /// <param name="cancellationToken">Ends the enumeration and unsubscribes.</param>
    /// <returns>An async sequence of events, running until canceled.</returns>
    /// <remarks>
    /// The subscription is attached before the first item is awaited, so a caller can start
    /// enumerating and then trigger the action that produces the event without racing it.
    /// </remarks>
    public static IAsyncEnumerable<TEventArgs> ReadAsync<TEventArgs>(
        string eventType,
        Action<EventHandler<TEventArgs>> subscribe,
        Action<EventHandler<TEventArgs>> unsubscribe,
        int capacity,
        ObsWebSocketMetrics metrics,
        CancellationToken cancellationToken
    )
        where TEventArgs : ObsEventArgs
    {
        // Checked here because the iterator would only throw once the caller enumerates.
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);

        return IterateAsync(
            eventType,
            subscribe,
            unsubscribe,
            capacity,
            metrics,
            cancellationToken
        );
    }

    private static async IAsyncEnumerable<TEventArgs> IterateAsync<TEventArgs>(
        string eventType,
        Action<EventHandler<TEventArgs>> subscribe,
        Action<EventHandler<TEventArgs>> unsubscribe,
        int capacity,
        ObsWebSocketMetrics metrics,
        [EnumeratorCancellation] CancellationToken cancellationToken
    )
        where TEventArgs : ObsEventArgs
    {
        TagList tags = new() { { "obsws.event_type", eventType } };
        var channel = Channel.CreateBounded<TEventArgs>(
            new BoundedChannelOptions(capacity)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = true,
                SingleWriter = false,
            },
            itemDropped: _ => metrics.EventsDropped.Add(1, tags)
        );

        void Handler(object? sender, TEventArgs e) => _ = channel.Writer.TryWrite(e);

        subscribe(Handler);
        try
        {
            await foreach (
                TEventArgs item in channel
                    .Reader.ReadAllAsync(cancellationToken)
                    .ConfigureAwait(false)
            )
            {
                yield return item;
            }
        }
        finally
        {
            unsubscribe(Handler);
            _ = channel.Writer.TryComplete();
        }
    }
}
