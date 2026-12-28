using Microsoft.Extensions.DependencyInjection;

namespace ObsWebSocket.DependencyInjection;

/// <summary>Configures one registered client. Every <c>AddObsWebSocketClient</c> returns one.</summary>
public interface IObsWebSocketClientBuilder
{
    /// <summary>Gets the services the client is registered in.</summary>
    IServiceCollection Services { get; }

    /// <summary>Gets the key the client is registered under, or <see langword="null"/> for the unnamed client.</summary>
    string? Name { get; }
}
