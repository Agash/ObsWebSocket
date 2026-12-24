namespace ObsWebSocket.Core;

/// <summary>
/// Failing a wait that may have nobody waiting on it.
/// </summary>
internal static class TaskCompletionSourceExtensions
{
    /// <summary>Fails the wait if it is still open.</summary>
    /// <remarks>
    /// The failure also reaches the caller as a thrown exception or a disconnect reason, so a wait
    /// that never started or already timed out must not report it again through
    /// <see cref="TaskScheduler.UnobservedTaskException"/>. Reading the exception marks it as seen.
    /// </remarks>
    /// <param name="source">The wait to fail.</param>
    /// <param name="failure">What went wrong.</param>
    public static void Fail(this TaskCompletionSource source, Exception failure)
    {
        if (source.TrySetException(failure))
        {
            _ = source.Task.Exception;
        }
    }

    /// <inheritdoc cref="Fail(TaskCompletionSource, Exception)"/>
    public static void Fail<T>(this TaskCompletionSource<T> source, Exception failure)
    {
        if (source.TrySetException(failure))
        {
            _ = source.Task.Exception;
        }
    }
}
