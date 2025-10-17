using OpentkApp.Runtime;

namespace OpentkApp.Tests.Runtime;

public sealed class EnvironmentOverrideApplierTests
{
    [Fact]
    public void Apply_SetsVariablesAndRemovesUnsetEntries()
    {
        var applier = new EnvironmentOverrideApplier();
        var previousDisplay = Environment.GetEnvironmentVariable("DISPLAY");
        var previousWaylandDisplay = Environment.GetEnvironmentVariable("WAYLAND_DISPLAY");
        var previousRuntimeDir = Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR");
        var runtimeDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        try
        {
            Environment.SetEnvironmentVariable("DISPLAY", ":0");

            var overrides = new WaylandEnvironmentOverrides(
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["XDG_RUNTIME_DIR"] = runtimeDir,
                    ["WAYLAND_DISPLAY"] = "wayland-0"
                },
                new[] { "DISPLAY" });

            applier.Apply(overrides);

            Assert.Null(Environment.GetEnvironmentVariable("DISPLAY"));
            Assert.Equal(runtimeDir, Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR"));
            Assert.Equal("wayland-0", Environment.GetEnvironmentVariable("WAYLAND_DISPLAY"));
            Assert.True(Directory.Exists(runtimeDir));

            if (OperatingSystem.IsLinux())
            {
                var mode = File.GetUnixFileMode(runtimeDir);
                Assert.Equal(
                    UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute,
                    mode);
            }
        }
        finally
        {
            Environment.SetEnvironmentVariable("DISPLAY", previousDisplay);
            Environment.SetEnvironmentVariable("WAYLAND_DISPLAY", previousWaylandDisplay);
            Environment.SetEnvironmentVariable("XDG_RUNTIME_DIR", previousRuntimeDir);

            if (Directory.Exists(runtimeDir))
            {
                Directory.Delete(runtimeDir, recursive: true);
            }
        }
    }
}
