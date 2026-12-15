namespace PhotoDateMark.App.WinForms;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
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

        Application.Run(new MainForm(args));
    }
}
