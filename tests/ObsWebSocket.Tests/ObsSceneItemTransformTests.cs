using ObsWebSocket.Core.Protocol;
using ObsWebSocket.Core.Protocol.Common;

namespace ObsWebSocket.Tests;

[TestClass]
public sealed class ObsSceneItemTransformTests
{
    [TestMethod]
    public void ToPatch_FullTransform_TakesWhatObsAccepts()
    {
        ObsSceneItemTransform transform = new()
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
            BoundsType = BoundsType.None,
            BoundsAlignment = 11,
            BoundsWidth = 12,
            BoundsHeight = 13,
            CropLeft = 14,
            CropTop = 15,
            CropRight = 16,
            CropBottom = 17,
            CropToBounds = true,
        };

        ObsSceneItemTransformPatch patch = transform.ToPatch();

        Assert.AreEqual(1, patch.PositionX);
        Assert.AreEqual(2, patch.PositionY);
        Assert.AreEqual(3, patch.Rotation);
        Assert.AreEqual(4, patch.ScaleX);
        Assert.AreEqual(5, patch.ScaleY);
        Assert.AreEqual(10, patch.Alignment);
        Assert.AreEqual(BoundsType.None, patch.BoundsType);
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

    [TestMethod]
    public void ToPatch_ItemWithoutBounds_LeavesOutTheBoundsSize()
    {
        ObsSceneItemTransform transform = new()
        {
            PositionX = 0,
            PositionY = 0,
            Rotation = 0,
            ScaleX = 1,
            ScaleY = 1,
            Width = 0,
            Height = 0,
            SourceWidth = 0,
            SourceHeight = 0,
            Alignment = 5,
            BoundsType = BoundsType.None,
            BoundsAlignment = 0,
            BoundsWidth = 0,
            BoundsHeight = 0,
            CropLeft = 0,
            CropTop = 0,
            CropRight = 0,
            CropBottom = 0,
        };

        ObsSceneItemTransformPatch patch = transform.ToPatch();

        Assert.IsNull(patch.BoundsWidth, "OBS refuses a size below 1");
        Assert.IsNull(patch.BoundsHeight, "OBS refuses a size below 1");
        Assert.AreEqual(BoundsType.None, patch.BoundsType);
    }
}
