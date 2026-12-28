using ObsWebSocket.Core.Protocol.Generated;
using Polly;
using Polly.Retry;

namespace ObsWebSocket.Core;

/// <summary>What requests go through on their way to OBS, for clients with a pipeline of their own.</summary>
public static class ObsWebSocketResilience
{
    /// <summary>Creates the retry of requests that OBS refuses with <c>NotReady</c>.</summary>
    /// <param name="options">How often and how fast to retry.</param>
    /// <returns>The strategy, to add to a pipeline.</returns>
    /// <remarks>Each attempt is a request of its own, since OBS pairs an answer with the ID it was asked with.</remarks>
    public static RetryStrategyOptions CreateNotReadyRetry(NotReadyRetryOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return new RetryStrategyOptions
        {
            MaxRetryAttempts = Math.Max(options.MaxRetryAttempts, 1),
            BackoffType = DelayBackoffType.Exponential,
            UseJitter = true,
            Delay = options.InitialDelay,
            MaxDelay =
                options.MaxDelay > options.InitialDelay ? options.MaxDelay : options.InitialDelay,
            ShouldHandle = static args =>
                ValueTask.FromResult(
                    args.Outcome.Exception
                        is ObsWebSocketRequestException { StatusCode: RequestStatusCode.NotReady }
                ),
        };
    }

    internal static ResiliencePipeline CreatePipeline(
        NotReadyRetryOptions options,
        TimeProvider timeProvider
    ) =>
        options.Enabled
            ? new ResiliencePipelineBuilder { TimeProvider = timeProvider }
                .AddRetry(CreateNotReadyRetry(options))
                .Build()
            : ResiliencePipeline.Empty;
}
