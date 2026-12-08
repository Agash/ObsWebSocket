using System.Text.Json;
using ObsWebSocket.Core;
using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Core.Protocol.Responses;

namespace ObsWebSocket.Tests;

/// <summary>
/// Payloads as obs-websocket writes them on the branches protocol.json does not describe: a
/// <c>nullptr</c> it assigns, a NaN or infinite double that nlohmann::json serializes as
/// <c>null</c>, and a response key its doc comment never tags.
/// </summary>
[TestClass]
public sealed class ObsNullFieldTests
{
    private static T? Read<T>(string requestType, string json)
        where T : class
    {
        using JsonDocument doc = JsonDocument.Parse(json);
        RequestResponsePayload<object> row = new(
            requestType,
            "id",
            new RequestStatus(true, 100),
            doc.RootElement.Clone()
        );
        return row.GetData<T>();
    }

    [TestMethod]
    public void GetStats_OutsideASession_ReadsNullCounters()
    {
        GetStatsResponseData? stats = Read<GetStatsResponseData>(
            "GetStats",
            """
            {"cpuUsage":1.5,"memoryUsage":200.0,"availableDiskSpace":1000.0,"activeFps":60.0,
             "averageFrameRenderTime":1.2,"renderSkippedFrames":0,"renderTotalFrames":10,
             "outputSkippedFrames":0,"outputTotalFrames":10,
             "webSocketSessionIncomingMessages":null,"webSocketSessionOutgoingMessages":null}
            """
        );

        Assert.IsNotNull(stats);
        Assert.IsNull(stats.WebSocketSessionIncomingMessages);
        Assert.IsNull(stats.WebSocketSessionOutgoingMessages);
    }

    [TestMethod]
    public void GetVideoSettings_WithoutVideoInfo_ReadsNulls()
    {
        GetVideoSettingsResponseData? video = Read<GetVideoSettingsResponseData>(
            "GetVideoSettings",
            """
            {"fpsNumerator":null,"fpsDenominator":null,"baseWidth":null,"baseHeight":null,
             "outputWidth":null,"outputHeight":null}
            """
        );

        Assert.IsNotNull(video);
        Assert.IsNull(video.BaseWidth);
        Assert.IsNull(video.FpsNumerator);
    }

    [TestMethod]
    public void GetOutputStatus_NaNCongestion_ReadsNull()
    {
        GetOutputStatusResponseData? status = Read<GetOutputStatusResponseData>(
            "GetOutputStatus",
            """
            {"outputActive":true,"outputReconnecting":false,"outputTimecode":"00:00:01.000",
             "outputDuration":1000,"outputCongestion":null,"outputBytes":10,
             "outputSkippedFrames":0,"outputTotalFrames":60}
            """
        );

        Assert.IsNotNull(status);
        Assert.IsNull(status.OutputCongestion);
    }

    [TestMethod]
    public void GetInputVolume_SilencedInput_ReadsNullDb()
    {
        GetInputVolumeResponseData? volume = Read<GetInputVolumeResponseData>(
            "GetInputVolume",
            """{"inputVolumeMul":0.0,"inputVolumeDb":null}"""
        );

        Assert.IsNotNull(volume);
        Assert.AreEqual(0.0, volume.InputVolumeMul);
        Assert.IsNull(volume.InputVolumeDb);
    }

    [TestMethod]
    public void ToggleRecordPause_Response_ReadsOutputPaused()
    {
        ToggleRecordPauseResponseData? toggled = Read<ToggleRecordPauseResponseData>(
            "ToggleRecordPause",
            """{"outputPaused":true}"""
        );

        Assert.IsNotNull(toggled);
        Assert.IsTrue(toggled.OutputPaused);
    }
}
