using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Events;
using ObsWebSocket.Core.Protocol.Common;
using ObsWebSocket.Core.Protocol.Responses;

namespace ObsWebSocket.Sample;

/// <summary>What the sample can do, one method for each part of the client it shows.</summary>
[SuppressMessage("Performance", "CA1812", Justification = "The service container creates it.")]
internal sealed class ObsCommands(ObsWebSocketClient client)
{
    private const string Help = """
        scenes                     list the scenes
        scene <name>               switch to a scene and wait until OBS has done it
        mute <input>               mute or unmute an input
        text <input> <text>        change a text source
        show <scene> <source>      show or hide a source in a scene
        settings <input>           print the settings of an input as JSON
        screenshot <source> <file> save a PNG
        batch                      several requests in one message
        watch                      print the scene changes of the next minute
        events                     print every event of the next ten seconds as JSON
        raw <request> [json]       any request by its name
        exit
        """;

    /// <summary>Runs a command.</summary>
    /// <returns>Whether there is such a command.</returns>
    public async Task<bool> RunAsync(
        string name,
        string[] arguments,
        CancellationToken cancellationToken
    )
    {
        Task? command = (name, arguments) switch
        {
            ("help", _) => Console.Out.WriteLineAsync(Help.AsMemory(), cancellationToken),
            ("scenes", _) => ListScenesAsync(cancellationToken),
            ("scene", [_, ..]) => SwitchSceneAsync(string.Join(' ', arguments), cancellationToken),
            ("mute", [_, ..]) => ToggleMuteAsync(string.Join(' ', arguments), cancellationToken),
            ("text", [string input, .. string[] text]) => client.Inputs.SetInputTextAsync(
                input,
                string.Join(' ', text),
                cancellationToken
            ),
            ("show", [string scene, string source]) => ToggleItemAsync(
                scene,
                source,
                cancellationToken
            ),
            ("settings", [_, ..]) => PrintSettingsAsync(
                string.Join(' ', arguments),
                cancellationToken
            ),
            ("screenshot", [string source, string file]) =>
                client.Sources.SaveSourceScreenshotToFileAsync(
                    source,
                    file,
                    cancellationToken: cancellationToken
                ),
            ("batch", _) => RunBatchAsync(cancellationToken),
            ("watch", _) => WatchScenesAsync(cancellationToken),
            ("events", _) => PrintEventsAsync(cancellationToken),
            ("raw", [string request, .. string[] json]) => SendAsync(
                request,
                string.Join(' ', json),
                cancellationToken
            ),
            _ => null,
        };

        if (command is not null)
        {
            await command;
        }

        return command is not null;
    }

    private async Task ListScenesAsync(CancellationToken cancellationToken)
    {
        GetSceneListResponseData list = await client.Scenes.GetSceneListAsync(
            new(),
            cancellationToken
        );
        foreach (ObsScene scene in list.Scenes ?? [])
        {
            Console.WriteLine(
                scene.SceneName == list.CurrentProgramSceneName
                    ? $"* {scene.SceneName}"
                    : $"  {scene.SceneName}"
            );
        }
    }

    private async Task SwitchSceneAsync(string scene, CancellationToken cancellationToken)
    {
        await client.Scenes.SwitchProgramSceneAndWaitAsync(
            scene,
            cancellationToken: cancellationToken
        );
        Console.WriteLine($"{scene} is on.");
    }

    /// <summary>Uses a handle, which knows the input so that the calls do not have to repeat it.</summary>
    private async Task ToggleMuteAsync(string input, CancellationToken cancellationToken)
    {
        bool muted = (await client.Input(input).ToggleMuteAsync(cancellationToken)).InputMuted;
        Console.WriteLine(muted ? $"{input} is muted." : $"{input} is on.");
    }

    private async Task ToggleItemAsync(
        string scene,
        string source,
        CancellationToken cancellationToken
    )
    {
        bool visible = await client.SceneItems.ToggleSceneItemEnabledAsync(
            scene,
            source,
            cancellationToken
        );
        Console.WriteLine(visible ? $"{source} is visible." : $"{source} is hidden.");
    }

    private async Task PrintSettingsAsync(string input, CancellationToken cancellationToken)
    {
        GetInputSettingsResponseData settings = await client
            .Input(input)
            .GetSettingsAsync(cancellationToken);
        Console.WriteLine($"{settings.InputKind}: {settings.InputSettings}");
    }

    private async Task RunBatchAsync(CancellationToken cancellationToken)
    {
        ObsBatchBuilder batch = [];
        BatchRef<GetVersionResponseData> version = batch.General.GetVersion();
        BatchRef<GetStatsResponseData> stats = batch.General.GetStats();
        BatchRef<GetStreamStatusResponseData> stream = batch.Stream.GetStreamStatus();

        BatchResults results = await client.CallBatchAsync(
            batch,
            cancellationToken: cancellationToken
        );

        Console.WriteLine($"OBS {results.Get(version).ObsVersion}");
        Console.WriteLine(
            string.Create(
                CultureInfo.InvariantCulture,
                $"{results.Get(stats).ActiveFps:0} frames per second"
            )
        );
        Console.WriteLine(results.Get(stream).OutputActive ? "Live" : "Not live");
    }

    private async Task WatchScenesAsync(CancellationToken cancellationToken)
    {
        using CancellationTokenSource limit = new(TimeSpan.FromMinutes(1), TimeProvider.System);
        using var minute = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            limit.Token
        );
        try
        {
            await foreach (
                CurrentProgramSceneChangedEventArgs change in client.Scenes.CurrentProgramSceneChangedStream(
                    cancellationToken: minute.Token
                )
            )
            {
                Console.WriteLine(change.EventData.SceneName);
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // The minute is over.
        }
    }

    private async Task PrintEventsAsync(CancellationToken cancellationToken)
    {
        client.EventReceived += Print;
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(10), TimeProvider.System, cancellationToken);
        }
        finally
        {
            client.EventReceived -= Print;
        }

        static void Print(object? sender, ObsEventReceivedEventArgs e) =>
            Console.WriteLine($"{e.EventType} {e.EventArgs.ToJsonElement()}");
    }

    /// <summary>Sends a request the way it works for those this library has no method for.</summary>
    private async Task SendAsync(string request, string json, CancellationToken cancellationToken)
    {
        ObsRequest message = new(request);
        if (json.Length > 0)
        {
            try
            {
                message = ObsRequest.Create(request, JsonElement.Parse(json));
            }
            catch (JsonException exception)
            {
                Console.WriteLine($"That is not JSON: {exception.Message}");
                return;
            }
        }

        ObsPayload answer = await client.CallAsync(message, cancellationToken: cancellationToken);
        Console.WriteLine(answer.IsEmpty ? "Done." : answer.ToJson());
    }
}
