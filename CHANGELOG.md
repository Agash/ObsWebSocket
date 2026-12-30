# Changelog

## Unreleased

The connection, the requests and both formats were rebuilt. JSON and MessagePack messages are read from their
bytes straight into the types, which takes a fraction of the time and memory for large ones, and data nobody
reads is not parsed.

### What to change

| Before | Now |
|---|---|
| `CallAsync("Name", data)` | `CallAsync(ObsRequest.Create("Name", data))`, or `new ObsRequest("Name")` without data |
| `CallAsyncValue<JsonElement>("Name", data)` | `(await CallAsync(request)).ToJson()` |
| `CallAsyncValue<T>("Name", data, typeInfo)` | `CallAsync(ObsRequest.Create("Name", data, typeInfo))` |
| `new BatchRequestItem("Name", data)` | `ObsRequest.Create("Name", data)` |
| `RequestResponsePayload<object>`, `BatchResults.Raw` | `ObsRequestResult`; `BatchResults` is the list |
| `result.RequestStatus` | `result.Status`; `result.Data.ToJson()` gives the data as JSON |
| `builder.Build()` | the `ObsBatchBuilder` is the list of its requests |
| `RequestTimeoutMs` and the other options in milliseconds | `RequestTimeout` and so on, as `TimeSpan`; in configuration `"00:00:05"` |
| `ReidentifyAsync(uint?, int?)` | `ReidentifyAsync` with the enum `EventSubscription` and a `TimeSpan` |
| `IWebSocketConnectionFactory`, `IWebSocketConnection` | `IObsConnector`, which returns an open `WebSocket` |
| `new ObsWebSocketClient(logger, serializerFactory, options)` | `new ObsWebSocketClient(options)`; serializers are internal |
| `InvalidOperationException` without a connection | `ObsWebSocketNotConnectedException` |
| `SwitchSceneAsync`, `SwitchSceneAndWaitAsync` | `SwitchProgramSceneAsync`, `SwitchProgramSceneAndWaitAsync` |
| `SceneStub`, `InputStub`, `SceneItemStub` and the other `...Stub` types | `ObsScene`, `ObsInput`, `ObsSceneItem` and so on |
| Texts in `SourceType`, `SceneItemBlendMode`, `SceneItemBlendMethod` and `BoundsType` | the enums `SourceType`, `BlendMode`, `BlendMethod` and `BoundsType` |
| `IObsHandle`, handles in `ObsWebSocket.Core` | the base record `ObsHandle`, handles in `ObsWebSocket.Core.Handles` |
| `Width`, `Height`, `SourceWidth` and `SourceHeight` of the transform patch | removed; OBS computes them and ignores them when sent |
| `new BrowserSourceSettings(Url: "...")` and the other settings, in `Protocol.Common.InputSettings`, `.FilterSettings` and `.StreamServiceSettings` | `new BrowserSourceSettings { Url = "..." }`, all in `ObsWebSocket.Core.Settings` |
| `TextGdiPlusInputSettings`, `TextFreetype2InputSettings` | `TextGdiPlusSettings`, `TextFreetype2Settings` |
| Numbers and texts for choices and colors, such as `WebpageControlLevel: 5` | types with names, such as `PageAccess = BrowserPageAccess.Full` and `ObsColor` |
| `CreateInputAsync(kind, name, settings, sceneName: scene)` | `CreateInputAsync(scene, name, settings)`; the type knows its kind |
| `CreateSourceFilterAsync(source, name, kind, settings)`, `SetStreamServiceSettingsAsync(type, settings)` | the same without the kind |
| Helpers with your own type and no `JsonTypeInfo` | implement `IObsInputSettings<T>` and so on, or pass the `JsonTypeInfo<T>` |
| Helpers with `sceneName`, `sceneUuid`, `inputName` and so on | one parameter of type `SceneHandle`, `InputHandle` or `SourceHandle`; a name converts by itself |
| Settings helpers and `GetSourceScreenshotBytesAsync` returning `null` when OBS refused | they throw `ObsWebSocketRequestException` |
| `SetSceneItemEnabledAsync(scene, source, null)` | `ToggleSceneItemEnabledAsync(scene, source)` |
| `SceneItemNotFoundException` | `ObsWebSocketResourceNotFoundException` |
| `transitionDurationMs` | `transitionDuration`, a `TimeSpan` |
| `Set...ActiveAndWaitAsync` returning `null` without an answer | `ObsWebSocketTimeoutException` |
| `GetSourceScreenshotOnCanvasBytesAsync` | `GetSourceScreenshotBytesAsync` |
| `AddObsWebSocketClient` and the health check in `ObsWebSocket.Core` | the package `ObsWebSocket.DependencyInjection`, with `using ObsWebSocket.DependencyInjection;` |
| `services.WithAutoConnect()` | `AddObsWebSocketClient().WithAutoConnect()` |
| `AddHealthChecks().AddObsWebSocket()` | `AddObsWebSocketClient().WithHealthCheck()` |
| `WithNotReadyPipeline`, a pipeline under `NotReadyPipelineKey` | `WithRequestPipeline(services => pipeline)`, for the client it is called on |
| `new ObsWebSocketClient(..., pipelines)` | the parameter `requestPipeline`, a `ResiliencePipeline` |
| `IOptions<ObsWebSocketClientOptions>` following the configuration | `IOptionsMonitor<ObsWebSocketClientOptions>` |
| `result.GetData<T>()`, `GetRequiredData<T>()`, `TryGetData` | `Read<T>()`, `ReadRequired<T>()`, `TryRead` |
| `results[batchRef]` | `results.Get(batchRef)` |
| `ObsEventEventArgs<T>` | `ObsEventArgs`, with the class of each event deriving from it; `EventData` is on that class |
| `EventStream` | the stream methods of the events, such as `CurrentProgramSceneChangedStream()` |
| `List<T>` and `Dictionary<TKey, TValue>` in answers, events and requests | `IReadOnlyList<T>` and `IReadOnlyDictionary<TKey, TValue>` |
| `using ObsWebSocket.Core.Protocol.Generated;`, `using ObsWebSocket.Core.Events.Generated;` | `using ObsWebSocket.Core.Protocol;`, `using ObsWebSocket.Core.Events;` |
| `TriggerHotkeyByKeySequenceRequestData_KeyModifiers` | `KeyModifiers` in `ObsWebSocket.Core.Protocol.Requests`; keys that are not pressed can be left out |
| `client.General.SleepAsync(...)` | removed: OBS refuses it outside a batch; `batch.General.Sleep(...)` stays |
| The texts in `ObsOutputState` and `ObsMediaInputAction` | the enums `OutputState` and `MediaInputAction` with `ToWireValue()` |
| `string` for the devices of `GetSpecialInputs` | `string?`; a channel without a device is `null` |
| `null` in a field that has to be there was accepted | refused: `ObsWebSocketSerializationException` when reading, `ArgumentNullException` when you create the type |

