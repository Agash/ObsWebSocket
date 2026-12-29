using ObsWebSocket.Core;
using ObsWebSocket.Core.Events;
using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Core.Protocol.Responses;

namespace ObsWebSocket.Tests.Integration;

/// <summary>Records with a running OBS, into a folder of the test.</summary>
/// <param name="testContext">The running test.</param>
[TestClass]
[DoNotParallelize]
[TestCategory("Integration")]
public sealed class LiveRecordTests(TestContext testContext) : LiveTest(testContext)
{
    [TestMethod]
    [BothFormats]
    public async Task Record_StartedWithTheHelper_WritesAFile(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);
        RecordGroup record = obs.Client.Record;
        await RecordIntoOwnFolderAsync(obs, async folder =>
        {
            Assert.AreEqual(
                OutputState.Started,
                await record.SetRecordActiveAndWaitAsync(activate: true, cancellationToken: Token)
            );
            Assert.IsTrue(await record.IsRecordActiveAsync(Token));

            await PauseAndResumeAsync(obs, record.PauseRecordAsync, record.ToggleRecordPauseAsync);
            await TryAsync(() => record.CreateRecordChapterAsync(new(chapterName: "test"), Token));
            await TryAsync(() => record.SplitRecordFileAsync(Token));

            StopRecordResponseData? stopped = null;
            _ = await obs.Client.SendAndWaitForEventAsync<RecordStateChangedEventArgs>(
                async cancel => stopped = await record.StopRecordAsync(cancel),
                changed => changed.EventData.OutputState is OutputState.Stopped,
                Soon,
                Token
            );
            Assert.IsNotNull(stopped);
            Assert.AreEqual(
                Path.GetFullPath(folder),
                Path.GetFullPath(Path.GetDirectoryName(stopped.OutputPath) ?? string.Empty)
            );
            Assert.IsTrue(File.Exists(stopped.OutputPath));
        });
    }

    [TestMethod]
    [BothFormats]
    public async Task ToggleRecordAsync_Twice_StartsAndStops(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);
        await RecordIntoOwnFolderAsync(obs, async folder =>
        {
            // OBS ignores a start while it finishes the recording of an earlier test.
            Assert.AreEqual(
                OutputState.Started,
                await obs.Client.Record.SetRecordActiveAndWaitAsync(
                    activate: true,
                    cancellationToken: Token
                )
            );
            Assert.IsFalse(await ToggleAsync(OutputState.Stopped));
            await WaitUntilFinishedAsync(obs);
            Assert.IsTrue(await ToggleAsync(OutputState.Started));
            await PauseAndResumeAsync(
                obs,
                obs.Client.Record.ToggleRecordPauseAsync,
                obs.Client.Record.ResumeRecordAsync
            );
            Assert.IsNotEmpty(Directory.EnumerateFiles(folder));
        });

        async Task<bool> ToggleAsync(OutputState expected)
        {
            bool active = false;
            _ = await obs.Client.SendAndWaitForEventAsync<RecordStateChangedEventArgs>(
                async cancel =>
                    active = (await obs.Client.Record.ToggleRecordAsync(cancel)).OutputActive,
                changed => changed.EventData.OutputState == expected,
                Soon,
                Token
            );
            return active;
        }
    }

    // OBS answers and ignores the pause when the recording uses the encoder of the stream.
    private async Task PauseAndResumeAsync(
        LiveScene obs,
        Func<CancellationToken, Task> pause,
        Func<CancellationToken, Task> resume
    )
    {
        try
        {
            await WaitForAsync(pause, OutputState.Paused);
        }
        catch (ObsWebSocketTimeoutException)
        {
            TestContext.WriteLine("This OBS does not pause.");
            return;
        }

        Assert.IsTrue((await obs.Client.Record.GetRecordStatusAsync(Token)).OutputPaused);
        await WaitForAsync(resume, OutputState.Resumed);
        Assert.IsFalse((await obs.Client.Record.GetRecordStatusAsync(Token)).OutputPaused);

        async Task WaitForAsync(Func<CancellationToken, Task> send, OutputState expected)
        {
            // A recording that is paused and resumed within a few frames never ends in OBS.
            await Task.Delay(TimeSpan.FromMilliseconds(200), TimeProvider.System, Token);
            _ = await obs.Client.SendAndWaitForEventAsync<RecordStateChangedEventArgs>(
                send,
                changed => changed.EventData.OutputState == expected,
                TimeSpan.FromSeconds(3),
                Token
            );
        }
    }

    private async Task WaitUntilFinishedAsync(LiveScene obs)
    {
        using PeriodicTimer timer = new(TimeSpan.FromMilliseconds(50), TimeProvider.System);
        while (await obs.Client.Record.IsRecordActiveAsync(Token))
        {
            _ = await timer.WaitForNextTickAsync(Token);
        }
    }

    // A recording right after another also shows that the helper gets past what OBS ignores.
    private async Task RecordIntoOwnFolderAsync(LiveScene obs, Func<string, Task> action)
    {
        string before = (await obs.Client.Config.GetRecordDirectoryAsync(Token)).RecordDirectory;
        DirectoryInfo folder = Directory.CreateTempSubdirectory("obsws-test-");
        await obs.Client.Config.SetRecordDirectoryAsync(new(folder.FullName), Token);
        try
        {
            await action(folder.FullName);
        }
        finally
        {
            _ = await obs.Client.Record.SetRecordActiveAndWaitAsync(
                activate: false,
                cancellationToken: CancellationToken.None
            );
            await obs.Client.Config.SetRecordDirectoryAsync(new(before), CancellationToken.None);
            // OBS keeps the file open until then.
            await WaitUntilFinishedAsync(obs);
            folder.Delete(recursive: true);
        }
    }

    // The container decides whether these work.
    private async Task TryAsync(Func<Task> send)
    {
        try
        {
            await send();
        }
        catch (ObsWebSocketRequestException refusal)
            when (refusal.StatusCode is RequestStatusCode.RequestProcessingFailed)
        {
            TestContext.WriteLine(refusal.Message);
        }
    }
}
