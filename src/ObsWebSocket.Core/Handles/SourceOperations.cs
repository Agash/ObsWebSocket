namespace ObsWebSocket.Core;

public readonly partial struct SourceOperations
{
    /// <summary>
    /// Looks up this source's uuid. A source is a scene or an input, so this may take two lookups.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the lookup.</param>
    /// <exception cref="ObsWebSocketResourceNotFoundException">
    /// Thrown when neither the inputs nor the scenes have that name.
    /// </exception>
    public async ValueTask<SourceOperations> ResolveAsync(
        CancellationToken cancellationToken = default
    ) =>
        new(
            client,
            await client.Sources.ResolveAsync(handle, cancellationToken).ConfigureAwait(false)
        );

    /// <summary>A filter on this source, by name.</summary>
    /// <param name="filterName">The filter's name.</param>
    public FilterOperations Filter(string filterName) => new(client, handle.Filter(filterName));
}
