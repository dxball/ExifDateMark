using PhotoDateMark.Core;
using Xunit;

namespace PhotoDateMark.Core.Tests;

public sealed class OutputFileNameFormatterTests
{
    private static readonly DateTime Exif = new(2026, 12, 20, 9, 35, 38);

    [Fact]
    public void Format_ExpandsDxExample()
    {
        var first = OutputFileNameFormatter.Format(
            "%date_%time_%name_TES-0001_%no", @"D:\Photos\IMG_1606.jpg", Exif, 1);
        var second = OutputFileNameFormatter.Format(
            "%date_%time_%name_TES-0001_%no", @"D:\Photos\IMG_1607.jpg",
            new DateTime(2026, 12, 20, 9, 40, 53), 2);

        Assert.Equal("20261220_093538_IMG_1606_TES-0001_01", first.Name);
        Assert.Equal("20261220_094053_IMG_1607_TES-0001_02", second.Name);
        Assert.Empty(first.UnknownTokens);
        Assert.False(first.UsedFallback);
    }

    [Fact]
    public void Format_ExpandsEveryToken()
    {
        var result = OutputFileNameFormatter.Format(
            "%yyyy-%yy-%MM-%dd_%hh-%mm-%ss_%name.%ext",
            @"D:\Photos\IMG_1606.JPG", new DateTime(2026, 1, 2, 23, 4, 5), 7);

        Assert.Equal("2026-26-01-02_23-04-05_IMG_1606.JPG", result.Name);
    }

    [Fact]
    public void Format_DefaultMatchesLegacyTimestampSuffix()
    {
        var result = OutputFileNameFormatter.Format(
            OutputFileNameFormatter.DefaultFormat, @"D:\Photos\IMG_1234.jpg", Exif, 1);

        Assert.Equal("IMG_1234_timestamp", result.Name);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("...")]
    public void Format_EmptyOrUnusableFallsBackToDefault(string? format)
    {
        var result = OutputFileNameFormatter.Format(format, @"D:\Photos\IMG_1234.jpg", Exif, 1);

        Assert.Equal("IMG_1234_timestamp", result.Name);
        Assert.True(result.UsedFallback);
    }

    [Fact]
    public void Format_DoublePercentIsLiteralPercent()
    {
        var result = OutputFileNameFormatter.Format("100%%_%name", @"D:\Photos\A.jpg", Exif, 1);

        Assert.Equal("100%_A", result.Name);
        Assert.Empty(result.UnknownTokens);
    }

    [Fact]
    public void Format_UnknownTokenIsKeptAndReported()
    {
        var result = OutputFileNameFormatter.Format("%name_%foo_%bar", @"D:\Photos\A.jpg", Exif, 1);

        Assert.Equal("A_%foo_%bar", result.Name);
        Assert.Equal(["%foo", "%bar"], result.UnknownTokens);
    }

    [Fact]
    public void Format_InvalidFileNameCharactersBecomeUnderscores()
    {
        var result = OutputFileNameFormatter.Format(
            "a<b>c:d\"e/f\\g|h?i*j", @"D:\Photos\A.jpg", Exif, 1);

        Assert.Equal("a_b_c_d_e_f_g_h_i_j", result.Name);
    }

    [Theory]
    [InlineData("CON", "_CON")]
    [InlineData("nul.txt", "_nul.txt")]
    [InlineData("COM1", "_COM1")]
    [InlineData("CONSOLE", "CONSOLE")]
    public void Format_ReservedWindowsNamesArePrefixed(string format, string expected)
    {
        var result = OutputFileNameFormatter.Format(format, @"D:\Photos\A.jpg", Exif, 1);

        Assert.Equal(expected, result.Name);
    }

    [Fact]
    public void Format_TrailingDotsAndSpacesAreTrimmed()
    {
        var result = OutputFileNameFormatter.Format("%name...  ", @"D:\Photos\A.jpg", Exif, 1);

        Assert.Equal("A", result.Name);
    }

    [Theory]
    [InlineData("%no", 1, "01")]
    [InlineData("%no", 99, "99")]
    [InlineData("%no", 100, "100")]
    [InlineData("%no3", 1, "001")]
    [InlineData("%no4", 42, "0042")]
    [InlineData("%no1", 7, "7")]
    public void Format_SequenceNumberPadding(string format, int sequence, string expected)
    {
        var result = OutputFileNameFormatter.Format(format, @"D:\Photos\A.jpg", Exif, sequence);

        Assert.Equal(expected, result.Name);
    }

    [Fact]
    public void Plan_UsesCustomFormatAndSequenceWithCollisionNumbering()
    {
        var options = new ProcessingOptions(
            WatermarkColors.WhiteOnBlack,
            OutputFileNameFormat: "%date_%name_%no",
            SequenceNumber: 3);
        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            @"D:\Photos\20261220_IMG_1606_03.jpg",
        };

        var result = OutputPathPlanner.Plan(
            @"D:\Photos\IMG_1606.jpg", PhotoFormat.Jpeg, options, existing.Contains, Exif);

        Assert.Equal(@"D:\Photos\20261220_IMG_1606_03 (1).jpg", result);
    }

    [Fact]
    public void Plan_HeicStillGetsJpegExtensionWithCustomFormat()
    {
        var options = new ProcessingOptions(
            WatermarkColors.WhiteOnBlack,
            OutputFileNameFormat: "%name_%ext");

        var result = OutputPathPlanner.Plan(
            @"D:\Photos\IMG_1606.heic", PhotoFormat.Heic, options, _ => false, Exif);

        Assert.Equal(@"D:\Photos\IMG_1606_heic.jpg", result);
    }

    [Fact]
    public void Settings_OldJsonWithoutFormatMigratesToDefault()
    {
        var settings = new AppSettings { OutputFileNameFormat = null! }.Normalize();

        Assert.Equal(OutputFileNameFormatter.DefaultFormat, settings.OutputFileNameFormat);
        Assert.Equal(
            OutputFileNameFormatter.DefaultFormat,
            AppSettings.Default.OutputFileNameFormat);
    }
}
