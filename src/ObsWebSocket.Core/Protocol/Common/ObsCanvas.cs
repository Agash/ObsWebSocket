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
    /// <summary>
    /// Gets or initializes the name of the canvas, for display and to find its UUID. No request takes it.
    /// </summary>
    [JsonPropertyName("canvasName")]
    [Key("canvasName")]
    public required string CanvasName
    {
        get;
        init => field = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>Gets or initializes the UUID of the canvas, which the requests take.</summary>
    [JsonPropertyName("canvasUuid")]
    [Key("canvasUuid")]
    public required string CanvasUuid
    {
        get;
        init => field = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>Gets or initializes what kind of canvas it is.</summary>
    [JsonPropertyName("canvasFlags")]
    [Key("canvasFlags")]
    public required ObsCanvasFlags CanvasFlags
    {
        get;
        init => field = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>Gets or initializes its sizes and frame rate.</summary>
    [JsonPropertyName("canvasVideoSettings")]
    [Key("canvasVideoSettings")]
    public required ObsCanvasVideoSettings CanvasVideoSettings
    {
        get;
        init => field = value ?? throw new ArgumentNullException(nameof(value));
    }
}
