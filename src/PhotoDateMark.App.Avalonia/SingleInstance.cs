using System.IO.Pipes;
using Avalonia.Threading;

namespace PhotoDateMark.App.Avalonia;

/// <summary>
/// Single-instance forwarding for the Avalonia app, mirroring the WinForms
/// implementation. Names are Avalonia-specific so both UIs can run side by
/// side during parity testing instead of forwarding into each other.
/// </summary>
internal static class SingleInstance
{
    private const string MutexName = @"Local\PhotoDateMark.Avalonia.SingleInstance";
    private const string PipeName = "PhotoDateMark.Avalonia.SingleInstance.Pipe";

    public static bool TryAcquire(out Mutex? mutex)
    {
        mutex = new Mutex(initiallyOwned: true, MutexName, out var createdNew);
        if (!createdNew)
        {
            mutex.Dispose();
            mutex = null;
        }

        return createdNew;
    }

    public static void ForwardToExistingInstance(string[] args)
    {
        try
        {
            using var client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out);
            client.Connect(timeout: 3000);
            using var writer = new StreamWriter(client);
            foreach (var arg in args)
            {
                writer.WriteLine(arg);
            }
        }
        catch
        {
            // The existing instance may be closing; nothing else sensible to do.
        }
    }

    public static void StartPipeServer(MainWindow window, CancellationToken cancellationToken)
    {
        _ = Task.Run(async () =>
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    await using var server = new NamedPipeServerStream(
                        PipeName,
                        PipeDirection.In,
                        maxNumberOfServerInstances: 1,
                        PipeTransmissionMode.Byte,
                        PipeOptions.Asynchronous);
                    await server.WaitForConnectionAsync(cancellationToken);
                    using var reader = new StreamReader(server);
                    var paths = new List<string>();
                    while (await reader.ReadLineAsync(cancellationToken) is { } line)
                    {
                        if (!string.IsNullOrWhiteSpace(line))
                        {
                            paths.Add(line);
                        }
                    }

                    Dispatcher.UIThread.Post(() => window.ReceiveExternalPaths(paths));
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch
                {
                    // Keep listening; a failed forward must not kill the app.
                }
            }
        }, cancellationToken);
    }
}
