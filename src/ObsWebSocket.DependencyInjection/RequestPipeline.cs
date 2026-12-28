using Polly;

namespace ObsWebSocket.DependencyInjection;

/// <summary>The pipeline an application chose for the requests of one client.</summary>
internal sealed record RequestPipeline(ResiliencePipeline Value);
