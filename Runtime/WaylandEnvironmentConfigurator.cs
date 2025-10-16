namespace OpentkApp.Runtime;

public sealed class WaylandEnvironmentConfigurator
{
    private static readonly IReadOnlyDictionary<string, string> DefaultValues =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["XDG_RUNTIME_DIR"] = "/tmp/1000-runtime-dir",
            ["WAYLAND_DISPLAY"] = "wayland-0",
            ["QT_QPA_PLATFORM"] = "wayland",
            ["SDL_VIDEODRIVER"] = "wayland"
        };

    private readonly IRuntimeEnvironment _runtime;

    public WaylandEnvironmentConfigurator(IRuntimeEnvironment runtime)
    {
        _runtime = runtime;
    }

    public IReadOnlyDictionary<string, string> BuildOverrides()
    {
        var overrides = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var pair in DefaultValues)
        {
            var current = _runtime.GetEnvironmentVariable(pair.Key);

            if (string.IsNullOrWhiteSpace(current))
            {
                overrides[pair.Key] = pair.Value;
            }
        }

        return overrides;
    }
}
