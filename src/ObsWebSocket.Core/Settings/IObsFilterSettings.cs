namespace ObsWebSocket.Core.Settings;

/// <summary>The settings of one kind of filter.</summary>
/// <typeparam name="TSelf">The type that implements the interface.</typeparam>
public interface IObsFilterSettings<TSelf> : IObsSettings<TSelf>
    where TSelf : class, IObsFilterSettings<TSelf>;
