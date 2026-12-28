using System.Text.Json.Serialization;
using MessagePack;

namespace ObsWebSocket.Core.Protocol.Common;

/// <summary>A monitor of the computer OBS runs on.</summary>
[MessagePackObject(AllowPrivate = true, OmitWritingMembers = OmitWritingMembersPolicy.Null)]
public sealed partial class ObsMonitor : ObsObject
{
    /// <summary>Monitor name.</summary>
    [JsonPropertyName("monitorName")]
    [Key("monitorName")]
    public required string MonitorName { get; init; }

    /// <summary>Monitor index.</summary>
    [JsonPropertyName("monitorIndex")]
    [Key("monitorIndex")]
    public required int MonitorIndex { get; init; }

    /// <summary>Monitor width.</summary>
    [JsonPropertyName("monitorWidth")]
    [Key("monitorWidth")]
    public required int MonitorWidth { get; init; }

    /// <summary>Monitor height.</summary>
    [JsonPropertyName("monitorHeight")]
    [Key("monitorHeight")]
    public required int MonitorHeight { get; init; }

    /// <summary>Monitor position X.</summary>
    [JsonPropertyName("monitorPositionX")]
    [Key("monitorPositionX")]
    public required int MonitorPositionX { get; init; }

    /// <summary>Monitor position Y.</summary>
    [JsonPropertyName("monitorPositionY")]
    [Key("monitorPositionY")]
    public required int MonitorPositionY { get; init; }
}
