using System.Text;
using MessagePack;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Core.Protocol.Common;
using ObsWebSocket.Core.Protocol.Responses;
using ObsWebSocket.Core.Wire;
using ObsWebSocket.Tests.Fakes;

namespace ObsWebSocket.Tests;

/// <summary>Reading payloads and request results, in both formats.</summary>
[TestClass]
public sealed class ObsPayloadTests
{
    [TestMethod]
    [DataRow(SerializationFormat.Json)]
    [DataRow(SerializationFormat.MsgPack)]
    public void Read_NestedStubs_KeepsUnknownFieldsAndTransforms(SerializationFormat format)
    {
        ObsPayload payload = Wire.Payload(
            format,
            """
            {"sceneItems":[{"sceneItemId":7,"sceneItemIndex":0,"sourceName":"Camera","sourceUuid":"u","sourceType":"OBS_SOURCE_TYPE_INPUT",
            "sceneItemEnabled":true,"sceneItemLocked":false,"sceneItemBlendMode":"OBS_BLEND_NORMAL","isGroup":null,"inputKind":null,
            "sceneItemTransform":{"positionX":1.5,"positionY":0,"rotation":0,"scaleX":1,"scaleY":1,"width":1920.0,"height":1080.0,
            "sourceWidth":1920.0,"sourceHeight":1080.0,"alignment":5,"boundsType":"OBS_BOUNDS_NONE","boundsAlignment":0,"boundsWidth":0,
            "boundsHeight":0,"cropLeft":0,"cropTop":0,"cropRight":0,"cropBottom":0,"customPart":true},"addedLater":{"list":[1,"two",null]}}]}
            """
        );

        ObsSceneItem? item = payload.Read<GetSceneItemListResponseData>()?.SceneItems?[0];
        Assert.IsNotNull(item);
        ObsSceneItemTransform transform = item.SceneItemTransform;
        Assert.IsNotNull(transform.ExtensionData);
        Assert.IsNotNull(item.ExtensionData);

        Assert.AreEqual("Camera", item.SourceName);
        Assert.AreEqual(SourceType.Input, item.SourceType);
        Assert.AreEqual(BlendMode.Normal, item.SceneItemBlendMode);
        Assert.IsNull(item.SceneItemBlendMethod);
        Assert.AreEqual(BoundsType.None, transform.BoundsType);
        Assert.AreEqual(1.5, transform.PositionX);
        Assert.IsTrue(transform.ExtensionData["customPart"].GetBoolean());
        Assert.AreEqual(
            """{"list":[1,"two",null]}""",
            item.ExtensionData["addedLater"].GetRawText()
        );
    }

    [TestMethod]
    [DataRow(SerializationFormat.Json)]
    [DataRow(SerializationFormat.MsgPack)]
    public void Read_WrongShape_ThrowsAndNamesTheType(SerializationFormat format)
    {
        ObsRequestResult result = Result(Wire.Payload(format, """{"inputMuted":"perhaps"}"""));

        ObsWebSocketSerializationException error =
            Assert.ThrowsExactly<ObsWebSocketSerializationException>(
                result.Read<GetInputMuteResponseData>
            );

        Assert.Contains(nameof(GetInputMuteResponseData), error.Message);
        Assert.IsNotNull(error.InnerException);
        Assert.IsFalse(result.TryRead(out GetInputMuteResponseData? _));
    }

    [TestMethod]
    [DataRow(SerializationFormat.Json)]
    [DataRow(SerializationFormat.MsgPack)]
    public void GetData_DataOfAnotherRequest_Refused(SerializationFormat format)
    {
        ObsRequestResult result = Result(Wire.Payload(format, """{"inputMuted":true}"""));

        ObsWebSocketSerializationException error =
            Assert.ThrowsExactly<ObsWebSocketSerializationException>(
                result.Read<GetVersionResponseData>
            );

        Assert.Contains("belongs to another request", error.Message);
        Assert.IsTrue(result.ReadRequired<GetInputMuteResponseData>().InputMuted);
    }

