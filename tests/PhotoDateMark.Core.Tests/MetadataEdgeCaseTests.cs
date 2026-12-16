using System.Xml.Linq;
using ImageMagick;
using PhotoDateMark.Core;
using PhotoDateMark.Imaging.Magick;
using Xunit;

namespace PhotoDateMark.Core.Tests;

public sealed class MetadataEdgeCaseTests : IDisposable
{
    private readonly string _testRoot = Path.Combine(
        AppContext.BaseDirectory,
        "test-data",
        Guid.NewGuid().ToString("N"));

    public MetadataEdgeCaseTests()
    {
        Directory.CreateDirectory(_testRoot);
        MagickNET.SetTempDirectory(_testRoot);
    }

    [Fact]
    public void Process_RemovesOnlyXmpLocationFieldsAndPreservesIptcCommentAndIcc()
    {
        var path = CreateJpegWithExif("metadata.jpg", image =>
        {
            var xmp = new XDocument(
                new XElement(
                    XName.Get("xmpmeta", "adobe:ns:meta/"),
                    new XElement(
                        XName.Get("RDF", "http://www.w3.org/1999/02/22-rdf-syntax-ns#"),
                        new XElement(
                            XName.Get("Description", "http://www.w3.org/1999/02/22-rdf-syntax-ns#"),
                            new XAttribute(XName.Get("GPSLatitude", "http://ns.adobe.com/exif/1.0/"), "25,2.0N"),
                            new XAttribute(XName.Get("title", "http://purl.org/dc/elements/1.1/"), "KeepMe")))));
            image.SetProfile(XmpProfile.FromXDocument(xmp));
            var iptc = new IptcProfile();
            iptc.SetValue(IptcTag.Caption, "IptcCaption");
            image.SetProfile(iptc);
            image.Comment = "PhotoComment";
            image.SetProfile(ColorProfiles.SRGB);
        });

        var scan = new PhotoScanner().Scan(path);
        var result = new MagickImageProcessor().Process(
            scan,
            new ProcessingOptions(WatermarkColors.WhiteOnBlack, RemoveGps: true));

        Assert.True(result.Success, result.Message);
        using var output = new MagickImage(result.OutputPath!);
        var xmpText = output.GetXmpProfile()?.ToXDocument()?.ToString() ?? string.Empty;
        Assert.Contains("KeepMe", xmpText);
        Assert.DoesNotContain("GPSLatitude", xmpText);
        Assert.Equal("IptcCaption", output.GetIptcProfile()?.GetValue(IptcTag.Caption)?.Value);
        Assert.Equal("PhotoComment", output.Comment);
        Assert.NotNull(output.GetColorProfile());
    }

    [Fact]
    public void Scan_MarksAnimatedWebPAndMultiPageTiffUnsupported()
    {
        var webpPath = Path.Combine(_testRoot, "animated.webp");
        using (var collection = new MagickImageCollection())
        {
            collection.Add(new MagickImage(MagickColors.Red, 64, 64));
            collection.Add(new MagickImage(MagickColors.Blue, 64, 64));
            collection.Write(webpPath, MagickFormat.WebP);
        }

        var tiffPath = Path.Combine(_testRoot, "multi.tiff");
        using (var collection = new MagickImageCollection())
        {
            collection.Add(new MagickImage(MagickColors.Red, 64, 64));
            collection.Add(new MagickImage(MagickColors.Blue, 64, 64));
            collection.Write(tiffPath, MagickFormat.Tiff);
        }

        var scanner = new PhotoScanner();
        Assert.Equal(PhotoStatus.Unsupported, scanner.Scan(webpPath).Status);
        Assert.Equal(PhotoStatus.Unsupported, scanner.Scan(tiffPath).Status);
    }

    [Fact]
    public void Scan_CorruptFileDoesNotThrow()
    {
        var path = Path.Combine(_testRoot, "corrupt.jpg");
        File.WriteAllBytes(path, [0xFF, 0xD8, 0x00, 0x01, 0x02, 0x03]);

        var scan = new PhotoScanner().Scan(path);

        Assert.False(scan.CanProcess);
    }

    [Fact]
    public void Process_PreCancelledLeavesNoOutput()
    {
        var path = CreateJpegWithExif("cancel.jpg");
        var scan = new PhotoScanner().Scan(path);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var result = new MagickImageProcessor().Process(
            scan,
            new ProcessingOptions(WatermarkColors.WhiteOnBlack),
            cancellation.Token);

        Assert.False(result.Success);
        Assert.Empty(Directory.GetFiles(_testRoot, "*_timestamp*"));
        Assert.Empty(Directory.GetFiles(_testRoot, "*.tmp*"));
    }

    [Fact]
    public async Task Process_SameNamePhotosConcurrentlyGetDistinctOutputs()
    {
        var folderA = Directory.CreateDirectory(Path.Combine(_testRoot, "a")).FullName;
        var folderB = Directory.CreateDirectory(Path.Combine(_testRoot, "b")).FullName;
        var outputFolder = Directory.CreateDirectory(Path.Combine(_testRoot, "out")).FullName;
        var scanA = new PhotoScanner().Scan(CreateJpegWithExif(Path.Combine("a", "same.jpg")));
        var scanB = new PhotoScanner().Scan(CreateJpegWithExif(Path.Combine("b", "same.jpg")));
        var options = new ProcessingOptions(
            WatermarkColors.WhiteOnBlack,
            OutputLocationMode: OutputLocationMode.CustomFolder,
            CustomOutputFolder: outputFolder);
        var processor = new MagickImageProcessor();

        var results = await Task.WhenAll(
            Task.Run(() => processor.Process(scanA, options)),
            Task.Run(() => processor.Process(scanB, options)));

        Assert.All(results, result => Assert.True(result.Success, result.Message));
        Assert.Equal(2, results.Select(result => result.OutputPath).Distinct().Count());
        Assert.Equal(2, Directory.GetFiles(outputFolder).Length);
        _ = folderA;
        _ = folderB;
    }

    [Fact]
    public void Process_GrayscalePhotoStaysGrayscale()
    {
        var path = CreateJpegWithExif("gray.jpg", image =>
        {
            image.Grayscale();
            image.ColorSpace = ColorSpace.Gray;
        });
        var scan = new PhotoScanner().Scan(path);

        var result = new MagickImageProcessor().Process(
            scan,
            new ProcessingOptions(WatermarkColors.Presets[4].Colors));

        Assert.True(result.Success, result.Message);
        using var output = new MagickImage(result.OutputPath!);
        Assert.Equal(ColorSpace.Gray, output.ColorSpace);
    }

    private string CreateJpegWithExif(string relativePath, Action<MagickImage>? customize = null)
    {
        var path = Path.Combine(_testRoot, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var image = new MagickImage(new MagickColor("#336699"), 800, 600);
        var exif = new ExifProfile();
        exif.SetValue(ExifTag.DateTimeOriginal, "2026:12:15 21:30:45");
        exif.SetValue(ExifTag.GPSLatitudeRef, "N");
        image.SetProfile(exif);
        customize?.Invoke(image);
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
