namespace ObsWebSocket.Core.Handles;

/// <summary>
/// A filter on a source, addressed by name.
/// </summary>
/// <remarks>
/// Filters have no uuid in the protocol, so the name is the identity and there is nothing to
/// resolve. A rename moves the filter out from under the handle.
/// </remarks>
public sealed record FilterHandle
{
    private FilterHandle(SourceHandle source, string filterName)
    {
        Source = source;
        FilterName = filterName;
    }

    /// <summary>Gets the source the filter is on.</summary>
    public SourceHandle Source { get; }

    /// <summary>Gets the filter's name, which is its identity.</summary>
    public string FilterName { get; }

    /// <summary>Builds a handle for a filter on a source.</summary>
    public static FilterHandle For(SourceHandle source, string filterName)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrEmpty(filterName);
        return new FilterHandle(source, filterName);
    }

    /// <inheritdoc cref="ToString()"/>
    public override string ToString() => $"filter '{FilterName}' on {Source}";
}
