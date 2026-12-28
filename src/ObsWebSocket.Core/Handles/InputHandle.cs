namespace ObsWebSocket.Core.Handles;

/// <summary>
/// An input, addressed by name or by uuid.
/// </summary>
/// <remarks>
/// Input requests carry no canvas field: an input is not scoped to one.
/// </remarks>
public sealed record InputHandle : ObsHandle
{
    private InputHandle(string? name, string? uuid)
        : base(name, uuid) { }

    /// <summary>Addresses an input by name.</summary>
    public static InputHandle FromName(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        return new InputHandle(name, null);
    }

    /// <summary>Addresses an input by uuid, with no lookup.</summary>
    public static InputHandle FromUuid(Guid uuid) => FromUuid(uuid.ToString("D"));

    /// <summary>Addresses an input by uuid as OBS wrote it.</summary>
    public static InputHandle FromUuid(string uuid)
    {
        ArgumentException.ThrowIfNullOrEmpty(uuid);
        return new InputHandle(null, uuid);
    }

    /// <summary>Addresses an input by name.</summary>
    public static implicit operator InputHandle(string name) => FromName(name);

    /// <summary>Addresses an input by uuid.</summary>
    public static implicit operator InputHandle(Guid uuid) => FromUuid(uuid);

    /// <summary>A filter on this input, by name. Filter names are the identity; nothing to resolve.</summary>
    public FilterHandle Filter(string filterName) => FilterHandle.For(AsSource(), filterName);

    /// <summary>This input addressed as a source, for the requests that take any source.</summary>
    public SourceHandle AsSource() =>
        IsResolved ? SourceHandle.FromUuid(Uuid) : SourceHandle.FromName(Name!);

    /// <inheritdoc cref="ToString()"/>
    public override string ToString() => IsResolved ? $"input {Uuid}" : $"input '{Name}'";
}
