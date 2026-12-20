using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.Media;

namespace PhotoDateMark.App.Avalonia;

/// <summary>
/// Avalonia counterpart of the WinForms AboutForm: version, offline
/// explanation, third-party licenses, settings/logs folder shortcuts and
/// diagnostics copy (app version / OS / architecture only).
/// </summary>
public sealed class AboutWindow : Window
{
    public AboutWindow(string languageCode)
    {
        string T(string key) =>
            MainWindow.Text.TryGetValue(languageCode, out var dict) &&
            dict.TryGetValue(key, out var value) ? value : key;

        Title = T("About");
        Width = 540;
        Height = 460;
        MinWidth = 460;
        MinHeight = 400;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.1.0";

        var licenses = new TextBox
        {
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            Text = T("ThirdPartyLicenses") + Environment.NewLine +
                   "Magick.NET / ImageMagick — Apache License 2.0" + Environment.NewLine +
                   "MetadataExtractor — Apache License 2.0" + Environment.NewLine +
                   "Avalonia — MIT License" + Environment.NewLine +
                   ".NET Runtime — MIT License" + Environment.NewLine +
                   "See THIRD-PARTY-NOTICES.txt for details.",
        };

        var buttons = new WrapPanel();
        void AddButton(string text, Action action)
        {
            var button = new Button { Content = text, Margin = new Thickness(0, 0, 8, 8) };
            button.Click += (_, _) => action();
            buttons.Children.Add(button);
        }
        AddButton(T("OpenSettingsFolder"), () => OpenFolder(AppDataFolder));
        AddButton(T("OpenLogsFolder"), () => OpenFolder(Path.Combine(AppDataFolder, "logs")));
        AddButton(T("CopyDiagnostics"), async () =>
        {
            if (Clipboard is not null)
            {
                await Clipboard.SetTextAsync(
                    $"PhotoDateMark {version}{Environment.NewLine}" +
                    $"OS: {RuntimeInformation.OSDescription}{Environment.NewLine}" +
                    $"Architecture: {RuntimeInformation.ProcessArchitecture}");
            }
        });

        var close = new Button
        {
            Content = T("Close"),
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        close.Click += (_, _) => Close();

        var layout = new DockPanel { Margin = new Thickness(16) };
        var header = new StackPanel
        {
            Spacing = 6,
            Children =
            {
                new TextBlock
                {
                    Text = "PhotoDateMark",
                    FontSize = 20,
                    FontWeight = FontWeight.Bold,
                },
                new TextBlock { Text = $"{T("Version")} {version}" },
                new TextBlock { Text = $"{T("Author")}: Dxball" },
                new TextBlock
                {
                    Text = T("OfflineExplanation"),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 8),
                },
            },
        };
        DockPanel.SetDock(header, Dock.Top);
        DockPanel.SetDock(close, Dock.Bottom);
        DockPanel.SetDock(buttons, Dock.Bottom);
        layout.Children.Add(header);
        layout.Children.Add(close);
        layout.Children.Add(buttons);
        layout.Children.Add(licenses);
        Content = layout;
    }

    private static string AppDataFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "PhotoDateMark");

    private static void OpenFolder(string folder)
    {
        try
        {
            Directory.CreateDirectory(folder);
            Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true });
        }
        catch
        {
            // Opening the file manager must not crash the About window.
        }
    }
}
