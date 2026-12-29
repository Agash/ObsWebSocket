using ObsWebSocket.Core;
using ObsWebSocket.Core.Events;
using ObsWebSocket.Core.Handles;
using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Core.Protocol.Responses;

namespace ObsWebSocket.Tests.Integration;

/// <summary>The helpers for inputs against a running OBS.</summary>
/// <param name="testContext">The running test.</param>
[TestClass]
[DoNotParallelize]
[TestCategory("Integration")]
public sealed class LiveInputTests(TestContext testContext) : LiveTest(testContext)
{
    [TestMethod]
    [BothFormats]
    public async Task SetInputVolumeAsync_DecibelsOrFactor_ReadsBack(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);
        InputOperations audio = obs.Client.Input(obs.Audio);

        await obs.Client.Inputs.SetInputVolumeDbAsync(obs.Audio, -6, Token);
        GetInputVolumeResponseData decibels = await audio.GetVolumeAsync(Token);
        await obs.Client.Inputs.SetInputVolumeMulAsync(obs.Audio, 0.25, Token);
        GetInputVolumeResponseData factor = await audio.GetVolumeAsync(Token);

        Assert.AreEqual(-6.0, decibels.InputVolumeDb ?? 0, 0.01);
        Assert.AreEqual(0.25, factor.InputVolumeMul, 0.001);
    }

    [TestMethod]
    [BothFormats]
    public async Task SetAudioSyncOffsetAsync_Negative_ReadsBack(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);
        InputOperations audio = obs.Client.Input(obs.Audio);

        await audio.SetAudioSyncOffsetAsync(-125, Token);

        Assert.AreEqual(-125, (await audio.GetAudioSyncOffsetAsync(Token)).InputAudioSyncOffset);
    }

    [TestMethod]
    [BothFormats]
    public async Task MediaHelpers_ClipPlaying_ChangeItsState(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);
        InputOperations media = obs.Client.Input(obs.Media);

        await obs.PlayMediaAsync(Token);
        Assert.AreEqual(MediaState.Playing, (await media.GetMediaStatusAsync(Token)).MediaState);
        await WaitForAsync(obs.Client.MediaInputs.PauseMediaAsync, MediaInputAction.Pause);
        Assert.AreEqual(MediaState.Paused, (await media.GetMediaStatusAsync(Token)).MediaState);
        await WaitForAsync(obs.Client.MediaInputs.PlayMediaAsync, MediaInputAction.Play);
        Assert.AreEqual(MediaState.Playing, (await media.GetMediaStatusAsync(Token)).MediaState);
        await WaitForAsync(obs.Client.MediaInputs.StopMediaAsync, MediaInputAction.Stop);
        Assert.AreEqual(MediaState.Stopped, (await media.GetMediaStatusAsync(Token)).MediaState);
        await WaitForAsync(obs.Client.MediaInputs.RestartMediaAsync, MediaInputAction.Restart);
        Assert.AreEqual(MediaState.Playing, (await media.GetMediaStatusAsync(Token)).MediaState);

        // OBS answers before it has done it.
        Task WaitForAsync(
            Func<InputHandle, CancellationToken, Task> send,
            MediaInputAction action
        ) =>
            obs.Client.SendAndWaitForEventAsync<MediaInputActionTriggeredEventArgs>(
                cancel => send(obs.Media, cancel),
                triggered =>
                    triggered.EventData.InputName == obs.Media
                    && triggered.EventData.MediaAction == action,
                Soon,
                Token
            );
    }
}
