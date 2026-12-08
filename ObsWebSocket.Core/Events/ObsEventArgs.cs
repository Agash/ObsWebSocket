using System.Text.Json;

namespace ObsWebSocket.Core.Events;

/// <summary>
/// Base class for OBS WebSocket event arguments.
/// </summary>
public abstract class ObsEventArgs : EventArgs
{
    private static readonly JsonElement s_emptyObject = CreateEmptyObject();

    /// <summary>
    /// The event's data in the protocol's JSON form, as OBS sends it.
    /// </summary>
    /// <returns>The event data object; an empty object for an event that carries none.</returns>
    public virtual JsonElement ToJsonElement() => s_emptyObject;

    private static JsonElement CreateEmptyObject()
    {
        using JsonDocument document = JsonDocument.Parse("{}");
        return document.RootElement.Clone();
    }
}
