using System.Text.Json;
using ObsWebSocket.Core.Wire;

namespace ObsWebSocket.Core.Events;

/// <summary>An event of OBS.</summary>
// Not a closed type: every version of OBS brings events, and each would break the exhaustive switches written before it.
public abstract class ObsEventArgs : EventArgs
{
    /// <summary>Gets the event's data as JSON, whichever format the connection uses.</summary>
    /// <returns>The data, or an empty object for an event that has none.</returns>
    public virtual JsonElement ToJsonElement() => JsonElement.Parse("{}");
}

/// <summary>An event of OBS that carries data.</summary>
/// <typeparam name="TData">The type of the data.</typeparam>
/// <param name="eventData">The data.</param>
public class ObsEventArgs<TData>(TData eventData) : ObsEventArgs
{
    /// <summary>Gets the data of this event.</summary>
    public TData EventData { get; } = eventData;

    /// <inheritdoc/>
    public override JsonElement ToJsonElement() =>
        JsonSerializer.SerializeToElement(EventData, JsonWireFormat.TypeInfoOf<TData>());
}
