namespace ObsWebSocket.Core;

/// <summary>
/// Identifies a request within a batch, without a response type.
/// </summary>
/// <param name="Index">Position of the request in the batch.</param>
public readonly record struct BatchRef(int Index);

/// <summary>
/// Identifies a request within a batch, carrying the type of its response.
/// </summary>
/// <typeparam name="TResponse">The response record this request produces.</typeparam>
/// <param name="Index">Position of the request in the batch.</param>
public readonly record struct BatchRef<TResponse>(int Index)
    where TResponse : class
{
    /// <summary>Drops the response type, leaving a plain reference.</summary>
    /// <param name="reference">The reference to convert.</param>
    public static implicit operator BatchRef(BatchRef<TResponse> reference) => new(reference.Index);

    /// <summary>Drops the response type, leaving a plain reference.</summary>
    public BatchRef ToBatchRef() => new(Index);
}
