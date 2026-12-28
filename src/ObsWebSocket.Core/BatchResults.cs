using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace ObsWebSocket.Core;

/// <summary>
/// The results of a batch call, addressable by the references the builder handed out.
/// </summary>
/// <remarks>
/// Indexing by a <see cref="BatchRef{TResponse}"/> ties a result to the request that produced it
/// and to that request's response type, so neither the position nor the type has to be restated
/// at the call site.
/// </remarks>
public sealed class BatchResults : IReadOnlyList<ObsRequestResult>
{
    private readonly IReadOnlyList<ObsRequestResult> _results;

    private readonly bool _payloadsTrustworthy;

    /// <summary>Initializes a new instance of the <see cref="BatchResults"/> class.</summary>
    /// <param name="results">The results, in submission order.</param>
    /// <param name="payloadsTrustworthy">
    /// Whether each result's data belongs to the request it is attached to. False for parallel
    /// execution, where OBS pairs every result with another request's response.
    /// </param>
    public BatchResults(IReadOnlyList<ObsRequestResult> results, bool payloadsTrustworthy = true)
    {
        ArgumentNullException.ThrowIfNull(results);
        _results = results;
        _payloadsTrustworthy = payloadsTrustworthy;
    }

    /// <summary>
    /// Gets the number of results. It is smaller than the number of requests when OBS stopped at a failure.
    /// </summary>
    /// <remarks>
    /// Fewer than the number of requests sent when OBS stopped early on a failure.
    /// </remarks>
    public int Count => _results.Count;

    /// <summary>Gets the result for a request by position.</summary>
    /// <param name="index">Position of the request in the batch.</param>
    public ObsRequestResult this[int index] => _results[index];

    /// <summary>Gets the result for a request that returns no data.</summary>
    /// <param name="reference">The reference the builder returned.</param>
    /// <exception cref="ObsWebSocketException">Thrown if the batch stopped before this request ran.</exception>
    public ObsRequestResult Get(BatchRef reference) => Require(reference.Index);

    /// <summary>Gets the typed response for a request.</summary>
    /// <typeparam name="TResponse">The response record for that request, inferred from the reference.</typeparam>
    /// <param name="reference">The reference the builder returned.</param>
    /// <exception cref="ObsWebSocketException">Thrown if the batch stopped before this request ran.</exception>
    /// <exception cref="ObsWebSocketRequestException">Thrown if OBS rejected that request.</exception>
    public TResponse Get<TResponse>(BatchRef<TResponse> reference)
        where TResponse : class => Require(reference.Index).ReadRequired<TResponse>();

    /// <summary>
    /// Reads a typed response, reporting whether it was available rather than throwing.
    /// </summary>
    /// <typeparam name="TResponse">The response record for that request.</typeparam>
    /// <param name="reference">The reference the builder returned.</param>
    /// <param name="data">The response data, when one was returned.</param>
    public bool TryGet<TResponse>(
        BatchRef<TResponse> reference,
        [NotNullWhen(true)] out TResponse? data
    )
        where TResponse : class
    {
        if (!_payloadsTrustworthy || reference.Index >= _results.Count)
        {
            data = null;
            return false;
        }

        return _results[reference.Index].TryRead(out data);
    }

    /// <inheritdoc/>
    public IEnumerator<ObsRequestResult> GetEnumerator() => _results.GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() =>
        GetEnumerator();

    /// <summary>Returns whether every request in the batch succeeded.</summary>
    public bool AllSucceeded() => _results.All(r => r.Status.Result);

    /// <summary>Returns the results OBS reported as failed.</summary>
    public IEnumerable<ObsRequestResult> GetFailures() => _results.Where(r => !r.Status.Result);

    private ObsRequestResult Require(int index)
    {
        if (!_payloadsTrustworthy)
        {
            throw new ObsWebSocketException(
                "OBS pairs each result with another request's response data when a batch runs with RequestBatchExecutionType.Parallel, so reading one by reference would return the wrong request's data. Its own response is already mis-paired, so this cannot be corrected here. Use a serial execution type, or read the results themselves and accept that their data is unreliable."
            );
        }

        return index < _results.Count
            ? _results[index]
            : throw new ObsWebSocketException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The batch returned {_results.Count} results, so the request at position {index} never ran. This happens when haltOnFailure stopped the batch early."
                )
            );
    }
}
