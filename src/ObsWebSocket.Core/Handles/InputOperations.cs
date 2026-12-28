using ObsWebSocket.Core.Handles;
using ObsWebSocket.Core.Settings;

namespace ObsWebSocket.Core;

public readonly partial struct InputOperations
{
    /// <summary>
    /// Looks up this input's uuid, so later requests survive a rename.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the lookup.</param>
    /// <exception cref="ObsWebSocketResourceNotFoundException">
    /// Thrown when no input has that name, listing the inputs that do.
    /// </exception>
    public async ValueTask<InputOperations> ResolveAsync(
        CancellationToken cancellationToken = default
    ) =>
        new(
            client,
            await client.Inputs.ResolveAsync(handle, cancellationToken).ConfigureAwait(false)
        );

    /// <summary>A filter on this input, by name, which is a filter's whole identity.</summary>
    /// <param name="filterName">The filter's name.</param>
    public FilterOperations Filter(string filterName) => new(client, handle.Filter(filterName));

    /// <summary>This input addressed as a source, for the requests that take any source.</summary>
    public SourceOperations AsSource() => new(client, handle.AsSource());

    /// <inheritdoc cref="InputsGroup.GetInputSettingsAsync{T}(InputHandle, CancellationToken)"/>
    public Task<T> GetSettingsAsync<T>(CancellationToken cancellationToken = default)
        where T : class, IObsInputSettings<T> =>
        client.Inputs.GetInputSettingsAsync<T>(handle, cancellationToken);

    /// <inheritdoc cref="InputsGroup.SetInputSettingsAsync{T}(InputHandle, T, bool, CancellationToken)"/>
    public Task SetSettingsAsync<T>(
        T settings,
        bool overlay = true,
        CancellationToken cancellationToken = default
    )
        where T : class, IObsInputSettings<T> =>
        client.Inputs.SetInputSettingsAsync(handle, settings, overlay, cancellationToken);
}
