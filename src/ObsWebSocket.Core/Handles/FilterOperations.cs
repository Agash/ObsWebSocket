using ObsWebSocket.Core.Settings;

namespace ObsWebSocket.Core;

/// <content>What a filter can do beyond its generated requests.</content>
public readonly partial struct FilterOperations
{
    /// <summary>Gets the source this filter is on.</summary>
    public SourceOperations Source => new(client, handle.Source);

    /// <inheritdoc cref="FiltersGroup.GetSourceFilterSettingsAsync{T}(Handles.SourceHandle, string, CancellationToken)"/>
    public Task<T> GetSettingsAsync<T>(CancellationToken cancellationToken = default)
        where T : class, IObsFilterSettings<T> =>
        client.Filters.GetSourceFilterSettingsAsync<T>(
            handle.Source,
            handle.FilterName,
            cancellationToken
        );

    /// <inheritdoc cref="FiltersGroup.SetSourceFilterSettingsAsync{T}(Handles.SourceHandle, string, T, bool, CancellationToken)"/>
    public Task SetSettingsAsync<T>(
        T settings,
        bool overlay = true,
        CancellationToken cancellationToken = default
    )
        where T : class, IObsFilterSettings<T> =>
        client.Filters.SetSourceFilterSettingsAsync(
            handle.Source,
            handle.FilterName,
            settings,
            overlay,
            cancellationToken
        );

    /// <inheritdoc cref="FiltersGroup.CreateSourceFilterAsync{T}(Handles.SourceHandle, string, T, CancellationToken)"/>
    public Task CreateAsync<T>(T settings, CancellationToken cancellationToken = default)
        where T : class, IObsFilterSettings<T> =>
        client.Filters.CreateSourceFilterAsync(
            handle.Source,
            handle.FilterName,
            settings,
            cancellationToken
        );
}
