namespace ObsWebSocket.Tests.Integration.Requests;

/// <summary>The requests about scenes, and about sources whatever they are.</summary>
internal static class SceneSamples
{
    public static IReadOnlyList<RequestSample> All { get; } =
    [
        new("GetSceneList", (obs, token) => obs.Client.Scenes.GetSceneListAsync(new(), token)),
        new("GetGroupList", (obs, token) => obs.Client.Scenes.GetGroupListAsync(token)),
        new("GetCurrentProgramScene", (obs, token) =>
            obs.Client.Scenes.GetCurrentProgramSceneAsync(token)
        ),
        new("SetCurrentProgramScene", (obs, token) =>
            obs.Client.Scenes.SetCurrentProgramSceneAsync(new(sceneName: obs.Name), token)
        ),
        new("GetCurrentPreviewScene", (obs, token) =>
            obs.InStudioModeAsync(() => obs.Client.Scenes.GetCurrentPreviewSceneAsync(token), token)
        ),
        new("SetCurrentPreviewScene", (obs, token) =>
            obs.InStudioModeAsync(
                () =>
                    obs.Client.Scenes.SetCurrentPreviewSceneAsync(new(sceneName: obs.Name), token),
                token
            )
        ),
        new("CreateScene", CreateAndRemoveAsync),
        new("RemoveScene", CreateAndRemoveAsync),
        new("SetSceneName", async (obs, token) =>
        {
            string renamed = LiveScene.NewName("renamed");
            await obs.Client.Scenes.SetSceneNameAsync(new(renamed, sceneName: obs.Name), token);
            await obs.Client.Scenes.SetSceneNameAsync(new(obs.Name, sceneName: renamed), token);
        }),
        new("GetSceneSceneTransitionOverride", (obs, token) =>
            obs.Client.Scenes.GetSceneSceneTransitionOverrideAsync(new(sceneName: obs.Name), token)
        ),
        new("SetSceneSceneTransitionOverride", (obs, token) =>
            obs.Client.Scenes.SetSceneSceneTransitionOverrideAsync(
                new(sceneName: obs.Name, transitionDuration: 100),
                token
            )
        ),
        new("GetSourceActive", (obs, token) =>
            obs.Client.Sources.GetSourceActiveAsync(new(sourceName: obs.Color), token)
        ),
        new("GetSourceScreenshot", (obs, token) =>
            obs.Client.Sources.GetSourceScreenshotAsync(new("png", sourceName: obs.Color), token)
        ),
        new("SaveSourceScreenshot", async (obs, token) =>
        {
            string path = Path.Combine(Path.GetTempPath(), $"{obs.Name}.png");
            await obs.Client.Sources.SaveSourceScreenshotAsync(
                new(imageFormat: "png", imageFilePath: path, sourceName: obs.Color),
                token
            );
            Assert.IsTrue(File.Exists(path));
            File.Delete(path);
        }),
    ];

    private static async Task CreateAndRemoveAsync(LiveScene obs, CancellationToken token)
    {
        string name = LiveScene.NewName("extra");
        _ = await obs.Client.Scenes.CreateSceneAsync(new(name), token);
        await obs.Client.Scenes.RemoveSceneAsync(new(sceneName: name), token);
    }
}
