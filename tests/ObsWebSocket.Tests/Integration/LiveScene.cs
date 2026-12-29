using Microsoft.Extensions.Logging;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Events;
using ObsWebSocket.Core.Handles;
using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Core.Protocol.Responses;
using ObsWebSocket.Core.Settings;
using ObsWebSocket.Tests.Fakes;

namespace ObsWebSocket.Tests.Integration;

/// <summary>A connection to OBS, and a scene of its own with an input of each sort.</summary>
internal sealed class LiveScene : IAsyncDisposable
{
    private static readonly SemaphoreSlim _outputsGate = new(1, 1);

    // Read once in each format, before a test changes OBS: listing the outputs after the video was reset reads an
    // encoder that is gone and takes OBS down (#25).
    private static readonly Dictionary<SerializationFormat, GetOutputListResponseData> _outputs =
    [];

    private readonly RecordingLogs _logs;

    private LiveScene(
        ObsWebSocketClient client,
        ObsSourceKinds kinds,
        GetOutputListResponseData outputs,
        RecordingLogs logs,
        string programScene
    )
    {
        Client = client;
        Kinds = kinds;
        Outputs = outputs;
        _logs = logs;
        ProgramScene = programScene;
        Name = NewName("scene");
        Color = NewName("color");
        Audio = NewName("audio");
        Media = NewName("media");
    }

    /// <summary>Gets the connected client.</summary>
    public ObsWebSocketClient Client { get; }

    /// <summary>Gets the kinds of inputs and filters this OBS has.</summary>
    public ObsSourceKinds Kinds { get; }

    /// <summary>Gets the outputs of OBS.</summary>
    public GetOutputListResponseData Outputs { get; }

    /// <summary>Gets the name of the scene.</summary>
    public string Name { get; }

    /// <summary>Gets the name of a color source in the scene.</summary>
    public string Color { get; }

    /// <summary>Gets the id of the color source as an item of the scene.</summary>
    public long ColorItem { get; private set; }

    /// <summary>Gets the name of an audio capture in the scene.</summary>
    public string Audio { get; }

    /// <summary>Gets the name of a media source in the scene, with a silent clip.</summary>
    public string Media { get; }

    /// <summary>Gets the name of a color correction on the color source.</summary>
    public string Filter { get; } = "obsws-test-filter";

    /// <summary>Gets the scene that was in the program before the test.</summary>
    public string ProgramScene { get; }

    /// <summary>Connects and makes the scene.</summary>
    /// <param name="format">The format to talk in.</param>
    /// <param name="context">The running test.</param>
    /// <returns>The scene.</returns>
    public static async Task<LiveScene> CreateAsync(SerializationFormat format, TestContext context)
    {
        (Uri uri, string? password) = ObsLiveEndpoint.Require(context);
        CancellationToken token = context.CancellationToken;
        RecordingLogs logs = new();
        await ReadOutputsAsync(uri, password, token);
        ObsWebSocketClient client = NewClient(uri, password, format, logs);
        try
        {
            await client.ConnectAsync(token);
            LiveScene scene = new(
                client,
                await ObsSourceKinds.ResolveAsync(client, token),
                _outputs[format],
                logs,
                (await client.Scenes.GetCurrentProgramSceneAsync(token)).SceneName
            );
            await scene.FillAsync(token);
            return scene;
        }
        catch
        {
            await client.DisposeAsync();
            throw;
        }
    }

    /// <summary>Makes a name that nothing in OBS has.</summary>
    /// <param name="what">What it is for.</param>
    /// <returns>The name.</returns>
    public static string NewName(string what) => $"obsws-test-{what}-{Guid.NewGuid():N}"[..32];

    /// <summary>Adds another color source to the scene. The caller removes it.</summary>
    /// <param name="cancellationToken">Stops it.</param>
    /// <returns>Its handle.</returns>
    public async Task<InputHandle> AddColorAsync(CancellationToken cancellationToken)
    {
        CreateInputResponseData created = await Client.Inputs.CreateInputAsync(
            Name,
            NewName("extra"),
            new ColorSourceSettings { Width = 64, Height = 64 },
            cancellationToken: cancellationToken
        );
        return created.Input;
    }

    /// <summary>
    /// Puts the scene in the program and plays the clip from its start. OBS plays only what is shown, and answers
    /// before it has started.
    /// </summary>
    /// <param name="cancellationToken">Stops it.</param>
    /// <returns>A task that ends when the clip plays.</returns>
    public async Task PlayMediaAsync(CancellationToken cancellationToken)
    {
        await Client.Scenes.SwitchProgramSceneAndWaitAsync(
            Name,
            cancellationToken: cancellationToken
        );
        await TriggerMediaAsync(MediaInputAction.Restart, cancellationToken);
    }

