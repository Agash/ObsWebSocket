using System.Text.Json.Serialization;
using MessagePack;

namespace ObsWebSocket.Core.Protocol.Common;

/// <summary>A canvas, as <c>GetCanvasList</c> returns it.</summary>
/// <remarks>
/// The protocol definition types the array as <c>Array&lt;Object&gt;</c> and says no more, so the
/// shape is taken from the request handler: name, uuid, flags and video settings.
/// </remarks>
[MessagePackObject(AllowPrivate = true, OmitWritingMembers = OmitWritingMembersPolicy.Null)]
public sealed partial class ObsCanvas : ObsObject
{
    /// <summary>Canvas name. No request accepts it; it is for display and for looking up a uuid.</summary>
    [JsonPropertyName("canvasName")]
    [Key("canvasName")]
    public required string CanvasName { get; init; }

    /// <summary>Canvas UUID. This is what every canvas-scoped request takes.</summary>
    [JsonPropertyName("canvasUuid")]
    [Key("canvasUuid")]
    public required string CanvasUuid { get; init; }

    /// <summary>Canvas capability flags.</summary>
    [JsonPropertyName("canvasFlags")]
    [Key("canvasFlags")]
    public required ObsCanvasFlags CanvasFlags { get; init; }

    /// <summary>Video settings for this canvas.</summary>
    [JsonPropertyName("canvasVideoSettings")]
    [Key("canvasVideoSettings")]
    public required ObsCanvasVideoSettings CanvasVideoSettings { get; init; }
}
