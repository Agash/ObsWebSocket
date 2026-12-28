using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ObsWebSocket.Core.Connection;
using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Core.Protocol.Generated;
using ObsWebSocket.Core.Wire;
using Polly;
using Polly.Registry;

namespace ObsWebSocket.Core;

/// <summary>Sends requests and batches: IDs, timeouts, the retry while OBS is not ready, metrics and traces.</summary>
internal sealed class RequestSender(
    Func<ObsConnection> connection,
    IOptions<ObsWebSocketClientOptions> options,
    ResiliencePipelineProvider<string>? pipelines,
    ConnectionServices services
)
{
    private const string BatchRequestType = "RequestBatch";

    private readonly Lazy<ResiliencePipeline> _ownPipeline = new(() =>
        ObsWebSocketResilience.CreateNotReadyPipeline(
            options.Value.NotReadyRetry,
            services.TimeProvider
        )
    );

    private TimeSpan RequestTimeout => options.Value.RequestTimeout;

    public async Task<ObsPayload> SendAsync(
        ObsRequest request,
        TimeSpan? timeout,
        CancellationToken cancellationToken
    )
    {
        // OBS pairs an answer with the ID it was sent with, so each attempt is a request of its own.
        ObsRequestResult result = await Pipeline
            .ExecuteAsync(
                async token =>
                    await ObservedAsync(request.RequestType, async id =>
                        {
                            ObsRequestResult answer = await connection()
                                .SendRequestAsync(
                                    new RequestMessage(id, request),
                                    timeout ?? RequestTimeout,
                                    token
                                )
                                .ConfigureAwait(false);
                            answer.EnsureSuccess();
                            return answer;
                        })
                        .ConfigureAwait(false),
                cancellationToken
            )
            .ConfigureAwait(false);
        return result.Data;
    }

    public async Task<BatchResults> SendBatchAsync(
        IReadOnlyList<ObsRequest> requests,
        RequestBatchExecutionType? executionType,
        bool? haltOnFailure,
        TimeSpan? timeout,
        CancellationToken cancellationToken
    )
    {
        bool paired = executionType != RequestBatchExecutionType.Parallel;
        if (requests.Count == 0)
        {
            services.Logger.LogEmptyBatchRequest();
            return new BatchResults([], paired);
        }

        // One round trip, but OBS carries the requests out one after another.
        TimeSpan limit = timeout ?? (RequestTimeout * (2 + (requests.Count / 2d)));
        IReadOnlyList<ObsRequestResult> results = await Pipeline
            .ExecuteAsync(
                async token =>
                    await ObservedAsync(BatchRequestType, async id =>
                        {
                            RequestMessage[] messages =
                            [
                                .. requests.Select(
                                    (request, index) => new RequestMessage($"{id}_{index}", request)
                                ),
                            ];
                            IReadOnlyList<ObsRequestResult> answers = await connection()
                                .SendBatchAsync(
                                    new BatchMessage(id, haltOnFailure, executionType, messages),
                                    limit,
                                    token
                                )
                                .ConfigureAwait(false);
                            ThrowIfNotReady(answers);
                            return InOrderOf(messages, answers);
                        })
                        .ConfigureAwait(false),
                cancellationToken
            )
            .ConfigureAwait(false);
        return new BatchResults(results, paired);
    }

    /// <summary>
    /// Gets the pipeline the application registered, or one from this client's options, which for a named client are its
    /// own.
    /// </summary>
    private ResiliencePipeline Pipeline =>
        pipelines?.TryGetPipeline(
            ObsWebSocketResilience.NotReadyPipelineKey,
            out ResiliencePipeline? registered
        ) == true
            ? registered
            : _ownPipeline.Value;

    /// <summary>
    /// Puts results into the order of the requests: under parallel execution OBS returns them as they finish. Results
    /// with an ID of nobody follow at the end.
    /// </summary>
    private static IReadOnlyList<ObsRequestResult> InOrderOf(
        RequestMessage[] requests,
        IReadOnlyList<ObsRequestResult> results
    )
    {
        Dictionary<string, int> positions = new(requests.Length, StringComparer.Ordinal);
        foreach (RequestMessage request in requests)
        {
            positions.Add(request.RequestId, positions.Count);
        }

        return
        [
            .. results.OrderBy(result =>
                positions.GetValueOrDefault(result.RequestId, requests.Length)
            ),
        ];
    }

    /// <summary>
    /// A batch OBS was not ready for comes back as results that all say so. As an exception the retry sees it too.
    /// </summary>
    private void ThrowIfNotReady(IReadOnlyList<ObsRequestResult> results)
    {
        if (
            options.Value.NotReadyRetry.Enabled
            && results.Count > 0
            && results.All(result => result.Status.Code == (int)RequestStatusCode.NotReady)
        )
        {
            throw new ObsWebSocketRequestException(
                "OBS is not ready to carry out the batch.",
                BatchRequestType,
                string.Empty,
                new RequestStatus(false, (int)RequestStatusCode.NotReady),
                comment: null
            );
        }
    }

    private async Task<T> ObservedAsync<T>(string requestType, Func<string, Task<T>> send)
    {
        string id = Guid.NewGuid().ToString();
        using Activity? activity = ObsWebSocketDiagnostics.ActivitySource.StartActivity(
            $"obsws {requestType}",
            ActivityKind.Client
        );
        _ = activity?.SetTag("obsws.request_type", requestType);
        _ = activity?.SetTag("obsws.request_id", id);
        TagList tags = new() { { "obsws.request_type", requestType } };
        long startedAt = services.TimeProvider.GetTimestamp();
        services.Metrics.RequestsSent.Add(1, tags);
        try
        {
            T answer = await send(id).ConfigureAwait(false);
            services.Metrics.RequestDuration.Record(
                services.TimeProvider.GetElapsedTime(startedAt).TotalMilliseconds,
                tags
            );
            return answer;
        }
        catch (OperationCanceledException)
        {
            services.Logger.LogRequestCanceled(requestType, id);
            throw;
        }
        catch (Exception exception)
        {
            services.Metrics.RequestsFailed.Add(1, tags);
            _ = activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
            services.Logger.LogRequestFailed(exception, requestType, id);
            throw;
        }
    }
}
