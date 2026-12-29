using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using ObsWebSocket.Core.Settings;

namespace ObsWebSocket.Tests.Samples;

/// <summary>The settings of a plug-in's input.</summary>
internal sealed record ClockSettings : ObsSettings, IObsInputSettings<ClockSettings>
{
    public static string Kind => "clock_source";

    public static JsonTypeInfo<ClockSettings> TypeInfo =>
        ClockSettingsContext.Default.ClockSettings;

    [JsonPropertyName("zone")]
    public string? Zone { get; init; }
}
