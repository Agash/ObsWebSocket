using System.Text.Json.Serialization.Metadata;
using ObsWebSocket.Core.Protocol.Requests;
using ObsWebSocket.Core.Protocol.Responses;
using ObsWebSocket.Core.Settings;

namespace ObsWebSocket.Core;

/// <summary>Conveniences for the <c>Transitions</c> category, alongside its generated requests.</summary>
public readonly partial struct TransitionsGroup
{
    /// <summary>Gets the settings of the current scene transition.</summary>
    /// <typeparam name="T">The settings type of the transition's kind.</typeparam>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The settings, or <see langword="null"/> when the transition has none, as a cut.</returns>
    /// <exception cref="ObsWebSocketSerializationException">The settings do not have that shape.</exception>
    public Task<T?> GetCurrentSceneTransitionSettingsAsync<T>(
        CancellationToken cancellationToken = default
    )
        where T : class, IObsTransitionSettings<T> =>
        GetCurrentSceneTransitionSettingsAsync(T.TypeInfo, cancellationToken);

    /// <summary>Gets the settings of the current scene transition.</summary>
    /// <typeparam name="T">The type to read the settings as.</typeparam>
    /// <param name="typeInfo">What reads <typeparamref name="T"/>, from your own <c>JsonSerializerContext</c>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The settings, or <see langword="null"/> when the transition has none, as a cut.</returns>
    /// <exception cref="ObsWebSocketSerializationException">The settings do not have that shape.</exception>
    public async Task<T?> GetCurrentSceneTransitionSettingsAsync<T>(
        JsonTypeInfo<T> typeInfo,
        CancellationToken cancellationToken = default
    )
        where T : class
    {
        GetCurrentSceneTransitionResponseData response = await client
            .Transitions.GetCurrentSceneTransitionAsync(cancellationToken)
            .ConfigureAwait(false);
        return response.GetTransitionSettings(typeInfo);
    }

    /// <summary>Changes the settings of the current scene transition.</summary>
    /// <typeparam name="T">The settings type of the transition's kind.</typeparam>
    /// <param name="settings">The settings.</param>
    /// <param name="overlay">
    /// <see langword="true"/> to keep the settings that are not given, <see langword="false"/> to reset them.
    /// </param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when OBS has taken the settings.</returns>
    /// <exception cref="ObsWebSocketRequestException">OBS refuses, for example because the transition has no settings.</exception>
    public Task SetCurrentSceneTransitionSettingsAsync<T>(
        T settings,
        bool overlay = true,
        CancellationToken cancellationToken = default
    )
        where T : class, IObsTransitionSettings<T> =>
        SetCurrentSceneTransitionSettingsAsync(settings, T.TypeInfo, overlay, cancellationToken);

    /// <summary>Changes the settings of the current scene transition.</summary>
    /// <typeparam name="T">The type of the settings.</typeparam>
    /// <param name="settings">The settings.</param>
    /// <param name="typeInfo">What writes <typeparamref name="T"/>, from your own <c>JsonSerializerContext</c>.</param>
    /// <param name="overlay">
    /// <see langword="true"/> to keep the settings that are not given, <see langword="false"/> to reset them.
    /// </param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when OBS has taken the settings.</returns>
    /// <exception cref="ObsWebSocketRequestException">OBS refuses, for example because the transition has no settings.</exception>
    public Task SetCurrentSceneTransitionSettingsAsync<T>(
        T settings,
        JsonTypeInfo<T> typeInfo,
        bool overlay = true,
        CancellationToken cancellationToken = default
    )
        where T : class
    {
        ArgumentNullException.ThrowIfNull(settings);
        return client.Transitions.SetCurrentSceneTransitionSettingsAsync(
            new SetCurrentSceneTransitionSettingsRequestData(
                transitionSettings: ObsFreeForm.Write(settings, typeInfo, "transitionSettings"),
                overlay: overlay
            ),
            cancellationToken
        );
    }
}
