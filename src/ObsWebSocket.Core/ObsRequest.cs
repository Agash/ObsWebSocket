using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using ObsWebSocket.Core.Requests;

namespace ObsWebSocket.Core;

/// <summary>A request to OBS by its protocol name, sent on its own or as part of a batch.</summary>
/// <remarks>
/// The request groups of the client cover the whole protocol. This is for requests of a newer OBS and for code that
/// decides the request at run time.
/// </remarks>
public sealed class ObsRequest
{
    /// <summary>Initializes a new instance of the <see cref="ObsRequest"/> class without data.</summary>
    /// <param name="requestType">The name of the request, such as <c>GetVersion</c>.</param>
    public ObsRequest(string requestType)
        : this(requestType, data: null) { }

    private ObsRequest(string requestType, ObsRequestData? data)
    {
        ArgumentException.ThrowIfNullOrEmpty(requestType);
        RequestType = requestType;
        Data = data;
    }

    /// <summary>Gets the name of the request.</summary>
    public string RequestType { get; }

    internal ObsRequestData? Data { get; }

    /// <summary>Creates a request with a request data type of this library.</summary>
    /// <typeparam name="T">The request data type.</typeparam>
    /// <param name="requestType">The name of the request.</param>
    /// <param name="data">The request data.</param>
    /// <returns>The request.</returns>
    public static ObsRequest Create<T>(string requestType, T data)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(data);
        return new(requestType, new ProtocolRequestData<T>(data));
    }

    /// <summary>Creates a request with a type of your own.</summary>
    /// <typeparam name="T">The type of the data.</typeparam>
    /// <param name="requestType">The name of the request.</param>
    /// <param name="data">The request data.</param>
    /// <param name="typeInfo">Its metadata, usually from your own <c>JsonSerializerContext</c>.</param>
    /// <returns>The request.</returns>
    public static ObsRequest Create<T>(string requestType, T data, JsonTypeInfo<T> typeInfo)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(typeInfo);
        return new(requestType, new CustomRequestData<T>(data, typeInfo));
    }

    /// <summary>Creates a request with data that is already JSON.</summary>
    /// <param name="requestType">The name of the request.</param>
    /// <param name="data">The request data.</param>
    /// <returns>The request.</returns>
    public static ObsRequest Create(string requestType, JsonElement data) =>
        new(requestType, new JsonRequestData(data));

    /// <inheritdoc/>
    public override string ToString() => RequestType;
}
