using ObsWebSocket.Core.Protocol.Common;

namespace ObsWebSocket.Tests;

[TestClass]
public sealed class SceneItemTransformStubTests
{
    [TestMethod]
    public void ToPatch_FullTransform_SetsEveryMember()
    {
        SceneItemTransformStub transform = new()
        {
            PositionX = 1,
            PositionY = 2,
            Rotation = 3,
            ScaleX = 4,
            ScaleY = 5,
            Width = 6,
            Height = 7,
            SourceWidth = 8,
            SourceHeight = 9,
            Alignment = 10,
            BoundsType = "OBS_BOUNDS_NONE",
            BoundsAlignment = 11,
            BoundsWidth = 12,
            BoundsHeight = 13,
            CropLeft = 14,
            CropTop = 15,
            CropRight = 16,
            CropBottom = 17,
            CropToBounds = true,
        };

        SceneItemTransformPatchStub patch = transform.ToPatch();

        Assert.AreEqual(1, patch.PositionX);
        Assert.AreEqual(2, patch.PositionY);
        Assert.AreEqual(3, patch.Rotation);
        Assert.AreEqual(4, patch.ScaleX);
        Assert.AreEqual(5, patch.ScaleY);
        Assert.AreEqual(6, patch.Width);
        Assert.AreEqual(7, patch.Height);
        Assert.AreEqual(8, patch.SourceWidth);
        Assert.AreEqual(9, patch.SourceHeight);
        Assert.AreEqual(10, patch.Alignment);
        Assert.AreEqual("OBS_BOUNDS_NONE", patch.BoundsType);
        Assert.AreEqual(11, patch.BoundsAlignment);
        Assert.AreEqual(12, patch.BoundsWidth);
        Assert.AreEqual(13, patch.BoundsHeight);
        Assert.AreEqual(14, patch.CropLeft);
        Assert.AreEqual(15, patch.CropTop);
        Assert.AreEqual(16, patch.CropRight);
        Assert.AreEqual(17, patch.CropBottom);
        Assert.IsTrue(patch.CropToBounds);
        Assert.IsNull(patch.ExtensionData);
    }
}
