using OpentkApp.Runtime;
using OpentkApp.Rendering;

WaylandEnvironment.Configure();

var host = new OpenTkAppHost();

using var cancellationSource = new CancellationTokenSource();

Console.CancelKeyPress += (_, args) =>
{
    args.Cancel = true;
    cancellationSource.Cancel();
};

host.Run(cancellationSource.Token);
