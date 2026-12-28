namespace ObsWebSocket.Core.Settings;

/// <summary>The settings of one kind of transition.</summary>
/// <typeparam name="TSelf">The type that implements the interface.</typeparam>
public interface IObsTransitionSettings<TSelf> : IObsSettings<TSelf>
    where TSelf : class, IObsTransitionSettings<TSelf>;
