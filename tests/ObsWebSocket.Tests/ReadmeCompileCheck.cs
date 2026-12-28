using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Events.Generated;
using ObsWebSocket.Core.Handles;
using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Core.Protocol.Generated;
using ObsWebSocket.Core.Protocol.Requests;
using ObsWebSocket.Core.Protocol.Responses;
using ObsWebSocket.Core.Serialization;
using ObsWebSocket.Core.Settings;
using ObsWebSocket.DependencyInjection;
using Polly;

namespace ObsWebSocket.Tests;

[JsonSerializable(typeof(OverlaySettings))]
[JsonSerializable(typeof(MyRequest))]
[JsonSerializable(typeof(MyAnswer))]
internal partial class MyContext : JsonSerializerContext;

/// <summary>A request payload the library does not model, described by the consumer's context.</summary>
/// <param name="SomeField">An arbitrary field.</param>
internal sealed record MyRequest([property: JsonPropertyName("someField")] int SomeField);

internal sealed record MyAnswer([property: JsonPropertyName("someValue")] int SomeValue);

internal sealed record OverlaySettings(
    [property: JsonPropertyName("url")] string? Url = null,
    [property: JsonPropertyName("css")] string? Css = null
);

// Compile-only check that the call shapes printed in README.md are real.
// Never executed; if this file compiles, the README examples compile.
internal static class ReadmeCompileCheck
{
    internal static async Task TextSourceAsync(ObsWebSocketClient client, CancellationToken ct)
    {
        await client.Inputs.SetInputTextAsync("NewsTicker", "Breaking: Live now!", ct);

        var settings = new TextGdiPlusSettings
        {
            Text = "Breaking: Live now!",
            ReadFromFile = false,
        };
        await client.Inputs.SetInputSettingsAsync("NewsTicker", settings, cancellationToken: ct);
    }

    internal static async Task ReplayBufferAsync(ObsWebSocketClient client, CancellationToken ct)
    {
        GetReplayBufferStatusResponseData status = await client.Outputs.GetReplayBufferStatusAsync(
            cancellationToken: ct
        );
        if (status?.OutputActive == true)
        {
            await client.Outputs.SaveReplayBufferAsync(cancellationToken: ct);
        }
    }

    internal static async Task BrowserSourceAsync(ObsWebSocketClient client, CancellationToken ct)
    {
        BrowserSourceSettings current =
            await client.Inputs.GetInputSettingsAsync<BrowserSourceSettings>("StreamOverlay", ct);
        _ = current?.Url;

        await client.Inputs.SetInputSettingsAsync(
            "StreamOverlay",
            new BrowserSourceSettings
            {
                Url = "https://myoverlay.example.com",
                Width = 1920,
                Height = 1080,
            },
            cancellationToken: ct
        );

        await client.Inputs.SetInputSettingsAsync(
            "StreamOverlay",
            new OverlaySettings(Url: "https://myoverlay.example.com"),
            MyContext.Default.OverlaySettings,
            cancellationToken: ct
        );
    }

    internal static async Task UtilitiesAsync(ObsWebSocketClient client, CancellationToken ct)
    {
        await client.Scenes.SwitchProgramSceneAndWaitAsync("Scene", cancellationToken: ct);
        _ = await client.Sources.SourceExistsAsync("Source", ct);
        await client.Filters.CreateSourceFilterAsync(
            "Source",
            "MyFilter",
            "gain_filter",
            new OverlaySettings(),
            MyContext.Default.OverlaySettings,
            ct
        );
        _ = await client.WaitForEventAsync<CurrentProgramSceneChangedEventArgs>(
            e => e.EventData.SceneName == "Scene",
            TimeSpan.FromSeconds(5),
            ct
        );
    }

    internal static async Task VersionAsync(ObsWebSocketClient client, CancellationToken ct)
    {
        GetVersionResponseData? version = await client.General.GetVersionAsync(
            cancellationToken: ct
        );
        _ = version?.ObsVersion;
    }

    internal static async Task BatchAsync(ObsWebSocketClient client, CancellationToken ct)
    {
        List<ObsRequest> items =
        [
            new("GetVersion"),
            ObsRequest.Create(
                "SetCurrentProgramScene",
                new SetCurrentProgramSceneRequestData(sceneName: "Intro")
            ),
            ObsRequest.Create("Sleep", new SleepRequestData(sleepMillis: 100)),
            ObsRequest.Create(
                "SetInputMute",
                new SetInputMuteRequestData { InputName = "Mic", InputMuted = false }
            ),
        ];

        BatchResults results = await client.CallBatchAsync(
            items,
            executionType: RequestBatchExecutionType.SerialRealtime,
            haltOnFailure: false,
            cancellationToken: ct
        );

        foreach (ObsRequestResult result in results)
        {
            _ = $"{result.RequestType}: {result.Status.Result}";
        }
    }

