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

        Assert.Equal("/tmp/1000-runtime-dir", overrides["XDG_RUNTIME_DIR"]);
        Assert.Equal("wayland-0", overrides["WAYLAND_DISPLAY"]);
        Assert.Equal("wayland", overrides["QT_QPA_PLATFORM"]);
        Assert.Equal("wayland", overrides["SDL_VIDEODRIVER"]);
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
                { "SDL_VIDEODRIVER", "x11" }
            });
        var configurator = new WaylandEnvironmentConfigurator(runtime);

        var overrides = configurator.BuildOverrides();

        Assert.False(overrides.ContainsKey("XDG_RUNTIME_DIR"));
        Assert.False(overrides.ContainsKey("WAYLAND_DISPLAY"));
        Assert.False(overrides.ContainsKey("QT_QPA_PLATFORM"));
        Assert.False(overrides.ContainsKey("SDL_VIDEODRIVER"));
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
