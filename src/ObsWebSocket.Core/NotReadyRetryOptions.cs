namespace ObsWebSocket.Core;

/// <summary>
/// Retry behaviour for requests OBS refuses with <c>NotReady</c>.
/// </summary>
/// <remarks>
/// OBS rejects the request before the handler runs, so nothing is partially applied and a
/// mutation is as safe to resend as a read.
/// </remarks>
public sealed class NotReadyRetryOptions
{
    /// <summary>Gets or sets a value indicating whether to retry. Off by default.</summary>
    public bool Enabled { get; set; }

    /// <summary>Gets or sets the number of retries after the first refusal. By default 3.</summary>
    public int MaxRetryAttempts { get; set; } = 3;

    /// <summary>Gets or sets the wait before the first retry. By default 250 milliseconds.</summary>
    public TimeSpan InitialDelay { get; set; } = TimeSpan.FromMilliseconds(250);

    /// <summary>Gets or sets the longest wait. By default 2 seconds.</summary>
    public TimeSpan MaxDelay { get; set; } = TimeSpan.FromSeconds(2);
}
