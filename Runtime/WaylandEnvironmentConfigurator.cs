namespace OpentkApp.Runtime;

public sealed class WaylandEnvironmentConfigurator
{
    private static readonly IReadOnlyDictionary<string, string> DefaultValues =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["XDG_RUNTIME_DIR"] = "/tmp/1000-runtime-dir",
            ["WAYLAND_DISPLAY"] = "wayland-0",
            ["QT_QPA_PLATFORM"] = "wayland",
            ["SDL_VIDEODRIVER"] = "wayland",
            ["GLFW_PLATFORM"] = "wayland",
            ["XDG_SESSION_TYPE"] = "wayland",
            ["GLFW_USE_WAYLAND"] = "1"
        };

    private readonly IRuntimeEnvironment _runtime;

    public WaylandEnvironmentConfigurator(IRuntimeEnvironment runtime)
    {
        _runtime = runtime;
    }

    public WaylandEnvironmentOverrides BuildOverrides()
    {
        var variablesToSet = new Dictionary<string, string>(StringComparer.Ordinal);
        var variablesToUnset = new List<string>();

        foreach (var pair in DefaultValues)
        {
            var current = _runtime.GetEnvironmentVariable(pair.Key);

            if (string.IsNullOrWhiteSpace(current))
            {
                variablesToSet[pair.Key] = pair.Value;
            }
        }

        var display = _runtime.GetEnvironmentVariable("DISPLAY");
        if (!string.IsNullOrWhiteSpace(display))
        {
            variablesToUnset.Add("DISPLAY");
        }

        return new WaylandEnvironmentOverrides(variablesToSet, variablesToUnset);
    }
}
