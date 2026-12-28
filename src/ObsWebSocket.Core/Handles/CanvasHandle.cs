using System.Diagnostics.CodeAnalysis;

namespace ObsWebSocket.Core.Handles;

/// <summary>
/// A canvas. Every canvas-scoped request takes a uuid and there is no <c>canvasName</c> field in
/// the protocol at all, so a name has to be resolved before it can be used.
/// </summary>
/// <remarks>
/// Omitting the canvas means the main canvas, which is why <see cref="Main"/> is a value rather
/// than a null check at every call site.
/// </remarks>
public sealed record CanvasHandle : ObsHandle
{
    private CanvasHandle(string? name, string? uuid)
        : base(name, uuid) { }

    /// <summary>Gets the main canvas, which is what OBS uses when no canvas uuid is sent.</summary>
    public static CanvasHandle Main { get; } = new(name: null, uuid: null);

    /// <summary>Addresses a canvas by name.</summary>
    [SuppressMessage(
        "Usage",
        "CA2225:Operator overloads have named alternates",
        Justification = "The alternates are FromName and FromUuid."
    )]
    public static implicit operator CanvasHandle(string name) => FromName(name);

    /// <summary>Addresses a canvas by uuid.</summary>
    [SuppressMessage(
        "Usage",
        "CA2225:Operator overloads have named alternates",
        Justification = "The alternates are FromName and FromUuid."
    )]
    public static implicit operator CanvasHandle(Guid uuid) => FromUuid(uuid);

    /// <summary>Addresses a canvas by name, which needs resolving before any request accepts it.</summary>
    public static CanvasHandle FromName(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        return new CanvasHandle(name, uuid: null);
    }

    /// <summary>Addresses a canvas by uuid, with no lookup.</summary>
    public static CanvasHandle FromUuid(Guid uuid) => FromUuid(uuid.ToString("D"));

    /// <summary>Addresses a canvas by uuid as OBS wrote it.</summary>
    public static CanvasHandle FromUuid(string uuid)
    {
        ArgumentException.ThrowIfNullOrEmpty(uuid);
        return new CanvasHandle(name: null, uuid);
    }

    /// <summary>A scene on this canvas, addressed by name.</summary>
    public SceneHandle Scene(string name) => SceneHandle.FromName(name, this);

    /// <inheritdoc cref="ToString()"/>
    public override string ToString() =>
        (Uuid, Name) switch
        {
            ({ } uuid, _) => $"canvas {uuid}",
            (_, { } name) => $"canvas '{name}'",
            _ => "the main canvas",
        };
}
