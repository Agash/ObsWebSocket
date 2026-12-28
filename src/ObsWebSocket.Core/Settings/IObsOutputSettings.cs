namespace ObsWebSocket.Core.Settings;

/// <summary>The settings of one kind of output.</summary>
/// <typeparam name="TSelf">The type that implements the interface.</typeparam>
public interface IObsOutputSettings<TSelf> : IObsSettings<TSelf>
    where TSelf : class, IObsOutputSettings<TSelf>;