    internal static async Task UtilitiesExtendedAsync(
        ObsWebSocketClient client,
        CancellationToken ct
    )
    {
        await client.Scenes.SwitchProgramSceneAsync("Scene", cancellationToken: ct);
        _ = await client.SceneItems.ToggleSceneItemEnabledAsync("Scene", "Source", ct);
        _ = await client.SceneItems.FindSceneItemIdAsync("Scene", "Source", ct);
        await client.Inputs.SetInputMutesAsync([("Mic", false), ("Desktop Audio", true)], ct);
        _ = await client.Sources.GetSourceScreenshotBytesAsync("Source", cancellationToken: ct);
        await client.Sources.SaveSourceScreenshotToFileAsync(
            "Source",
            "shot.png",
            cancellationToken: ct
        );
        _ = await client.Config.EnsureProfileActiveAsync("Profile", ct);
        _ = await client.Config.EnsureSceneCollectionActiveAsync("Collection", ct);
        _ = await client.Outputs.IsVirtualCamActiveAsync(ct);
        _ = await client.Outputs.SetVirtualCamActiveAndWaitAsync(
            activate: true,
            cancellationToken: ct
        );
        await client.General.TriggerHotkeyAsync("OBSBasic.StartRecording", ct);
        await client.Inputs.CreateInputAsync(
            "Intro",
            "Overlay",
            new BrowserSourceSettings
            {
                Url = "https://example.com",
                Width = 1920,
                Height = 1080,
            },
            cancellationToken: ct
        );
        await client.Filters.CreateSourceFilterAsync(
            "Mic",
            "Gain",
            new GainFilterSettings { Db = 3 },
            ct
        );
        _ = await client.Inputs.CreateInputAsync(
            "Scene",
            "NewOverlay",
            "browser_source",
            new OverlaySettings(),
            MyContext.Default.OverlaySettings,
            cancellationToken: ct
        );
    }

    internal static async Task EventStreamsAsync(ObsWebSocketClient client, CancellationToken ct)
    {
        await foreach (
            CurrentProgramSceneChangedEventArgs e in client.Scenes.CurrentProgramSceneChangedStream(
                cancellationToken: ct
            )
        )
        {
            _ = e.EventData.SceneName;
            break;
        }

        client.Scenes.CurrentProgramSceneChanged += (_, e) => _ = e.EventData.SceneName;

        _ = await client.WaitForEventAsync<CurrentProgramSceneChangedEventArgs>(ct);
        _ = await client.WaitForEventAsync<CurrentProgramSceneChangedEventArgs>(
            e => e.EventData.SceneName == "Intro",
            TimeSpan.FromSeconds(5),
            ct
        );
    }

    internal static async Task TypedBatchAsync(ObsWebSocketClient client, CancellationToken ct)
    {
        ObsBatchBuilder batch = [];
        BatchRef<GetVersionResponseData> version = batch.General.GetVersion();
        _ = batch.Scenes.SetCurrentProgramScene(new(sceneName: "Intro"));
        _ = batch.General.Sleep(new(sleepMillis: 100));
        _ = batch.Inputs.SetInputMute(new() { InputName = "Mic", InputMuted = false });

        BatchResults results = await client.CallBatchAsync(
            batch,
            executionType: RequestBatchExecutionType.SerialRealtime,
            haltOnFailure: false,
            cancellationToken: ct
        );

        _ = results.Get(version).ObsVersion;
        _ = results.TryGet(version, out GetVersionResponseData? maybe);
        _ = maybe;

        if (!results.AllSucceeded())
        {
            foreach (ObsRequestResult failed in results.GetFailures())
            {
                _ = $"{failed.RequestType}: {failed.Status.Comment}";
            }
        }

        ObsBatchBuilder raw = [];
        _ = raw.Add("GetStats");
        _ = raw.Add("SetInputSettings", System.Text.Json.JsonDocument.Parse("{}").RootElement);
    }

