using OpentkApp.Runtime;
using OpentkApp.Rendering;

WaylandEnvironment.Configure();

var host = new OpenTkAppHost();

using var cancellationSource = new CancellationTokenSource();

Console.CancelKeyPress += (_, args) =>
{
    args.Cancel = true;
    if (!cancellationSource.IsCancellationRequested)
    {
        AppLogger.Info("App", "Ctrl+C received, shutting down");
        cancellationSource.Cancel();
    }
};

host.Run(cancellationSource.Token);
