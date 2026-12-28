namespace ObsWebSocket.Core.Settings;

/// <summary>The settings of one kind of input.</summary>
/// <typeparam name="TSelf">The type that implements the interface.</typeparam>
public interface IObsInputSettings<TSelf> : IObsSettings<TSelf>
    where TSelf : class, IObsInputSettings<TSelf>;