    internal static void TypedEnums(ObsWebSocketClient client)
    {
        client.Outputs.StreamStateChanged += (_, e) =>
        {
            string what = e.EventData.OutputState switch
            {
                OutputState.Started => "live",
                OutputState.Starting or OutputState.Reconnecting => "coming up",
                OutputState.Stopped or OutputState.Stopping => "going down",
                OutputState.Unknown => "in an unrecognised state",
                _ => "in between",
            };

            _ = what;
        };
    }

    internal static async Task NewHelpersAsync(ObsWebSocketClient client, CancellationToken ct)
    {
        await client.MediaInputs.PlayMediaAsync("Stinger", ct);
        await client.MediaInputs.TriggerMediaActionAsync("Stinger", MediaInputAction.Restart, ct);
        _ = MediaInputAction.Play.ToWireValue();

        _ = await client.Record.SetRecordActiveAndWaitAsync(activate: true, cancellationToken: ct);
        _ = await client.Stream.SetStreamActiveAndWaitAsync(activate: false, cancellationToken: ct);
        _ = await client.Record.IsRecordActiveAsync(ct);
        _ = await client.Stream.IsStreamActiveAsync(ct);
        _ = await client.Scenes.SceneExistsAsync("Scene", ct);
        _ = await client.SceneItems.FindSceneItemIdAsync("Scene", "Source", ct);
        await client.Inputs.SetInputVolumeDbAsync("Mic", -6, ct);
        await client.Inputs.SetInputVolumeMulAsync("Mic", 0.5, ct);
    }

    internal static async Task TypedBatchResultsAsync(
        ObsWebSocketClient client,
        CancellationToken ct
    )
    {
        ObsBatchBuilder batch = [];
        BatchRef<GetSceneItemListResponseData> intro = batch.SceneItems.GetSceneItemList(
            new(sceneName: "Intro")
        );
        BatchRef<GetVersionResponseData> version = batch.General.GetVersion();
        BatchRef<GetSceneItemListResponseData> outro = batch.SceneItems.GetSceneItemList(
            new(sceneName: "Outro")
        );

        BatchResults results = await client.CallBatchAsync(batch, cancellationToken: ct);

        _ = results.Get(intro);
        _ = results.Get(version);
        _ = results.Get(outro);
    }

    internal static async Task TypedErrorsAsync(ObsWebSocketClient client, CancellationToken ct)
    {
        try
        {
            await client.Ui.SetStudioModeEnabledAsync(new(studioModeEnabled: true), ct);
        }
        catch (ObsWebSocketRequestException ex)
        {
            _ = $"{ex.RequestType} failed with {(int?)ex.StatusCode}: {ex.Comment}";
        }
        catch (ObsWebSocketTimeoutException)
        {
            // No response within the request timeout.
        }
    }

    internal static async Task TypedStatusFilterAsync(
        ObsWebSocketClient client,
        CancellationToken ct
    )
    {
        try
        {
            await client.SceneItems.GetSceneItemListAsync(new("Missing"), ct);
        }
        catch (ObsWebSocketRequestException ex)
            when (ex.StatusCode is RequestStatusCode.ResourceNotFound)
        {
            // The scene, input or filter does not exist.
        }
    }

    internal static async Task NumbersAsync(ObsWebSocketClient client, CancellationToken ct)
    {
        long id = await client.SceneItems.FindSceneItemIdAsync("Intro", "Logo", ct)
            ?? throw new InvalidOperationException();
        await client.SceneItems.SetSceneItemIndexAsync(
            new(sceneItemId: id, sceneItemIndex: 0, sceneName: "Intro"),
            ct
        );

        long bytes = (await client.Stream.GetStreamStatusAsync(ct)).OutputBytes;
        double volume = (await client.Inputs.GetInputVolumeAsync(new("Mic"), ct)).InputVolumeMul;
        _ = $"{bytes} {volume}";
    }

    internal static async Task DroppingToTheWireAsync(
        ObsWebSocketClient client,
        CancellationToken ct
    )
    {
        string wire = MediaInputAction.Restart.ToWireValue();

        ObsPayload raw = await client.CallAsync(
            new ObsRequest("SomeNewRequest"),
            cancellationToken: ct
        );
        _ = $"{wire} {raw}";
    }

