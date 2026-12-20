using System.Globalization;
using System.Xml.Linq;
using ImageMagick;
using ImageMagick.Drawing;
using PhotoDateMark.Core;

namespace PhotoDateMark.Imaging.Magick;

public sealed class MagickImageProcessor
{
    private readonly WatermarkStyle _style = new();

    public byte[] CreatePreview(
        PhotoScanResult photo,
        WatermarkColors colors,
        int maxWidth = 1400,
        int maxHeight = 1000,
        bool showWatermark = true,
        bool includeShadow = true,
        double outlineWidthPercent = 4.5)
    {
        var readSettings = new MagickReadSettings
        {
            Width = (uint)maxWidth,
            Height = (uint)maxHeight,
        };
        using var image = LoadOriented(photo.Path, readSettings);
        if (image.Width > maxWidth || image.Height > maxHeight)
        {
            image.Resize(new MagickGeometry((uint)maxWidth, (uint)maxHeight));
        }

        if (showWatermark && photo.ExifTime is not null)
        {
            DrawWatermark(image, photo.ExifTime.Value, colors, includeShadow, outlineWidthPercent);
        }

        if (image.HasAlpha)
        {
            return image.ToByteArray(MagickFormat.Png);
        }

        image.Quality = 88;
        return image.ToByteArray(MagickFormat.Jpeg);
    }

