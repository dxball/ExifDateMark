using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;

namespace PhotoDateMark.App.WinForms;

internal sealed class AboutForm : Form
{
    public AboutForm(string languageCode)
    {
        Text = UiText.Get("About", languageCode);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(520, 430);

        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.1.0";
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 7,
            Padding = new Padding(16),
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));

        layout.Controls.Add(new Label
        {
            Text = "PhotoDateMark",
            Font = new Font(Font.FontFamily, 16, FontStyle.Bold),
            AutoSize = true,
        }, 0, 0);
        layout.Controls.Add(new Label
        {
            Text = $"{UiText.Get("Version", languageCode)} {version}",
            AutoSize = true,
        }, 0, 1);
        layout.Controls.Add(new Label
        {
            Text = $"{UiText.Get("Author", languageCode)}: Dxball",
            AutoSize = true,
        }, 0, 2);
        layout.Controls.Add(new Label
        {
            Text = UiText.Get("OfflineExplanation", languageCode),
            Dock = DockStyle.Fill,
            AutoSize = false,
        }, 0, 3);

        var licenses = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            TabStop = false,
            Text = UiText.Get("ThirdPartyLicenses", languageCode) + Environment.NewLine +
                   "Magick.NET / ImageMagick — Apache License 2.0" + Environment.NewLine +
                   "MetadataExtractor — Apache License 2.0" + Environment.NewLine +
                   ".NET Runtime — MIT License" + Environment.NewLine +
                   "See THIRD-PARTY-NOTICES.txt for details.",
        };
        layout.Controls.Add(licenses, 0, 4);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        buttons.Controls.Add(CreateButton(UiText.Get("OpenSettingsFolder", languageCode), () => OpenFolder(AppDataFolder)));
        buttons.Controls.Add(CreateButton(UiText.Get("OpenLogsFolder", languageCode), () => OpenFolder(Path.Combine(AppDataFolder, "logs"))));
        buttons.Controls.Add(CreateButton(UiText.Get("CopyDiagnostics", languageCode), () =>
            Clipboard.SetText(
                $"PhotoDateMark {version}{Environment.NewLine}" +
                $"Windows: {Environment.OSVersion.VersionString}{Environment.NewLine}" +
                $"Architecture: {RuntimeInformation.ProcessArchitecture}")));
        layout.Controls.Add(buttons, 0, 5);

        var close = new Button { Text = UiText.Get("Close", languageCode), AutoSize = true, DialogResult = DialogResult.OK };
        layout.Controls.Add(close, 0, 6);
        AcceptButton = close;
        Controls.Add(layout);
    }

    private static string AppDataFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "PhotoDateMark");

    private static Button CreateButton(string text, Action action)
    {
        var button = new Button { Text = text, AutoSize = true };
        button.Click += (_, _) => action();
        return button;
    }

    private static void OpenFolder(string folder)
    {
        Directory.CreateDirectory(folder);
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{folder}\"") { UseShellExecute = true });
    }
}
