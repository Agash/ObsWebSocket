using Microsoft.Extensions.Logging;

namespace ObsWebSocket.DependencyInjection;

internal static partial class DependencyInjectionLog
{
    [LoggerMessage(
        EventId = 115,
        Level = LogLevel.Warning,
        Message = "Could not connect to OBS. The client tries again when its connection settings change."
    )]
    public static partial void LogConnectingFailed(this ILogger logger, Exception exception);

    [LoggerMessage(
        EventId = 116,
        Level = LogLevel.Information,
        Message = "OBS connection settings changed, reconnecting to {ServerUri}."
    )]
    public static partial void LogConnectionSettingsChanged(this ILogger logger, Uri? serverUri);

    [LoggerMessage(
        EventId = 117,
        Level = LogLevel.Warning,
        Message = "The changed options are not valid. The previous ones stay in use."
    )]
    public static partial void LogInvalidOptionsIgnored(this ILogger logger, Exception exception);
}
