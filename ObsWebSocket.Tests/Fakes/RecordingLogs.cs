using Microsoft.Extensions.Logging;

namespace ObsWebSocket.Tests.Fakes;

/// <summary>Keeps every log line for a test to look at.</summary>
internal sealed class RecordingLogs : ILoggerProvider, ILogger
{
    private readonly System.Collections.Concurrent.ConcurrentQueue<(
        LogLevel Level,
        string Message
    )> _entries = new();

    public IEnumerable<(LogLevel Level, string Message)> Entries => _entries;

    public ILogger CreateLogger(string categoryName) => this;

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter
    ) => _entries.Enqueue((logLevel, formatter(state, exception)));

    public void Dispose() { }
}