    [TestMethod]
    [DataRow(SerializationFormat.Json)]
    [DataRow(SerializationFormat.MsgPack)]
    public void Read_NullOrNothing_IsEmpty(SerializationFormat format)
    {
        foreach (ObsPayload payload in new[] { Wire.Payload(format, "null"), ObsPayload.Empty })
        {
            Assert.IsTrue(payload.IsEmpty);
            Assert.IsNull(payload.Read<GetVersionResponseData>());
            Assert.IsNull(payload.ToJson());
            Assert.IsNull(Result(payload).Read<GetVersionResponseData>());
            Assert.IsFalse(Result(payload).TryRead(out GetVersionResponseData? _));
            _ = Assert.ThrowsExactly<ObsWebSocketSerializationException>(() =>
                Result(payload).ReadRequired<GetVersionResponseData>()
            );
        }
    }

    [TestMethod]
    public void ReadRequired_FailedRequest_ThrowsTheStatus()
    {
        ObsRequestResult failed = Result(
            Wire.Payload(SerializationFormat.Json, """{"inputMuted":true}""")
        ) with
        {
            Status = new RequestStatus(Result: false, 604, "nope"),
        };

        ObsWebSocketRequestException error = Assert.ThrowsExactly<ObsWebSocketRequestException>(
            failed.ReadRequired<GetInputMuteResponseData>
        );

        Assert.AreEqual(604, (int?)error.StatusCode);
        Assert.IsFalse(failed.TryRead(out GetInputMuteResponseData? _));
    }

    [TestMethod]
    [DataRow(SerializationFormat.Json)]
    [DataRow(SerializationFormat.MsgPack)]
    public void ToString_LargeOrDamaged_StaysShort(SerializationFormat format)
    {
        ObsPayload large = Wire.Payload(format, $$"""{"text":"{{new string('x', 5000)}}"}""");
        ObsPayload damaged = new(ObsWireFormat.Of(format), new byte[] { 0x92, 0x01 });

        Assert.HasCount(515, large.ToString());
        Assert.AreEqual("(2 unreadable bytes)", damaged.ToString());
        _ = Assert.ThrowsExactly<ObsWebSocketSerializationException>(() => damaged.ToJson());
    }

    [TestMethod]
    [DataRow(SerializationFormat.Json)]
    [DataRow(SerializationFormat.MsgPack)]
    public void ToJson_AKeyTwice_Throws(SerializationFormat format)
    {
        // {"a":1,"a":2}, by hand: a converter could drop one of them.
        byte[] twice =
            format == SerializationFormat.Json
                ? [.. """{"b":{"a":1,"a":2}}"""u8]
                : [0x81, 0xA1, (byte)'b', 0x82, 0xA1, (byte)'a', 1, 0xA1, (byte)'a', 2];

        _ = Assert.ThrowsExactly<ObsWebSocketSerializationException>(() =>
            new ObsPayload(ObsWireFormat.Of(format), twice).ToJson()
        );
    }

    [TestMethod]
    [DataRow("""{"op":5,"op":5,"d":{"eventType":"X"}}""", DisplayName = "A field twice")]
    [DataRow("""{"d":{}}""", DisplayName = "No kind")]
    [DataRow("""{"op":5,"d":{"eventData":{}}}""", DisplayName = "No event type")]
    [DataRow("""{"op":7,"d":{"requestType":"X","requestId":"1"}}""", DisplayName = "No status")]
    [DataRow("[]", DisplayName = "No object")]
    public void ReadMessage_Damaged_Throws(string message)
    {
        _ = Assert.ThrowsExactly<ObsWebSocketSerializationException>(() =>
            JsonWireFormat.Instance.Read(Encoding.UTF8.GetBytes(message))
        );
        _ = Assert.ThrowsExactly<ObsWebSocketSerializationException>(() =>
            MessagePackWireFormat.Instance.Read(MessagePackSerializer.ConvertFromJson(message))
        );
    }

    private static ObsRequestResult Result(ObsPayload data) =>
        new("GetSomething", "1", new RequestStatus(Result: true, 100), data);
}
