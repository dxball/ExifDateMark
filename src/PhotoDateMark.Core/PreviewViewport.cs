namespace PhotoDateMark.Core;

public sealed class PreviewViewport
{
    public PreviewViewport(double viewportWidth, double viewportHeight, double imageWidth, double imageHeight)
    {
        ViewportWidth = Math.Max(1, viewportWidth);
        ViewportHeight = Math.Max(1, viewportHeight);
        ImageWidth = Math.Max(1, imageWidth);
        ImageHeight = Math.Max(1, imageHeight);
        Fit();
    }

    public double ViewportWidth { get; private set; }
    public double ViewportHeight { get; private set; }
    public double ImageWidth { get; }
    public double ImageHeight { get; }
    public double Scale { get; private set; } = 1;
    public double OffsetX { get; private set; }
    public double OffsetY { get; private set; }
    public double FitScale => Math.Min(ViewportWidth / ImageWidth, ViewportHeight / ImageHeight);

    public void Resize(double viewportWidth, double viewportHeight, bool keepFit)
    {
        ViewportWidth = Math.Max(1, viewportWidth);
        ViewportHeight = Math.Max(1, viewportHeight);
        if (keepFit)
        {
            Fit();
        }
        else
        {
            ClampOffsets();
        }
    }

    public void Fit()
    {
        Scale = FitScale;
        OffsetX = (ViewportWidth - ImageWidth * Scale) / 2;
        OffsetY = (ViewportHeight - ImageHeight * Scale) / 2;
    }

    public void SetScale(double scale)
    {
        Scale = Math.Clamp(scale, FitScale * 0.5, 8);
        Center();
        ClampOffsets();
    }

    public void ZoomAt(double cursorX, double cursorY, double factor)
    {
        var imagePoint = ScreenToImage(cursorX, cursorY);
        Scale = Math.Clamp(Scale * factor, FitScale * 0.5, 8);
        OffsetX = cursorX - imagePoint.X * Scale;
        OffsetY = cursorY - imagePoint.Y * Scale;
        ClampOffsets();
    }

    public void ToggleFitAndActualSize(double cursorX, double cursorY)
    {
        if (Math.Abs(Scale - FitScale) < 0.001)
        {
            ZoomAt(cursorX, cursorY, 1 / Scale);
        }
        else
        {
            Fit();
        }
    }

    public void Pan(double deltaX, double deltaY)
    {
        OffsetX += deltaX;
        OffsetY += deltaY;
        ClampOffsets();
    }

    public void ViewWatermark()
    {
        Scale = Math.Clamp(Math.Max(0.5, FitScale * 3), FitScale * 0.5, 2);
        OffsetX = ViewportWidth - ImageWidth * Scale - ViewportWidth * 0.04;
        OffsetY = ViewportHeight - ImageHeight * Scale - ViewportHeight * 0.04;
        ClampOffsets(allowWatermarkMargin: true);
    }

    public (double X, double Y) ScreenToImage(double x, double y) =>
        ((x - OffsetX) / Scale, (y - OffsetY) / Scale);

    public (double X, double Y) ImageToScreen(double x, double y) =>
        (OffsetX + x * Scale, OffsetY + y * Scale);

    private void Center()
    {
        OffsetX = (ViewportWidth - ImageWidth * Scale) / 2;
        OffsetY = (ViewportHeight - ImageHeight * Scale) / 2;
    }

    private void ClampOffsets(bool allowWatermarkMargin = false)
    {
        var displayWidth = ImageWidth * Scale;
        var displayHeight = ImageHeight * Scale;
        var marginX = allowWatermarkMargin ? ViewportWidth * 0.04 : 0;
        var marginY = allowWatermarkMargin ? ViewportHeight * 0.04 : 0;

        OffsetX = displayWidth <= ViewportWidth
            ? (ViewportWidth - displayWidth) / 2
            : Math.Clamp(OffsetX, ViewportWidth - displayWidth - marginX, marginX);
        OffsetY = displayHeight <= ViewportHeight
            ? (ViewportHeight - displayHeight) / 2
            : Math.Clamp(OffsetY, ViewportHeight - displayHeight - marginY, marginY);
    }
}
