using System.Text.Json.Serialization.Metadata;
using ObsWebSocket.Core.Events.Generated;
using ObsWebSocket.Core.Groups;
using ObsWebSocket.Core.Protocol.Generated;
using ObsWebSocket.Core.Protocol.Requests;
using ObsWebSocket.Core.Protocol.Responses;
using ObsWebSocket.Core.Settings;

namespace ObsWebSocket.Core;

/// <summary>Conveniences for the <c>Outputs</c> category, alongside its generated requests.</summary>
public readonly partial struct OutputsGroup
{
    /// <summary>Gets the settings of an output.</summary>
    /// <typeparam name="T">The settings type of the output's kind.</typeparam>
    /// <param name="outputName">The name of the output.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The settings somebody has set. The others are <see langword="null"/>.</returns>
    /// <exception cref="ObsWebSocketRequestException">OBS refuses, for example because there is no such output.</exception>
    /// <exception cref="ObsWebSocketSerializationException">The settings do not have that shape.</exception>
    public Task<T> GetOutputSettingsAsync<T>(
        string outputName,
        CancellationToken cancellationToken = default
    )
        where T : class, IObsOutputSettings<T> =>
        GetOutputSettingsAsync(outputName, T.TypeInfo, cancellationToken);

    /// <summary>Gets the settings of an output.</summary>
    /// <typeparam name="T">The type to read the settings as.</typeparam>
    /// <param name="outputName">The name of the output.</param>
    /// <param name="typeInfo">What reads <typeparamref name="T"/>, from your own <c>JsonSerializerContext</c>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The settings somebody has set. The others are <see langword="null"/>.</returns>
    /// <exception cref="ObsWebSocketRequestException">OBS refuses, for example because there is no such output.</exception>
    /// <exception cref="ObsWebSocketSerializationException">The settings do not have that shape.</exception>
    public async Task<T> GetOutputSettingsAsync<T>(
        string outputName,
        JsonTypeInfo<T> typeInfo,
        CancellationToken cancellationToken = default
    )
        where T : class
    {
        ArgumentException.ThrowIfNullOrEmpty(outputName);
        GetOutputSettingsResponseData response = await client
            .Outputs.GetOutputSettingsAsync(
                new GetOutputSettingsRequestData(outputName: outputName),
                cancellationToken
            )
            .ConfigureAwait(false);
        return ObsFreeForm.Required(response.GetOutputSettings(typeInfo), "outputSettings");
    }

    /// <summary>Changes the settings of an output.</summary>
    /// <typeparam name="T">The settings type of the output's kind.</typeparam>
    /// <param name="outputName">The name of the output.</param>
    /// <param name="settings">The settings. OBS keeps the ones that are not given.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when OBS has taken the settings.</returns>
    /// <exception cref="ObsWebSocketRequestException">OBS refuses, for example because there is no such output.</exception>
    public Task SetOutputSettingsAsync<T>(
        string outputName,
        T settings,
        CancellationToken cancellationToken = default
    )
        where T : class, IObsOutputSettings<T> =>
        SetOutputSettingsAsync(outputName, settings, T.TypeInfo, cancellationToken);

    /// <summary>Changes the settings of an output.</summary>
    /// <typeparam name="T">The type of the settings.</typeparam>
    /// <param name="outputName">The name of the output.</param>
    /// <param name="settings">The settings. OBS keeps the ones that are not given.</param>
    /// <param name="typeInfo">What writes <typeparamref name="T"/>, from your own <c>JsonSerializerContext</c>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when OBS has taken the settings.</returns>
    /// <exception cref="ObsWebSocketRequestException">OBS refuses, for example because there is no such output.</exception>
    public Task SetOutputSettingsAsync<T>(
        string outputName,
        T settings,
        JsonTypeInfo<T> typeInfo,
        CancellationToken cancellationToken = default
    )
        where T : class
    {
        ArgumentException.ThrowIfNullOrEmpty(outputName);
        ArgumentNullException.ThrowIfNull(settings);
        return client.Outputs.SetOutputSettingsAsync(
            new SetOutputSettingsRequestData(
                outputName: outputName,
                outputSettings: ObsFreeForm.Write(settings, typeInfo, "outputSettings")
            ),
            cancellationToken
        );
    }

    /// <summary>Tells whether the virtual camera is on.</summary>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>Whether it is on.</returns>
    public async Task<bool> IsVirtualCamActiveAsync(CancellationToken cancellationToken = default)
    {
        GetVirtualCamStatusResponseData status = await client
            .Outputs.GetVirtualCamStatusAsync(cancellationToken)
            .ConfigureAwait(false);
        return status.OutputActive;
    }

    /// <summary>Turns the virtual camera on or off and waits until it is.</summary>
    /// <param name="activate">Whether it is to be on.</param>
    /// <param name="timeout">How long to wait, 10 seconds by default.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>
    /// The state it ended in. After turning it on, <see cref="OutputState.Stopped"/> says that it failed to start.
    /// </returns>
    /// <exception cref="ObsWebSocketTimeoutException">OBS did not confirm it in time.</exception>
    public async Task<OutputState> SetVirtualCamActiveAndWaitAsync(
        bool activate,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default
    )
    {
        OutputsGroup outputs = this;
        return await OutputSwitch
            .SetAsync<VirtualcamStateChangedEventArgs>(
                client,
                activate,
                await IsVirtualCamActiveAsync(cancellationToken).ConfigureAwait(false),
                token =>
                    activate
                        ? outputs.StartVirtualCamAsync(token)
                        : outputs.StopVirtualCamAsync(token),
                static changed => changed.EventData.OutputState,
                timeout,
                cancellationToken
            )
            .ConfigureAwait(false);
    }
}