    /// <summary>Triggers something on the media source and waits until OBS has done it.</summary>
    /// <param name="action">What to trigger.</param>
    /// <param name="cancellationToken">Stops it.</param>
    /// <returns>A task that ends when it is done.</returns>
    public Task TriggerMediaAsync(MediaInputAction action, CancellationToken cancellationToken) =>
        Client.SendAndWaitForEventAsync<MediaInputActionTriggeredEventArgs>(
            cancel => Client.MediaInputs.TriggerMediaActionAsync(Media, action, cancel),
            triggered =>
                triggered.EventData.InputName == Media && triggered.EventData.MediaAction == action,
            TimeSpan.FromSeconds(10),
            cancellationToken
        );

    /// <summary>Does something in studio mode, and leaves it when it was off.</summary>
    /// <param name="action">What to do.</param>
    /// <param name="cancellationToken">Stops it.</param>
    /// <returns>A task that ends when it is done.</returns>
    public async Task InStudioModeAsync(Func<Task> action, CancellationToken cancellationToken)
    {
        bool before = (
            await Client.Ui.GetStudioModeEnabledAsync(cancellationToken)
        ).StudioModeEnabled;
        await Client.Ui.SetStudioModeEnabledAsync(new(studioModeEnabled: true), cancellationToken);
        try
        {
            await action();
        }
        finally
        {
            await Client.Ui.SetStudioModeEnabledAsync(new(before), CancellationToken.None);
        }
    }

    /// <summary>Takes the warnings the client logged, for a test that expects them.</summary>
    /// <returns>The warnings.</returns>
    public IReadOnlyList<string> TakeWarnings()
    {
        string[] warnings =
        [
            .. _logs
                .Entries.Where(entry => entry.Level >= LogLevel.Warning)
                .Select(entry => entry.Message),
        ];
        _logs.Clear();
        return warnings;
    }

    /// <summary>Checks that the client logged no warning that no test took.</summary>
    public void AssertNothingLogged()
    {
        IReadOnlyList<string> warnings = TakeWarnings();
        Assert.IsEmpty(warnings, string.Join(Environment.NewLine, warnings));
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        await using (Client)
        {
            await Client.Scenes.SwitchProgramSceneAsync(
                ProgramScene,
                cancellationToken: CancellationToken.None
            );
            await Client.Input(Color).RemoveAsync(CancellationToken.None);
            await Client.Input(Audio).RemoveAsync(CancellationToken.None);
            await Client.Input(Media).RemoveAsync(CancellationToken.None);
            await Client.Scene(Name).RemoveAsync(CancellationToken.None);
        }
    }

    private static ObsWebSocketClient NewClient(
        Uri uri,
        string? password,
        SerializationFormat format,
        RecordingLogs logs
    ) =>
        new(
            new ObsWebSocketClientOptions
            {
                ServerUri = uri,
                Password = password,
                Format = format,
                AutoReconnectEnabled = false,
            },
            logs.For<ObsWebSocketClient>()
        );

    private static async Task ReadOutputsAsync(
        Uri uri,
        string? password,
        CancellationToken cancellationToken
    )
    {
        await _outputsGate.WaitAsync(cancellationToken);
        try
        {
            foreach (
                SerializationFormat format in Enum.GetValues<SerializationFormat>()
                    .Where(format => !_outputs.ContainsKey(format))
            )
            {
                using RecordingLogs logs = new();
                await using ObsWebSocketClient client = NewClient(uri, password, format, logs);
                await client.ConnectAsync(cancellationToken);
                _outputs[format] = await client.Outputs.GetOutputListAsync(cancellationToken);
            }
        }
        finally
        {
            _ = _outputsGate.Release();
        }
    }

    private async Task FillAsync(CancellationToken cancellationToken)
    {
        string clip = await SilentClip.GetPathAsync(cancellationToken);
        _ = await Client.Scenes.CreateSceneAsync(new(Name), cancellationToken);
        CreateInputResponseData color = await Client.Inputs.CreateInputAsync(
            Name,
            Color,
            new ColorSourceSettings { Width = 320, Height = 180 },
            cancellationToken: cancellationToken
        );
        ColorItem = color.SceneItemId;
        await Client.Filters.CreateSourceFilterAsync(
            Color,
            Filter,
            new ColorCorrectionFilterSettings { Opacity = 1 },
            cancellationToken
        );
        _ = await Client.Inputs.CreateInputAsync(
            new(inputName: Audio, inputKind: Kinds.AudioCapture, sceneName: Name),
            cancellationToken
        );
        _ = await Client.Inputs.CreateInputAsync(
            Name,
            Media,
            new MediaSourceSettings
            {
                IsLocalFile = true,
                LocalFile = clip,
                Looping = true,
            },
            cancellationToken: cancellationToken
        );
    }
}
