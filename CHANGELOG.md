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
| `result.RequestStatus`, `result.GetDataJson()` | `result.Status`, `result.Data.ToJson()` |
| `builder.Build()` | the `ObsBatchBuilder` is the list of its requests |
| `RequestTimeoutMs` and the other options in milliseconds | `RequestTimeout` and so on, as `TimeSpan`; in configuration `"00:00:05"` |
| `EventSubscriptions` as `uint`, `ReidentifyAsync(uint)` | the enum `EventSubscription` |
| `IWebSocketConnectionFactory`, `IWebSocketConnection` | `IObsConnector`, which returns an open `WebSocket` |
| `new ObsWebSocketClient(logger, serializerFactory, options)` | `new ObsWebSocketClient(options)`; serializers are internal |
| `InvalidOperationException` without a connection | `ObsWebSocketNotConnectedException` |
| `SwitchSceneAsync`, `SwitchSceneAndWaitAsync` | `SwitchProgramSceneAsync`, `SwitchProgramSceneAndWaitAsync` |
| `services.WithAutoConnect()` | `AddObsWebSocketClient().WithAutoConnect()` |

### Fixed

- `ConnectAsync` had a hidden time limit over all attempts and gave up before `MaxReconnectAttempts` was reached.
- `WithAutoConnect` held up the start of the host until OBS answered.
- `ReidentifyAsync` without subscriptions forgot the ones in use.
- Requests waiting when the connection was lost looked canceled. They now fail with the reason, and
  `Disconnected` says whether the client reconnects.
- Canceling a request while it was sent could end the connection.
- After a change to invalid options every request failed. The last valid ones stay in use.
- The metric `obsws.events.dropped` was not recorded on the meter factory of the application.
- A request that OBS refuses is no longer also logged as an error; the exception says it.
