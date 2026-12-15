using ImageMagick;
using MetadataExtractor;
using MetadataExtractor.Formats.Exif;
using PhotoDateMark.Core;

namespace PhotoDateMark.Imaging.Magick;

public sealed class PhotoScanner
{
    public PhotoScanResult Scan(string path)
    {
        var fullPath = Path.GetFullPath(path);
        if (!File.Exists(fullPath))
        {
            return new PhotoScanResult(
                fullPath,
                PhotoFormat.Unknown,
                0,
                0,
                null,
                ExifTimeSource.None,
                PhotoStatus.Missing,
                "檔案不存在");
        }

        try
        {
            using var collection = new MagickImageCollection();
            collection.Ping(fullPath);
            if (collection.Count == 0)
            {
                return new PhotoScanResult(
                    fullPath,
                    PhotoFormat.Unknown,
                    0,
                    0,
                    null,
                    ExifTimeSource.None,
                    PhotoStatus.Unsupported,
                    "無法辨識照片格式");
            }

            var info = collection[0];
            var format = MapFormat(info.Format);
            if (format == PhotoFormat.Unknown)
            {
                return new PhotoScanResult(
                    fullPath,
                    format,
                    (int)info.Width,
                    (int)info.Height,
                    null,
                    ExifTimeSource.None,
                    PhotoStatus.Unsupported,
                    $"不支援的格式：{info.Format}");
            }

            if (format == PhotoFormat.WebP && collection.Count > 1)
            {
                return Unsupported(fullPath, format, info, "動畫 WebP 不支援");
            }

            if (format == PhotoFormat.Tiff && collection.Count > 1)
            {
                return Unsupported(fullPath, format, info, "多頁 TIFF 不支援");
            }

            var directories = ImageMetadataReader.ReadMetadata(fullPath);
            var subIfd = directories.OfType<ExifSubIfdDirectory>().FirstOrDefault();
            var ifd0 = directories.OfType<ExifIfd0Directory>().FirstOrDefault();

            var original = ReadDate(subIfd, ExifSubIfdDirectory.TagDateTimeOriginal);
            var create = ReadDate(subIfd, ExifSubIfdDirectory.TagDateTimeDigitized);
            var modify = ReadDate(ifd0, ExifIfd0Directory.TagDateTime);
            var (time, source) = ExifTimeSelector.Select(original, create, modify);

            var orientation = ifd0 is not null
                && ifd0.TryGetInt32(ExifIfd0Directory.TagOrientation, out var orientationValue)
                    ? orientationValue
                    : 1;
            var swapDimensions = orientation is >= 5 and <= 8;
            var width = swapDimensions ? (int)info.Height : (int)info.Width;
            var height = swapDimensions ? (int)info.Width : (int)info.Height;

            if (time is null)
            {
                return new PhotoScanResult(
                    fullPath,
                    format,
                    width,
                    height,
                    null,
                    ExifTimeSource.None,
                    PhotoStatus.NoExifTime,
                    "沒有 EXIF 時間");
            }

            var message = format == PhotoFormat.Heic ? "HEIC 將輸出為 JPG" : null;
            return new PhotoScanResult(
                fullPath,
                format,
                width,
                height,
                time,
                source,
                PhotoStatus.Ready,
                message);
        }
        catch (Exception ex)
        {
            return new PhotoScanResult(
                fullPath,
                PhotoFormat.Unknown,
                0,
                0,
                null,
                ExifTimeSource.None,
                PhotoStatus.Failed,
                ex.Message);
        }
    }

    private static PhotoScanResult Unsupported(
        string path,
        PhotoFormat format,
        IMagickImage<ushort> info,
        string message) =>
        new(
            path,
            format,
            (int)info.Width,
            (int)info.Height,
            null,
            ExifTimeSource.None,
            PhotoStatus.Unsupported,
            message);

    private static DateTime? ReadDate(MetadataExtractor.Directory? directory, int tag)
    {
        if (directory is null)
        {
            return null;
        }

        try
        {
            return directory.TryGetDateTime(tag, out var value) ? value : null;
        }
        catch
        {
            return null;
        }
    }

    internal static PhotoFormat MapFormat(MagickFormat format)
    {
        var mapped = format switch
        {
            MagickFormat.Jpeg or MagickFormat.Pjpeg => PhotoFormat.Jpeg,
            MagickFormat.Png or MagickFormat.Png8 or MagickFormat.Png24 or MagickFormat.Png32
                or MagickFormat.Png48 or MagickFormat.Png64 => PhotoFormat.Png,
            MagickFormat.WebP => PhotoFormat.WebP,
            MagickFormat.Tiff or MagickFormat.Tiff64 => PhotoFormat.Tiff,
            MagickFormat.Bmp or MagickFormat.Bmp2 or MagickFormat.Bmp3 => PhotoFormat.Bmp,
            MagickFormat.Heic or MagickFormat.Heif => PhotoFormat.Heic,
            _ => PhotoFormat.Unknown,
        };
        if (mapped != PhotoFormat.Unknown)
        {
            return mapped;
        }

        return format.ToString().ToUpperInvariant() switch
        {
            "JPG" or "JPEG" or "PJPEG" => PhotoFormat.Jpeg,
            "PNG" => PhotoFormat.Png,
            "WEBP" => PhotoFormat.WebP,
            "TIF" or "TIFF" => PhotoFormat.Tiff,
            "BMP" => PhotoFormat.Bmp,
            "HEIC" or "HEIF" => PhotoFormat.Heic,
            _ => PhotoFormat.Unknown,
        };
    }

    internal static MagickFormat MapFormat(PhotoFormat format) =>
        format switch
        {
            PhotoFormat.Jpeg => MagickFormat.Jpeg,
            PhotoFormat.Png => MagickFormat.Png,
            PhotoFormat.WebP => MagickFormat.WebP,
            PhotoFormat.Tiff => MagickFormat.Tiff,
            PhotoFormat.Bmp => MagickFormat.Bmp,
            PhotoFormat.Heic => MagickFormat.Heic,
            _ => throw new ArgumentOutOfRangeException(nameof(format)),
        };
}
