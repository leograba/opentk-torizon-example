using OpentkApp.Runtime;
using OpentkApp.Rendering;

var runtime = new RuntimeEnvironment();
var host = new OpenTkAppHost(runtime);

WaylandEnvironment.Configure();

using var cancellationSource = new CancellationTokenSource();

Console.CancelKeyPress += (_, args) =>
{
    args.Cancel = true;
    cancellationSource.Cancel();
};

host.Run(cancellationSource.Token);
