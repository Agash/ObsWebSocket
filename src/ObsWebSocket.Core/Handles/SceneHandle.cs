using System.Diagnostics.CodeAnalysis;

namespace ObsWebSocket.Core.Handles;

/// <summary>
/// A scene, addressed by name or by uuid.
/// </summary>
/// <remarks>
/// A name is only unique within a canvas, which is why the canvas travels with a name handle and
/// is dropped from a uuid handle: OBS reads <c>canvasUuid</c> only on the name path and ignores it
/// otherwise.
/// </remarks>
public sealed record SceneHandle : ObsHandle
{
    private SceneHandle(string? name, string? uuid, CanvasHandle canvas)
        : base(name, uuid) => Canvas = canvas;

    /// <summary>
    /// Gets the canvas a name is looked up in. It has no meaning for a resolved handle, because OBS does not read the
    /// canvas next to a uuid.
    /// </summary>
    public CanvasHandle Canvas { get; }

    /// <summary>Addresses a scene by name on the main canvas.</summary>
    [SuppressMessage(
        "Usage",
        "CA2225:Operator overloads have named alternates",
        Justification = "The alternates are FromName and FromUuid."
    )]
    public static implicit operator SceneHandle(string name) => FromName(name);

    /// <summary>Addresses a scene by uuid.</summary>
    [SuppressMessage(
        "Usage",
        "CA2225:Operator overloads have named alternates",
        Justification = "The alternates are FromName and FromUuid."
    )]
    public static implicit operator SceneHandle(Guid uuid) => FromUuid(uuid);

    /// <summary>Addresses a scene by name, optionally on a canvas other than the main one.</summary>
    public static SceneHandle FromName(string name, CanvasHandle? canvas = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        return new SceneHandle(name, uuid: null, canvas ?? CanvasHandle.Main);
    }

    /// <summary>Addresses a scene by uuid, with no lookup.</summary>
    public static SceneHandle FromUuid(Guid uuid) => FromUuid(uuid.ToString("D"));

    /// <summary>Addresses a scene by uuid as OBS wrote it.</summary>
    public static SceneHandle FromUuid(string uuid)
    {
        ArgumentException.ThrowIfNullOrEmpty(uuid);
        return new SceneHandle(name: null, uuid, CanvasHandle.Main);
    }

    /// <summary>
    /// A scene item in this scene, by the numeric id OBS assigned it.
    /// </summary>
    public SceneItemHandle Item(long sceneItemId) => SceneItemHandle.For(this, sceneItemId);

    /// <summary>
    /// A scene item in this scene, by the name of the source it shows. Needs resolving, because
    /// only <c>GetSceneItemId</c> knows the id.
    /// </summary>
    public UnresolvedSceneItem Item(string sourceName) =>
        new(this, sourceName ?? throw new ArgumentNullException(nameof(sourceName)));

    /// <summary>This scene addressed as a source, for the requests that take any source.</summary>
    public SourceHandle AsSource() =>
        IsResolved ? SourceHandle.FromUuid(Uuid) : SourceHandle.FromName(RequiredName, Canvas);

    /// <inheritdoc cref="ToString()"/>
    public override string ToString() => IsResolved ? $"scene {Uuid}" : $"scene '{Name}'";
}
