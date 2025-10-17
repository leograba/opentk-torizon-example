using System.Collections.Generic;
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
        var result = Select(architecture);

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
        var result = Select(architecture);

        Assert.Equal(GraphicsApiKind.OpenGl, result.Api);
        Assert.Equal(new Version(4, 6), result.Version);
    }

    [Fact]
    public void Select_ReturnsGles_ForWaylandSession_OnX64()
    {
        var result = Select(
            Architecture.X64,
            new Dictionary<string, string?>
            {
                { "XDG_SESSION_TYPE", "wayland" },
                { "WAYLAND_DISPLAY", "wayland-0" }
            });

        Assert.Equal(GraphicsApiKind.OpenGles, result.Api);
        Assert.Equal(new Version(3, 1), result.Version);
    }

    [Fact]
    public void Select_ReturnsGles_WhenRuntimeDirPresentAndDisplayMissing_OnX64()
    {
        var result = Select(
            Architecture.X64,
            new Dictionary<string, string?>
            {
                { "XDG_RUNTIME_DIR", "/tmp/runtime" }
            });

        Assert.Equal(GraphicsApiKind.OpenGles, result.Api);
    }

    [Fact]
    public void Select_ReturnsOpenGl_WhenDisplaySet_OnX64()
    {
        var result = Select(
            Architecture.X64,
            new Dictionary<string, string?>
            {
                { "DISPLAY", ":0" }
            });

        Assert.Equal(GraphicsApiKind.OpenGl, result.Api);
    }

    [Fact]
    public void Select_AllowsForceBackend_ToGles()
    {
        var result = Select(
            Architecture.X64,
            new Dictionary<string, string?>
            {
                { RuntimeEnvironmentVariableNames.ForceBackend, "gles" }
            });

        Assert.Equal(GraphicsApiKind.OpenGles, result.Api);
    }

    [Fact]
    public void Select_AllowsForceBackend_ToOpenGl()
    {
        var result = Select(
            Architecture.Arm64,
            new Dictionary<string, string?>
            {
                { RuntimeEnvironmentVariableNames.ForceBackend, "gl" }
            });

        Assert.Equal(GraphicsApiKind.OpenGl, result.Api);
    }

    [Theory]
    [InlineData("4.5", 4, 5)]
    [InlineData("3.3", 3, 3)]
    public void Select_UsesForcedVersion_WhenValid(string forcedVersion, int expectedMajor, int expectedMinor)
    {
        var result = Select(
            Architecture.X64,
            new Dictionary<string, string?>
            {
                { RuntimeEnvironmentVariableNames.ForceBackend, "gl" },
                { RuntimeEnvironmentVariableNames.ForceVersion, forcedVersion }
            });

        Assert.Equal(new Version(expectedMajor, expectedMinor), result.Version);
    }

    [Fact]
    public void Select_FallsBackToDefault_WhenForcedVersionInvalid()
    {
        var result = Select(
            Architecture.Arm64,
            new Dictionary<string, string?>
            {
                { RuntimeEnvironmentVariableNames.ForceBackend, "gles" },
                { RuntimeEnvironmentVariableNames.ForceVersion, "banana" }
            });

        Assert.Equal(new Version(3, 1), result.Version);
    }

    private static GraphicsBackendSelection Select(
        Architecture architecture,
        IDictionary<string, string?>? environment = null)
    {
        var comparer = StringComparer.OrdinalIgnoreCase;
        var map = environment is null
            ? new Dictionary<string, string?>(comparer)
            : new Dictionary<string, string?>(environment, comparer);

        string? Provider(string name) => map.TryGetValue(name, out var value) ? value : null;

        return GraphicsBackendSelector.Select(architecture, Provider);
    }
}
