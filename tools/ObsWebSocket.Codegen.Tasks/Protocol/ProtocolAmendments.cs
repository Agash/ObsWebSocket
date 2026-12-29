namespace ObsWebSocket.Codegen.Tasks.Protocol;

/// <summary>Fields of answers that obs-websocket sends and <c>protocol.json</c> leaves out.</summary>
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
