# ObsWebSocket.Core

A .NET client for the OBS Studio WebSocket v5 protocol, with generated request types and a package that
registers it in a .NET host.

[![Build Status](https://img.shields.io/github/actions/workflow/status/Agash/ObsWebSocket/build.yml?branch=master&style=flat-square&logo=github&logoColor=white)](https://github.com/Agash/ObsWebSocket/actions)
[![NuGet Version](https://img.shields.io/nuget/v/ObsWebSocket.Core.svg?style=flat-square&logo=nuget&logoColor=white)](https://www.nuget.org/packages/ObsWebSocket.Core/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg?style=flat-square)](https://opensource.org/licenses/MIT)

Targets `net11.0` and `net10.0`.

## Install

```bash
dotnet add package ObsWebSocket.Core
dotnet add package ObsWebSocket.DependencyInjection
```

The packages are pre-1.0 and currently published as prereleases, so `--prerelease` is needed to
install them and the public surface can still change between versions.

Enable the server under *Tools > WebSocket Server Settings*.

- **Base protocol**: OBS Studio 28 or newer, which is where obs-websocket v5 arrived. Connecting,
  identifying, events and the long-standing requests work against any of those.
- **Full generated surface**: the request and event types are generated from a pinned upstream
  protocol definition, recorded in [`protocol.lock.json`](protocol.lock.json). It includes requests
  added well after v5 shipped, such as `GetCanvasList`. Calling one against an older OBS returns a
  protocol error from the server rather than failing at compile time.

Validation runs against the current OBS release; see [Contributing](#contributing).

## Quick start

`appsettings.json`:

```json
{
  "ConnectionStrings": {
    "obs": "ws://localhost:4455?password=secret"
  }
}
```

`Program.cs`:

```csharp
using ObsWebSocket.DependencyInjection;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

builder.AddObsWebSocketClient("obs")    // endpoint from ConnectionStrings:obs
       .WithAutoConnect();              // connect on start, disconnect on stop
builder.Services.AddHostedService<Worker>();

await builder.Build().RunAsync();
```

`Worker.cs`:

```csharp
using ObsWebSocket.Core;
using ObsWebSocket.Core.Events;

public sealed class Worker(ObsWebSocketClient client) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var version = await client.General.GetVersionAsync(ct);
        Console.WriteLine($"Connected to OBS {version.ObsVersion}");

        await client.Input("Mic").SetMuteAsync(true, ct);

        await foreach (var e in client.Scenes.CurrentProgramSceneChangedStream(cancellationToken: ct))
        {
            Console.WriteLine($"Scene changed: {e.EventData.SceneName}");
        }
    }
}
```

## Ways for calling OBS

| | Example | Use it for |
|---|---|---|
| [Handles](#handles) | `client.Input("Mic").SetMuteAsync(true, ct)` | Requests about one scene, input, source, scene item or filter |
| [Category groups](#category-groups) | `client.Inputs.SetInputMuteAsync(new(inputMuted: true, inputName: "Mic"), ct)` | Everything. One method per protocol request, plus helpers |
| [Raw requests](#raw-requests) | `client.CallAsync(new ObsRequest("NewRequest"), cancellationToken: ct)` | Requests this build does not model |

Each forwards to the one below it, so they mix freely.

## Category groups

The client mirrors the categories the protocol defines. Requests, event streams and the helpers this
library adds sit in the group their category owns:

```csharp
await client.Scenes.GetSceneListAsync(new(), ct);
await client.Scenes.SwitchProgramSceneAndWaitAsync("Intro", cancellationToken: ct);
await client.Inputs.SetInputVolumeDbAsync("Mic", -6, ct);
await client.SceneItems.SetSceneItemEnabledAsync("Intro", "Logo", false, ct);

client.Scenes.CurrentProgramSceneChanged += (_, e) => { };
await foreach (var e in client.Scenes.CurrentProgramSceneChangedStream(cancellationToken: ct)) { break; }
```

The groups are `Canvases`, `Config`, `Filters`, `General`, `Inputs`, `MediaInputs`, `Outputs`,
`Record`, `SceneItems`, `Scenes`, `Sources`, `Stream`, `Transitions` and `Ui`.

`WaitForEventAsync` and `CallBatchAsync` sit on the client itself, since neither belongs to a
category.

## Handles

Most OBS requests identify their target by name or by uuid. A handle carries that identity so it is
not repeated on every call. A string is a name, a `Guid` is a uuid:

```csharp
await client.Scene("Intro").SetCurrentProgramAsync(ct);
await client.Scene(sceneGuid).SetNameAsync("Outro", ct);
await client.Input("Mic").SetMuteAsync(true, ct);
await client.Input("Mic").Filter("EQ").SetEnabledAsync(false, ct);
```

The entry points are `Scene`, `Input`, `Source`, `SceneItem` and `Filter`. Each carries the requests
the protocol defines for that kind of thing, with the entity dropped from the method name:
`SetSceneItemEnabled` is `SetEnabledAsync` on a scene item, `GetInputMute` is `GetMuteAsync` on an
input. The protocol name is in the XML docs and on the category group.

Requests that are not about a particular thing, such as `GetVersion`, `GetStats` and the record and
stream controls, are on their group only.

### Names and uuids

A name works, but breaks if the thing is renamed. Resolving a name to a uuid costs one round trip:

```csharp
SceneOperations intro = await client.Scene("Intro").ResolveAsync(ct);
// intro.Handle.IsResolved is true, and a rename no longer affects it
```

The protocol has no lookup for a single uuid, so this reads the scene list. When the name is not
found, the exception lists the names that were:

```
ObsWebSocketResourceNotFoundException: No scene named 'Intor'. Available: 'Intro', 'Gameplay', 'BRB'.
```

### Handles from events and responses

Events and responses that carry a uuid expose a handle for it, so acting on one costs no extra request:

```csharp
await foreach (var e in client.Scenes.CurrentProgramSceneChangedStream(cancellationToken: ct))
{
    var items = await client.Scene(e.EventData.Scene).GetItemListAsync(ct);
}

CreateSceneResponseData created = await client.Scenes.CreateSceneAsync(new("Intro"), ct);
await client.Scene(created.Scene).SetCurrentProgramAsync(ct);
```

### Scene items

OBS addresses scene items by a numeric id that only `GetSceneItemId` reports, so an item known by
source name has to be resolved before it can be used:

```csharp
SceneItemOperations logo = await client.Scene("Intro").ItemAsync("Logo", cancellationToken: ct);
await logo.SetEnabledAsync(false, ct);
await logo.Scene.GetItemListAsync(ct);

await client.Scene("Intro").Item(3).SetIndexAsync(0, ct);   // an id resolves directly
```

`Item(long)` and `Filter(string)` send nothing, since an id and a filter name are the whole
identity.

### Canvases

Canvas-scoped requests take a uuid; `canvasName` appears only in `GetCanvasList`. Resolve a canvas
by name to use it:

```csharp
CanvasHandle vertical = await client.Canvases.ResolveAsync("Vertical", ct);
await client.Scene(vertical.Scene("Intro")).GetItemListAsync(ct);
```

Omitting the canvas means the main one, which is `CanvasHandle.Main`. A canvas scopes a name only,
so a resolved handle drops it.

## Helpers

Each group carries helpers for things that otherwise take several calls or a lookup. They are
hand-written, so they are on the group rather than on a handle.

A helper takes a scene, an input or a source as a handle. A name converts to one by itself, and
`InputHandle.FromUuid` and the like make one from a uuid. When OBS refuses, a helper throws
`ObsWebSocketRequestException` like the request it wraps.

**Settings**

`ObsWebSocket.Core.Settings` has a type for the settings of every input, filter and transition that comes with
OBS on Windows, macOS and Linux, and of the common outputs and stream services: 80 types, checked
against the source of OBS. Each knows its kind, so the kind is not repeated:

```csharp
await client.Inputs.CreateInputAsync(
    "Intro",
    "Overlay",
    new BrowserSourceSettings { Url = "https://example.com", Width = 1920, Height = 1080 },
    cancellationToken: ct
);
await client.Filters.CreateSourceFilterAsync("Mic", "Gain", new GainFilterSettings { Db = 3 }, ct);
```

Only the properties you set are sent. Choices such as `TransitionDirection.Left` are typed, and a value or a
setting that a newer OBS or a plug-in adds is kept when settings are read and sent back (`ExtensionData`).
OBS leaves out what nobody has changed when it reports settings; `GetInputDefaultSettingsAsync<T>` has the rest.

| Helper | Notes |
|---|---|
| `Inputs.GetInputSettingsAsync<T>` / `SetInputSettingsAsync<T>` | Input settings; Set supports `overlay` |
| `Inputs.GetInputDefaultSettingsAsync<T>` | Defaults for an input kind |
| `Filters.GetSourceFilterSettingsAsync<T>` / `SetSourceFilterSettingsAsync<T>` | Filter settings; Set supports `overlay` |
| `Filters.GetSourceFilterDefaultSettingsAsync<T>` | Defaults for a filter kind |
| `Transitions.GetCurrentSceneTransitionSettingsAsync<T>` / `SetCurrentSceneTransitionSettingsAsync<T>` | Transition settings |
| `Outputs.GetOutputSettingsAsync<T>` / `SetOutputSettingsAsync<T>` | Output settings |
| `Config.GetStreamServiceSettingsAsync<T>` / `SetStreamServiceSettingsAsync<T>` | Stream service settings |

Every one of them also takes a `JsonTypeInfo<T>`, for a type of your own. For a plug-in's source or filter,
implement `IObsInputSettings<T>` or `IObsFilterSettings<T>` and your type works like the ones above:

```csharp
internal sealed record ClockSettings : ObsSettings, IObsInputSettings<ClockSettings>
{
    public static string Kind => "clock_source";
    public static JsonTypeInfo<ClockSettings> TypeInfo => ClockContext.Default.ClockSettings;

    [JsonPropertyName("zone")]
    public string? Zone { get; init; }
}
```

**Your own data**

These carry data only you know the shape of, so they take a `JsonTypeInfo` for it.

| Helper | Notes |
|---|---|
| `Config.GetPersistentDataAsync<T>` / `SetPersistentDataAsync<T>` | A persistent data slot; realm is `OBS_WEBSOCKET_DATA_REALM_GLOBAL` or `OBS_WEBSOCKET_DATA_REALM_PROFILE` |
| `General.CallVendorRequestAsync<TRequest, TResponse>` | A request another plugin registered, typed both ways |
| `General.BroadcastCustomEventAsync<T>` | A `CustomEvent` with your own payload |

Most take optional parameters before the cancellation token, so pass it as `cancellationToken: ct`.

**Free-form fields in events and responses**

Fields the protocol leaves free-form, such as an input's settings or a vendor's reply, are
`JsonElement?` on the payload. Each has a typed reader named after the field that takes your
`JsonTypeInfo`; for settings there is one more, for the settings types:

```csharp
client.InputSettingsChanged += (_, e) =>
{
    BrowserSourceSettings? browser = e.EventData.GetInputSettings<BrowserSourceSettings>();
};

client.CustomEvent += (_, e) =>
{
    OverlaySettings? cue = e.EventData.GetEventData(MyContext.Default.OverlaySettings);
};
```

They work on responses too, including a batch result read with `ReadRequired`. A reader returns
null when OBS sent nothing, and throws `ObsWebSocketSerializationException` when the field has a
different shape.

**Scenes and scene items**

- `Scenes.SwitchProgramSceneAsync(scene, ct)` and `Scenes.SwitchPreviewSceneAsync(scene, ct)`.
  The program scene also takes a `transitionName` and a `transitionDuration`, which OBS keeps using afterwards.
- `Scenes.SwitchProgramSceneAndWaitAsync` and `Scenes.SwitchPreviewSceneAndWaitAsync` also wait for
  the confirming event.
- `SceneItems.SetSceneItemEnabledAsync(scene, sourceName, isEnabled, ct)` shows or hides a source, and
  `ToggleSceneItemEnabledAsync(scene, sourceName, ct)` returns whether it shows afterwards.
- `SceneItems.FindSceneItemIdAsync(scene, sourceName, ct)` returns `long?`, null when the item is
  not in the scene.
- `Sources.SourceExistsAsync(name, ct)` and `Scenes.SceneExistsAsync(name, ct)`.

**Inputs and filters**

- `Inputs.SetInputTextAsync(name, text, ct)` updates text source content.
- `Inputs.SetInputVolumeDbAsync(name, db, ct)` and `Inputs.SetInputVolumeMulAsync(name, mul, ct)`
  each pick one unit. The underlying request accepts either and fails when given neither.
- `Inputs.SetInputMutesAsync(inputMutes, ct)` sets many mute states in one batch and returns the
  per-input results.
- `Inputs.CreateInputAsync(scene, name, settings, ...)` creates an input with typed settings.
- `Filters.CreateSourceFilterAsync(source, filterName, settings, ct)` adds a filter with typed settings.

**Media**

- `MediaInputs.PlayMediaAsync`, `PauseMediaAsync`, `StopMediaAsync` and `RestartMediaAsync` wrap
  `TriggerMediaActionAsync(name, MediaInputAction, ct)`.

**Screenshots**

- `Sources.GetSourceScreenshotBytesAsync(source, ...)` returns decoded image bytes.
- `Sources.SaveSourceScreenshotToFileAsync(source, filePath, ...)` writes to disk.

**Outputs**

- `Record.SetRecordActiveAndWaitAsync(activate, timeout, ct)`,
  `Stream.SetStreamActiveAndWaitAsync(...)` and `Outputs.SetVirtualCamActiveAndWaitAsync(...)` start
  or stop the output and wait until it has started or stopped. They return the state it ended in, so
  `OutputState.Stopped` after a start means that it failed. Without an answer in time they throw
  `ObsWebSocketTimeoutException`.
- `Record.IsRecordActiveAsync(ct)`, `Stream.IsStreamActiveAsync(ct)` and
  `Outputs.IsVirtualCamActiveAsync(ct)` read current state.

**Application state**

- `Config.EnsureProfileActiveAsync(name, ct)` and `Config.EnsureSceneCollectionActiveAsync(name, ct)`
  switch only if needed, returning whether the target is active.
- `General.TriggerHotkeyAsync(hotkeyName, ct)` fires a hotkey by name.

## Events

Every event is available as an async sequence on its group. The stream subscribes for the lifetime
of the loop and unsubscribes when it ends:

```csharp
await foreach (var e in client.Scenes.CurrentProgramSceneChangedStream(cancellationToken: ct))
{
    Console.WriteLine($"Program scene is now {e.EventData.SceneName}");
}
```

Streams buffer a bounded number of events and drop the oldest when a consumer falls behind. Pass
`capacity` to change that.

The classic handler is on the same group:

```csharp
client.Scenes.CurrentProgramSceneChanged += (_, e) =>
    Console.WriteLine($"Program scene is now {e.EventData.SceneName}");
```

The group's event is the client's event, so both work at once.

`Connected`, `Disconnected`, `ConnectionFailed` and `AuthenticationFailure` are on the client, since
they belong to no protocol category.

To handle every event in one place, for example to relay events as JSON, subscribe to
`EventReceived`. It is raised after each event's own handler, with the event type and the typed
arguments; `ToJsonElement()` returns the event data in the protocol's JSON form:

```csharp
client.EventReceived += (_, e) =>
    Console.WriteLine($"{e.EventType}: {e.EventArgs.ToJsonElement()}");
```

`e.EventArgs` can be matched against the types of the events. They are a closed set: in C# 15 a `switch` without a
default case warns about every event it leaves out, also after an update of the library that brings new ones.

```csharp
string? line = e.EventArgs switch
{
    CurrentProgramSceneChangedEventArgs { EventData: var scene } => $"Now live: {scene.SceneName}",
    ExitStartedEventArgs => "OBS is closing",
    _ => null,
};
```

To wait for a single occurrence, use `WaitForEventAsync`. It subscribes before returning, so you can
start the wait and then trigger the action:

```csharp
var changed = await client.WaitForEventAsync<CurrentProgramSceneChangedEventArgs>(ct);

var intro = await client.WaitForEventAsync<CurrentProgramSceneChangedEventArgs>(
    e => e.EventData.SceneName == "Intro",
    TimeSpan.FromSeconds(5),
    ct
);
```

It throws `ObsWebSocketTimeoutException` when the wait elapses.

## Common tasks

### Update a text source

```csharp
await client.Inputs.SetInputTextAsync("NewsTicker", "Breaking: Live now!", ct);

var settings = new TextGdiPlusSettings { Text = "Breaking: Live now!", ReadFromFile = false };
await client.Inputs.SetInputSettingsAsync("NewsTicker", settings, cancellationToken: ct);
```

`TextGdiPlusSettings` is the text source on Windows, `TextFreetype2Settings` the one on macOS and Linux.

### Save the replay buffer

```csharp
var status = await client.Outputs.GetReplayBufferStatusAsync(ct);
if (status.OutputActive)
{
    await client.Outputs.SaveReplayBufferAsync(ct);
}
```

### Create or update a browser source

```csharp
var current = await client.Inputs.GetInputSettingsAsync<BrowserSourceSettings>("StreamOverlay", ct);
Console.WriteLine($"Current URL: {current.Url}");

await client.Inputs.SetInputSettingsAsync(
    "StreamOverlay",
    new BrowserSourceSettings { Url = "https://myoverlay.example.com", Width = 1920, Height = 1080 },
    cancellationToken: ct
);
```

For settings this library does not model, define your own type and pass its `JsonTypeInfo`:

```csharp
[JsonSerializable(typeof(OverlaySettings))]
internal partial class MyContext : JsonSerializerContext { }

internal sealed record OverlaySettings(
    [property: JsonPropertyName("url")] string? Url = null,
    [property: JsonPropertyName("css")] string? Css = null
);

await client.Inputs.SetInputSettingsAsync(
    "StreamOverlay",
    new OverlaySettings(Url: "https://myoverlay.example.com"),
    MyContext.Default.OverlaySettings,
    cancellationToken: ct
);
```

`overlay` comes before the cancellation token and defaults to true, merging your values onto the
existing settings. Pass `overlay: false` to replace them.

### Screenshots

```csharp
byte[] png = await client.Sources.GetSourceScreenshotBytesAsync("Intro", "png", cancellationToken: ct);
await client.Sources.SaveSourceScreenshotToFileAsync("Intro", "shot.png", cancellationToken: ct);
```

## Batches

Send several requests in one round trip. Each returns a reference carrying its response type:

```csharp
ObsBatchBuilder batch = new();
BatchRef<GetVersionResponseData> version = batch.General.GetVersion();
BatchRef<GetSceneListResponseData> scenes = batch.Scenes.GetSceneList(new());
_ = batch.General.Sleep(new(sleepMillis: 100));
_ = batch.Inputs.SetInputMute(new() { InputName = "Mic", InputMuted = false });

BatchResults results = await client.CallBatchAsync(
    batch,
    executionType: RequestBatchExecutionType.SerialRealtime,
    haltOnFailure: false,
    cancellationToken: ct
);

Console.WriteLine(results.Get(version).ObsVersion);
Console.WriteLine(results.Get(scenes).Scenes?.Count);
```

A request type may appear several times in one batch; each reference resolves to its own result.
`Sleep` exists only in batches: `sleepMillis` in a `SerialRealtime` batch, which is the default, and `sleepFrames`
in a `SerialFrame` batch.

`TryGet` reports a failed or missing result instead of throwing. `Get` throws
`ObsWebSocketRequestException` carrying the OBS status code:

```csharp
if (!results.AllSucceeded())
{
    foreach (var failed in results.GetFailures())
    {
        Console.WriteLine($"{failed.RequestType}: {failed.Status.Comment}");
    }
}
```

With `haltOnFailure: true`, OBS stops at the first failure, so fewer results come back than requests
were sent. Reading a reference past that point throws, and `Count` reports how many ran.

`Add` takes any request by its name, with data as a `JsonElement` or as your own type with its
`JsonTypeInfo<T>`:

```csharp
batch.Add("GetStats");
batch.Add("SetInputSettings", myJsonElement);
```

### Parallel batches

`RequestBatchExecutionType.Parallel` works, but OBS labels the results incorrectly. It collects them
in completion order and labels them from the submission order, so `requestType` and `requestId` on a
row may not match the `requestStatus` and `responseData` beside them. This happens inside OBS and
cannot be corrected here. See [#16](https://github.com/Agash/ObsWebSocket/issues/16).

Status and payload do come from the same object, so `Get` and the indexer throw rather than return
data under the wrong reference, and `TryGet` returns false. Results that do not depend on ordering
are still exact:

```csharp
BatchResults results = await client.CallBatchAsync(
    batch, executionType: RequestBatchExecutionType.Parallel, cancellationToken: ct);

bool everythingWorked = results.AllSucceeded();
int failureCount = results.GetFailures().Count();
```

`BatchResults` is a list of `ObsRequestResult`. `Read<T>` on a result reads its data without
consulting the label, so a batch where every request returns the same type is fully recoverable.
`Data.ToJson()` returns the data as JSON on either format, for results you pass on rather than read.

Use `Parallel` for a set of writes you only need a pass or fail on. When you need results attributed
to requests, send them concurrently instead; the client multiplexes on the request id:

```csharp
Task<GetVersionResponseData> version = client.General.GetVersionAsync(ct);
Task<GetStatsResponseData> stats = client.General.GetStatsAsync(ct);

await Task.WhenAll(version, stats);
```

That costs a round trip per request. Use a serial batch when the round trip is what you are saving.

## Analyzers

The package brings analyzers for calls that compile and that OBS then refuses or misunderstands:

| Rule | Reports |
|---|---|
| `OBSWS001` | Arguments of a request without their names, as in `new GetSceneItemListRequestData("Intro")`, which sets `canvasUuid`. The parameters follow the fields of the protocol, and a field that OBS adds can move the others. A single argument for a required field may go without. A code fix writes the names. |
| `OBSWS002` | `Get` and `TryGet` on the results of a parallel batch, which OBS mixes up. |
| `OBSWS003` | `Sleep` in a batch of a type that does not take it: a parallel one, or milliseconds and frames the wrong way round. |

They are warnings. Set their severity in `.editorconfig`, for example `dotnet_diagnostic.OBSWS001.severity = none`.

## Raw requests

Every generated request sends an `ObsRequest`, which you can also create yourself for requests this
build does not model, a newer OBS, or a vendor plugin:

```csharp
// The answer as it is. It is read when you ask for it.
ObsPayload answer = await client.CallAsync(new ObsRequest("SomeNewRequest"), cancellationToken: ct);
JsonElement? json = answer.ToJson();

// Your own types, with your own context.
[JsonSerializable(typeof(MyRequest))]
[JsonSerializable(typeof(MyAnswer))]
internal sealed partial class MyContext : JsonSerializerContext;

ObsPayload typed = await client.CallAsync(
    ObsRequest.Create("SomeNewRequest", new MyRequest(1), MyContext.Default.MyRequest),
    TimeSpan.FromSeconds(30),
    ct);
MyAnswer? read = typed.Read(MyContext.Default.MyAnswer);

// Data that is JSON already.
using JsonDocument body = JsonDocument.Parse("""{"someField":1}""");
await client.CallAsync(ObsRequest.Create("SomeNewRequest", body.RootElement), cancellationToken: ct);

// The types of this library need no metadata.
GetVersionResponseData version = await client.CallAsync<GetVersionResponseData>(
    new ObsRequest("GetVersion"), cancellationToken: ct);

// A batch without the typed builder.
BatchResults results = await client.CallBatchAsync(
    [new ObsRequest("GetVersion"), new ObsRequest("GetStats")], cancellationToken: ct);
```

Request data has to be a type of this library, a `JsonElement`, or a type you supply metadata for. An
anonymous object throws `ObsWebSocketSerializationException`.

Events and enums have the same escape hatch: `client.SceneCreated` remains alongside
`client.Scenes.SceneCreated`, and `ToWireValue()` and `FromWireValue()` convert an enum to and from
the protocol string.

## Protocol types

The protocol definition has one numeric type and describes enum-valued fields as plain strings. The
generated types narrow both.

**Numbers.** Fields holding whole numbers are generated as `int` or `long`, from an explicit list in
the generator rather than a rule over field names:

```csharp
long id = await client.SceneItems.FindSceneItemIdAsync("Intro", "Logo", ct) ?? throw new(...);
await client.SceneItems.SetSceneItemIndexAsync(new(sceneItemId: id, sceneItemIndex: 0, sceneName: "Intro"), ct);

long bytes = (await client.Stream.GetStreamStatusAsync(ct)).OutputBytes;
double volume = (await client.Inputs.GetInputVolumeAsync(new(inputName: "Mic"), ct)).InputVolumeMul;
```

**Enums.** Fields carrying a protocol enum are typed as that enum on both the read and the write
side:

```csharp
client.Outputs.StreamStateChanged += (_, e) =>
{
    string what = e.EventData.OutputState switch
    {
        OutputState.Started => "live",
        OutputState.Starting or OutputState.Reconnecting => "coming up",
        OutputState.Stopped or OutputState.Stopping => "going down",
        OutputState.Unknown => "unrecognised",
        _ => "in between",
    };
};

await client.MediaInputs.TriggerMediaActionAsync("Stinger", MediaInputAction.Restart, ct);
```

A value this build does not know maps to the enum's zero member rather than throwing.

The protocol lists the values of some fields only in its descriptions, such as `mediaState`, `monitorType` and
`sceneItemBlendMode`. They are enums too. For the text OBS uses there are `state.ToWireValue()` and
`OutputStateExtensions.FromWireValue(text)`.

## Host integration

This part is the package `ObsWebSocket.DependencyInjection`.

```csharp
builder.AddObsWebSocketClient("obs")   // reads ConnectionStrings:obs
       .WithAutoConnect()              // connects on start, disconnects on stop
       .WithHealthCheck();
```

The password can travel in the connection string or be set on the options; either way it is kept off
`ServerUri`. The host does not wait for the connection, since OBS is often started after the
application. The client tries as often as `MaxReconnectAttempts` allows; a negative number means
without end.

Options are read through `IOptionsMonitor`, so configuration changes take effect without a restart.
This holds for a named client as much as for the unnamed one.

Options divide in two. Timeouts and reconnect settings are read per call and apply to the next call
that uses them. The endpoint, password, wire format and event subscriptions are fixed for the life
of a connection. With `WithAutoConnect`, changing any of them reconnects.

To configure in code instead:

```csharp
builder.Services.AddObsWebSocketClient(o =>
{
    o.ServerUri = new Uri("ws://localhost:4455");
    o.Password = "secret";
    o.Format = SerializationFormat.MsgPack;
});
```

### Multiple OBS instances

Register clients by name and resolve them with `[FromKeyedServices]`:

```csharp
builder.Services.AddObsWebSocketClient("main", o => o.ServerUri = new Uri("ws://localhost:4455"))
       .WithAutoConnect()
       .WithHealthCheck();

builder.Services.AddObsWebSocketClient("booth", o => o.ServerUri = new Uri("ws://booth:4455"))
       .WithAutoConnect();

public sealed class Worker(
    [FromKeyedServices("main")] ObsWebSocketClient main,
    [FromKeyedServices("booth")] ObsWebSocketClient booth);
```

Each client gets its own options, connection service and health check named after its key. An
`IObsConnector` or `IObsReconnectDelays` registered under the same key applies to that client alone.

## Errors

```csharp
try
{
    await client.Ui.SetStudioModeEnabledAsync(new(true), ct);
}
catch (ObsWebSocketRequestException ex)
{
    Console.WriteLine($"{ex.RequestType} failed with {ex.StatusCode}: {ex.Comment}");
}
catch (ObsWebSocketTimeoutException)
{
    // No response within the request timeout.
}
catch (ObsWebSocketNotConnectedException)
{
    // There is no connection, or it ended before the response arrived.
}
```

`StatusCode` is the `RequestStatusCode` enum, so a filter can name the reason:

```csharp
using ObsWebSocket.Core.Protocol;

catch (ObsWebSocketRequestException ex) when (ex.StatusCode is RequestStatusCode.ResourceNotFound)
{
    // The scene, input or filter does not exist.
}
```

`ObsWebSocketSerializationException` covers payloads that cannot be written or read. All of
them derive from `ObsWebSocketException`.

## Connection lifetime

```csharp
await using ObsWebSocketClient client = new(
    new ObsWebSocketClientOptions
    {
        ServerUri = new Uri("ws://localhost:4455"),
        Password = "secret",
    }
);

client.Disconnected += (_, e) =>
    Console.WriteLine(e.WillReconnect ? $"Lost OBS: {e.ReasonException?.Message}" : "Disconnected");

await client.ConnectAsync();
```

`AddObsWebSocketClient` creates the client for you if you use dependency injection.

- `ConnectAsync` returns with the first connection. With `AutoReconnectEnabled` it goes on trying
  until `MaxReconnectAttempts` is reached or its token is cancelled. The token has no effect on a
  connection that exists.
- When a connection is lost, the client connects again at once and then with growing waits. Requests
  that were waiting for an answer fail with `ObsWebSocketNotConnectedException`.
- `DisconnectAsync` ends the connection and the attempts, and completes when the client is
  disconnected. `ConnectAsync` can be called again afterwards.

`IsConnected`, `NegotiatedRpcVersion` and `CurrentEventSubscriptions` describe the live connection.
`Connecting`, `Connected`, `Disconnected`, `ConnectionFailed` and `AuthenticationFailure` mark the
transitions. `Disconnected` carries the reason, unless you disconnected, and `WillReconnect`.

`ReidentifyAsync(EventSubscription.All | EventSubscription.InputVolumeMeters)` changes which events
OBS sends without a new connection.

For a proxy or another kind of transport, pass or register your own `IObsConnector`. It returns the
open `WebSocket`.

## Reconnect

Reconnect delays grow by `ReconnectBackoffMultiplier`, are capped at `MaxReconnectDelay`, and
carry jitter so several clients recovering from one outage do not retry in lockstep. Authentication
failures are not retried.

Register your own `IObsReconnectDelays` to replace the waits.

## Retrying NotReady

OBS answers `NotReady` (207) while changing scene collection or shutting down, and documents it as
retryable. It rejects the request before the handler runs, so a mutation is as safe to resend as a
read. Off by default:

```csharp
builder.AddObsWebSocketClient("obs", o =>
{
    o.NotReadyRetry.Enabled = true;
    o.NotReadyRetry.MaxRetryAttempts = 5;
});
```

Each attempt sends a fresh request id, because OBS pairs a response to the id it was sent with.
Only 207 is retried. To send requests through a [Polly](https://www.pollydocs.org) pipeline of your own
instead, which then also decides about these retries:

```csharp
builder.AddObsWebSocketClient("obs")
       .WithRequestPipeline(_ => new ResiliencePipelineBuilder()
           .AddRetry(ObsWebSocketResilience.CreateNotReadyRetry(new() { MaxRetryAttempts = 10 }))
           .Build());
```

## Telemetry

Traces and metrics are published under the name `ObsWebSocket.Core`, inert until something
subscribes:

```csharp
builder.Services.AddOpenTelemetry()
    .WithTracing(t => t.AddSource(ObsWebSocketDiagnostics.ActivitySourceName))
    .WithMetrics(m => m.AddMeter(ObsWebSocketDiagnostics.MeterName));
```

One activity per request, and one per batch rather than per item. Instruments are created from
`IMeterFactory`:

| Instrument | What it records |
| --- | --- |
| `obsws.requests.sent` | Requests sent, tagged by request type. |
| `obsws.requests.failed` | Requests OBS rejected, or that timed out. |
| `obsws.request.duration` | Time from sending a request to its response. |
| `obsws.events.received` | Events received, tagged by event type. |
| `obsws.reconnects` | Reconnection attempts. |
| `obsws.events.dropped` | Events discarded because an event stream's consumer fell behind. |
| `obsws.messages.dropped` | Inbound messages discarded without being dispatched. |

Watch the last two if you rely on events. Streams drop the oldest event when full and the receive
loop ignores a message it cannot read, and neither is visible any other way.

Timeouts and reconnect delays run on an injectable `TimeProvider`, so tests can drive them with
`FakeTimeProvider`.

## Limits

`MaxIncomingMessageBytes` caps how large a single inbound message may grow, and defaults to 64 MiB.
A larger message ends the connection with `ObsWebSocketMessageTooLargeException`. Size it to the
largest response you ask OBS for: a `GetSourceScreenshot` of a 4K canvas is several megabytes long.

## Formats

OBS speaks JSON and MessagePack, and so does this client; `Format` selects one. Everything in this
document works the same with either. Messages are read from their bytes straight into the types,
and an event or response nobody reads is not parsed. Types of your own have a JSON contract only, so over MessagePack they take a detour through
JSON.

Changing `Format` takes effect with the next connection.

MessagePack takes less time and memory, most of all for messages with many numbers. Measured with .NET 11 on a
Ryzen 9 5900HX, for one message from its bytes to the typed object or back:

| Operation | JSON | MessagePack |
|---|--:|--:|
| Read `InputMuteStateChanged` | 0.91 µs, 456 B | 0.37 µs, 312 B |
| Read `InputVolumeMeters`, 8 inputs | 15.4 µs, 5,472 B | 1.7 µs, 2,808 B |
| Read `GetSceneList`, 30 scenes | 22.3 µs, 10,816 B | 3.2 µs, 6,112 B |
| Write `SetInputMute` | 0.76 µs, 1,008 B | 0.14 µs, 168 B |

`dotnet run -c Release --project tools/ObsWebSocket.Benchmarks` measures it on your computer.

## Sample

[`ObsWebSocket.Sample`](samples/ObsWebSocket.Sample) is a small console application with the calls most
applications need. Start it for a prompt, or with a command:

```bash
export Obs__Password=secret
dotnet run --project samples/ObsWebSocket.Sample -- scene Intro
```

## Native AOT

The library is trim- and AOT-compatible. CI publishes the sample as a native executable for Linux and
Windows and fails on any warning.

## Contributing

See [`CONTRIBUTING.md`](.github/CONTRIBUTING.md).

## License

MIT. See [`LICENSE`](LICENSE).
