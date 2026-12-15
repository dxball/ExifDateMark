using PhotoDateMark.Core;
using Xunit;

namespace PhotoDateMark.Core.Tests;

public sealed class ExifTimeSelectorTests
{
    private static readonly DateTime Original = new(2026, 12, 15, 21, 30, 45);
    private static readonly DateTime Created = new(2026, 12, 15, 21, 31, 0);
    private static readonly DateTime Modified = new(2026, 12, 15, 22, 0, 0);

    [Fact]
    public void Select_PrefersDateTimeOriginal()
    {
        var result = ExifTimeSelector.Select(Original, Created, Modified);

        Assert.Equal(Original, result.Time);
        Assert.Equal(ExifTimeSource.DateTimeOriginal, result.Source);
    }

    [Fact]
    public void Select_FallsBackToCreateDate()
    {
        var result = ExifTimeSelector.Select(null, Created, Modified);

        Assert.Equal(Created, result.Time);
        Assert.Equal(ExifTimeSource.CreateDate, result.Source);
    }

    [Fact]
    public void Select_FallsBackToModifyDate()
    {
        var result = ExifTimeSelector.Select(null, null, Modified);

        Assert.Equal(Modified, result.Time);
        Assert.Equal(ExifTimeSource.ModifyDate, result.Source);
    }

    [Fact]
    public void Select_ReturnsNoneWhenNoExifTimeExists()
    {
        var result = ExifTimeSelector.Select(null, null, null);

        Assert.Null(result.Time);
        Assert.Equal(ExifTimeSource.None, result.Source);
    }
}

public sealed class OutputPathPlannerTests
{
    [Theory]
    [InlineData(PhotoFormat.Jpeg, OutputFormat.KeepOriginal, PhotoFormat.Jpeg)]
    [InlineData(PhotoFormat.WebP, OutputFormat.KeepOriginal, PhotoFormat.WebP)]
    [InlineData(PhotoFormat.Heic, OutputFormat.KeepOriginal, PhotoFormat.Jpeg)]
    [InlineData(PhotoFormat.Heic, OutputFormat.Png, PhotoFormat.Png)]
    [InlineData(PhotoFormat.Png, OutputFormat.Jpeg, PhotoFormat.Jpeg)]
    public void ResolveOutputFormat_AppliesKeepOriginalAndHeicRules(
        PhotoFormat input,
        OutputFormat requested,
        PhotoFormat expected)
    {
        Assert.Equal(expected, OutputPathPlanner.ResolveOutputFormat(input, requested));
    }

    [Fact]
    public void Plan_AppendsTimestampSuffixInOriginalFolder()
    {
        var result = OutputPathPlanner.Plan(
            @"D:\Photos\IMG_1234.jpg",
            PhotoFormat.Jpeg,
            new ProcessingOptions(WatermarkColors.WhiteOnBlack),
            _ => false);

        Assert.Equal(@"D:\Photos\IMG_1234_timestamp.jpg", result);
    }

    [Fact]
    public void Plan_AddsNumberWhenOutputAlreadyExists()
    {
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            @"D:\Photos\IMG_1234_timestamp.jpg",
            @"D:\Photos\IMG_1234_timestamp (1).jpg",
        };

        var result = OutputPathPlanner.Plan(
            @"D:\Photos\IMG_1234.jpg",
            PhotoFormat.Jpeg,
            new ProcessingOptions(WatermarkColors.WhiteOnBlack),
            existing.Contains);

        Assert.Equal(@"D:\Photos\IMG_1234_timestamp (2).jpg", result);
    }

    [Fact]
    public void Plan_UsesTimestampedSubfolder()
    {
        var options = new ProcessingOptions(
            WatermarkColors.WhiteOnBlack,
            OutputLocationMode: OutputLocationMode.TimestampedSubfolder);

        var result = OutputPathPlanner.Plan(
            @"D:\Photos\IMG_1234.png",
            PhotoFormat.Png,
            options,
            _ => false);

        Assert.Equal(@"D:\Photos\timestamped\IMG_1234_timestamp.png", result);
    }

    [Fact]
    public void Plan_UsesCustomFolderAndHeicJpegExtension()
    {
        var options = new ProcessingOptions(
            WatermarkColors.WhiteOnBlack,
            OutputLocationMode: OutputLocationMode.CustomFolder,
            CustomOutputFolder: @"D:\Output");

        var result = OutputPathPlanner.Plan(
            @"D:\Photos\IMG_1234.heic",
            PhotoFormat.Heic,
            options,
            _ => false);

        Assert.Equal(@"D:\Output\IMG_1234_timestamp.jpg", result);
    }
}

public sealed class ProcessingOptionsTests
{
    [Theory]
    [InlineData(50, 70)]
    [InlineData(95, 95)]
    [InlineData(120, 100)]
    public void NormalizedQuality_ClampsToSupportedRange(int quality, int expected)
    {
        var options = new ProcessingOptions(WatermarkColors.WhiteOnBlack, Quality: quality);

        Assert.Equal(expected, options.NormalizedQuality);
    }

    [Fact]
    public void RgbColor_RoundTripsHex()
    {
        var color = RgbColor.FromHex("#FF8C00");

        Assert.Equal(new RgbColor(255, 140, 0), color);
        Assert.Equal("#FF8C00", color.ToHex());
    }

    [Fact]
    public void WatermarkStyle_UsesConfirmedDefaults()
    {
        var style = new WatermarkStyle();

        Assert.Equal("yyyy/MM/dd HH:mm:ss", style.DateTimeFormat);
        Assert.Equal(0.03, style.FontSizeRatioOfShortSide);
        Assert.Equal(0.02, style.HorizontalMarginRatio);
        Assert.Equal(0.02, style.VerticalMarginRatio);
    }
}