### Added

- Types for the settings of all inputs, filters and transitions that come with OBS on Windows, macOS and Linux, and
  of the file, replay buffer and Spout outputs and the WHIP service: 80 in all. They hold every setting OBS reads,
  document its default and range, and keep settings they do not know.
- `IObsInputSettings<T>` and its siblings, with which settings of a plug-in work like those of the library.
- The filters of `GetSourceFilterListAsync` read their settings with `GetFilterSettings<T>()`.
- Analyzers for arguments of a request without their names, typed reads of a parallel batch and a `Sleep` that does
  not fit its batch, with a code fix that writes the names.
- `ObsEventArgs` is a `closed` class: in C# 15 a `switch` over it without a default case warns about the events it leaves
  out, those of a newer version included.
- `SendAndWaitForEventAsync` sends something and waits for the event that confirms it.

### Fixed

- Several settings had a name OBS does not know, so setting them did nothing: the stretch option of the image mask,
  the size of crop and scroll, the time of the delay filters, the detector of the expander and most of the options of
  the text source on Windows.
- `SetRecordActiveAndWaitAsync` and its siblings returned while the output was still starting, and asked OBS to start
  what was running, which it refuses. When the request failed, they kept waiting. Right after a stop, OBS ignored the
  start.
- `SendAndWaitForEventAsync` waited for the request beyond its time limit.
- `SourceExistsAsync` answered no when OBS refused to say, and did not know groups.
- `SwitchProgramSceneAsync` ignored a duration given without a transition.
- `ConnectAsync` had a hidden time limit over all attempts and gave up before `MaxReconnectAttempts` was reached.
- `WithAutoConnect` held up the start of the host until OBS answered.
- `ReidentifyAsync` without subscriptions forgot the ones in use.
- Requests waiting when the connection was lost looked canceled. They now fail with the reason, and
  `Disconnected` says whether the client reconnects.
- Canceling a request while it was sent could end the connection.
- After a change to invalid options every request failed. The last valid ones stay in use.
- The retry of `NotReady` used the options of the unnamed client for every named one.
- The metric `obsws.events.dropped` was not recorded on the meter factory of the application.
- `ToJson()` accepted data with a field twice and kept one of them. It now fails, as typed reads do.
- `ToPatch()` of a scene item without bounds gave a patch that OBS refused.
- `TriggerHotkeyByKeySequence` wanted a value for every modifier key.
- A request that OBS refuses is no longer also logged as an error; the exception says it.
