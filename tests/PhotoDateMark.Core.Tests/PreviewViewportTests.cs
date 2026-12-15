using PhotoDateMark.Core;
using Xunit;

namespace PhotoDateMark.Core.Tests;

public sealed class PreviewViewportTests
{
    [Fact]
    public void Fit_CentersWholeImage()
    {
        var viewport = new PreviewViewport(800, 600, 1200, 600);

        viewport.Fit();

        Assert.Equal(2d / 3d, viewport.Scale, 6);
        Assert.Equal(0, viewport.OffsetX, 6);
        Assert.Equal(100, viewport.OffsetY, 6);
    }

    [Fact]
    public void ZoomAt_KeepsImagePointUnderCursor()
    {
        var viewport = new PreviewViewport(800, 600, 1200, 800);
        viewport.Fit();
        var before = viewport.ScreenToImage(600, 450);

        viewport.ZoomAt(600, 450, 2);
        var after = viewport.ScreenToImage(600, 450);

        Assert.Equal(before.X, after.X, 6);
        Assert.Equal(before.Y, after.Y, 6);
    }

    [Fact]
    public void Pan_ClampsImageWithinViewport()
    {
        var viewport = new PreviewViewport(800, 600, 1200, 800);
        viewport.SetScale(1);

        viewport.Pan(-10000, -10000);

        Assert.Equal(-400, viewport.OffsetX);
        Assert.Equal(-200, viewport.OffsetY);
    }

    [Fact]
    public void ViewWatermark_MovesBottomRightIntoView()
    {
        var viewport = new PreviewViewport(800, 600, 4000, 3000);

        viewport.ViewWatermark();

        var bottomRight = viewport.ImageToScreen(4000, 3000);
        Assert.InRange(bottomRight.X, 700, 800);
        Assert.InRange(bottomRight.Y, 500, 600);
        Assert.True(viewport.Scale >= 0.5);
    }
}
