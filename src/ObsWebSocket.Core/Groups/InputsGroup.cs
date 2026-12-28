using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Logging;
using ObsWebSocket.Core.Handles;
using ObsWebSocket.Core.Protocol.Common;
using ObsWebSocket.Core.Protocol.Generated;
using ObsWebSocket.Core.Protocol.Requests;
using ObsWebSocket.Core.Protocol.Responses;
using ObsWebSocket.Core.Settings;

namespace ObsWebSocket.Core;

/// <summary>Conveniences for the <c>Inputs</c> category, alongside its generated requests.</summary>
public readonly partial struct InputsGroup
{
    /// <summary>Changes the text of a text input.</summary>
    /// <param name="input">The input, by name or uuid.</param>
    /// <param name="text">The text.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when OBS has taken the text.</returns>
    /// <remarks>The text sources of every platform keep their text under the same key.</remarks>
    public Task SetInputTextAsync(
        InputHandle input,
        string text,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(text);
        return SetInputSettingsAsync(
            input,
            new TextGdiPlusSettings { Text = text },
            overlay: true,
            cancellationToken
        );
    }

    /// <summary>Mutes and unmutes several inputs at once.</summary>
    /// <param name="inputMutes">The inputs, each with whether it is to be muted.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>One result for each input, in the same order. One OBS refuses does not stop the others.</returns>
    public async Task<BatchResults> SetInputMutesAsync(
        IEnumerable<(InputHandle Input, bool IsMuted)> inputMutes,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(inputMutes);
        ObsBatchBuilder batch = [];
        List<InputHandle> inputs = [];
        foreach ((InputHandle input, bool isMuted) in inputMutes)
        {
            _ = batch.Inputs.SetInputMute(
                new SetInputMuteRequestData(
                    inputMuted: isMuted,
                    inputName: input.Name,
                    inputUuid: input.Uuid
                )
            );
            inputs.Add(input);
        }

        if (inputs.Count == 0)
        {
            client.Logger.LogNoInputMutesToSet();
            return new BatchResults([]);
        }

        // Serial keeps each result paired with the input at the same position.
        BatchResults results = await client
            .CallBatchAsync(
                batch,
                executionType: RequestBatchExecutionType.SerialRealtime,
                haltOnFailure: false,
                cancellationToken: cancellationToken
            )
            .ConfigureAwait(false);
        for (int i = 0; i < results.Count; i++)
        {
            if (!results[i].Status.Result && client.Logger.IsEnabled(LogLevel.Warning))
            {
                client.Logger.LogInputMuteRejected(
                    inputs[i].ToString(),
                    results[i].Status.Code,
                    results[i].Status.Comment ?? "no comment"
                );
            }
        }

        return results;
    }

    /// <summary>Gets the settings of an input.</summary>
    /// <typeparam name="T">The settings type of the input's kind.</typeparam>
    /// <param name="input">The input, by name or uuid.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The settings somebody has set. The others are <see langword="null"/>.</returns>
    /// <exception cref="ObsWebSocketRequestException">OBS refuses, for example because there is no such input.</exception>
    /// <exception cref="ObsWebSocketSerializationException">The settings do not have that shape.</exception>
    public Task<T> GetInputSettingsAsync<T>(
        InputHandle input,
        CancellationToken cancellationToken = default
    )
        where T : class, IObsInputSettings<T> =>
        GetInputSettingsAsync(input, T.TypeInfo, cancellationToken);

    /// <summary>Gets the settings of an input.</summary>
    /// <typeparam name="T">The type to read the settings as.</typeparam>
    /// <param name="input">The input, by name or uuid.</param>
    /// <param name="typeInfo">What reads <typeparamref name="T"/>, from your own <c>JsonSerializerContext</c>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The settings somebody has set. The others are <see langword="null"/>.</returns>
    /// <exception cref="ObsWebSocketRequestException">OBS refuses, for example because there is no such input.</exception>
    /// <exception cref="ObsWebSocketSerializationException">The settings do not have that shape.</exception>
    public async Task<T> GetInputSettingsAsync<T>(
        InputHandle input,
        JsonTypeInfo<T> typeInfo,
        CancellationToken cancellationToken = default
    )
        where T : class
    {
        ArgumentNullException.ThrowIfNull(input);
        GetInputSettingsResponseData response = await client
            .Inputs.GetInputSettingsAsync(
                new GetInputSettingsRequestData(inputName: input.Name, inputUuid: input.Uuid),
                cancellationToken
            )
            .ConfigureAwait(false);
        return ObsFreeForm.Required(response.GetInputSettings(typeInfo), "inputSettings");
    }

    /// <summary>Changes the settings of an input.</summary>
    /// <typeparam name="T">The settings type of the input's kind.</typeparam>
    /// <param name="input">The input, by name or uuid.</param>
    /// <param name="settings">The settings.</param>
    /// <param name="overlay">
    /// <see langword="true"/> to keep the settings that are not given, <see langword="false"/> to reset them.
    /// </param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when OBS has taken the settings.</returns>
    /// <exception cref="ObsWebSocketRequestException">OBS refuses, for example because there is no such input.</exception>
    public Task SetInputSettingsAsync<T>(
        InputHandle input,
        T settings,
        bool overlay = true,
        CancellationToken cancellationToken = default
    )
        where T : class, IObsInputSettings<T> =>
        SetInputSettingsAsync(input, settings, T.TypeInfo, overlay, cancellationToken);

    /// <summary>Changes the settings of an input.</summary>
    /// <typeparam name="T">The type of the settings.</typeparam>
    /// <param name="input">The input, by name or uuid.</param>
    /// <param name="settings">The settings.</param>
    /// <param name="typeInfo">What writes <typeparamref name="T"/>, from your own <c>JsonSerializerContext</c>.</param>
    /// <param name="overlay">
    /// <see langword="true"/> to keep the settings that are not given, <see langword="false"/> to reset them.
    /// </param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when OBS has taken the settings.</returns>
    /// <exception cref="ObsWebSocketRequestException">OBS refuses, for example because there is no such input.</exception>
    public Task SetInputSettingsAsync<T>(
        InputHandle input,
        T settings,
        JsonTypeInfo<T> typeInfo,
        bool overlay = true,
        CancellationToken cancellationToken = default
    )
        where T : class
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(settings);
        return client.Inputs.SetInputSettingsAsync(
            new SetInputSettingsRequestData(
                inputSettings: ObsFreeForm.Write(settings, typeInfo, "inputSettings"),
                inputName: input.Name,
                inputUuid: input.Uuid,
                overlay: overlay
            ),
            cancellationToken
        );
    }

    /// <summary>Creates an input and adds it to a scene.</summary>
    /// <typeparam name="T">The settings type of the input's kind, which also says the kind.</typeparam>
    /// <param name="scene">The scene, by name or uuid.</param>
    /// <param name="inputName">The name of the new input.</param>
    /// <param name="settings">The settings to start with.</param>
    /// <param name="sceneItemEnabled">Whether the scene shows it right away.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The uuid of the input and the id of its item in the scene.</returns>
    /// <exception cref="ObsWebSocketRequestException">
    /// OBS refuses, for example because the name is taken or because it does not have the kind on this platform.
    /// </exception>
    public Task<CreateInputResponseData> CreateInputAsync<T>(
        SceneHandle scene,
        string inputName,
        T settings,
        bool sceneItemEnabled = true,
        CancellationToken cancellationToken = default
    )
        where T : class, IObsInputSettings<T> =>
        CreateInputAsync(
            scene,
            inputName,
            T.Kind,
            settings,
            T.TypeInfo,
            sceneItemEnabled,
            cancellationToken
        );

    /// <summary>Creates an input and adds it to a scene.</summary>
    /// <typeparam name="T">The type of the settings.</typeparam>
    /// <param name="scene">The scene, by name or uuid.</param>
    /// <param name="inputName">The name of the new input.</param>
    /// <param name="inputKind">The kind of the input.</param>
    /// <param name="settings">The settings to start with.</param>
    /// <param name="typeInfo">What writes <typeparamref name="T"/>, from your own <c>JsonSerializerContext</c>.</param>
    /// <param name="sceneItemEnabled">Whether the scene shows it right away.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The uuid of the input and the id of its item in the scene.</returns>
    /// <exception cref="ObsWebSocketRequestException">
    /// OBS refuses, for example because the name is taken or because it does not have the kind on this platform.
    /// </exception>
    public Task<CreateInputResponseData> CreateInputAsync<T>(
        SceneHandle scene,
        string inputName,
        string inputKind,
        T settings,
        JsonTypeInfo<T> typeInfo,
        bool sceneItemEnabled = true,
        CancellationToken cancellationToken = default
    )
        where T : class
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentException.ThrowIfNullOrEmpty(inputName);
        ArgumentException.ThrowIfNullOrEmpty(inputKind);
        ArgumentNullException.ThrowIfNull(settings);
        return client.Inputs.CreateInputAsync(
            new CreateInputRequestData(
                inputName: inputName,
                inputKind: inputKind,
                canvasUuid: scene.Canvas.Uuid,
                sceneName: scene.Name,
                sceneUuid: scene.Uuid,
                inputSettings: ObsFreeForm.Write(settings, typeInfo, "inputSettings"),
                sceneItemEnabled: sceneItemEnabled
            ),
            cancellationToken
        );
    }

    /// <summary>Gets the settings a kind of input starts with.</summary>
    /// <typeparam name="T">The settings type of the kind.</typeparam>
    /// <param name="inputKind">The kind, when it is an older version than the one of <typeparamref name="T"/>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="ObsWebSocketRequestException">This OBS does not have the kind.</exception>
    public Task<T> GetInputDefaultSettingsAsync<T>(
        string? inputKind = null,
        CancellationToken cancellationToken = default
    )
        where T : class, IObsInputSettings<T> =>
        GetInputDefaultSettingsAsync(inputKind ?? T.Kind, T.TypeInfo, cancellationToken);

    /// <summary>Gets the settings a kind of input starts with.</summary>
    /// <typeparam name="T">The type to read the settings as.</typeparam>
    /// <param name="inputKind">The kind.</param>
    /// <param name="typeInfo">What reads <typeparamref name="T"/>, from your own <c>JsonSerializerContext</c>.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="ObsWebSocketRequestException">This OBS does not have the kind.</exception>
    public async Task<T> GetInputDefaultSettingsAsync<T>(
        string inputKind,
        JsonTypeInfo<T> typeInfo,
        CancellationToken cancellationToken = default
    )
        where T : class
    {
        ArgumentException.ThrowIfNullOrEmpty(inputKind);
        GetInputDefaultSettingsResponseData response = await client
            .Inputs.GetInputDefaultSettingsAsync(
                new GetInputDefaultSettingsRequestData(inputKind: inputKind),
                cancellationToken
            )
            .ConfigureAwait(false);
        return ObsFreeForm.Required(
            response.GetDefaultInputSettings(typeInfo),
            "defaultInputSettings"
        );
    }

    /// <summary>Sets the volume of an input in decibels.</summary>
    /// <param name="input">The input, by name or uuid.</param>
    /// <param name="volumeDb">The volume, from -100 to 26.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when OBS has set the volume.</returns>
    public Task SetInputVolumeDbAsync(
        InputHandle input,
        double volumeDb,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(input);
        return client.Inputs.SetInputVolumeAsync(
            new SetInputVolumeRequestData
            {
                InputName = input.Name,
                InputUuid = input.Uuid,
                InputVolumeDb = volumeDb,
            },
            cancellationToken
        );
    }

    /// <summary>Sets the volume of an input as a factor.</summary>
    /// <param name="input">The input, by name or uuid.</param>
    /// <param name="volumeMul">The volume, from 0 to 20, where 1 leaves it as it is.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when OBS has set the volume.</returns>
    public Task SetInputVolumeMulAsync(
        InputHandle input,
        double volumeMul,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(input);
        return client.Inputs.SetInputVolumeAsync(
            new SetInputVolumeRequestData
            {
                InputName = input.Name,
                InputUuid = input.Uuid,
                InputVolumeMul = volumeMul,
            },
            cancellationToken
        );
    }

    /// <summary>
    /// Looks up an input's uuid, so the handle survives a rename.
    /// </summary>
    /// <param name="input">The input to resolve. Already-resolved handles are returned unchanged.</param>
    /// <param name="cancellationToken">A token to cancel the lookup.</param>
    /// <exception cref="ObsWebSocketResourceNotFoundException">
    /// Thrown when no input has that name, listing the inputs that do exist.
    /// </exception>
    public async ValueTask<InputHandle> ResolveAsync(
        InputHandle input,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.IsResolved)
        {
            return input;
        }

        GetInputListResponseData inputs = await this.GetInputListAsync(
                new GetInputListRequestData(),
                cancellationToken
            )
            .ConfigureAwait(false);

        ObsInput? match = inputs.Inputs.FirstOrDefault(i =>
            string.Equals(i.InputName, input.Name, StringComparison.Ordinal)
        );

        return match is not null
            ? InputHandle.FromUuid(match.InputUuid)
            : throw ObsWebSocketResourceNotFoundException.For(
                "input",
                input.RequiredName,
                [.. inputs.Inputs.Select(i => i.InputName)],
                canvas: null
            );
    }
}
