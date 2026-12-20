using Avalonia;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;

namespace PhotoDateMark.App.Avalonia;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        var themeIndex = Array.FindIndex(
            args,
            arg => string.Equals(arg, "--theme", StringComparison.OrdinalIgnoreCase));
        if (themeIndex >= 0 && themeIndex + 1 < args.Length)
        {
            ForcedTheme = args[themeIndex + 1].ToLowerInvariant() switch
            {
                "dark" => ThemeVariant.Dark,
                "light" => ThemeVariant.Light,
                _ => null,
            };
            args = args.Where((_, i) => i != themeIndex && i != themeIndex + 1).ToArray();
        }

        var screenshotIndex = Array.FindIndex(
            args,
            arg => string.Equals(arg, "--screenshot", StringComparison.OrdinalIgnoreCase));
        if (screenshotIndex >= 0 && screenshotIndex + 1 < args.Length)
        {
            return Screenshot(args[screenshotIndex + 1], args.Skip(screenshotIndex + 2).ToArray());
        }

        if (args.Contains("--smoke-test", StringComparer.OrdinalIgnoreCase))
        {
            return Screenshot(null, args.Where(a => !a.StartsWith("--")).ToArray());
        }

        var aboutIndex = Array.FindIndex(
            args,
            arg => string.Equals(arg, "--screenshot-about", StringComparison.OrdinalIgnoreCase));
        if (aboutIndex >= 0 && aboutIndex + 1 < args.Length)
        {
            return ScreenshotAbout(args[aboutIndex + 1]);
        }

        if (!SingleInstance.TryAcquire(out var mutex))
        {
            SingleInstance.ForwardToExistingInstance(args);
            return 0;
        }

        using var instanceMutex = mutex;
        InitialPaths = args;
        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    /// <summary>Photo paths from the first launch (drag onto exe / CLI).</summary>
    internal static string[] InitialPaths { get; private set; } = [];

    /// <summary>Forced theme for screenshot verification; null follows the system.</summary>
    internal static ThemeVariant? ForcedTheme { get; private set; }

    private static void ApplyForcedTheme()
    {
        if (ForcedTheme is { } theme && Application.Current is { } app)
        {
            app.RequestedThemeVariant = theme;
        }
    }

    private static int ScreenshotAbout(string outputPath)
    {
        AppBuilder.Configure<App>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
            .SetupWithoutStarting();
        ApplyForcedTheme();

        var window = new AboutWindow("zh-TW");
        window.Show();
        Dispatcher.UIThread.RunJobs();
        using var bitmap = window.CaptureRenderedFrame()
            ?? throw new InvalidOperationException("Headless frame capture returned null.");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath))!);
        using var stream = File.Create(outputPath);
        bitmap.Save(stream, new PngBitmapEncoderOptions());
        stream.Flush();
        window.Close();
        return 0;
    }

    private static int Screenshot(string? outputPath, string[]? photoPaths = null)
    {
        AppBuilder.Configure<App>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
            .SetupWithoutStarting();
        ApplyForcedTheme();

        var window = new MainWindow();
        if (photoPaths is { Length: > 0 }) window.LoadPathsSync(photoPaths);
        window.Show();
        Dispatcher.UIThread.RunJobs();

        if (outputPath is not null)
        {
            Dispatcher.UIThread.RunJobs();
            using var bitmap = window.CaptureRenderedFrame()
                ?? throw new InvalidOperationException("Headless frame capture returned null.");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath))!);
            using var stream = File.Create(outputPath);
            bitmap.Save(stream, new PngBitmapEncoderOptions());
            stream.Flush();
        }

        window.Close();
        return 0;
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}