    internal static async Task ParallelRecoveryAsync(
        ObsWebSocketClient client,
        ObsBatchBuilder batch,
        CancellationToken ct
    )
    {
        BatchResults results = await client.CallBatchAsync(
            batch,
            executionType: RequestBatchExecutionType.Parallel,
            haltOnFailure: false,
            cancellationToken: ct
        );

        foreach (ObsRequestResult row in results)
        {
            if (!row.Status.Result)
            {
                _ = $"one request failed with {row.Status.Code}";
                continue;
            }

            GetSceneItemListResponseData? data = row.Read<GetSceneItemListResponseData>();
            _ = data?.SceneItems?.Count;
        }

        _ = results.AllSucceeded();
        _ = results.GetFailures().Count();
    }

    internal static async Task ConcurrentRequestsAsync(
        ObsWebSocketClient client,
        string[] sceneNames,
        CancellationToken ct
    )
    {
        Task<GetVersionResponseData> version = client.General.GetVersionAsync(ct);
        Task<GetStatsResponseData> stats = client.General.GetStatsAsync(ct);
        Task<GetSceneItemListResponseData>[] perScene =
        [
            .. sceneNames.Select(n =>
                client.SceneItems.GetSceneItemListAsync(new(sceneName: n), ct)
            ),
        ];

        await Task.WhenAll([version, stats, .. perScene.Cast<Task>()]);
        _ = version.Result.ObsVersion;
    }

    internal static async Task LowLevelAsync(ObsWebSocketClient client, CancellationToken ct)
    {
        ObsPayload answer = await client.CallAsync(
            new ObsRequest("SomeNewRequest"),
            cancellationToken: ct
        );
        System.Text.Json.JsonElement? json = answer.ToJson();

        ObsPayload typed = await client.CallAsync(
            ObsRequest.Create("SomeNewRequest", new MyRequest(1), MyContext.Default.MyRequest),
            TimeSpan.FromSeconds(30),
            ct
        );
        MyAnswer? read = typed.Read(MyContext.Default.MyAnswer);

        using var body = System.Text.Json.JsonDocument.Parse("""{"someField":1}""");
        _ = await client.CallAsync(
            ObsRequest.Create("SomeNewRequest", body.RootElement),
            cancellationToken: ct
        );

        GetVersionResponseData version = await client.CallAsync<GetVersionResponseData>(
            new ObsRequest("GetVersion"),
            cancellationToken: ct
        );

        BatchResults results = await client.CallBatchAsync(
            [new ObsRequest("GetVersion"), new ObsRequest("GetStats")],
            cancellationToken: ct
        );

        _ = $"{version.ObsVersion} {json} {read} {results.Count}";
    }

    internal static async Task HandlesAsync(
        ObsWebSocketClient client,
        Guid sceneGuid,
        CancellationToken ct
    )
    {
        await client.Scene("Intro").SetCurrentProgramAsync(ct);
        await client.Scene(sceneGuid).SetNameAsync("Outro", ct);
        await client.Input("Mic").SetMuteAsync(inputMuted: true, ct);
        await client.Input("Mic").Filter("EQ").SetEnabledAsync(filterEnabled: false, ct);
    }

    internal static async Task HandleResolveAsync(ObsWebSocketClient client, CancellationToken ct)
    {
        SceneOperations intro = await client.Scene("Intro").ResolveAsync(ct);
        _ = intro.Handle.IsResolved;
    }

    internal static void FreeSceneHandle(ObsWebSocketClient client)
    {
        client.Scenes.CurrentProgramSceneChanged += async (_, e) =>
            await client.Scene(e.EventData.Scene).GetItemListAsync();
    }

    internal static async Task FreeResponseHandleAsync(
        ObsWebSocketClient client,
        CancellationToken ct
    )
    {
        CreateSceneResponseData created = await client.Scenes.CreateSceneAsync(new("Intro"), ct);
        await client.Scene(created.Scene).SetCurrentProgramAsync(ct);
    }

    internal static async Task SceneItemHandlesAsync(
        ObsWebSocketClient client,
        CancellationToken ct
    )
    {
        SceneItemOperations logo = await client
            .Scene("Intro")
            .ItemAsync("Logo", cancellationToken: ct);
        await logo.SetEnabledAsync(sceneItemEnabled: false, ct);
        await logo.Scene.GetItemListAsync(ct);

        await client.Scene("Intro").Item(3).SetIndexAsync(0, ct);
    }

    internal static async Task CanvasHandlesAsync(ObsWebSocketClient client, CancellationToken ct)
    {
        CanvasHandle vertical = await client.Canvases.ResolveAsync("Vertical", ct);
        await client.Scene(vertical.Scene("Intro")).GetItemListAsync(ct);
    }

