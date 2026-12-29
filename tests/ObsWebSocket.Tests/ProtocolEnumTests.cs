using ObsWebSocket.Core.Protocol;

namespace ObsWebSocket.Tests;

/// <summary>
/// Covers the typed enums generated for string-valued protocol enums, and their conversion
/// back to the wire strings OBS expects.
/// </summary>
[TestClass]
public sealed class ProtocolEnumTests
{
    [TestMethod]
    public void OutputState_WireValue_RoundTrips()
    {
        foreach (OutputState value in Enum.GetValues<OutputState>())
        {
            string wire = value.ToWireValue();
            Assert.AreEqual(
                value,
                OutputStateExtensions.FromWireValue(wire),
                $"round trip for {value}"
            );
        }
    }

    [TestMethod]
    public void MediaInputAction_WireValue_RoundTrips()
    {
        foreach (MediaInputAction value in Enum.GetValues<MediaInputAction>())
        {
            string wire = value.ToWireValue();
            Assert.AreEqual(
                value,
                MediaInputActionExtensions.FromWireValue(wire),
                $"round trip for {value}"
            );
        }
    }

    [TestMethod]
    public void ToWireValue_Member_IsTheTextOfTheProtocol()
    {
        Assert.AreEqual("OBS_WEBSOCKET_OUTPUT_STARTED", OutputState.Started.ToWireValue());
        Assert.AreEqual(
            "OBS_WEBSOCKET_MEDIA_INPUT_ACTION_PLAY",
            MediaInputAction.Play.ToWireValue()
        );
    }

    [TestMethod]
    public void FromWireValue_WithUnknownOrNullInput_ReturnsNull()
    {
        Assert.IsNull(OutputStateExtensions.FromWireValue("OBS_WEBSOCKET_OUTPUT_NOT_A_STATE"));
        Assert.IsNull(OutputStateExtensions.FromWireValue(value: null));
        Assert.IsNull(MediaInputActionExtensions.FromWireValue("nonsense"));
    }
}
