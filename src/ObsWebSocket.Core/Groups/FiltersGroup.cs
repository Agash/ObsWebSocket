using System.Text.Json.Serialization.Metadata;
using ObsWebSocket.Core.Handles;
using ObsWebSocket.Core.Protocol.Requests;
using ObsWebSocket.Core.Protocol.Responses;
using ObsWebSocket.Core.Settings;

namespace ObsWebSocket.Core;

/// <summary>Conveniences for the <c>Filters</c> category, alongside its generated requests.</summary>
public readonly partial struct FiltersGroup
{
    /// <summary>Gets the settings of a filter.</summary>
    /// <typeparam name="T">The settings type of the filter's kind.</typeparam>
    /// <param name="source">The source, by name or uuid.</param>
    /// <param name="filterName">The name of the filter.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The settings somebody has set. The others are <see langword="null"/>.</returns>
    /// <exception cref="ObsWebSocketRequestException">OBS refuses, for example because there is no such filter.</exception>
    /// <exception cref="ObsWebSocketSerializationException">The settings do not have that shape.</exception>
    public Task<T> GetSourceFilterSettingsAsync<T>(
        SourceHandle source,
        string filterName,
        CancellationToken cancellationToken = default
    )
        where T : class, IObsFilterSettings<T> =>
        GetSourceFilterSettingsAsync(source, filterName, T.TypeInfo, cancellationToken);

    /// <summary>Gets the settings of a filter.</summary>
    /// <typeparam name="T">The type to read the settings as.</typeparam>
    /// <param name="source">The source, by name or uuid.</param>
    /// <param name="filterName">The name of the filter.</param>
    /// <param name="typeInfo">What reads <typeparamref name="T"/>, from your own <c>JsonSerializerContext</c>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The settings somebody has set. The others are <see langword="null"/>.</returns>
    /// <exception cref="ObsWebSocketRequestException">OBS refuses, for example because there is no such filter.</exception>
    /// <exception cref="ObsWebSocketSerializationException">The settings do not have that shape.</exception>
    public async Task<T> GetSourceFilterSettingsAsync<T>(
        SourceHandle source,
        string filterName,
        JsonTypeInfo<T> typeInfo,
        CancellationToken cancellationToken = default
    )
        where T : class
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrEmpty(filterName);
        GetSourceFilterResponseData filter = await client
            .Filters.GetSourceFilterAsync(
                new GetSourceFilterRequestData(
                    filterName: filterName,
                    canvasUuid: source.Canvas.Uuid,
                    sourceName: source.Name,
                    sourceUuid: source.Uuid
                ),
                cancellationToken
            )
            .ConfigureAwait(false);
        return ObsFreeForm.Required(filter.GetFilterSettings(typeInfo), "filterSettings");
    }

    /// <summary>Changes the settings of a filter.</summary>
    /// <typeparam name="T">The settings type of the filter's kind.</typeparam>
    /// <param name="source">The source, by name or uuid.</param>
    /// <param name="filterName">The name of the filter.</param>
    /// <param name="settings">The settings.</param>
    /// <param name="overlay">
    /// <see langword="true"/> to keep the settings that are not given, <see langword="false"/> to reset them.
    /// </param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when OBS has taken the settings.</returns>
    /// <exception cref="ObsWebSocketRequestException">OBS refuses, for example because there is no such filter.</exception>
    public Task SetSourceFilterSettingsAsync<T>(
        SourceHandle source,
        string filterName,
        T settings,
        bool overlay = true,
        CancellationToken cancellationToken = default
    )
        where T : class, IObsFilterSettings<T> =>
        SetSourceFilterSettingsAsync(
            source,
            filterName,
            settings,
            T.TypeInfo,
            overlay,
            cancellationToken
        );

    /// <summary>Changes the settings of a filter.</summary>
    /// <typeparam name="T">The type of the settings.</typeparam>
    /// <param name="source">The source, by name or uuid.</param>
    /// <param name="filterName">The name of the filter.</param>
    /// <param name="settings">The settings.</param>
    /// <param name="typeInfo">What writes <typeparamref name="T"/>, from your own <c>JsonSerializerContext</c>.</param>
    /// <param name="overlay">
    /// <see langword="true"/> to keep the settings that are not given, <see langword="false"/> to reset them.
    /// </param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when OBS has taken the settings.</returns>
    /// <exception cref="ObsWebSocketRequestException">OBS refuses, for example because there is no such filter.</exception>
    public Task SetSourceFilterSettingsAsync<T>(
        SourceHandle source,
        string filterName,
        T settings,
        JsonTypeInfo<T> typeInfo,
        bool overlay = true,
        CancellationToken cancellationToken = default
    )
        where T : class
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrEmpty(filterName);
        ArgumentNullException.ThrowIfNull(settings);
        return client.Filters.SetSourceFilterSettingsAsync(
            new SetSourceFilterSettingsRequestData(
                filterName: filterName,
                filterSettings: ObsFreeForm.Write(settings, typeInfo, "filterSettings"),
                canvasUuid: source.Canvas.Uuid,
                sourceName: source.Name,
                sourceUuid: source.Uuid,
                overlay: overlay
            ),
            cancellationToken
        );
    }

    /// <summary>Adds a filter to a source.</summary>
    /// <typeparam name="T">The settings type of the filter's kind, which also says the kind.</typeparam>
    /// <param name="source">The source, by name or uuid.</param>
    /// <param name="filterName">The name of the new filter.</param>
    /// <param name="settings">The settings to start with.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when OBS has added the filter.</returns>
    /// <exception cref="ObsWebSocketRequestException">OBS refuses, for example because the name is taken.</exception>
    public Task CreateSourceFilterAsync<T>(
        SourceHandle source,
        string filterName,
        T settings,
        CancellationToken cancellationToken = default
    )
        where T : class, IObsFilterSettings<T> =>
        CreateSourceFilterAsync(
            source,
            filterName,
            T.Kind,
            settings,
            T.TypeInfo,
            cancellationToken
        );

    /// <summary>Adds a filter to a source.</summary>
    /// <typeparam name="T">The type of the settings.</typeparam>
    /// <param name="source">The source, by name or uuid.</param>
    /// <param name="filterName">The name of the new filter.</param>
    /// <param name="filterKind">The kind of the filter.</param>
    /// <param name="settings">The settings to start with.</param>
    /// <param name="typeInfo">What writes <typeparamref name="T"/>, from your own <c>JsonSerializerContext</c>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when OBS has added the filter.</returns>
    /// <exception cref="ObsWebSocketRequestException">OBS refuses, for example because the name is taken.</exception>
    public Task CreateSourceFilterAsync<T>(
        SourceHandle source,
        string filterName,
        string filterKind,
        T settings,
        JsonTypeInfo<T> typeInfo,
        CancellationToken cancellationToken = default
    )
        where T : class
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrEmpty(filterName);
        ArgumentException.ThrowIfNullOrEmpty(filterKind);
        ArgumentNullException.ThrowIfNull(settings);
        return client.Filters.CreateSourceFilterAsync(
            new CreateSourceFilterRequestData(
                filterName: filterName,
                filterKind: filterKind,
                canvasUuid: source.Canvas.Uuid,
                sourceName: source.Name,
                sourceUuid: source.Uuid,
                filterSettings: ObsFreeForm.Write(settings, typeInfo, "filterSettings")
            ),
            cancellationToken
        );
    }

    /// <summary>Gets the settings a kind of filter starts with.</summary>
    /// <typeparam name="T">The settings type of the kind.</typeparam>
    /// <param name="filterKind">The kind, when it is an older version than the one of <typeparamref name="T"/>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="ObsWebSocketRequestException">This OBS does not have the kind.</exception>
    public Task<T> GetSourceFilterDefaultSettingsAsync<T>(
        string? filterKind = null,
        CancellationToken cancellationToken = default
    )
        where T : class, IObsFilterSettings<T> =>
        GetSourceFilterDefaultSettingsAsync(filterKind ?? T.Kind, T.TypeInfo, cancellationToken);

    /// <summary>Gets the settings a kind of filter starts with.</summary>
    /// <typeparam name="T">The type to read the settings as.</typeparam>
    /// <param name="filterKind">The kind.</param>
    /// <param name="typeInfo">What reads <typeparamref name="T"/>, from your own <c>JsonSerializerContext</c>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="ObsWebSocketRequestException">This OBS does not have the kind.</exception>
    public async Task<T> GetSourceFilterDefaultSettingsAsync<T>(
        string filterKind,
        JsonTypeInfo<T> typeInfo,
        CancellationToken cancellationToken = default
    )
        where T : class
    {
        ArgumentException.ThrowIfNullOrEmpty(filterKind);
        GetSourceFilterDefaultSettingsResponseData response = await client
            .Filters.GetSourceFilterDefaultSettingsAsync(
                new GetSourceFilterDefaultSettingsRequestData(filterKind: filterKind),
                cancellationToken
            )
            .ConfigureAwait(false);
        return ObsFreeForm.Required(
            response.GetDefaultFilterSettings(typeInfo),
            "defaultFilterSettings"
        );
    }
}
