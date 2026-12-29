using ObsWebSocket.Core;
using ObsWebSocket.Core.Protocol.Responses;

namespace ObsWebSocket.Tests.Integration;

/// <summary>The kinds of the test inputs and filters. They depend on the system and its version of OBS.</summary>
/// <param name="AudioCapture">The kind that captures what the computer plays.</param>
/// <param name="Color">The kind of the color source.</param>
/// <param name="ColorFilter">The kind of the color correction.</param>
internal sealed record ObsSourceKinds(string AudioCapture, string Color, string ColorFilter)
{
    /// <summary>Asks OBS for its kinds.</summary>
    /// <param name="client">The client.</param>
    /// <param name="cancellationToken">Stops it.</param>
    /// <returns>The kinds.</returns>
    public static async Task<ObsSourceKinds> ResolveAsync(
        ObsWebSocketClient client,
        CancellationToken cancellationToken
    )
    {
        GetInputKindListResponseData inputs = await client.Inputs.GetInputKindListAsync(
            new(),
            cancellationToken
        );
        GetSourceFilterKindListResponseData filters =
            await client.Filters.GetSourceFilterKindListAsync(cancellationToken);
        return new(
            Find(
                inputs.InputKinds,
                "wasapi_output_capture",
                "pulse_output_capture",
                "coreaudio_output_capture"
            ),
            Find(inputs.InputKinds, "color_source"),
            Find(filters.SourceFilterKinds, "color_filter")
        );
    }

    // A kind can end in its version, as color_source_v3 does.
    private static string Find(IReadOnlyList<string> kinds, params string[] names) =>
        kinds.FirstOrDefault(kind =>
            names.Any(name => kind.StartsWith(name, StringComparison.Ordinal))
        )
        ?? throw new AssertFailedException(
            $"OBS has no kind of {string.Join(", ", names)} among {string.Join(", ", kinds)}."
        );
}
