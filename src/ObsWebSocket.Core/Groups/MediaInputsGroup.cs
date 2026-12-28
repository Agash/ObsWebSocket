using ObsWebSocket.Core.Handles;
using ObsWebSocket.Core.Protocol.Generated;
using ObsWebSocket.Core.Protocol.Requests;

namespace ObsWebSocket.Core;

/// <summary>
/// Conveniences for the <c>MediaInputs</c> category, alongside its generated requests.
/// </summary>
public readonly partial struct MediaInputsGroup
{
    /// <summary>
    /// Triggers a media action on an input using the typed <see cref="MediaInputAction"/> enum
    /// rather than a protocol string constant.
    /// </summary>
    /// <param name="input">The media input, by name or uuid.</param>
    /// <param name="action">The transport action to perform.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <exception cref="ObsWebSocketException">Thrown if OBS rejects the request.</exception>
    /// <exception cref="ObsWebSocketNotConnectedException">Thrown if the client is not connected.</exception>
    public async Task TriggerMediaActionAsync(
        InputHandle input,
        MediaInputAction action,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(input);

        await client
            .MediaInputs.TriggerMediaInputActionAsync(
                new TriggerMediaInputActionRequestData
                {
                    InputName = input.Name,
                    InputUuid = input.Uuid,
                    MediaAction = action,
                },
                cancellationToken
            )
            .ConfigureAwait(false);
    }

    /// <summary>Plays a media input.</summary>
    public Task PlayMediaAsync(InputHandle input, CancellationToken cancellationToken = default) =>
        client.MediaInputs.TriggerMediaActionAsync(input, MediaInputAction.Play, cancellationToken);

    /// <summary>Pauses a media input.</summary>
    public Task PauseMediaAsync(InputHandle input, CancellationToken cancellationToken = default) =>
        client.MediaInputs.TriggerMediaActionAsync(
            input,
            MediaInputAction.Pause,
            cancellationToken
        );

    /// <summary>Stops a media input.</summary>
    public Task StopMediaAsync(InputHandle input, CancellationToken cancellationToken = default) =>
        client.MediaInputs.TriggerMediaActionAsync(input, MediaInputAction.Stop, cancellationToken);

    /// <summary>Restarts a media input from the beginning.</summary>
    public Task RestartMediaAsync(
        InputHandle input,
        CancellationToken cancellationToken = default
    ) =>
        client.MediaInputs.TriggerMediaActionAsync(
            input,
            MediaInputAction.Restart,
            cancellationToken
        );
}
