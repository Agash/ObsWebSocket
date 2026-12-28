using Microsoft.Extensions.Logging;

namespace ObsWebSocket.Core.Connection;

/// <summary>What every connection of a client shares.</summary>
internal sealed record ConnectionServices(
    IObsConnector Connector,
    IObsReconnectDelays? ReconnectDelays,
    TimeProvider TimeProvider,
    ObsWebSocketMetrics Metrics,
    ILogger Logger
);
