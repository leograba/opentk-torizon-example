using System.Runtime.InteropServices;

namespace OpentkApp.Runtime;

public static class WaylandEnvironment
{
    private const string RuntimeDirVariable = "XDG_RUNTIME_DIR";
    private const string DefaultRuntimeDir = "/tmp/1000-runtime-dir";
    private const string DisplayVariable = "DISPLAY";
    private const string WaylandDisplayVariable = "WAYLAND_DISPLAY";
    private const string DefaultWaylandDisplay = "wayland-0";
    private const string GlfwPlatformVariable = "GLFW_PLATFORM";
    private const string GlfwUseWaylandVariable = "GLFW_USE_WAYLAND";

    public static void Configure()
    {
        var runtimeDir = Environment.GetEnvironmentVariable(RuntimeDirVariable);

        if (string.IsNullOrWhiteSpace(runtimeDir))
        {
            runtimeDir = DefaultRuntimeDir;
            Environment.SetEnvironmentVariable(RuntimeDirVariable, runtimeDir);
        }

        Directory.CreateDirectory(runtimeDir);

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            TrySetUnixPermissions(runtimeDir);
        }

        if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(DisplayVariable)))
        {
            Environment.SetEnvironmentVariable(DisplayVariable, null);
        }

        EnsureVariable(WaylandDisplayVariable, DefaultWaylandDisplay);
        EnsureVariable(GlfwPlatformVariable, "wayland");
        EnsureVariable(GlfwUseWaylandVariable, "1");
    }

    [System.Runtime.Versioning.SupportedOSPlatform("linux")]
    private static void TrySetUnixPermissions(string path)
    {
        try
        {
            File.SetUnixFileMode(
                path,
                UnixFileMode.UserRead |
                UnixFileMode.UserWrite |
                UnixFileMode.UserExecute);
        }
        catch (PlatformNotSupportedException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (IOException)
        {
        }
    }

    private static void EnsureVariable(string name, string value)
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(name)))
        {
            Environment.SetEnvironmentVariable(name, value);
        }
    }
}
