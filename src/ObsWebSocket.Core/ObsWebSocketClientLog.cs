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
        EventId = 101,
        Level = LogLevel.Warning,
        Message = "Could not switch to scene collection '{TargetName}': OBS does not know it."
    )]
    public static partial void LogSceneCollectionNotFound(this ILogger logger, string targetName);

    [LoggerMessage(
        EventId = 102,
        Level = LogLevel.Warning,
        Message = "Could not switch to profile '{TargetName}': OBS does not know it."
    )]
    public static partial void LogProfileNotFound(this ILogger logger, string targetName);

    [LoggerMessage(
        EventId = 103,
        Level = LogLevel.Error,
        Message = "Could not read the settings of filter '{FilterName}' on '{SourceName}' as {TypeName}."
    )]
    public static partial void LogFilterSettingsUnreadable(
        this ILogger logger,
        Exception exception,
        string filterName,
        string sourceName,
        string typeName
    );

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
        EventId = 106,
        Level = LogLevel.Error,
        Message = "Could not read the settings of input '{InputName}' as {TypeName}."
    )]
    public static partial void LogInputSettingsUnreadable(
        this ILogger logger,
        Exception exception,
        string inputName,
        string typeName
    );

    [LoggerMessage(
        EventId = 107,
        Level = LogLevel.Debug,
        Message = "Switch to '{SceneName}' sent, waiting for {EventDescription}."
    )]
    public static partial void LogSceneSwitchSent(
        this ILogger logger,
        string sceneName,
        string eventDescription
    );

    [LoggerMessage(
        EventId = 108,
        Level = LogLevel.Debug,
        Message = "Switch confirmed by {EventDescription}."
    )]
    public static partial void LogSceneSwitchConfirmed(
        this ILogger logger,
        string eventDescription
    );

    [LoggerMessage(
        EventId = 109,
        Level = LogLevel.Debug,
        Message = "Waiting for the switch to '{SceneName}' was cancelled."
    )]
    public static partial void LogSceneSwitchCancelled(this ILogger logger, string sceneName);

    [LoggerMessage(
        EventId = 110,
        Level = LogLevel.Error,
        Message = "Switching to '{SceneName}' and waiting for confirmation failed."
    )]
    public static partial void LogSceneSwitchFailed(
        this ILogger logger,
        Exception exception,
        string sceneName
    );

    [LoggerMessage(
        EventId = 111,
        Level = LogLevel.Warning,
        Message = "OBS refused the lookup for source '{SourceName}', so it is reported as absent."
    )]
    public static partial void LogSourceLookupRefused(
        this ILogger logger,
        Exception exception,
        string sourceName
    );

    [LoggerMessage(
        EventId = 112,
        Level = LogLevel.Warning,
        Message = "No source named '{SourceName}' to take a screenshot of."
    )]
    public static partial void LogScreenshotSourceNotFound(this ILogger logger, string sourceName);

    [LoggerMessage(
        EventId = 113,
        Level = LogLevel.Warning,
        Message = "OBS returned no image data for the screenshot of '{SourceName}'."
    )]
    public static partial void LogScreenshotEmpty(this ILogger logger, string sourceName);

    [LoggerMessage(
        EventId = 114,
        Level = LogLevel.Error,
        Message = "The screenshot of '{SourceName}' was not valid Base64."
    )]
    public static partial void LogScreenshotUndecodable(
        this ILogger logger,
        Exception exception,
        string sourceName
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
