#nullable enable

using System.Net.WebSockets;
using Microsoft.Extensions.Logging;
using ObsWebSocket.Core.Protocol.Generated;

namespace ObsWebSocket.Core;

/// <summary>Source-generated log messages.</summary>
internal static partial class ObsWebSocketClientLog
{
    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Debug,
        Message = "Connected to the server, subprotocol {SubProtocol}."
    )]
    public static partial void LogSocketOpened(this ILogger logger, string subProtocol);

    [LoggerMessage(
        EventId = 2,
        Level = LogLevel.Debug,
        Message = "OBS greeted the client: version {ObsVersion}, RPC version {RpcVersion}."
    )]
    public static partial void LogGreeted(this ILogger logger, string obsVersion, int rpcVersion);

    [LoggerMessage(
        EventId = 3,
        Level = LogLevel.Information,
        Message = "Connected to OBS at {ServerUri}, RPC version {RpcVersion}."
    )]
    public static partial void LogConnected(this ILogger logger, Uri serverUri, int rpcVersion);

    [LoggerMessage(
        EventId = 4,
        Level = LogLevel.Information,
        Message = "Disconnected from OBS: {Reason}"
    )]
    public static partial void LogDisconnected(this ILogger logger, string reason);

    [LoggerMessage(
        EventId = 5,
        Level = LogLevel.Information,
        Message = "Attempt {Attempt} of {MaxAttempts} to connect starts in {Delay}."
    )]
    public static partial void LogReconnecting(
        this ILogger logger,
        int attempt,
        string maxAttempts,
        TimeSpan delay
    );

    [LoggerMessage(
        EventId = 9,
        Level = LogLevel.Debug,
        Message = "Request {RequestType} ({RequestId}) failed"
    )]
    public static partial void LogRequestFailed(
        this ILogger logger,
        Exception exception,
        string requestType,
        string requestId
    );

    [LoggerMessage(
        EventId = 10,
        Level = LogLevel.Debug,
        Message = "Request {RequestType} ({RequestId}) canceled."
    )]
    public static partial void LogRequestCanceled(
        this ILogger logger,
        string requestType,
        string requestId
    );

    [LoggerMessage(EventId = 13, Level = LogLevel.Warning, Message = "Empty batch request.")]
    public static partial void LogEmptyBatchRequest(this ILogger logger);

    [LoggerMessage(
        EventId = 34,
        Level = LogLevel.Error,
        Message = "OBS refused the password (attempt {Attempt}). The client stops connecting."
    )]
    public static partial void LogAuthenticationFailed(
        this ILogger logger,
        Exception exception,
        int attempt
    );

    [LoggerMessage(
        EventId = 35,
        Level = LogLevel.Warning,
        Message = "Attempt {Attempt} to connect failed, the client tries again: {Reason}"
    )]
    public static partial void LogAttemptFailedRetrying(
        this ILogger logger,
        int attempt,
        string reason
    );

    [LoggerMessage(
        EventId = 36,
        Level = LogLevel.Debug,
        Message = "Attempt {Attempt} to connect failed."
    )]
    public static partial void LogAttemptFailed(
        this ILogger logger,
        Exception exception,
        int attempt
    );

    [LoggerMessage(
        EventId = 38,
        Level = LogLevel.Warning,
        Message = "Lost the connection to OBS: {Reason}"
    )]
    public static partial void LogConnectionLost(this ILogger logger, string reason);

    [LoggerMessage(
        EventId = 39,
        Level = LogLevel.Critical,
        Message = "Keeping the connection to OBS failed."
    )]
    public static partial void LogConnectionLoopFailed(this ILogger logger, Exception exception);

    [LoggerMessage(
        EventId = 53,
        Level = LogLevel.Warning,
        Message = "Dropped a message of {Length} bytes that could not be read."
    )]
    public static partial void LogMessageUnreadable(
        this ILogger logger,
        Exception exception,
        int length
    );

    [LoggerMessage(EventId = 57, Level = LogLevel.Debug, Message = "The connection ended.")]
    public static partial void LogConnectionEnded(this ILogger logger, Exception? exception);

    [LoggerMessage(
        EventId = 58,
        Level = LogLevel.Debug,
        Message = "The connection was closed by the client."
    )]
    public static partial void LogConnectionClosed(this ILogger logger);

    [LoggerMessage(
        EventId = 63,
        Level = LogLevel.Debug,
        Message = "The other side did not take part in closing the connection."
    )]
    public static partial void LogCloseUnanswered(this ILogger logger, Exception exception);

    [LoggerMessage(
        EventId = 73,
        Level = LogLevel.Warning,
        Message = "Received a message of the unknown kind {OpCode}."
    )]
    public static partial void LogUnknownMessage(this ILogger logger, WebSocketOpCode opCode);

    [LoggerMessage(
        EventId = 76,
        Level = LogLevel.Warning,
        Message = "Received an answer to {RequestId}, which nobody waits for any more."
    )]
    public static partial void LogAnswerUnexpected(this ILogger logger, string requestId);

    [LoggerMessage(
        EventId = 84,
        Level = LogLevel.Error,
        Message = "A handler of the event {EventType} failed."
    )]
    public static partial void LogEventHandlerFailed(
        this ILogger logger,
        Exception exception,
        string eventType
    );

    [LoggerMessage(
        EventId = 85,
        Level = LogLevel.Warning,
        Message = "Received the event {EventType}, which this version does not know."
    )]
    public static partial void LogEventUnknown(this ILogger logger, string eventType);

    [LoggerMessage(
        EventId = 86,
        Level = LogLevel.Error,
        Message = "Could not read the event {EventType}: {Data}"
    )]
    public static partial void LogEventUnreadable(
        this ILogger logger,
        Exception exception,
        string eventType,
        string data
    );

    [LoggerMessage(EventId = 91, Level = LogLevel.Trace, Message = "{OpCode} message sent.")]
    public static partial void LogMessageSent(this ILogger logger, WebSocketOpCode opCode);

    [LoggerMessage(
        EventId = 104,
        Level = LogLevel.Debug,
        Message = "SetInputMutesAsync was given no inputs, so nothing was sent."
    )]
    public static partial void LogNoInputMutesToSet(this ILogger logger);

    [LoggerMessage(
        EventId = 105,
        Level = LogLevel.Warning,
        Message = "OBS rejected the mute state for input '{InputName}': code {Code}, {Comment}"
    )]
    public static partial void LogInputMuteRejected(
        this ILogger logger,
        string inputName,
        int code,
        string comment
    );

    [LoggerMessage(
        EventId = 115,
        Level = LogLevel.Warning,
        Message = "Could not reach OBS during startup. The client will keep trying."
    )]
    public static partial void LogObsUnreachableAtStartup(this ILogger logger, Exception exception);

    [LoggerMessage(
        EventId = 116,
        Level = LogLevel.Information,
        Message = "OBS connection settings changed, reconnecting to {ServerUri}."
    )]
    public static partial void LogConnectionSettingsChanged(this ILogger logger, Uri serverUri);

    [LoggerMessage(
        EventId = 117,
        Level = LogLevel.Warning,
        Message = "The changed options are not valid. The previous ones stay in use."
    )]
    public static partial void LogInvalidOptionsIgnored(this ILogger logger, Exception exception);
}
