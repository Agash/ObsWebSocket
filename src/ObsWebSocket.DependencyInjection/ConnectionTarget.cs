using ObsWebSocket.Core;
using ObsWebSocket.Core.Protocol.Generated;

namespace ObsWebSocket.DependencyInjection;

/// <summary>The options a connection is made with. When one of them changes, it takes a new connection.</summary>
internal sealed record ConnectionTarget(
    Uri? ServerUri,
    string? Password,
    SerializationFormat Format,
    EventSubscription EventSubscriptions
)
{
    public static ConnectionTarget Of(ObsWebSocketClientOptions options) =>
        new(
            options.ServerUri,
            options.Password,
            options.Format,
            options.EventSubscriptions ?? EventSubscription.All
        );
}
