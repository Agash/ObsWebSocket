using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Core.Protocol.Generated;

namespace ObsWebSocket.Core;

/// <summary>
/// Thrown when OBS rejects a request, carrying the status it reported.
/// </summary>
public class ObsWebSocketRequestException : ObsWebSocketException
{
    /// <summary>Initializes a new instance of the <see cref="ObsWebSocketRequestException"/> class.</summary>
    /// <param name="message">The error message.</param>
    /// <param name="requestType">The request type OBS rejected.</param>
    /// <param name="requestId">The identifier of the rejected request.</param>
    /// <param name="status">The status code OBS reported.</param>
    /// <param name="comment">The comment OBS attached, if any.</param>
    public ObsWebSocketRequestException(
        string message,
        string requestType,
        string requestId,
        RequestStatus? status,
        string? comment
    )
        : base(message)
    {
        RequestType = requestType;
        RequestId = requestId;
        StatusCode = status is null ? null : (RequestStatusCode)status.Code;
        Comment = comment;
    }

    /// <summary>Initializes a new instance of the <see cref="ObsWebSocketRequestException"/> class.</summary>
    public ObsWebSocketRequestException() { }

    /// <summary>Initializes a new instance of the <see cref="ObsWebSocketRequestException"/> class.</summary>
    /// <param name="message">The error message.</param>
    public ObsWebSocketRequestException(string message)
        : base(message) { }

    /// <summary>Initializes a new instance of the <see cref="ObsWebSocketRequestException"/> class.</summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The underlying cause.</param>
    public ObsWebSocketRequestException(string message, Exception innerException)
        : base(message, innerException) { }

    /// <summary>Gets the name of the request.</summary>
    public string RequestType { get; } = string.Empty;

    /// <summary>Gets the ID of the request.</summary>
    public string RequestId { get; } = string.Empty;

    /// <summary>Gets the comment of OBS, if it gave one.</summary>
    public string? Comment { get; }

    /// <summary>
    /// Gets the reason OBS gave. A code this version does not know keeps its number, which a cast to <see
    /// cref="int"/> gives back.
    /// </summary>
    /// <example>
    /// <code>
    /// catch (ObsWebSocketRequestException ex)
    ///     when (ex.StatusCode is RequestStatusCode.ResourceNotFound) { }
    /// </code>
    /// </example>
    public RequestStatusCode? StatusCode { get; }
}
