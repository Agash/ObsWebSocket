using System.Globalization;
using System.Text;
using System.Text.Json;
using MessagePack;
using ObsWebSocket.Benchmarks;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Protocol.Events;
using ObsWebSocket.Core.Protocol.Requests;
using ObsWebSocket.Core.Protocol.Responses;
using ObsWebSocket.Core.Wire;

// Compares both formats: how long it takes to read or write a message, what that allocates, and its size on the wire.
// Run it with: dotnet run -c Release --project tools/ObsWebSocket.Benchmarks
Report report = new(Console.Out);
await report.WriteHeaderAsync();

string levels = string.Join(
    ',',
    Enumerable
        .Range(10, 8)
        .Select(i => i.ToString(CultureInfo.InvariantCulture))
        .Select(i =>
            $$"""{"inputName":"Input {{i}}","inputUuid":"3b7de5ba-ff80-48f1-b0c5-d42a3f4b8b{{i}}","inputLevelsMul":[[0.12345678,0.2345678,0.3456789],[0.1245678,0.2345678,0.3456789]]}"""
        )
);
string scenes = string.Join(
    ',',
    Enumerable
        .Range(10, 30)
        .Select(i => i.ToString(CultureInfo.InvariantCulture))
        .Select(i =>
            $$"""{"sceneIndex":{{i}},"sceneName":"Scene {{i}}","sceneUuid":"3b7de5ba-ff80-48f1-b0c5-d42a3f4b8b{{i}}"}"""
        )
);

await ReadEventAsync<InputMuteStateChangedPayload>(
    "InputMuteStateChanged",
    """{"inputName":"Mic","inputUuid":"3b7de5ba-ff80-48f1-b0c5-d42a3f4b8b00","inputMuted":true}"""
);
await ReadEventAsync<InputVolumeMetersPayload>(
    "InputVolumeMeters, 8 inputs",
    $$"""{"inputs":[{{levels}}]}"""
);
await ReadAnswerAsync<GetSceneListResponseData>(
    "GetSceneList, 30 scenes",
    $$"""{"currentProgramSceneName":"A","currentProgramSceneUuid":"u","currentPreviewSceneName":null,"currentPreviewSceneUuid":null,"scenes":[{{scenes}}]}"""
);

RequestMessage request = new(
    "3b7de5ba-ff80-48f1-b0c5-d42a3f4b8b00",
    ObsRequest.Create(
        "SetInputMute",
        new SetInputMuteRequestData(inputMuted: true, inputName: "Mic")
    )
);
await report.MeasureAsync(
    "Write SetInputMute",
    format => ObsWireFormat.Of(format).Write(request).Length,
    format => ObsWireFormat.Of(format).Write(request).Length
);

Task ReadEventAsync<T>(string name, string data)
    where T : class =>
    ReadAsync(
        $"Read {name}",
        $$$"""{"op":5,"d":{"eventType":"{{{typeof(T).Name[..^7]}}}","eventIntent":8,"eventData":{{{data}}}}}""",
        message => ((EventMessage)message).Data.Read<T>()
    );

Task ReadAnswerAsync<T>(string name, string data)
    where T : class =>
    ReadAsync(
        $"Read {name}",
        $$$"""{"op":7,"d":{"requestType":"{{{typeof(T).Name[..^12]}}}","requestId":"1","requestStatus":{"result":true,"code":100},"responseData":{{{data}}}}}""",
        message => ((ResponseMessage)message).Result.Data.Read<T>()
    );

async Task ReadAsync(string name, string json, Func<ServerMessage, object?> read)
{
    _ = JsonElement.Parse(json);
    byte[] text = Encoding.UTF8.GetBytes(json);
    byte[] packed = MessagePackSerializer.ConvertFromJson(json);
    await report.MeasureAsync(
        name,
        format => BytesOf(format).Length,
        format =>
            read(ObsWireFormat.Of(format).Read(BytesOf(format)))
            ?? throw new InvalidOperationException($"{name} read nothing.")
    );

    byte[] BytesOf(SerializationFormat format) =>
        format is SerializationFormat.Json ? text : packed;
}
