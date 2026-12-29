using System.Text.Json;
using MessagePack;
using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Core.Protocol.Common;
using ObsWebSocket.Core.Protocol.Events;
using ObsWebSocket.Core.Protocol.Requests;
using ObsWebSocket.Core.Protocol.Responses;
using ObsWebSocket.Core.Serialization;
using ObsWebSocket.Core.Wire;

namespace ObsWebSocket.Tests;

/// <summary>
/// Protocol enums that travel as strings are generated as C# enums, so the value on the wire has
/// to stay the protocol string on both transports. MessagePack would otherwise write the ordinal,
/// which OBS rejects, and which no round trip through this library alone would notice.
/// </summary>
[TestClass]
public sealed class WireEnumTests
{
    [TestMethod]
    public void JsonWrite_WireEnum_UsesProtocolString()
    {
        TriggerMediaInputActionRequestData request = new(
            mediaAction: MediaInputAction.Stop,
            inputName: "Stinger"
        );

        string json = JsonSerializer.Serialize(
            request,
            ObsWebSocketJsonContext.Default.TriggerMediaInputActionRequestData
        );

        Assert.Contains("OBS_WEBSOCKET_MEDIA_INPUT_ACTION_STOP", json);
        Assert.IsFalse(json.Contains("\"Stop\"", StringComparison.Ordinal), "member name leaked");
    }

    [TestMethod]
    public void MsgPackWrite_WireEnum_UsesProtocolString()
    {
        TriggerMediaInputActionRequestData request = new(
            mediaAction: MediaInputAction.Stop,
            inputName: "Stinger"
        );

        byte[] bytes = MessagePackSerializer.Serialize(request, MessagePackWireFormat.Options);

        // Converting to JSON shows what actually landed in the buffer.
        string asJson = MessagePackSerializer.ConvertToJson(bytes);

        Assert.Contains("OBS_WEBSOCKET_MEDIA_INPUT_ACTION_STOP", asJson);
    }

    [TestMethod]
    public void MsgPackRead_ProtocolString_ReturnsEnum()
    {
        StreamStateChangedPayload payload = new(
            outputActive: true,
            outputState: OutputState.Reconnecting
        );

        byte[] bytes = MessagePackSerializer.Serialize(payload, MessagePackWireFormat.Options);
        Assert.Contains(
            "OBS_WEBSOCKET_OUTPUT_RECONNECTING",
            MessagePackSerializer.ConvertToJson(bytes)
        );

        StreamStateChangedPayload read =
            MessagePackSerializer.Deserialize<StreamStateChangedPayload>(
                bytes,
                MessagePackWireFormat.Options
            );

        Assert.AreEqual(OutputState.Reconnecting, read.OutputState);
    }

    [TestMethod]
    public void Read_UnrecognisedWireValue_FallsBackToZeroMember()
    {
        // A state added by a newer OBS must not fail the whole message.
        const string Json =
            """{"outputActive":true,"outputState":"OBS_WEBSOCKET_OUTPUT_FUTURE_STATE"}""";

        StreamStateChangedPayload? read = JsonSerializer.Deserialize(
            Json,
            ObsWebSocketJsonContext.Default.StreamStateChangedPayload
        );

        Assert.IsNotNull(read);
        Assert.AreEqual(OutputState.Unknown, read.OutputState);
        Assert.IsTrue(read.OutputActive);
    }

    // Vocabularies the protocol lists only in a request's description (GetSceneItemBlendMethod) are typed too.
    [TestMethod]
    public void JsonWrite_DescribedVocabulary_UsesProtocolString()
    {
        SetSceneItemBlendMethodRequestData request = new(
            sceneItemId: 7,
            sceneItemBlendMethod: BlendMethod.SrgbOff,
            sceneName: "Main"
        );

        string json = JsonSerializer.Serialize(
            request,
            ObsWebSocketJsonContext.Default.SetSceneItemBlendMethodRequestData
        );

        Assert.Contains("\"OBS_BLEND_METHOD_SRGB_OFF\"", json);
    }

    // The protocol describes a transform only as an object.
    [TestMethod]
    public void JsonWrite_NestedVocabulary_UsesProtocolString()
    {
        string json = JsonSerializer.Serialize(
            new ObsSceneItemTransformPatch { BoundsType = BoundsType.ScaleInner },
            ObsWebSocketJsonContext.Default.ObsSceneItemTransformPatch
        );

        Assert.AreEqual("""{"boundsType":"OBS_BOUNDS_SCALE_INNER"}""", json);
    }

    [TestMethod]
    public void MsgPackRoundTrip_DescribedVocabulary_KeepsTheValue()
    {
        InputAudioMonitorTypeChangedPayload payload = new(
            inputName: "Mic",
            inputUuid: "8f1c",
            monitorType: MonitorType.MonitorAndOutput
        );

        byte[] bytes = MessagePackSerializer.Serialize(payload, MessagePackWireFormat.Options);
        Assert.Contains(
            "OBS_MONITORING_TYPE_MONITOR_AND_OUTPUT",
            MessagePackSerializer.ConvertToJson(bytes)
        );

        InputAudioMonitorTypeChangedPayload read =
            MessagePackSerializer.Deserialize<InputAudioMonitorTypeChangedPayload>(
                bytes,
                MessagePackWireFormat.Options
            );

        Assert.AreEqual(MonitorType.MonitorAndOutput, read.MonitorType);
    }

    // A value a newer OBS adds reads as the first value the protocol lists, rather than failing the message.
    [TestMethod]
    public void JsonRead_UnknownDescribedValue_FallsBackToTheFirstValue()
    {
        GetMediaInputStatusResponseData? read = JsonSerializer.Deserialize(
            """{"mediaState":"OBS_MEDIA_STATE_SOMETHING_NEW","mediaDuration":null,"mediaCursor":null}""",
            ObsWebSocketJsonContext.Default.GetMediaInputStatusResponseData
        );
        Assert.IsNotNull(read);
        Assert.AreEqual(MediaState.None, read.MediaState);
    }
}
