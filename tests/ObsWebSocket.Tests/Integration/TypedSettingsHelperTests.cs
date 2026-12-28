using System.Text.Json.Serialization;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Events.Generated;
using ObsWebSocket.Core.Protocol.Common;
using ObsWebSocket.Core.Protocol.Responses;
using ObsWebSocket.Core.Settings;

namespace ObsWebSocket.Tests.Integration;

/// <summary>
/// Covers the typed settings helpers on each group: read as a library type, read as a raw
/// element, and write back what was read.
/// </summary>
[TestClass]
[DoNotParallelize]
[TestCategory("Integration")]
public sealed class TypedSettingsHelperTests
{
    private const int TimeoutMs = 120_000;

    /// <summary>Gets or sets the context MSTest assigns, used for cancellation.</summary>
    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [Timeout(TimeoutMs, CooperativeCancellation = true)]
    public async Task TransitionSettings_LiveObs_RoundTrip()
    {
        CancellationToken token = TestContext.CancellationToken;
        await using LiveClient live = await LiveClient
            .ConnectAsync(SerializationFormat.Json, TestContext)
            .ConfigureAwait(false);

        GetSceneTransitionListResponseData transitions = await live
            .Client.Transitions.GetSceneTransitionListAsync(token)
            .ConfigureAwait(false);

        // Chosen by kind rather than taken from whichever is active: the built-in Cut and Fade
        // have no properties, and the record below models a swipe. obs-websocket cannot create a
        // transition, so one has to come from the scene collection, as the CI collection's does.
        ObsTransition? swipe = transitions.Transitions.FirstOrDefault(t =>
            t.TransitionKind == "swipe_transition"
        );
        if (swipe is null)
        {
            ObsLiveEndpoint.Unavailable(
                TestContext,
                "This scene collection has no swipe transition, and obs-websocket cannot add one."
            );
        }

        string? original = transitions.CurrentSceneTransitionName;
        if (original != swipe.TransitionName)
        {
            await SetTransitionAsync(live.Client, swipe.TransitionName, token)
                .ConfigureAwait(false);
        }

        SwipeTransitionSettings before = await live
            .Client.Transitions.GetCurrentSceneTransitionSettingsAsync<SwipeTransitionSettings>(
                token
            )
            .ConfigureAwait(false)
            ?? new SwipeTransitionSettings();

        try
        {
            SwipeTransitionSettings changed = before with { SwipeIn = !(before.SwipeIn ?? false) };
            await live
                .Client.Transitions.SetCurrentSceneTransitionSettingsAsync(
                    changed,
                    cancellationToken: token
                )
                .ConfigureAwait(false);

            SwipeTransitionSettings? after = await live
                .Client.Transitions.GetCurrentSceneTransitionSettingsAsync<SwipeTransitionSettings>(
                    token
                )
                .ConfigureAwait(false);
            Assert.IsNotNull(after);
            Assert.AreEqual(changed.SwipeIn, after.SwipeIn, "the written value must read back");
        }
        finally
        {
            await live
                .Client.Transitions.SetCurrentSceneTransitionSettingsAsync(
                    before,
                    cancellationToken: CancellationToken.None
                )
                .ConfigureAwait(false);
            if (original is not null)
            {
                await live
                    .Client.Transitions.SetCurrentSceneTransitionAsync(
                        new(original),
                        CancellationToken.None
                    )
                    .ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    /// Sets the transition and waits until OBS has it. OBS answers before that, and drops the request without a
    /// word while a transition from an earlier test still runs.
    /// </summary>
    private static async Task SetTransitionAsync(
        ObsWebSocketClient client,
        string name,
        CancellationToken token
    )
    {
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                _ = await client
                    .SendAndWaitForEventAsync<CurrentSceneTransitionChangedEventArgs>(
                        cancel =>
                            client.Transitions.SetCurrentSceneTransitionAsync(new(name), cancel),
                        changed => changed.EventData.TransitionName == name,
                        TimeSpan.FromSeconds(1),
                        token
                    )
                    .ConfigureAwait(false);
                return;
            }
            catch (ObsWebSocketTimeoutException) when (attempt < 5)
            {
                // The running transition is over by the next attempt.
            }
        }
    }

    [TestMethod]
    [Timeout(TimeoutMs, CooperativeCancellation = true)]
    public async Task OutputSettings_LiveObs_ReadRawAndTyped()
    {
        CancellationToken token = TestContext.CancellationToken;
        await using LiveClient live = await LiveClient
            .ConnectAsync(SerializationFormat.Json, TestContext)
            .ConfigureAwait(false);

        string outputName = live.Outputs.Outputs[0].OutputName;

        // Read only. Writing settings back to a real output wedges the output subsystem.
        FileOutputSettings settings = await live
            .Client.Outputs.GetOutputSettingsAsync<FileOutputSettings>(outputName, token)
            .ConfigureAwait(false);

        TestContext.WriteLine($"{outputName} path: {settings.Path ?? "none"}");
    }

    [TestMethod]
    [Timeout(TimeoutMs, CooperativeCancellation = true)]
    public async Task InputAndFilterSettings_LiveObs_RoundTrip()
    {
        CancellationToken token = TestContext.CancellationToken;
        await using LiveClient live = await LiveClient
            .ConnectAsync(SerializationFormat.Json, TestContext)
            .ConfigureAwait(false);

        string input = $"__obsws_typed_{Guid.NewGuid():N}"[..26];
        GetSceneListResponseData scenes = await live
            .Client.Scenes.GetSceneListAsync(new(), token)
            .ConfigureAwait(false);

        await live
            .Client.Inputs.CreateInputAsync(
                new(
                    inputName: input,
                    inputKind: live.Kinds.Color!,
                    sceneName: scenes.CurrentProgramSceneName!
                ),
                token
            )
            .ConfigureAwait(false);

        try
        {
            ColorSourceSettings raw = await live
                .Client.Inputs.GetInputSettingsAsync<ColorSourceSettings>(input, token)
                .ConfigureAwait(false);

            await live
                .Client.Inputs.SetInputSettingsAsync(input, raw, cancellationToken: token)
                .ConfigureAwait(false);

            if (live.Kinds.ColorFilter is { } filterKind)
            {
                await live
                    .Client.Filters.CreateSourceFilterAsync(
                        new(
                            filterName: "__obsws_typed_filter",
                            filterKind: filterKind,
                            sourceName: input
                        ),
                        token
                    )
                    .ConfigureAwait(false);

                ColorCorrectionFilterSettings filterRaw = await live
                    .Client.Filters.GetSourceFilterSettingsAsync<ColorCorrectionFilterSettings>(
                        input,
                        "__obsws_typed_filter",
                        token
                    )
                    .ConfigureAwait(false);

                await live
                    .Client.Filters.SetSourceFilterSettingsAsync(
                        input,
                        "__obsws_typed_filter",
                        filterRaw,
                        cancellationToken: token
                    )
                    .ConfigureAwait(false);
            }
        }
        finally
        {
            await live
                .Client.Inputs.RemoveInputAsync(new(inputName: input), CancellationToken.None)
                .ConfigureAwait(false);
        }
    }

    [TestMethod]
    [Timeout(TimeoutMs, CooperativeCancellation = true)]
    public async Task PersistentData_LiveObs_RoundTrip()
    {
        CancellationToken token = TestContext.CancellationToken;
        await using LiveClient live = await LiveClient
            .ConnectAsync(SerializationFormat.Json, TestContext)
            .ConfigureAwait(false);

        // One fixed slot, overwritten each run: OBS treats a null value as a missing field, so a
        // slot can never be cleared, and a fresh name per run would leave one behind every time.
        const string realm = "OBS_WEBSOCKET_DATA_REALM_GLOBAL";
        const string slot = "obsws_test_persistent_data";
        SlotContent written = new($"run-{Guid.NewGuid():N}", Seen: true);

        await live
            .Client.Config.SetPersistentDataAsync(
                realm,
                slot,
                written,
                SlotContentContext.Default.SlotContent,
                token
            )
            .ConfigureAwait(false);

        SlotContent? read = await live
            .Client.Config.GetPersistentDataAsync(
                realm,
                slot,
                SlotContentContext.Default.SlotContent,
                token
            )
            .ConfigureAwait(false);

        Assert.AreEqual(written, read);
    }
}

/// <summary>What a caller might keep in a persistent data slot.</summary>
internal sealed record SlotContent(string? Label = null, bool? Seen = null);

[JsonSerializable(typeof(SlotContent))]
internal sealed partial class SlotContentContext : JsonSerializerContext;
