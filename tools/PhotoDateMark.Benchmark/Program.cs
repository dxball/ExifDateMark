using System.Diagnostics;
using PhotoDateMark.Core;
using PhotoDateMark.Imaging.Magick;

var root = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
var demo = Path.Combine(root, ".Muse", "demo");
var output = Path.Combine(root, ".Muse", "benchmark-output");
Directory.CreateDirectory(output);
foreach (var file in Directory.GetFiles(output))
{
    File.Delete(file);
}

var files = Directory.GetFiles(demo, "IMG_*.jpeg").OrderBy(path => path).ToArray();
var scanner = new PhotoScanner();
var processor = new MagickImageProcessor();

var stopwatch = Stopwatch.StartNew();
var photos = files.Select(scanner.Scan).ToArray();
stopwatch.Stop();
Console.WriteLine($"Files: {photos.Length}");
foreach (var photo in photos)
{
    Console.WriteLine($"{photo.FileName}: {photo.Width}x{photo.Height}, {photo.Format}, EXIF={photo.ExifTime}");
}
Console.WriteLine($"Scan total: {stopwatch.Elapsed.TotalSeconds:F2}s");

stopwatch.Restart();
foreach (var photo in photos)
{
    _ = processor.CreatePreview(photo, WatermarkColors.WhiteOnBlack);
}
stopwatch.Stop();
Console.WriteLine($"Preview sequential: {stopwatch.Elapsed.TotalSeconds:F2}s ({stopwatch.Elapsed.TotalSeconds / photos.Length:F2}s/photo)");

foreach (var includeShadow in new[] { true, false })
{
    foreach (var file in Directory.GetFiles(output))
    {
        File.Delete(file);
    }

    var options = new ProcessingOptions(
        WatermarkColors.WhiteOnBlack,
        OutputLocationMode: OutputLocationMode.CustomFolder,
        CustomOutputFolder: output,
        IncludeShadow: includeShadow);
    stopwatch.Restart();
    foreach (var photo in photos)
    {
        var result = processor.Process(photo, options);
        if (!result.Success)
        {
            throw new InvalidOperationException(result.Message);
        }
    }
    stopwatch.Stop();
    Console.WriteLine($"Process sequential shadow={includeShadow}: {stopwatch.Elapsed.TotalSeconds:F2}s ({stopwatch.Elapsed.TotalSeconds / photos.Length:F2}s/photo)");
}

foreach (var file in Directory.GetFiles(output))
{
    File.Delete(file);
}

var parallelOptions = new ProcessingOptions(
    WatermarkColors.WhiteOnBlack,
    OutputLocationMode: OutputLocationMode.CustomFolder,
    CustomOutputFolder: output);
stopwatch.Restart();
await Parallel.ForEachAsync(
    photos,
    new ParallelOptions { MaxDegreeOfParallelism = 4 },
    async (photo, cancellationToken) =>
    {
        var result = await Task.Run(() => processor.Process(photo, parallelOptions, cancellationToken), cancellationToken);
        if (!result.Success)
        {
            throw new InvalidOperationException(result.Message);
        }
    });
stopwatch.Stop();
Console.WriteLine($"Process parallel-4 shadow=True: {stopwatch.Elapsed.TotalSeconds:F2}s ({stopwatch.Elapsed.TotalSeconds / photos.Length:F2}s/photo)");
