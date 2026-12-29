using ObsWebSocket.Core;
using ObsWebSocket.Core.Events;
using ObsWebSocket.Core.Protocol.Common;
using ObsWebSocket.Core.Protocol.Responses;

namespace ObsWebSocket.Tests.Integration;

/// <summary>Profiles, scene collections and canvases of a running OBS.</summary>
/// <param name="testContext">The running test.</param>
[TestClass]
[DoNotParallelize]
[TestCategory("Integration")]
public sealed class LiveConfigTests(TestContext testContext) : LiveTest(testContext)
{
    private const string Absent = "obsws-test-absent";

    // OBS goes on writing into the folder of a profile that is removed while it is in use (#42), so the one from before
    // comes back first. It answers before it has switched.
    [TestMethod]
    [BothFormats]
    public async Task Profile_CreatedLeftAndRemoved_IsGone(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);
        string before = (await obs.Client.Config.GetProfileListAsync(Token)).CurrentProfileName;
        string own = LiveScene.NewName("profile");

        _ = await obs.Client.SendAndWaitForEventAsync<CurrentProfileChangedEventArgs>(
            cancel => obs.Client.Config.CreateProfileAsync(new(own), cancel),
            changed => changed.EventData.ProfileName == own,
            Soon,
            Token
        );
        _ = await obs.Client.SendAndWaitForEventAsync<CurrentProfileChangedEventArgs>(
            cancel => obs.Client.Config.SetCurrentProfileAsync(new(before), cancel),
            changed => changed.EventData.ProfileName == before,
            Soon,
            Token
        );
        _ = await obs.Client.SendAndWaitForEventAsync<ProfileListChangedEventArgs>(
            cancel => obs.Client.Config.RemoveProfileAsync(new(own), cancel),
            changed => !changed.EventData.Profiles.Contains(own),
            Soon,
            Token
        );

        GetProfileListResponseData after = await obs.Client.Config.GetProfileListAsync(Token);
        Assert.AreEqual(before, after.CurrentProfileName);
        Assert.DoesNotContain(own, after.Profiles);
    }

    [TestMethod]
    [BothFormats]
    public async Task EnsureActiveAsync_ActiveOrMissing_SaysWhich(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);
        ConfigGroup config = obs.Client.Config;
        string profile = (await config.GetProfileListAsync(Token)).CurrentProfileName;
        string collection = (
            await config.GetSceneCollectionListAsync(Token)
        ).CurrentSceneCollectionName;

        Assert.IsTrue(await config.EnsureProfileActiveAsync(profile, Token));
        Assert.IsFalse(await config.EnsureProfileActiveAsync(Absent, Token));
        Assert.IsTrue(await config.EnsureSceneCollectionActiveAsync(collection, Token));
        Assert.IsFalse(await config.EnsureSceneCollectionActiveAsync(Absent, Token));
    }

    [TestMethod]
    [BothFormats]
    public async Task GetCanvasListAsync_AnyObs_HasTheMainCanvas(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);

        GetCanvasListResponseData canvases = await obs.Client.Canvases.GetCanvasListAsync(Token);
        GetVideoSettingsResponseData video = await obs.Client.Config.GetVideoSettingsAsync(Token);

        ObsCanvas main = canvases.Canvases.Single(canvas => canvas.CanvasFlags.Main);
        Assert.AreEqual(video.BaseWidth, main.CanvasVideoSettings.BaseWidth);
        Assert.AreEqual(video.FpsNumerator, main.CanvasVideoSettings.FpsNumerator);
    }
}
