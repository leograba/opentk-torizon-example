using OpentkApp.Rendering;
using OpentkApp.Runtime;

var runtime = new RuntimeEnvironment();
var host = new OpenTkAppHost(runtime);

var waylandConfigurator = new WaylandEnvironmentConfigurator(runtime);
var environmentOverrideApplier = new EnvironmentOverrideApplier();
environmentOverrideApplier.Apply(waylandConfigurator.BuildOverrides());

using var cancellationSource = new CancellationTokenSource();

Console.CancelKeyPress += (_, args) =>
{
    args.Cancel = true;
    cancellationSource.Cancel();
};

host.Run(cancellationSource.Token);
