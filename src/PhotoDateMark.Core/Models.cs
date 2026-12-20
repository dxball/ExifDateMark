namespace PhotoDateMark.Core;

public enum PhotoFormat
{
    Unknown,
    Jpeg,
    Png,
    WebP,
    Tiff,
    Bmp,
    Heic,
}

public enum ExifTimeSource
{
    None,
    DateTimeOriginal,
    CreateDate,
    ModifyDate,
}

public enum PhotoStatus
{
    Ready,
    NoExifTime,
    Unsupported,
    Missing,
    Failed,
    Completed,
}

public enum OutputFormat
{
    KeepOriginal,
    Jpeg,
    Png,
}

public enum OutputLocationMode
{
    OriginalFolder,
    TimestampedSubfolder,
    CustomFolder,
}

public sealed record RgbColor(byte Red, byte Green, byte Blue)
{
    public string ToHex() => $"#{Red:X2}{Green:X2}{Blue:X2}";

    public static RgbColor FromHex(string value)
    {
        var hex = value.Trim().TrimStart('#');
        if (hex.Length != 6)
        {
            throw new ArgumentException("Color must use RRGGBB format.", nameof(value));
        }

        return new RgbColor(
            Convert.ToByte(hex[..2], 16),
            Convert.ToByte(hex[2..4], 16),
            Convert.ToByte(hex[4..6], 16));
    }
}

public sealed record WatermarkColors(RgbColor Text, RgbColor Shadow, RgbColor? Outline = null)
{
    // Outline defaults to the shadow color, matching behavior before outline
    // color became independently editable.
    public RgbColor OutlineColor => Outline ?? Shadow;

    public static WatermarkColors WhiteOnBlack { get; } =
        new(new RgbColor(255, 255, 255), new RgbColor(0, 0, 0), new RgbColor(0, 0, 0));

    public static IReadOnlyList<(string Name, WatermarkColors Colors)> Presets { get; } =
    [
        ("白字／黑影", WhiteOnBlack),
        ("黑字／白影", new(new RgbColor(0, 0, 0), new RgbColor(255, 255, 255), new RgbColor(255, 255, 255))),
        ("黃字／黑影", new(new RgbColor(255, 235, 0), new RgbColor(0, 0, 0), new RgbColor(0, 0, 0))),
        ("橘字／黑影", new(new RgbColor(255, 140, 0), new RgbColor(0, 0, 0), new RgbColor(0, 0, 0))),
        ("紅字／白影", new(new RgbColor(230, 0, 0), new RgbColor(255, 255, 255), new RgbColor(255, 255, 255))),
    ];
}

public sealed record PhotoScanResult(
    string Path,
    PhotoFormat Format,
    int Width,
    int Height,
    DateTime? ExifTime,
    ExifTimeSource TimeSource,
    PhotoStatus Status,
    string? Message = null)
{
    public string FileName => System.IO.Path.GetFileName(Path);
    public bool CanProcess =>
        Status is PhotoStatus.Ready or PhotoStatus.Failed or PhotoStatus.Completed &&
        ExifTime is not null;
}

public sealed record ProcessingOptions(
    WatermarkColors Colors,
    OutputFormat OutputFormat = OutputFormat.KeepOriginal,
    OutputLocationMode OutputLocationMode = OutputLocationMode.OriginalFolder,
    string? CustomOutputFolder = null,
    int Quality = 95,
    bool PreserveExif = true,
    bool RemoveGps = true,
    bool SetOutputFileTimeToExifTime = false,
    bool IncludeShadow = true,
    double OutlineWidthPercent = 4.5,
    string OutputFileNameFormat = OutputFileNameFormatter.DefaultFormat,
    int SequenceNumber = 1)
{
    public int NormalizedQuality => Math.Clamp(Quality, 70, 100);
    public double NormalizedOutlineWidthPercent => Math.Clamp(OutlineWidthPercent, 0, 12);
}

public sealed record ProcessingResult(
    string SourcePath,
    string? OutputPath,
    bool Success,
    string Message);