    internal static async Task GroupedSurfaceAsync(ObsWebSocketClient client, CancellationToken ct)
    {
        await client.Scenes.GetSceneListAsync(new(), ct);
        await client.Scenes.SwitchProgramSceneAndWaitAsync("Intro", cancellationToken: ct);
        await client.Inputs.SetInputVolumeDbAsync("Mic", -6, ct);
        await client.SceneItems.SetSceneItemEnabledAsync("Intro", "Logo", isEnabled: false, ct);

        client.Scenes.CurrentProgramSceneChanged += (_, e) => { };
        await foreach (
            CurrentProgramSceneChangedEventArgs e in client.Scenes.CurrentProgramSceneChangedStream(
                cancellationToken: ct
            )
        )
        {
            break;
        }
    }

    internal static async Task TimeoutTypeAsync(ObsWebSocketClient client, CancellationToken ct)
    {
        try
        {
            _ = await client.WaitForEventAsync<CurrentProgramSceneChangedEventArgs>(
                TimeSpan.FromSeconds(5),
                ct
            );
        }
        catch (ObsWebSocketTimeoutException)
        {
            // One catch covers a request timeout and a wait timeout alike.
        }
    }

    internal static void HostIntegration(
        Microsoft.Extensions.Hosting.IHostApplicationBuilder builder
    )
    {
        _ = builder
            .AddObsWebSocketClient("obs")
            .WithAutoConnect()
            .WithHealthCheck()
            .WithRequestPipeline(_ =>
                new ResiliencePipelineBuilder()
                    .AddRetry(
                        ObsWebSocketResilience.CreateNotReadyRetry(new() { MaxRetryAttempts = 10 })
                    )
                    .Build()
            );
    }

    internal static void TelemetryAndKeyedRegistration(IServiceCollection services)
    {
        _ = services.AddObsWebSocketClient("main", o =>
            o.ServerUri = new Uri("ws://localhost:4455")
        );
        _ = services.AddObsWebSocketClient("booth", o => o.ServerUri = new Uri("ws://booth:4455"));
        _ = ObsWebSocketDiagnostics.ActivitySourceName;
        _ = ObsWebSocketDiagnostics.MeterName;
    }

    internal static async Task ScreenshotsAsync(ObsWebSocketClient client, CancellationToken ct)
    {
        byte[] png = await client.Sources.GetSourceScreenshotBytesAsync(
            "Intro",
            "png",
            cancellationToken: ct
        );
        _ = png;
        await client.Sources.SaveSourceScreenshotToFileAsync(
            "Intro",
            "shot.png",
            cancellationToken: ct
        );
    }

    internal static async Task ReplayBufferAsync2(ObsWebSocketClient client, CancellationToken ct)
    {
        GetReplayBufferStatusResponseData status = await client.Outputs.GetReplayBufferStatusAsync(
            ct
        );
        if (status.OutputActive)
        {
            await client.Outputs.SaveReplayBufferAsync(ct);
        }
    }

    internal static async Task StudioModeAsync(ObsWebSocketClient client, CancellationToken ct)
    {
        try
        {
            await client.Ui.SetStudioModeEnabledAsync(new(studioModeEnabled: true), ct);
        }
        catch (ObsWebSocketRequestException ex)
        {
            _ = $"{ex.RequestType} failed with {(int?)ex.StatusCode}: {ex.Comment}";
        }
        catch (ObsWebSocketTimeoutException) { }
        catch (ObsWebSocketNotConnectedException) { }
    }

    internal static async Task WithoutDependencyInjectionAsync(CancellationToken ct)
    {
        await using ObsWebSocketClient client = new(
            new ObsWebSocketClientOptions
            {
                ServerUri = new Uri("ws://localhost:4455"),
                Password = "secret",
            }
        );

        client.Disconnected += (_, e) =>
            Console.WriteLine(
                e.WillReconnect ? $"Lost OBS: {e.ReasonException?.Message}" : "Disconnected"
            );

        await client.ConnectAsync(ct);
        await client.ReidentifyAsync(
            EventSubscription.All | EventSubscription.InputVolumeMeters,
            cancellationToken: ct
        );
    }

    internal static void FreeFormReaders(ObsWebSocketClient client)
    {
        client.InputSettingsChanged += (_, e) =>
        {
            BrowserSourceSettings? browser = e.EventData.GetInputSettings<BrowserSourceSettings>();
        };

        client.CustomEvent += (_, e) =>
        {
            OverlaySettings? cue = e.EventData.GetEventData(MyContext.Default.OverlaySettings);
        };
    }
}
