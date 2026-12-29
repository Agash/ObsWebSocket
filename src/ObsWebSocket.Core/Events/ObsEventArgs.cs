using System.Text.Json;

namespace ObsWebSocket.Core.Events;

/// <summary>
/// An event of OBS. The types derived from it are all events this version of the library knows, so the compiler says
/// which of them a <see langword="switch"/> without a default case leaves out.
/// </summary>
public closed class ObsEventArgs : EventArgs
{
    /// <summary>Gets the event's data as JSON, whichever format the connection uses.</summary>
    /// <returns>The data, or an empty object for an event that has none.</returns>
    public virtual JsonElement ToJsonElement() => JsonElement.Parse("{}");
}
