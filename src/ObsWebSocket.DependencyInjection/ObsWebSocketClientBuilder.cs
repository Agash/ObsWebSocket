using Microsoft.Extensions.DependencyInjection;

namespace ObsWebSocket.DependencyInjection;

internal sealed record ObsWebSocketClientBuilder(IServiceCollection Services, string? Name)
    : IObsWebSocketClientBuilder;
