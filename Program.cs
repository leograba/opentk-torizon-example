using OpentkApp.Rendering;
using OpentkApp.Runtime;

var runtime = new RuntimeEnvironment();
var host = new OpenTkAppHost(runtime);

var waylandConfigurator = new WaylandEnvironmentConfigurator(runtime);
ApplyEnvironmentOverrides(waylandConfigurator.BuildOverrides());

using var cancellationSource = new CancellationTokenSource();

Console.CancelKeyPress += (_, args) =>
{
    args.Cancel = true;
    cancellationSource.Cancel();
};

host.Run(cancellationSource.Token);

static void ApplyEnvironmentOverrides(IReadOnlyDictionary<string, string> overrides)
{
    foreach (var pair in overrides)
    {
        Environment.SetEnvironmentVariable(pair.Key, pair.Value);

        if (pair.Key.Equals("XDG_RUNTIME_DIR", StringComparison.Ordinal))
        {
            Directory.CreateDirectory(pair.Value);
        }
    }
}
