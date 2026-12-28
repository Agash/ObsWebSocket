using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization.Metadata;
using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Core.Protocol.Generated;
using ObsWebSocket.Core.Serialization;

namespace ObsWebSocket.Core;

/// <summary>What OBS answered to one request.</summary>
/// <param name="RequestType">The name of the request.</param>
/// <param name="RequestId">The ID the request was sent with.</param>
/// <param name="Status">Whether it succeeded, and why not.</param>
/// <param name="Data">The response data.</param>
public sealed record ObsRequestResult(
    string RequestType,
    string RequestId,
    RequestStatus Status,
    ObsPayload Data
)
{
    /// <summary>Reads the response data as a type of the protocol.</summary>
    /// <typeparam name="T">The response data type.</typeparam>
    /// <returns>The value, or <see langword="null"/> when OBS sent no data.</returns>
    /// <exception cref="ObsWebSocketSerializationException">
    /// The data does not have this shape, or has none of its fields and so belongs to another request.
    /// </exception>
    public T? Read<T>()
        where T : class
    {
        // Under parallel execution OBS labels results with other requests' types. Most fields of a response are
        // optional, so another request's data would read as an object full of nulls.
        string[] fields = ObsWebSocketPayloadSchema.KnownKeys(typeof(T).Name);
        return fields.Length == 0 || Data.CouldHave(fields)
            ? Data.Read<T>()
            : throw new ObsWebSocketSerializationException(
                $"The data of '{RequestType}' has none of the fields of {typeof(T).Name} "
                    + $"({string.Join(", ", fields)}), so it belongs to another request. OBS mixes up the results of a "
                    + "batch that runs with RequestBatchExecutionType.Parallel."
            );
    }

    /// <summary>Reads the response data as a type of your own.</summary>
    /// <typeparam name="T">The type to read.</typeparam>
    /// <param name="typeInfo">Its metadata, usually from your own <c>JsonSerializerContext</c>.</param>
    /// <returns>The value, or the default of <typeparamref name="T"/> when OBS sent no data.</returns>
    /// <exception cref="ObsWebSocketSerializationException">The data does not have this shape.</exception>
    public T? Read<T>(JsonTypeInfo<T> typeInfo) => Data.Read(typeInfo);

    /// <summary>Reads the response data of a request that has to have succeeded.</summary>
    /// <typeparam name="T">The response data type.</typeparam>
    /// <returns>The value.</returns>
    /// <exception cref="ObsWebSocketRequestException">OBS reported a failure.</exception>
    /// <exception cref="ObsWebSocketSerializationException">There is no data, or it has another shape.</exception>
    public T ReadRequired<T>()
        where T : class
    {
        EnsureSuccess();
        return Read<T>()
            ?? throw new ObsWebSocketSerializationException(
                $"OBS reported success for '{RequestType}' but sent no {typeof(T).Name}."
            );
    }

    /// <summary>Reads the response data if the request succeeded and has it.</summary>
    /// <typeparam name="T">The response data type.</typeparam>
    /// <param name="data">The value.</param>
    /// <returns>Whether there is a value.</returns>
    public bool TryRead<T>([NotNullWhen(true)] out T? data)
        where T : class
    {
        try
        {
            data = Status.Result ? Read<T>() : null;
        }
        catch (ObsWebSocketSerializationException)
        {
            // Deliberately not logged: the caller asked whether the data can be read, and the answer is no.
            data = null;
        }

        return data is not null;
    }

    /// <summary>Throws when OBS reported a failure.</summary>
    /// <exception cref="ObsWebSocketRequestException">OBS reported a failure.</exception>
    public void EnsureSuccess()
    {
        if (!Status.Result)
        {
            throw new ObsWebSocketRequestException(
                $"OBS request '{RequestType}' ({RequestId}) failed with {(RequestStatusCode)Status.Code}: {Status.Comment ?? "no comment"}",
                RequestType,
                RequestId,
                Status,
                Status.Comment
            );
        }
    }
}
