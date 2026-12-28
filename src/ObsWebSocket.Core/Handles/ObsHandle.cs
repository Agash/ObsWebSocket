using System.Diagnostics.CodeAnalysis;

namespace ObsWebSocket.Core.Handles;

/// <summary>
/// How a request addresses one thing in OBS: by name, or by uuid.
/// </summary>
/// <remarks>
/// The protocol takes both as optional fields and resolves them in a fixed order. From
/// <c>Request::AcquireSource</c>: a uuid wins outright, a name is only read when no uuid was sent,
/// the canvas is only consulted on the name path, and neither field present is
/// <c>MissingRequestField</c>. So sending both is not an error, it silently ignores the name, and
/// sending neither fails.
/// <para>
/// A handle is that choice made once and carried, rather than restated on every call. It holds
/// identity only: OBS state drifts, and a handle that cached a name or a scene item id would go
/// stale without saying so.
/// </para>
/// </remarks>
public closed record ObsHandle
{
    /// <summary>Initializes a new instance of the <see cref="ObsHandle"/> class.</summary>
    /// <param name="name">The name, when it is the address.</param>
    /// <param name="uuid">The uuid, when it is the address.</param>
    protected ObsHandle(string? name, string? uuid)
    {
        Name = name;
        Uuid = uuid;
    }

    /// <summary>Gets the name this handle addresses by, or <see langword="null"/> when it holds a uuid.</summary>
    public string? Name { get; }

    /// <summary>Gets the uuid this handle addresses by, or <see langword="null"/> when it holds a name.</summary>
    /// <remarks>It stays the text OBS wrote, whether or not that is a valid uuid.</remarks>
    public string? Uuid { get; }

    /// <summary>Gets a value indicating whether this handle addresses by uuid, and so survives a rename.</summary>
    [MemberNotNullWhen(true, nameof(Uuid))]
    public bool IsResolved => Uuid is not null;

    /// <summary>Gets the name of a handle that has one because it is not resolved.</summary>
    internal string RequiredName =>
        Name ?? throw new InvalidOperationException($"{this} is not addressed by name.");
}
