namespace PhotoDateMark.Core;

public static class ExifTimeSelector
{
    public static (DateTime? Time, ExifTimeSource Source) Select(
        DateTime? dateTimeOriginal,
        DateTime? createDate,
        DateTime? modifyDate)
    {
        if (dateTimeOriginal is not null)
        {
            return (dateTimeOriginal, ExifTimeSource.DateTimeOriginal);
        }

        if (createDate is not null)
        {
            return (createDate, ExifTimeSource.CreateDate);
        }

        if (modifyDate is not null)
        {
            return (modifyDate, ExifTimeSource.ModifyDate);
        }

        return (null, ExifTimeSource.None);
    }
}

public static class OutputPathPlanner
{
    public static PhotoFormat ResolveOutputFormat(PhotoFormat input, OutputFormat requested) =>
        requested switch
        {
            OutputFormat.Jpeg => PhotoFormat.Jpeg,
            OutputFormat.Png => PhotoFormat.Png,
            _ => input == PhotoFormat.Heic ? PhotoFormat.Jpeg : input,
        };

    public static string GetExtension(PhotoFormat format) =>
        format switch
        {
            PhotoFormat.Jpeg => ".jpg",
            PhotoFormat.Png => ".png",
            PhotoFormat.WebP => ".webp",
            PhotoFormat.Tiff => ".tiff",
            PhotoFormat.Bmp => ".bmp",
            PhotoFormat.Heic => ".heic",
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unsupported output format."),
        };

    public static string Plan(
        string sourcePath,
        PhotoFormat inputFormat,
        ProcessingOptions options,
        Func<string, bool>? exists = null,
        DateTime? exifTime = null)
    {
        exists ??= File.Exists;
        var sourceDirectory = Path.GetDirectoryName(Path.GetFullPath(sourcePath))
            ?? throw new ArgumentException("Source path has no directory.", nameof(sourcePath));

        var outputDirectory = options.OutputLocationMode switch
        {
            OutputLocationMode.OriginalFolder => sourceDirectory,
            OutputLocationMode.TimestampedSubfolder => Path.Combine(sourceDirectory, "timestamped"),
            OutputLocationMode.CustomFolder => string.IsNullOrWhiteSpace(options.CustomOutputFolder)
                ? throw new ArgumentException("Custom output folder is required.", nameof(options))
                : Path.GetFullPath(options.CustomOutputFolder),
            _ => throw new ArgumentOutOfRangeException(nameof(options)),
        };

        var outputFormat = ResolveOutputFormat(inputFormat, options.OutputFormat);
        var baseName = OutputFileNameFormatter.Format(
            options.OutputFileNameFormat, sourcePath, exifTime, options.SequenceNumber).Name;
        var extension = GetExtension(outputFormat);
        var candidate = Path.Combine(outputDirectory, baseName + extension);

        for (var index = 1; exists(candidate); index++)
        {
            candidate = Path.Combine(outputDirectory, $"{baseName} ({index}){extension}");
        }

        return candidate;
    }
}
