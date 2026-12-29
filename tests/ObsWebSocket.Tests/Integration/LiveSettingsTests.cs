using System.Text.Json;
using System.Text.Json.Serialization;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Events;
using ObsWebSocket.Core.Protocol.Common;
using ObsWebSocket.Core.Protocol.Responses;
using ObsWebSocket.Core.Settings;

namespace ObsWebSocket.Tests.Integration;

/// <summary>Settings written to a running OBS and read back, as types of the library, own types and JSON.</summary>
/// <param name="testContext">The running test.</param>
[TestClass]
[DoNotParallelize]
[TestCategory("Integration")]
public sealed partial class LiveSettingsTests(TestContext testContext) : LiveTest(testContext)
{
    [TestMethod]
    [BothFormats]
    public async Task InputSettings_WrittenInEachWay_ReadBack(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);
        InputsGroup inputs = obs.Client.Inputs;

        await inputs.SetInputSettingsAsync(
            obs.Color,
            new ColorSourceSettings { Width = 640 },
            cancellationToken: Token
        );
        OwnSize own = await inputs.GetInputSettingsAsync(
            obs.Color,
            SettingsContext.Default.OwnSize,
            Token
        );
        await inputs.SetInputSettingsAsync(
            obs.Color,
            new OwnSize(Width: 800),
            SettingsContext.Default.OwnSize,
            cancellationToken: Token
        );
        ColorSourceSettings library = await inputs.GetInputSettingsAsync<ColorSourceSettings>(
            obs.Color,
            Token
        );
        await inputs.SetInputSettingsAsync(
            new(JsonElement.Parse("""{"width":1024}"""), inputName: obs.Color),
            Token
        );
        GetInputSettingsResponseData json = await obs
            .Client.Input(obs.Color)
            .GetSettingsAsync(Token);

        Assert.AreEqual(640, own.Width);
        Assert.AreEqual(800, library.Width);
        ColorSourceSettings? typed = json.GetInputSettings<ColorSourceSettings>();
        Assert.IsNotNull(json.InputSettings);
        Assert.AreEqual(1024, json.InputSettings.Value.GetProperty("width").GetInt32());
        Assert.IsNotNull(typed);
        Assert.AreEqual(1024, typed.Width);
    }

    [TestMethod]
    [BothFormats]
    public async Task FilterSettings_WrittenInEachWay_ReadBack(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);
        FiltersGroup filters = obs.Client.Filters;

        await filters.SetSourceFilterSettingsAsync(
            obs.Color,
            obs.Filter,
            new ColorCorrectionFilterSettings { Opacity = 0.25 },
            cancellationToken: Token
        );
        OwnOpacity own = await filters.GetSourceFilterSettingsAsync(
            obs.Color,
            obs.Filter,
            SettingsContext.Default.OwnOpacity,
            Token
        );
        await filters.SetSourceFilterSettingsAsync(
            obs.Color,
            obs.Filter,
            new OwnOpacity(Opacity: 0.75),
            SettingsContext.Default.OwnOpacity,
            cancellationToken: Token
        );
        ObsFilter listed = (
            await obs.Client.Source(obs.Color).GetFilterListAsync(Token)
        ).Filters.Single();

        Assert.AreEqual(0.25, own.Opacity);
        ColorCorrectionFilterSettings? correction =
            listed.GetFilterSettings<ColorCorrectionFilterSettings>();
        Assert.IsNotNull(correction);
        Assert.AreEqual(0.75, correction.Opacity);
    }

    // Cut and Fade have no settings and no request adds a transition, so the scene collection has to have a swipe.
    [TestMethod]
    [BothFormats]
    public async Task TransitionSettings_Written_ReadBack(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);
        TransitionsGroup transitions = obs.Client.Transitions;
        GetSceneTransitionListResponseData list = await transitions.GetSceneTransitionListAsync(
            Token
        );
        if (
            list.Transitions.FirstOrDefault(transition =>
                transition.TransitionKind is "swipe_transition"
            )
            is not { } swipe
        )
        {
            ObsLiveEndpoint.Unavailable(
                TestContext,
                "The scene collection has no swipe transition."
            );
            return;
        }

        string before = (await transitions.GetCurrentSceneTransitionAsync(Token)).TransitionName;
        await SetTransitionAsync(obs.Client, before, swipe.TransitionName);
        try
        {
            SwipeTransitionSettings? settings =
                await transitions.GetCurrentSceneTransitionSettingsAsync<SwipeTransitionSettings>(
                    Token
                );
            bool swipeIn = !(settings?.SwipeIn ?? false);
            await transitions.SetCurrentSceneTransitionSettingsAsync(
                new SwipeTransitionSettings { SwipeIn = swipeIn },
                cancellationToken: Token
            );
            SwipeTransitionSettings? after =
                await transitions.GetCurrentSceneTransitionSettingsAsync<SwipeTransitionSettings>(
                    Token
                );
            Assert.IsNotNull(after);
            Assert.AreEqual(swipeIn, after.SwipeIn);
        }
        finally
        {
            await transitions.SetCurrentSceneTransitionAsync(new(before), CancellationToken.None);
        }
    }

    [TestMethod]
    [BothFormats]
    public async Task PersistentData_OwnType_ReadsBack(SerializationFormat format)
    {
        LiveScene obs = await ArrangeAsync(format);
        const string Realm = "OBS_WEBSOCKET_DATA_REALM_GLOBAL";
        // No request empties a slot, so every run writes the same one.
        const string Slot = "obsws-test";
        OwnSlot written = new(LiveScene.NewName("slot"), Seen: true);

        await obs.Client.Config.SetPersistentDataAsync(
            Realm,
            Slot,
            written,
            SettingsContext.Default.OwnSlot,
            Token
        );

        Assert.AreEqual(
            written,
            await obs.Client.Config.GetPersistentDataAsync(
                Realm,
                Slot,
                SettingsContext.Default.OwnSlot,
                Token
            )
        );
    }

    /// <summary>
    /// Sets the transition and waits until OBS has it. OBS answers before that, and drops the request without a word
    /// while another transition runs.
    /// </summary>
    private async Task SetTransitionAsync(ObsWebSocketClient client, string current, string name)
    {
        for (int attempt = 1; current != name; attempt++)
        {
            try
            {
                CurrentSceneTransitionChangedEventArgs changed =
                    await client.SendAndWaitForEventAsync<CurrentSceneTransitionChangedEventArgs>(
                        cancel =>
                            client.Transitions.SetCurrentSceneTransitionAsync(new(name), cancel),
                        e => e.EventData.TransitionName == name,
                        TimeSpan.FromSeconds(1),
                        Token
                    );
                current = changed.EventData.TransitionName;
            }
            catch (ObsWebSocketTimeoutException) when (attempt < 5)
            {
                // The transition that ran is over by the next attempt.
            }
        }
    }

    internal sealed record OwnSize([property: JsonPropertyName("width")] int? Width = null);

    internal sealed record OwnOpacity(
        [property: JsonPropertyName("opacity")] double? Opacity = null
    );

    internal sealed record OwnSlot(string? Label = null, bool? Seen = null);

    [JsonSourceGenerationOptions(
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    )]
    [JsonSerializable(typeof(OwnSize))]
    [JsonSerializable(typeof(OwnOpacity))]
    [JsonSerializable(typeof(OwnSlot))]
    internal sealed partial class SettingsContext : JsonSerializerContext;
}