    public ProcessingResult Process(
        PhotoScanResult photo,
        ProcessingOptions options,
        CancellationToken cancellationToken = default)
    {
        if (!photo.CanProcess || photo.ExifTime is null)
        {
            return new ProcessingResult(photo.Path, null, false, photo.Message ?? "無法處理");
        }

        string? tempPath = null;
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var outputPath = OutputPathPlanner.Plan(photo.Path, photo.Format, options, exifTime: photo.ExifTime);
            var outputDirectory = Path.GetDirectoryName(outputPath)!;
            Directory.CreateDirectory(outputDirectory);

            using var image = LoadOriented(photo.Path);
            var outputFormat = OutputPathPlanner.ResolveOutputFormat(photo.Format, options.OutputFormat);

            if (outputFormat is PhotoFormat.Jpeg or PhotoFormat.Bmp)
            {
                image.BackgroundColor = MagickColors.White;
                image.Alpha(AlphaAction.Remove);
            }

            DrawWatermark(image, photo.ExifTime.Value, options.Colors, options.IncludeShadow, options.NormalizedOutlineWidthPercent);
            ConfigureMetadata(image, options);
            ConfigureEncoding(image, outputFormat, options.NormalizedQuality);

            tempPath = Path.Combine(
                outputDirectory,
                $".{Path.GetFileNameWithoutExtension(outputPath)}.{Guid.NewGuid():N}.tmp{Path.GetExtension(outputPath)}");

            cancellationToken.ThrowIfCancellationRequested();
            image.Write(tempPath, PhotoScanner.MapFormat(outputFormat));

            // Re-open the encoded file before publishing it as the final output.
            using (var verification = new MagickImage())
            {
                verification.Ping(tempPath);
            }
            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    File.Move(tempPath, outputPath, overwrite: false);
                    break;
                }
                catch (IOException) when (File.Exists(outputPath) && attempt < 20)
                {
                    // Another same-named photo published first; plan the next
                    // numbered name instead of failing or overwriting.
                    outputPath = OutputPathPlanner.Plan(photo.Path, photo.Format, options, exifTime: photo.ExifTime);
                }
            }
            tempPath = null;

            if (options.SetOutputFileTimeToExifTime)
            {
                File.SetCreationTime(outputPath, photo.ExifTime.Value);
                File.SetLastWriteTime(outputPath, photo.ExifTime.Value);
            }

            var message = photo.Format == PhotoFormat.Heic && options.OutputFormat == OutputFormat.KeepOriginal
                ? "完成（HEIC 已輸出為 JPG）"
                : "完成";
            return new ProcessingResult(photo.Path, outputPath, true, message);
        }
        catch (OperationCanceledException)
        {
            return new ProcessingResult(photo.Path, null, false, "已取消");
        }
        catch (Exception ex)
        {
            return new ProcessingResult(photo.Path, null, false, ex.Message);
        }
        finally
        {
            if (tempPath is not null && File.Exists(tempPath))
            {
                try
                {
                    File.Delete(tempPath);
                }
                catch
                {
                    // Best effort cleanup; the original result is more important.
                }
            }
        }
    }

    private static MagickImage LoadOriented(string path, MagickReadSettings? readSettings = null)
    {
        var image = readSettings is null ? new MagickImage(path) : new MagickImage(path, readSettings);
        image.AutoOrient();
        return image;
    }

    private void DrawWatermark(
        MagickImage image,
        DateTime exifTime,
        WatermarkColors colors,
        bool includeShadow,
        double outlineWidthPercent)
    {
        if (image.ColorSpace == ColorSpace.Gray)
        {
            colors = new WatermarkColors(
                ToGrayscale(colors.Text),
                ToGrayscale(colors.Shadow),
                ToGrayscale(colors.OutlineColor));
        }

        var text = exifTime.ToString(_style.DateTimeFormat, CultureInfo.InvariantCulture);
        var fontSize = Math.Max(12d, Math.Min(image.Width, image.Height) * _style.FontSizeRatioOfShortSide);
        var marginX = image.Width * _style.HorizontalMarginRatio;
        var marginY = image.Height * _style.VerticalMarginRatio;
        var outlineWidth = fontSize * Math.Clamp(outlineWidthPercent, 0, 12) / 100d;
        var shadowOffset = fontSize * 0.03;
        var shadowBlur = Math.Max(0.5d, fontSize * 0.02);

        // Only allocate the bottom-right watermark region. Allocating and blurring
        // full-size transparent layers dominates processing time for large photos.
        var padding = Math.Ceiling(fontSize * 0.35 + outlineWidth + shadowBlur * 3);
        var overlayWidth = (uint)Math.Min(
            image.Width,
            Math.Ceiling(fontSize * 12.5 + marginX + padding));
        var overlayHeight = (uint)Math.Min(
            image.Height,
            Math.Ceiling(fontSize * 1.8 + marginY + padding));
        var overlayX = (int)(image.Width - overlayWidth);
        var overlayY = (int)(image.Height - overlayHeight);
        var textX = overlayWidth - marginX;
        var textY = overlayHeight - marginY;

        if (includeShadow)
        {
            // Render and blur the soft shadow at half resolution, then upscale it.
            // The blur hides the lower resolution while cutting shadow cost by ~75%.
            const double shadowScale = 0.5;
            var shadowWidth = Math.Max(1u, (uint)Math.Ceiling(overlayWidth * shadowScale));
            var shadowHeight = Math.Max(1u, (uint)Math.Ceiling(overlayHeight * shadowScale));
            using var shadow = new MagickImage(MagickColors.Transparent, shadowWidth, shadowHeight);
            CreateTextDrawable(
                    fontSize * shadowScale,
                    colors.Shadow,
                    colors.Shadow,
                    outlineWidth * shadowScale)
                .Text((textX + shadowOffset) * shadowScale, (textY + shadowOffset) * shadowScale, text)
                .Draw(shadow);
            shadow.Blur(0, shadowBlur * shadowScale);
            shadow.Evaluate(Channels.Alpha, EvaluateOperator.Multiply, 0.35);
            shadow.Resize(overlayWidth, overlayHeight);
            image.Composite(shadow, overlayX, overlayY, CompositeOperator.Over);
        }

        using var overlay = new MagickImage(MagickColors.Transparent, overlayWidth, overlayHeight);
        if (outlineWidth > 0)
        {
            // Paint the outline first, then the fill. A centered stroke painted
            // together with the fill eats into the text color.
            CreateTextDrawable(fontSize, colors.OutlineColor, colors.OutlineColor, outlineWidth * 2)
                .Text(textX, textY, text)
                .Draw(overlay);
        }

        CreateTextDrawable(fontSize, colors.Text, colors.Text, 0)
            .Text(textX, textY, text)
            .Draw(overlay);
        image.Composite(overlay, overlayX, overlayY, CompositeOperator.Over);
    }

    private static IDrawables<ushort> CreateTextDrawable(
        double fontSize,
        RgbColor fill,
        RgbColor stroke,
        double strokeWidth)
    {
        var drawables = new Drawables()
            .Font("Segoe UI Semibold")
            .FontPointSize(fontSize)
            .TextAlignment(TextAlignment.Right)
            .FillColor(ToMagickColor(fill))
            .StrokeColor(ToMagickColor(stroke))
            .StrokeWidth(strokeWidth)
            .EnableStrokeAntialias()
            .EnableTextAntialias();
        return drawables;
    }

    private static RgbColor ToGrayscale(RgbColor color)
    {
        var luminance = (byte)Math.Clamp(
            (int)Math.Round(color.Red * 0.2126 + color.Green * 0.7152 + color.Blue * 0.0722),
            0,
            255);
        return new RgbColor(luminance, luminance, luminance);
    }

    private static MagickColor ToMagickColor(RgbColor color) =>
        // Magick.NET Q16 uses 16-bit channel values (0-65535), while RgbColor is 8-bit.
        new(
            (ushort)(color.Red * 257),
            (ushort)(color.Green * 257),
            (ushort)(color.Blue * 257),
            ushort.MaxValue);

    private static void ConfigureMetadata(MagickImage image, ProcessingOptions options)
    {
        var iccProfile = image.GetColorProfile();

        if (!options.PreserveExif)
        {
            image.Strip();
            if (iccProfile is not null)
            {
                image.SetProfile(iccProfile);
            }

            return;
        }

        var exif = image.GetExifProfile();
        if (exif is not null)
        {
            if (options.RemoveGps)
            {
                var gpsTags = exif.Values
                    .Select(value => value.Tag)
                    .Where(tag => tag.ToString().StartsWith("GPS", StringComparison.OrdinalIgnoreCase))
                    .Distinct()
                    .ToList();
                foreach (var tag in gpsTags)
                {
                    exif.RemoveValue(tag);
                }
            }

            exif.RemoveThumbnail();
            exif.SetValue(ExifTag.Orientation, (ushort)1);
            exif.SetValue(ExifTag.PixelXDimension, new Number(image.Width));
            exif.SetValue(ExifTag.PixelYDimension, new Number(image.Height));
            exif.SetValue(
                ExifTag.DateTime,
                DateTime.Now.ToString("yyyy:MM:dd HH:mm:ss", CultureInfo.InvariantCulture));
            exif.SetValue(ExifTag.Software, "PhotoDateMark 0.1.0");
            image.SetProfile(exif);
        }

        if (options.RemoveGps)
        {
            var xmp = image.GetXmpProfile();
            if (xmp is not null)
            {
                try
                {
                    var document = xmp.ToXDocument() ?? throw new InvalidOperationException("Empty XMP profile.");
                    RemoveXmpLocationFields(document);
                    image.SetProfile(XmpProfile.FromXDocument(document));
                }
                catch
                {
                    // Unparseable XMP cannot be safely scrubbed; remove it rather
                    // than risk leaking location data.
                    image.RemoveProfile("xmp");
                }
            }
        }

        if (iccProfile is not null)
        {
            image.SetProfile(iccProfile);
        }
    }

    private static void RemoveXmpLocationFields(XDocument document)
    {
        static bool IsLocationName(string localName) =>
            localName.Contains("GPS", StringComparison.OrdinalIgnoreCase)
            || localName.Contains("Latitude", StringComparison.OrdinalIgnoreCase)
            || localName.Contains("Longitude", StringComparison.OrdinalIgnoreCase)
            || localName.Contains("Altitude", StringComparison.OrdinalIgnoreCase)
            || localName.Equals("Location", StringComparison.OrdinalIgnoreCase)
            || localName.Contains("LocationCreated", StringComparison.OrdinalIgnoreCase)
            || localName.Contains("LocationShown", StringComparison.OrdinalIgnoreCase);

        foreach (var element in document.Descendants().ToList())
        {
            element.Attributes()
                .Where(attribute => IsLocationName(attribute.Name.LocalName))
                .Remove();
            if (IsLocationName(element.Name.LocalName))
            {
                element.Remove();
            }
        }
    }

    private static void ConfigureEncoding(MagickImage image, PhotoFormat outputFormat, int quality)
    {
        switch (outputFormat)
        {
            case PhotoFormat.Jpeg:
                image.Format = MagickFormat.Jpeg;
                image.Quality = (uint)quality;
                image.Settings.SetDefine(MagickFormat.Jpeg, "sampling-factor", "1x1");
                image.Settings.SetDefine(MagickFormat.Jpeg, "optimize-coding", "true");
                break;
            case PhotoFormat.WebP:
                image.Format = MagickFormat.WebP;
                image.Quality = (uint)quality;
                if (quality >= 100)
                {
                    image.Settings.SetDefine(MagickFormat.WebP, "lossless", "true");
                }
                break;
            case PhotoFormat.Png:
                image.Format = MagickFormat.Png;
                break;
            case PhotoFormat.Tiff:
                image.Format = MagickFormat.Tiff;
                image.Settings.Compression = CompressionMethod.Zip;
                break;
            case PhotoFormat.Bmp:
                image.Format = MagickFormat.Bmp;
                image.Depth = 8;
                break;
        }
    }
}
