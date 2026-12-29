using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace ObsWebSocket.Tests.Fakes;

/// <summary>Keeps what is logged, for a test to look at.</summary>
internal sealed class RecordingLogs : ILoggerProvider
{
    private readonly ConcurrentQueue<(LogLevel Level, string Message)> _entries = new();

    /// <summary>Gets what was logged. The text of an exception follows the message.</summary>
    public IEnumerable<(LogLevel Level, string Message)> Entries => _entries;

    /// <summary>Forgets what was logged.</summary>
    public void Clear() => _entries.Clear();

    /// <summary>Makes a logger for a type.</summary>
    /// <typeparam name="T">The type.</typeparam>
    /// <returns>The logger.</returns>
    public ILogger<T> For<T>() => new Logger<T>(this);

    /// <inheritdoc/>
    public ILogger CreateLogger(string categoryName) => new Logger<object>(this);

    /// <inheritdoc/>
    public void Dispose()
    {
        // Nothing to release. The entries stay readable.
    }

    private sealed class Logger<T>(RecordingLogs logs) : ILogger<T>
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter
        )
        {
            string message = formatter(state, exception);
            logs._entries.Enqueue(
                (logLevel, exception is null ? message : $"{message} {exception.Message}")
            );
        }
    }
}
