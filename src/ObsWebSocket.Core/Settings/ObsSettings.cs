using System.Text.Json;
using System.Text.Json.Serialization;

namespace ObsWebSocket.Core.Settings;

/// <summary>Settings OBS keeps for an input, a filter, a transition, an output or a stream service.</summary>
/// <remarks>
/// A property that is <see langword="null"/> is not sent, so OBS keeps what it has. OBS in turn leaves out what
/// nobody has set; the default settings of a kind hold those values.
/// </remarks>
public abstract record ObsSettings
{
    /// <summary>
    /// Gets or sets the settings that have no property here, by key, such as the ones that depend on a device. They
    /// are sent back with the rest.
    /// </summary>
    [JsonExtensionData]
    public Dictionary<string, JsonElement>? ExtensionData { get; set; }
}
