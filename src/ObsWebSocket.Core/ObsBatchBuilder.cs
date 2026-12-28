using System.Collections;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace ObsWebSocket.Core;

/// <summary>Collects the requests of a batch.</summary>
/// <remarks>
/// The groups, such as <c>batch.Scenes</c>, have a method for each request of the protocol. The reference such a method
/// returns reads the answer from the <see cref="BatchResults"/> with its type. A builder is for one thread at a time.
/// </remarks>
public sealed partial class ObsBatchBuilder : IReadOnlyList<ObsRequest>
{
    private readonly List<ObsRequest> _requests = [];

    /// <summary>Gets the number of requests.</summary>
    public int Count => _requests.Count;

    /// <summary>Gets a request by its position.</summary>
    /// <param name="index">The position.</param>
    public ObsRequest this[int index] => _requests[index];

    /// <summary>Adds a request.</summary>
    /// <param name="request">The request.</param>
    /// <returns>A reference to its result.</returns>
    public BatchRef Add(ObsRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        _requests.Add(request);
        return new(_requests.Count - 1);
    }

    /// <summary>Adds a request without data by its name.</summary>
    /// <param name="requestType">The name of the request.</param>
    /// <returns>A reference to its result.</returns>
    public BatchRef Add(string requestType) => Add(new ObsRequest(requestType));

    /// <summary>Adds a request with data that is already JSON.</summary>
    /// <param name="requestType">The name of the request.</param>
    /// <param name="data">The request data.</param>
    /// <returns>A reference to its result.</returns>
    public BatchRef Add(string requestType, JsonElement data) =>
        Add(ObsRequest.Create(requestType, data));

    /// <summary>Adds a request with a type of your own.</summary>
    /// <typeparam name="T">The type of the data.</typeparam>
    /// <param name="requestType">The name of the request.</param>
    /// <param name="data">The request data.</param>
    /// <param name="typeInfo">Its metadata, usually from your own <c>JsonSerializerContext</c>.</param>
    /// <returns>A reference to its result.</returns>
    public BatchRef Add<T>(string requestType, T data, JsonTypeInfo<T> typeInfo) =>
        Add(ObsRequest.Create(requestType, data, typeInfo));

    /// <inheritdoc/>
    public IEnumerator<ObsRequest> GetEnumerator() => _requests.GetEnumerator();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
