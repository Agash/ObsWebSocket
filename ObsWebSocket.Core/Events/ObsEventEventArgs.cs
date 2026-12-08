using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using ObsWebSocket.Core.Serialization;

namespace ObsWebSocket.Core.Events;

/// <summary>
/// Generic base class for OBS WebSocket event arguments containing specific event data.
/// </summary>
/// <typeparam name="TData">The type of the specific event data payload.</typeparam>
/// <param name="eventData">The deserialized event data payload.</param>
public class ObsEventEventArgs<TData>(TData eventData) : ObsEventArgs
{
    /// <summary>
    /// Gets the specific data payload for this event.
    /// </summary>
    public TData EventData { get; } = eventData;

    /// <inheritdoc/>
    public override JsonElement ToJsonElement() =>
        JsonSerializer.SerializeToElement(
            EventData,
            (JsonTypeInfo<TData>)ObsWebSocketJsonContext.Default.GetTypeInfo(typeof(TData))!
        );
}
