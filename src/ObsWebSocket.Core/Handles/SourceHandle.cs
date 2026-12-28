using System.Diagnostics.CodeAnalysis;

namespace ObsWebSocket.Core.Handles;

/// <summary>
/// A source, which in OBS means either a scene or an input. The requests that take a source accept
/// both, and validate the kind themselves.
/// </summary>
public sealed record SourceHandle : ObsHandle
{
    private SourceHandle(string? name, string? uuid, CanvasHandle canvas)
        : base(name, uuid) => Canvas = canvas;

    /// <summary>Gets the canvas a name is looked up in.</summary>
    public CanvasHandle Canvas { get; }

    /// <summary>Addresses a source by name.</summary>
    [SuppressMessage(
        "Usage",
        "CA2225:Operator overloads have named alternates",
        Justification = "The alternates are FromName and FromUuid."
    )]
    public static implicit operator SourceHandle(string name) => FromName(name);

    /// <summary>Addresses a source by uuid.</summary>
    [SuppressMessage(
        "Usage",
        "CA2225:Operator overloads have named alternates",
        Justification = "The alternates are FromName and FromUuid."
    )]
    public static implicit operator SourceHandle(Guid uuid) => FromUuid(uuid);

    /// <summary>Addresses a source by name.</summary>
    public static SourceHandle FromName(string name, CanvasHandle? canvas = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        return new SourceHandle(name, uuid: null, canvas ?? CanvasHandle.Main);
    }

    /// <summary>Addresses a source by uuid, with no lookup.</summary>
    public static SourceHandle FromUuid(Guid uuid) => FromUuid(uuid.ToString("D"));

    /// <summary>Addresses a source by uuid as OBS wrote it.</summary>
    public static SourceHandle FromUuid(string uuid)
    {
        ArgumentException.ThrowIfNullOrEmpty(uuid);
        return new SourceHandle(name: null, uuid, CanvasHandle.Main);
    }

    /// <summary>A filter on this source, by name.</summary>
    public FilterHandle Filter(string filterName) => FilterHandle.For(this, filterName);

    /// <inheritdoc cref="ToString()"/>
    public override string ToString() => IsResolved ? $"source {Uuid}" : $"source '{Name}'";
}
