using System.Text.Json.Serialization;
using MessagePack;

namespace ObsWebSocket.Core.Protocol.Common;

/// <summary>A monitor of the computer OBS runs on.</summary>
[MessagePackObject(AllowPrivate = true, OmitWritingMembers = OmitWritingMembersPolicy.Null)]
public sealed partial class ObsMonitor : ObsObject
{
    /// <summary>Gets or initializes the name.</summary>
    [JsonPropertyName("monitorName")]
    [Key("monitorName")]
    public required string MonitorName
    {
        get;
        init => field = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>Gets or initializes the number OBS knows the monitor by.</summary>
    [JsonPropertyName("monitorIndex")]
    [Key("monitorIndex")]
    public required int MonitorIndex { get; init; }

    /// <summary>Gets or initializes the width in pixels.</summary>
    [JsonPropertyName("monitorWidth")]
    [Key("monitorWidth")]
    public required int MonitorWidth { get; init; }

    /// <summary>Gets or initializes the height in pixels.</summary>
    [JsonPropertyName("monitorHeight")]
    [Key("monitorHeight")]
    public required int MonitorHeight { get; init; }

    /// <summary>Gets or initializes the left edge on the desktop, in pixels.</summary>
    [JsonPropertyName("monitorPositionX")]
    [Key("monitorPositionX")]
    public required int MonitorPositionX { get; init; }

    /// <summary>Gets or initializes the upper edge on the desktop, in pixels.</summary>
    [JsonPropertyName("monitorPositionY")]
    [Key("monitorPositionY")]
    public required int MonitorPositionY { get; init; }
}
