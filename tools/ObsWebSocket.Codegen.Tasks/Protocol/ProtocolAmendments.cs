namespace ObsWebSocket.Codegen.Tasks.Protocol;

/// <summary>What obs-websocket sends and <c>protocol.json</c> leaves out.</summary>
/// <remarks>
/// protocol.json is made from the <c>@responseField</c> tags in the comments of the handlers, so a handler that writes a
/// key without a tag has an answer that looks empty. Each amendment names the handler it was read from, at the commit in
/// protocol.lock.json. Once the protocol has the field, its own definition is used. Check the handlers again when the
/// commit moves.
/// </remarks>
internal static class ProtocolAmendments
{
    // RequestHandler_Record.cpp, ToggleRecordPause: responseData["outputPaused"].
    private static readonly FieldDefinition _outputPaused = new(
        "outputPaused",
        "Boolean",
        "Whether the output is paused after the toggle"
    );

    /// <summary>
    /// Gets the texts of fields inside objects, which the protocol describes only as objects: a scene item and its
    /// transform. They are read from <c>utils/Json.h</c>.
    /// </summary>
    public static IReadOnlyList<(
        string Name,
        IReadOnlyList<string> Values
    )> NestedVocabularies { get; } =
    [
        (
            "SourceType",
            [
                "OBS_SOURCE_TYPE_INPUT",
                "OBS_SOURCE_TYPE_FILTER",
                "OBS_SOURCE_TYPE_TRANSITION",
                "OBS_SOURCE_TYPE_SCENE",
            ]
        ),
        (
            "BoundsType",
            [
                "OBS_BOUNDS_NONE",
                "OBS_BOUNDS_STRETCH",
                "OBS_BOUNDS_SCALE_INNER",
                "OBS_BOUNDS_SCALE_OUTER",
                "OBS_BOUNDS_SCALE_TO_WIDTH",
                "OBS_BOUNDS_SCALE_TO_HEIGHT",
                "OBS_BOUNDS_MAX_ONLY",
            ]
        ),
    ];

    /// <summary>Adds the fields the protocol lacks.</summary>
    /// <param name="protocol">The protocol.</param>
    /// <returns>The protocol with them.</returns>
    public static ProtocolDefinition Apply(ProtocolDefinition protocol) =>
        protocol with
        {
            Requests =
            [
                .. protocol.Requests.Select(request =>
                    request.RequestType == "ToggleRecordPause"
                        ? With(request, _outputPaused)
                        : request
                ),
            ],
        };

    private static RequestDefinition With(RequestDefinition request, FieldDefinition field) =>
        request.ResponseFields.Any(existing => existing.ValueName == field.ValueName)
            ? request
            : request with
            {
                ResponseFields = [.. request.ResponseFields, field],
            };
}
