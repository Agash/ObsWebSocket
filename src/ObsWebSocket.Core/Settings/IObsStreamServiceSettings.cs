namespace ObsWebSocket.Core.Settings;

/// <summary>The settings of one kind of stream service.</summary>
/// <typeparam name="TSelf">The type that implements the interface.</typeparam>
public interface IObsStreamServiceSettings<TSelf> : IObsSettings<TSelf>
    where TSelf : class, IObsStreamServiceSettings<TSelf>;
