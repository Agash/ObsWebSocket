using ObsWebSocket.Core;

namespace ObsWebSocket.Tests;

/// <summary>
/// OBS returns screenshots as a data URI, whose prefix has to go before the Base64 is decoded.
/// </summary>
[TestClass]
public sealed class ScreenshotDecodeTests
{
    // The eight byte PNG signature, which is what a caller checks to know it got an image.
    private static readonly byte[] _pngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    [TestMethod]
    public void DecodeImageData_WithDataUriPrefix_ReturnsTheImageBytes()
    {
        string dataUri = "data:image/png;base64," + Convert.ToBase64String(_pngSignature);

        byte[] decoded = SourcesGroup.DecodeImageData(dataUri);

        Assert.AreSequenceEqual(_pngSignature, decoded);
    }

    [TestMethod]
    public void DecodeImageData_WithBareBase64_StillDecodes()
    {
        byte[] decoded = SourcesGroup.DecodeImageData(Convert.ToBase64String(_pngSignature));

        Assert.AreSequenceEqual(_pngSignature, decoded);
    }

    [TestMethod]
    public void DecodeImageData_WhenEmpty_Throws() =>
        Assert.ThrowsExactly<ObsWebSocketSerializationException>(() =>
            SourcesGroup.DecodeImageData("")
        );
}
