using System.Collections.Immutable;
using System.Runtime.InteropServices;
using OpentkApp.Runtime;

namespace OpentkApp.Tests.Runtime;

public sealed class WaylandEnvironmentConfiguratorTests
{
    [Fact]
    public void BuildOverrides_SetsDefaults_WhenEnvironmentMissing()
    {
        var runtime = new TestRuntimeEnvironment(Architecture.X64);
        var configurator = new WaylandEnvironmentConfigurator(runtime);

        var overrides = configurator.BuildOverrides();

        Assert.Equal("/tmp/1000-runtime-dir", overrides.VariablesToSet["XDG_RUNTIME_DIR"]);
        Assert.Equal("wayland-0", overrides.VariablesToSet["WAYLAND_DISPLAY"]);
        Assert.Equal("wayland", overrides.VariablesToSet["QT_QPA_PLATFORM"]);
        Assert.Equal("wayland", overrides.VariablesToSet["SDL_VIDEODRIVER"]);
        Assert.Equal("wayland", overrides.VariablesToSet["GLFW_PLATFORM"]);
        Assert.Equal("wayland", overrides.VariablesToSet["XDG_SESSION_TYPE"]);
        Assert.Equal("1", overrides.VariablesToSet["GLFW_USE_WAYLAND"]);
        Assert.DoesNotContain("DISPLAY", overrides.VariablesToUnset);
    }

    [Fact]
    public void BuildOverrides_DoesNotOverrideExistingVariables()
    {
        var runtime = new TestRuntimeEnvironment(
            Architecture.X64,
            new Dictionary<string, string?>
            {
                { "XDG_RUNTIME_DIR", "/custom/runtime" },
                { "WAYLAND_DISPLAY", "wayland-custom" },
                { "QT_QPA_PLATFORM", "wayland-egl" },
                { "SDL_VIDEODRIVER", "x11" },
                { "GLFW_PLATFORM", "wayland" },
                { "XDG_SESSION_TYPE", "wayland" },
                { "GLFW_USE_WAYLAND", "1" }
            });
        var configurator = new WaylandEnvironmentConfigurator(runtime);

        var overrides = configurator.BuildOverrides();

        Assert.False(overrides.VariablesToSet.ContainsKey("XDG_RUNTIME_DIR"));
        Assert.False(overrides.VariablesToSet.ContainsKey("WAYLAND_DISPLAY"));
        Assert.False(overrides.VariablesToSet.ContainsKey("QT_QPA_PLATFORM"));
        Assert.False(overrides.VariablesToSet.ContainsKey("SDL_VIDEODRIVER"));
        Assert.False(overrides.VariablesToSet.ContainsKey("GLFW_PLATFORM"));
        Assert.False(overrides.VariablesToSet.ContainsKey("XDG_SESSION_TYPE"));
        Assert.False(overrides.VariablesToSet.ContainsKey("GLFW_USE_WAYLAND"));
    }

    [Fact]
    public void BuildOverrides_RemovesDisplayVariable_WhenPresent()
    {
        var runtime = new TestRuntimeEnvironment(
            Architecture.X64,
            new Dictionary<string, string?>
            {
                ["DISPLAY"] = ":0"
            });
        var configurator = new WaylandEnvironmentConfigurator(runtime);

        var overrides = configurator.BuildOverrides();

        Assert.Contains("DISPLAY", overrides.VariablesToUnset);
    }

    [Fact]
    public void BuildOverrides_DoesNotRemoveDisplay_WhenUnsetOrEmpty()
    {
        var runtime = new TestRuntimeEnvironment(
            Architecture.X64,
            new Dictionary<string, string?>
            {
                ["DISPLAY"] = ""
            });
        var configurator = new WaylandEnvironmentConfigurator(runtime);

        var overrides = configurator.BuildOverrides();

        Assert.DoesNotContain("DISPLAY", overrides.VariablesToUnset);
    }

    private sealed class TestRuntimeEnvironment : IRuntimeEnvironment
    {
        private readonly ImmutableDictionary<string, string?> _env;

        public TestRuntimeEnvironment(Architecture architecture, IDictionary<string, string?>? environment = null)
        {
            Architecture = architecture;
            _env = environment?.ToImmutableDictionary(StringComparer.OrdinalIgnoreCase)
                ?? ImmutableDictionary<string, string?>.Empty;
        }

        public Architecture Architecture { get; }

        public string? GetEnvironmentVariable(string name)
        {
            return _env.TryGetValue(name, out var value) ? value : null;
        }
    }
}
