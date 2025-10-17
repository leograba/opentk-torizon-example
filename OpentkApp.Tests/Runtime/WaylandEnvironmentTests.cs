using System.IO;
using System.Runtime.InteropServices;
using OpentkApp.Runtime;

namespace OpentkApp.Tests.Runtime;

public sealed class WaylandEnvironmentTests
{
    [Fact]
    public void Configure_SetsDefaultRuntimeDir_WhenMissing()
    {
        var previousRuntimeDir = Environment.GetEnvironmentVariable(RuntimeDirVariable);
        var previousDisplay = Environment.GetEnvironmentVariable(DisplayVariable);
        var expectedDir = "/tmp/1000-runtime-dir";
        var directoryExisted = Directory.Exists(expectedDir);
        var previousWaylandDisplay = Environment.GetEnvironmentVariable(WaylandDisplayVariable);
        var previousGlfwPlatform = Environment.GetEnvironmentVariable(GlfwPlatformVariable);
        var previousGlfwUseWayland = Environment.GetEnvironmentVariable(GlfwUseWaylandVariable);

        try
        {
            Environment.SetEnvironmentVariable(RuntimeDirVariable, null);
            Environment.SetEnvironmentVariable(DisplayVariable, null);
            Environment.SetEnvironmentVariable(WaylandDisplayVariable, null);
            Environment.SetEnvironmentVariable(GlfwPlatformVariable, null);
            Environment.SetEnvironmentVariable(GlfwUseWaylandVariable, null);

            WaylandEnvironment.Configure();

            Assert.Equal(expectedDir, Environment.GetEnvironmentVariable(RuntimeDirVariable));
            Assert.True(Directory.Exists(expectedDir));

            if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                var mode = File.GetUnixFileMode(expectedDir);
                Assert.Equal(
                    UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute,
                    mode);
            }
            Assert.Equal(DefaultWaylandDisplay, Environment.GetEnvironmentVariable(WaylandDisplayVariable));
            Assert.Equal("wayland", Environment.GetEnvironmentVariable(GlfwPlatformVariable));
            Assert.Equal("1", Environment.GetEnvironmentVariable(GlfwUseWaylandVariable));
        }
        finally
        {
            Environment.SetEnvironmentVariable(RuntimeDirVariable, previousRuntimeDir);
            Environment.SetEnvironmentVariable(DisplayVariable, previousDisplay);
            Environment.SetEnvironmentVariable(WaylandDisplayVariable, previousWaylandDisplay);
            Environment.SetEnvironmentVariable(GlfwPlatformVariable, previousGlfwPlatform);
            Environment.SetEnvironmentVariable(GlfwUseWaylandVariable, previousGlfwUseWayland);

            if (!directoryExisted && Directory.Exists(expectedDir))
            {
                Directory.Delete(expectedDir, recursive: true);
            }
        }
    }

    [Fact]
    public void Configure_RemovesDisplayVariable_WhenPresent()
    {
        const string testValue = ":0";
        var previousDisplay = Environment.GetEnvironmentVariable(DisplayVariable);

        try
        {
            Environment.SetEnvironmentVariable(DisplayVariable, testValue);

            WaylandEnvironment.Configure();

            Assert.Null(Environment.GetEnvironmentVariable(DisplayVariable));
        }
        finally
        {
            Environment.SetEnvironmentVariable(DisplayVariable, previousDisplay);
        }
    }

    private const string RuntimeDirVariable = "XDG_RUNTIME_DIR";
    private const string DisplayVariable = "DISPLAY";
    private const string WaylandDisplayVariable = "WAYLAND_DISPLAY";
    private const string GlfwPlatformVariable = "GLFW_PLATFORM";
    private const string GlfwUseWaylandVariable = "GLFW_USE_WAYLAND";
    private const string DefaultWaylandDisplay = "wayland-0";
}
