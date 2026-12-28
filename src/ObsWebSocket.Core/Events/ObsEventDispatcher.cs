using System.Collections.Frozen;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using ObsWebSocket.Core.Connection;
using ObsWebSocket.Core.Protocol.Events;
using ObsWebSocket.Core.Wire;

namespace ObsWebSocket.Core.Events;

/// <summary>Reads each event from OBS into its type and raises it on the client.</summary>
internal sealed partial class ObsEventDispatcher(
    ObsWebSocketClient client,
    ConnectionServices services
)
{
    private static readonly FrozenDictionary<
        string,
        Action<ObsEventDispatcher, EventMessage>
    > _handlers = CreateHandlers().ToFrozenDictionary(StringComparer.Ordinal);

    private ObsWebSocketClient Client { get; } = client;

    /// <summary>Raises an event. A failure is logged, so one event cannot end the connection.</summary>
    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "A handler of the application that throws must not end the connection."
    )]
    public void Dispatch(EventMessage message)
    {
        if (
            !_handlers.TryGetValue(
                message.EventType,
                out Action<ObsEventDispatcher, EventMessage>? handler
            )
        )
        {
            services.Logger.LogEventUnknown(message.EventType);
            return;
        }

        services.Metrics.EventsReceived.Add(
            1,
            new TagList { { "obsws.event_type", message.EventType } }
        );
        try
        {
            handler(this, message);
        }
        catch (ObsWebSocketSerializationException exception)
        {
            services.Logger.LogEventUnreadable(
                exception,
                message.EventType,
                message.Data.ToString()
            );
        }
        catch (Exception exception)
        {
            services.Logger.LogEventHandlerFailed(exception, message.EventType);
        }
    }

    private static T Read<T>(EventMessage message)
        where T : class =>
        message.Data.Read<T>()
        ?? throw new ObsWebSocketSerializationException(
            $"The event '{message.EventType}' has no data."
        );

    /// <summary>
    /// The protocol describes this event with a field <c>eventData</c>, but OBS sends the object of the sender as the
    /// event data itself.
    /// </summary>
    private void RaiseCustomEvent(EventMessage message) =>
        Client.OnCustomEvent(new(new CustomEventPayload(message.Data.ToJson())));
}
