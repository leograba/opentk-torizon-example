using System.Collections.Immutable;
using System.Runtime.InteropServices;
using OpentkApp.Runtime;

namespace OpentkApp.Tests.Runtime;

public sealed class GraphicsBackendSelectorTests
{
    [Theory]
    [InlineData(Architecture.Arm)]
    [InlineData(Architecture.Arm64)]
    public void Select_ReturnsGles_ForArmArchitectures(Architecture architecture)
    {
        var runtime = new TestRuntimeEnvironment(architecture);
        var selector = new GraphicsBackendSelector(runtime);

        var result = selector.Select();

        Assert.Equal(GraphicsApiKind.OpenGles, result.Api);
        Assert.Equal(new Version(3, 1), result.Version);
    }

    [Theory]
    [InlineData(Architecture.X64)]
    [InlineData(Architecture.X86)]
    [InlineData(Architecture.S390x)]
    [InlineData(Architecture.Wasm)]
    public void Select_ReturnsOpenGl_ForNonArmArchitectures(Architecture architecture)
    {
        var runtime = new TestRuntimeEnvironment(architecture);
        var selector = new GraphicsBackendSelector(runtime);

        var result = selector.Select();

        Assert.Equal(GraphicsApiKind.OpenGl, result.Api);
        Assert.Equal(new Version(4, 6), result.Version);
    }

    [Fact]
    public void Select_ReturnsGles_ForWaylandSession_OnX64()
    {
        var runtime = new TestRuntimeEnvironment(
            Architecture.X64,
            new Dictionary<string, string?>
            {
                { "XDG_SESSION_TYPE", "wayland" },
                { "WAYLAND_DISPLAY", "wayland-0" }
            });
        var selector = new GraphicsBackendSelector(runtime);

        var result = selector.Select();

        Assert.Equal(GraphicsApiKind.OpenGles, result.Api);
        Assert.Equal(new Version(3, 1), result.Version);
    }

    [Fact]
    public void Select_AllowsForceBackend_ToGles()
    {
        var runtime = new TestRuntimeEnvironment(
            Architecture.X64,
            new Dictionary<string, string?>
            {
                { RuntimeEnvironmentVariableNames.ForceBackend, "gles" }
            });
        var selector = new GraphicsBackendSelector(runtime);

        var result = selector.Select();

        Assert.Equal(GraphicsApiKind.OpenGles, result.Api);
    }

    [Fact]
    public void Select_AllowsForceBackend_ToOpenGl()
    {
        var runtime = new TestRuntimeEnvironment(
            Architecture.Arm64,
            new Dictionary<string, string?>
            {
                { RuntimeEnvironmentVariableNames.ForceBackend, "gl" }
            });
        var selector = new GraphicsBackendSelector(runtime);

        var result = selector.Select();

        Assert.Equal(GraphicsApiKind.OpenGl, result.Api);
    }

    [Theory]
    [InlineData("4.5", 4, 5)]
    [InlineData("3.3", 3, 3)]
    public void Select_UsesForcedVersion_WhenValid(string forcedVersion, int expectedMajor, int expectedMinor)
    {
        var runtime = new TestRuntimeEnvironment(
            Architecture.X64,
            new Dictionary<string, string?>
            {
                { RuntimeEnvironmentVariableNames.ForceBackend, "gl" },
                { RuntimeEnvironmentVariableNames.ForceVersion, forcedVersion }
            });
        var selector = new GraphicsBackendSelector(runtime);

        var result = selector.Select();

        Assert.Equal(new Version(expectedMajor, expectedMinor), result.Version);
    }

    [Fact]
    public void Select_FallsBackToDefault_WhenForcedVersionInvalid()
    {
        var runtime = new TestRuntimeEnvironment(
            Architecture.Arm64,
            new Dictionary<string, string?>
            {
                { RuntimeEnvironmentVariableNames.ForceBackend, "gles" },
                { RuntimeEnvironmentVariableNames.ForceVersion, "banana" }
            });
        var selector = new GraphicsBackendSelector(runtime);

        var result = selector.Select();

        Assert.Equal(new Version(3, 1), result.Version);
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
