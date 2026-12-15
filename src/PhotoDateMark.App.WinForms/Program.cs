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

        Application.Run(new MainForm(args));
    }
}
