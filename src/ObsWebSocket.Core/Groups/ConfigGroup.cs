using System.Text.Json.Serialization.Metadata;
using ObsWebSocket.Core.Protocol.Requests;
using ObsWebSocket.Core.Protocol.Responses;
using ObsWebSocket.Core.Settings;

namespace ObsWebSocket.Core;

/// <summary>Conveniences for the <c>Config</c> category, alongside its generated requests.</summary>
public readonly partial struct ConfigGroup
{
    /// <summary>Gets the settings of the stream service.</summary>
    /// <typeparam name="T">The settings type of the service's kind.</typeparam>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="ObsWebSocketSerializationException">The settings do not have that shape.</exception>
    public Task<T> GetStreamServiceSettingsAsync<T>(CancellationToken cancellationToken = default)
        where T : class, IObsStreamServiceSettings<T> =>
        GetStreamServiceSettingsAsync(T.TypeInfo, cancellationToken);

    /// <summary>Gets the settings of the stream service.</summary>
    /// <typeparam name="T">The type to read the settings as.</typeparam>
    /// <param name="typeInfo">What reads <typeparamref name="T"/>, from your own <c>JsonSerializerContext</c>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="ObsWebSocketSerializationException">The settings do not have that shape.</exception>
    public async Task<T> GetStreamServiceSettingsAsync<T>(
        JsonTypeInfo<T> typeInfo,
        CancellationToken cancellationToken = default
    )
        where T : class
    {
        GetStreamServiceSettingsResponseData response = await client
            .Config.GetStreamServiceSettingsAsync(cancellationToken)
            .ConfigureAwait(false);
        return ObsFreeForm.Required(
            response.GetStreamServiceSettings(typeInfo),
            "streamServiceSettings"
        );
    }

    /// <summary>Sets the stream service and its settings.</summary>
    /// <typeparam name="T">The settings type of the service's kind, which also says the kind.</typeparam>
    /// <param name="settings">The settings.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when OBS has taken the settings.</returns>
    /// <exception cref="ObsWebSocketRequestException">OBS refuses, for example because it is streaming.</exception>
    public Task SetStreamServiceSettingsAsync<T>(
        T settings,
        CancellationToken cancellationToken = default
    )
        where T : class, IObsStreamServiceSettings<T> =>
        SetStreamServiceSettingsAsync(T.Kind, settings, T.TypeInfo, cancellationToken);

    /// <summary>Sets the stream service and its settings.</summary>
    /// <typeparam name="T">The type of the settings.</typeparam>
    /// <param name="streamServiceType">The kind of the service.</param>
    /// <param name="settings">The settings.</param>
    /// <param name="typeInfo">What writes <typeparamref name="T"/>, from your own <c>JsonSerializerContext</c>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when OBS has taken the settings.</returns>
    /// <exception cref="ObsWebSocketRequestException">OBS refuses, for example because it is streaming.</exception>
    public Task SetStreamServiceSettingsAsync<T>(
        string streamServiceType,
        T settings,
        JsonTypeInfo<T> typeInfo,
        CancellationToken cancellationToken = default
    )
        where T : class
    {
        ArgumentException.ThrowIfNullOrEmpty(streamServiceType);
        ArgumentNullException.ThrowIfNull(settings);
        return client.Config.SetStreamServiceSettingsAsync(
            new SetStreamServiceSettingsRequestData(
                streamServiceType: streamServiceType,
                streamServiceSettings: ObsFreeForm.Write(
                    settings,
                    typeInfo,
                    "streamServiceSettings"
                )
            ),
            cancellationToken
        );
    }

    /// <summary>Switches to a scene collection, unless it is the current one.</summary>
    /// <param name="sceneCollectionName">The name of the scene collection.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns><see langword="false"/> when OBS has no scene collection of that name.</returns>
    public async Task<bool> EnsureSceneCollectionActiveAsync(
        string sceneCollectionName,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentException.ThrowIfNullOrEmpty(sceneCollectionName);
        GetSceneCollectionListResponseData collections = await client
            .Config.GetSceneCollectionListAsync(cancellationToken)
            .ConfigureAwait(false);
        if (!collections.SceneCollections.Contains(sceneCollectionName, StringComparer.Ordinal))
        {
            return false;
        }

        if (collections.CurrentSceneCollectionName != sceneCollectionName)
        {
            await client
                .Config.SetCurrentSceneCollectionAsync(
                    new SetCurrentSceneCollectionRequestData(
                        sceneCollectionName: sceneCollectionName
                    ),
                    cancellationToken
                )
                .ConfigureAwait(false);
        }

        return true;
    }

    /// <summary>Switches to a profile, unless it is the current one.</summary>
    /// <param name="profileName">The name of the profile.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns><see langword="false"/> when OBS has no profile of that name.</returns>
    public async Task<bool> EnsureProfileActiveAsync(
        string profileName,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentException.ThrowIfNullOrEmpty(profileName);
        GetProfileListResponseData profiles = await client
            .Config.GetProfileListAsync(cancellationToken)
            .ConfigureAwait(false);
        if (!profiles.Profiles.Contains(profileName, StringComparer.Ordinal))
        {
            return false;
        }

        if (profiles.CurrentProfileName != profileName)
        {
            await client
                .Config.SetCurrentProfileAsync(
                    new SetCurrentProfileRequestData(profileName: profileName),
                    cancellationToken
                )
                .ConfigureAwait(false);
        }

        return true;
    }

    /// <summary>Reads a value from the persistent data of OBS.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="realm">Where the value is: for all of OBS or for the current profile.</param>
    /// <param name="slotName">The name of the value.</param>
    /// <param name="typeInfo">What reads <typeparamref name="T"/>, from your own <c>JsonSerializerContext</c>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The value, or <see langword="null"/> when there is none.</returns>
    /// <exception cref="ObsWebSocketSerializationException">The value does not have that shape.</exception>
    public async Task<T?> GetPersistentDataAsync<T>(
        string realm,
        string slotName,
        JsonTypeInfo<T> typeInfo,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentException.ThrowIfNullOrEmpty(realm);
        ArgumentException.ThrowIfNullOrEmpty(slotName);
        GetPersistentDataResponseData response = await client
            .Config.GetPersistentDataAsync(
                new GetPersistentDataRequestData(realm: realm, slotName: slotName),
                cancellationToken
            )
            .ConfigureAwait(false);
        return response.GetSlotValue(typeInfo);
    }

    /// <summary>Writes a value into the persistent data of OBS.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="realm">Where the value goes: for all of OBS or for the current profile.</param>
    /// <param name="slotName">The name of the value.</param>
    /// <param name="value">The value.</param>
    /// <param name="typeInfo">What writes <typeparamref name="T"/>, from your own <c>JsonSerializerContext</c>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when OBS has stored the value.</returns>
    public Task SetPersistentDataAsync<T>(
        string realm,
        string slotName,
        T value,
        JsonTypeInfo<T> typeInfo,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentException.ThrowIfNullOrEmpty(realm);
        ArgumentException.ThrowIfNullOrEmpty(slotName);
        return client.Config.SetPersistentDataAsync(
            new SetPersistentDataRequestData(
                realm: realm,
                slotName: slotName,
                slotValue: ObsFreeForm.Write(value, typeInfo, "slotValue")
            ),
            cancellationToken
        );
    }
}
