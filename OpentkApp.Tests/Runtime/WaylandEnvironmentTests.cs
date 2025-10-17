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

        try
        {
            Environment.SetEnvironmentVariable(RuntimeDirVariable, null);
            Environment.SetEnvironmentVariable(DisplayVariable, null);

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
        }
        finally
        {
            Environment.SetEnvironmentVariable(RuntimeDirVariable, previousRuntimeDir);
            Environment.SetEnvironmentVariable(DisplayVariable, previousDisplay);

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
}
