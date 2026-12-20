namespace PhotoDateMark.App.WinForms;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        var themeIndex = Array.FindIndex(
            args,
            arg => string.Equals(arg, "--theme", StringComparison.OrdinalIgnoreCase));
        if (themeIndex >= 0 && themeIndex + 1 < args.Length)
        {
            Environment.SetEnvironmentVariable("PHOTODATEMARK_THEME", args[themeIndex + 1]);
            args = args.Where((_, i) => i != themeIndex && i != themeIndex + 1).ToArray();
        }

        ApplicationConfiguration.Initialize();
        if (args.Contains("--smoke-test", StringComparer.OrdinalIgnoreCase))
        {
            using var form = new MainForm();
            form.Show();
            Application.DoEvents();
            Thread.Sleep(500);
            Application.DoEvents();
            form.Close();
            return;
        }

        var screenshotIndex = Array.FindIndex(
            args,
            arg => string.Equals(arg, "--screenshot", StringComparison.OrdinalIgnoreCase));
        if (screenshotIndex >= 0 && screenshotIndex + 1 < args.Length)
        {
            var outputPath = args[screenshotIndex + 1];
            var photoPaths = args
                .Where((_, index) => index != screenshotIndex && index != screenshotIndex + 1)
                .ToArray();
            using var form = new MainForm(photoPaths);
            form.Show();
            var deadline = DateTime.UtcNow.AddSeconds(5);
            while (DateTime.UtcNow < deadline)
            {
                Application.DoEvents();
                Thread.Sleep(50);
            }

            Application.DoEvents();
            using var bitmap = new Bitmap(form.Width, form.Height);
            form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, form.Size));
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath))!);
            bitmap.Save(outputPath, System.Drawing.Imaging.ImageFormat.Png);
            form.Close();
            return;
        }

        var aboutIndex = Array.FindIndex(
            args,
            arg => string.Equals(arg, "--screenshot-about", StringComparison.OrdinalIgnoreCase));
        if (aboutIndex >= 0 && aboutIndex + 1 < args.Length)
        {
            using var about = new AboutForm(UiText.TraditionalChineseTaiwan);
            about.Show();
            Application.DoEvents();
            Thread.Sleep(500);
            Application.DoEvents();
            using var bitmap = new Bitmap(about.Width, about.Height);
            about.DrawToBitmap(bitmap, new Rectangle(Point.Empty, about.Size));
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(args[aboutIndex + 1]))!);
            bitmap.Save(args[aboutIndex + 1], System.Drawing.Imaging.ImageFormat.Png);
            about.Close();
            return;
        }

        if (!SingleInstance.TryAcquire(out var mutex))
        {
            SingleInstance.ForwardToExistingInstance(args);
            return;
        }

        using var instanceMutex = mutex;
        using var mainForm = new MainForm(args);
        using var pipeCancellation = new CancellationTokenSource();
        SingleInstance.StartPipeServer(mainForm, pipeCancellation.Token);
        Application.Run(mainForm);
        pipeCancellation.Cancel();
    }
}
