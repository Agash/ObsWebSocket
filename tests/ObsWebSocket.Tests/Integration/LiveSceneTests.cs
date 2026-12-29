using ObsWebSocket.Core;
using ObsWebSocket.Core.Protocol.Responses;

namespace ObsWebSocket.Tests.Integration;

/// <summary>The helpers for scenes, their items and sources against a running OBS.</summary>
/// <param name="testContext">The running test.</param>
[TestClass]
[DoNotParallelize]
[TestCategory("Integration")]
public sealed class LiveSceneTests(TestContext testContext) : LiveTest(testContext)
{
    private const string Absent = "obsws-test-absent";

    [TestMethod]
    [BothFormats]
    public async Task ExistsAsync_ThereOrMissing_SaysWhich(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);

        Assert.IsTrue(await obs.Client.Scenes.SceneExistsAsync(obs.Name, Token));
        Assert.IsFalse(await obs.Client.Scenes.SceneExistsAsync(Absent, Token));
        Assert.IsTrue(await obs.Client.Sources.SourceExistsAsync(obs.Color, Token));
        Assert.IsFalse(await obs.Client.Sources.SourceExistsAsync(Absent, Token));
        Assert.AreEqual(
            obs.ColorItem,
            await obs.Client.SceneItems.FindSceneItemIdAsync(obs.Name, obs.Color, Token)
        );
        Assert.IsNull(await obs.Client.SceneItems.FindSceneItemIdAsync(obs.Name, Absent, Token));
    }

    [TestMethod]
    [BothFormats]
    public async Task SwitchProgramSceneAndWaitAsync_AnotherOrTheSame_IsInTheProgram(
        SerializationFormat format
    )
    {
        LiveScene obs = await ArrangeAsync(format);

        await obs.Client.Scenes.SwitchProgramSceneAndWaitAsync(obs.Name, cancellationToken: Token);
        await obs.Client.Scenes.SwitchProgramSceneAndWaitAsync(obs.Name, cancellationToken: Token);

        Assert.AreEqual(
            obs.Name,
            (await obs.Client.Scenes.GetCurrentProgramSceneAsync(Token)).SceneName
        );
    }

    [TestMethod]
    [BothFormats]
    public async Task SwitchPreviewSceneAndWaitAsync_StudioMode_IsInThePreview(
        SerializationFormat format
    )
    {
        LiveScene obs = await ArrangeAsync(format);
        await obs.InStudioModeAsync(
            async () =>
            {
                await obs.Client.Scenes.SwitchPreviewSceneAndWaitAsync(
                    obs.Name,
                    cancellationToken: Token
                );
                GetCurrentPreviewSceneResponseData preview =
                    await obs.Client.Scenes.GetCurrentPreviewSceneAsync(Token);
                Assert.AreEqual(obs.Name, preview.SceneName);
            },
            Token
        );
    }

    [TestMethod]
    [BothFormats]
    public async Task ToggleSceneItemEnabledAsync_Hidden_ShowsIt(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);

        await obs.Client.SceneItems.SetSceneItemEnabledAsync(
            obs.Name,
            obs.Color,
            isEnabled: false,
            Token
        );

        Assert.IsTrue(
            await obs.Client.SceneItems.ToggleSceneItemEnabledAsync(obs.Name, obs.Color, Token)
        );
    }

    [TestMethod]
    [BothFormats]
    public async Task Screenshot_AsBytesOrFile_IsAPng(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);
        string path = Path.Combine(Path.GetTempPath(), $"{obs.Name}.png");

        byte[] bytes = await obs.Client.Sources.GetSourceScreenshotBytesAsync(
            obs.Name,
            cancellationToken: Token
        );
        await obs.Client.Sources.SaveSourceScreenshotToFileAsync(
            obs.Name,
            path,
            cancellationToken: Token
        );
        byte[] file = await File.ReadAllBytesAsync(path, Token);
        File.Delete(path);

        Assert.IsTrue(IsPng(bytes));
        Assert.IsTrue(IsPng(file));
    }

    private static bool IsPng(ReadOnlySpan<byte> image) =>
        image.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
}
