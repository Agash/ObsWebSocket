namespace ObsWebSocket.Core.Events;

/// <summary>
/// Any event received from OBS, raised alongside the event's own typed handler.
/// </summary>
/// <param name="eventType">The protocol event type, such as <c>CurrentProgramSceneChanged</c>.</param>
/// <param name="eventArgs">The typed event arguments the event's own handler receives.</param>
public sealed class ObsEventReceivedEventArgs(string eventType, ObsEventArgs eventArgs) : EventArgs
{
    /// <summary>
    /// Gets the protocol event type.
    /// </summary>
    public string EventType { get; } = eventType;

    /// <summary>
    /// Gets the typed event arguments; <see cref="ObsEventArgs.ToJsonElement"/> gives the data as JSON.
    /// </summary>
    public ObsEventArgs EventArgs { get; } = eventArgs;
}
