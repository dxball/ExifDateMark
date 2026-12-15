using System.Globalization;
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
        bool showWatermark = true)
    {
        using var image = LoadOriented(photo.Path);
        if (showWatermark && photo.ExifTime is not null)
        {
            DrawWatermark(image, photo.ExifTime.Value, colors);
        }

        if (image.Width > maxWidth || image.Height > maxHeight)
        {
            image.Resize(new MagickGeometry((uint)maxWidth, (uint)maxHeight));
        }

        return image.ToByteArray(MagickFormat.Png);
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
            var outputPath = OutputPathPlanner.Plan(photo.Path, photo.Format, options);
            var outputDirectory = Path.GetDirectoryName(outputPath)!;
            Directory.CreateDirectory(outputDirectory);

            using var image = LoadOriented(photo.Path);
            var outputFormat = OutputPathPlanner.ResolveOutputFormat(photo.Format, options.OutputFormat);

            if (outputFormat is PhotoFormat.Jpeg or PhotoFormat.Bmp)
            {
                image.BackgroundColor = MagickColors.White;
                image.Alpha(AlphaAction.Remove);
            }

            DrawWatermark(image, photo.ExifTime.Value, options.Colors);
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
            File.Move(tempPath, outputPath, overwrite: false);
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

    private static MagickImage LoadOriented(string path)
    {
        var image = new MagickImage(path);
        image.AutoOrient();
        return image;
    }

    private void DrawWatermark(MagickImage image, DateTime exifTime, WatermarkColors colors)
    {
        var text = exifTime.ToString(_style.DateTimeFormat, CultureInfo.InvariantCulture);
        var fontSize = Math.Max(12d, Math.Min(image.Width, image.Height) * _style.FontSizeRatioOfShortSide);
        var marginX = image.Width * _style.HorizontalMarginRatio;
        var marginY = image.Height * _style.VerticalMarginRatio;
        var x = image.Width - marginX;
        var y = image.Height - marginY;
        var outlineWidth = Math.Max(0.75d, fontSize * 0.045);
        var shadowOffset = fontSize * 0.03;
        var shadowBlur = Math.Max(0.5d, fontSize * 0.02);

        using var shadow = new MagickImage(MagickColors.Transparent, image.Width, image.Height);
        CreateTextDrawable(fontSize, colors.Shadow, colors.Shadow, outlineWidth)
            .Text(x + shadowOffset, y + shadowOffset, text)
            .Draw(shadow);
        shadow.Blur(0, shadowBlur);
        shadow.Evaluate(Channels.Alpha, EvaluateOperator.Multiply, 0.35);
        image.Composite(shadow, CompositeOperator.Over);

        using var overlay = new MagickImage(MagickColors.Transparent, image.Width, image.Height);
        CreateTextDrawable(fontSize, colors.Text, colors.Shadow, outlineWidth)
            .Text(x, y, text)
            .Draw(overlay);
        image.Composite(overlay, CompositeOperator.Over);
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
                // Prototype: remove XMP entirely when GPS removal is requested.
                // The full version will remove only location fields and preserve the rest.
                image.RemoveProfile("xmp");
            }
        }

        if (iccProfile is not null)
        {
            image.SetProfile(iccProfile);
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
