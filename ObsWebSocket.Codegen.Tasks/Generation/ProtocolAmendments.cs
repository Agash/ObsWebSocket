// ObsWebSocket.Codegen.Tasks/Generation/ProtocolAmendments.cs
namespace ObsWebSocket.Codegen.Tasks.Generation;

/// <summary>
/// Response fields obs-websocket sends that protocol.json leaves out.
/// </summary>
/// <remarks>
/// protocol.json is generated from the <c>@responseField</c> tags in the handlers' doc comments, so
/// a handler that writes a key without tagging it produces a response the protocol calls empty.
/// Each amendment here names the handler it was read from at the commit pinned in
/// protocol.lock.json, and is added only while the protocol still lacks the field: once upstream
/// tags it, the protocol's own definition wins and the amendment does nothing. Recheck the handlers
/// when the pinned commit moves.
/// </remarks>
internal static class ProtocolAmendments
{
    private static readonly (string RequestType, FieldDefinition Field)[] s_responseFields =
    [
        // RequestHandler_Record.cpp ToggleRecordPause writes responseData["outputPaused"] with
        // the pause state it just set.
        (
            "ToggleRecordPause",
            new FieldDefinition(
                "outputPaused",
                "Boolean",
                "Whether the output is paused after the toggle",
                null,
                null,
                null
            )
        ),
    ];

    /// <summary>Adds the response fields the protocol is missing.</summary>
    public static void Apply(ProtocolDefinition protocol)
    {
        foreach ((string requestType, FieldDefinition field) in s_responseFields)
        {
            int index = protocol.Requests.FindIndex(r => r.RequestType == requestType);
            if (index < 0)
            {
                continue;
            }

            RequestDefinition request = protocol.Requests[index];
            List<FieldDefinition> fields = request.ResponseFields ?? [];
            if (fields.Exists(f => f.ValueName == field.ValueName))
            {
                continue;
            }

            protocol.Requests[index] = request with { ResponseFields = [.. fields, field] };
        }
    }
}
