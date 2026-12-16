using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace PhotoDateMark.App.Avalonia;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var window = new MainWindow(Program.InitialPaths);
            desktop.MainWindow = window;
            var pipeCancellation = new CancellationTokenSource();
            SingleInstance.StartPipeServer(window, pipeCancellation.Token);
            desktop.Exit += (_, _) => pipeCancellation.Cancel();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
