namespace PhotoDateMark.Core;

/// <summary>
/// Platform-independent watermark settings. The first version uses fixed
/// placement and sizing while keeping the model ready for future options.
/// </summary>
public sealed record WatermarkStyle(
    string DateTimeFormat = "yyyy/MM/dd HH:mm:ss",
    double FontSizeRatioOfShortSide = 0.03,
    double HorizontalMarginRatio = 0.02,
    double VerticalMarginRatio = 0.02);
