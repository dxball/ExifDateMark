using ImageMagick;
using PhotoDateMark.Core;
using PhotoDateMark.Imaging.Magick;
using Xunit;

namespace PhotoDateMark.Core.Tests;

public sealed class ImagingIntegrationTests : IDisposable
{
    // Keep generated test files under the test project's output directory,
    // which is inside the PhotoDateMark project tree.
    private readonly string _testRoot = Path.Combine(
        AppContext.BaseDirectory,
        "test-data",
        Guid.NewGuid().ToString("N"));

    public ImagingIntegrationTests()
    {
        Directory.CreateDirectory(_testRoot);
        MagickNET.SetTempDirectory(_testRoot);
    }

    [Fact]
    public void Scan_ReadsExifTimeAndProcessCreatesWatermarkedOutputWithoutGps()
    {
        var sourcePath = CreateJpegWithExif("sample.jpg");

        var scan = new PhotoScanner().Scan(sourcePath);

        Assert.True(scan.Status == PhotoStatus.Ready, scan.Message);
        Assert.Equal(PhotoFormat.Jpeg, scan.Format);
        Assert.Equal(new DateTime(2026, 12, 15, 21, 30, 45), scan.ExifTime);
        Assert.Equal(ExifTimeSource.DateTimeOriginal, scan.TimeSource);
        Assert.Equal(800, scan.Width);
        Assert.Equal(600, scan.Height);

        var processor = new MagickImageProcessor();
        var preview = processor.CreatePreview(scan, WatermarkColors.WhiteOnBlack, 400, 300);
        Assert.NotEmpty(preview);

        var result = processor.Process(scan, new ProcessingOptions(WatermarkColors.WhiteOnBlack));

        Assert.True(result.Success, result.Message);
        Assert.NotNull(result.OutputPath);
        Assert.True(File.Exists(result.OutputPath));

        using var outputInfo = new MagickImage();
        outputInfo.Ping(result.OutputPath);
        Assert.Equal(800u, outputInfo.Width);
        Assert.Equal(600u, outputInfo.Height);

        using var output = new MagickImage(result.OutputPath);
        var exif = output.GetExifProfile();
        Assert.False(
            exif?.Values.Any(value =>
                value.Tag.ToString().StartsWith("GPS", StringComparison.OrdinalIgnoreCase)) == true);
    }

    [Fact]
    public void Preview_UsesSelectedTextColor()
    {
        var sourcePath = CreateJpegWithExif("color.jpg");
        var scan = new PhotoScanner().Scan(sourcePath);
        var redColors = WatermarkColors.Presets[4].Colors;

        var preview = new MagickImageProcessor().CreatePreview(scan, redColors, 800, 600);

        using var image = new MagickImage(preview);
        using var pixels = image.GetPixels();
        var foundRedPixel = false;
        ushort maxRed = 0;
        ushort minGreenAtMaxRed = ushort.MaxValue;
        ushort minBlueAtMaxRed = ushort.MaxValue;
        for (var y = 500; y < 600 && !foundRedPixel; y++)
        {
            for (var x = 400; x < 800; x++)
            {
                var pixel = pixels.GetPixel(x, y);
                var red = pixel.GetChannel(0);
                var green = pixel.GetChannel(1);
                var blue = pixel.GetChannel(2);
                if (red > maxRed)
                {
                    maxRed = red;
                    minGreenAtMaxRed = green;
                    minBlueAtMaxRed = blue;
                }

                if (red > 50000 && red > green + 20000 && red > blue + 20000)
                {
                    foundRedPixel = true;
                    break;
                }
            }
        }

        Assert.True(
            foundRedPixel,
            $"Preview watermark did not contain red text. Max red pixel: R={maxRed}, G={minGreenAtMaxRed}, B={minBlueAtMaxRed}.");
    }

    [Fact]
    public void Preview_UsesIndependentOutlineColor()
    {
        var sourcePath = CreateJpegWithExif("outline.jpg");
        var scan = new PhotoScanner().Scan(sourcePath);
        // White text, black shadow (disabled), blue outline.
        var colors = new WatermarkColors(
            new RgbColor(255, 255, 255),
            new RgbColor(0, 0, 0),
            new RgbColor(0, 0, 255));

        var preview = new MagickImageProcessor().CreatePreview(
            scan, colors, 800, 600, includeShadow: false, outlineWidthPercent: 12);

        using var image = new MagickImage(preview);
        using var pixels = image.GetPixels();
        var foundBlue = false;
        for (var y = 500; y < 600 && !foundBlue; y++)
        {
            for (var x = 400; x < 800; x++)
            {
                var pixel = pixels.GetPixel(x, y);
                var red = pixel.GetChannel(0);
                var green = pixel.GetChannel(1);
                var blue = pixel.GetChannel(2);
                if (blue > 40000 && blue > red + 20000 && blue > green + 20000)
                {
                    foundBlue = true;
                    break;
                }
            }
        }

        Assert.True(foundBlue, "Preview watermark did not contain blue outline pixels.");
    }

    [Fact]
    public void Scan_MarksPhotoWithoutExifTime()
    {
        var path = Path.Combine(_testRoot, "no-exif.png");
        using (var image = new MagickImage(MagickColors.White, 320, 240))
        {
            image.Format = MagickFormat.Png;
            image.Write(path);
        }

        var scan = new PhotoScanner().Scan(path);

        Assert.Equal(PhotoFormat.Png, scan.Format);
        Assert.Equal(PhotoStatus.NoExifTime, scan.Status);
        Assert.False(scan.CanProcess);
    }

    [Fact]
    public void Scan_DetectsActualFormatWhenExtensionIsWrong()
    {
        var jpegPath = CreateJpegWithExif("actually-jpeg.png");

        var scan = new PhotoScanner().Scan(jpegPath);

        Assert.Equal(PhotoFormat.Jpeg, scan.Format);
        Assert.Equal(PhotoStatus.Ready, scan.Status);
    }

    private string CreateJpegWithExif(string fileName)
    {
        var path = Path.Combine(_testRoot, fileName);
        using var image = new MagickImage(new MagickColor("#336699"), 800, 600);
        var exif = new ExifProfile();
        exif.SetValue(ExifTag.DateTimeOriginal, "2026:12:15 21:30:45");
        exif.SetValue(ExifTag.DateTimeDigitized, "2026:12:15 21:31:00");
        exif.SetValue(ExifTag.GPSLatitudeRef, "N");
        image.SetProfile(exif);
        image.Format = MagickFormat.Jpeg;
        image.Quality = 95;
        image.Write(path);
        return path;
    }

    public void Dispose()
    {
        if (Directory.Exists(_testRoot))
        {
            Directory.Delete(_testRoot, recursive: true);
        }
    }
}
