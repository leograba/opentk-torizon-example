using System.Runtime.InteropServices;

namespace OpentkApp.Runtime;

public static class WaylandEnvironment
{
    private const string RuntimeDirVariable = "XDG_RUNTIME_DIR";
    private const string DefaultRuntimeDir = "/tmp/1000-runtime-dir";
    private const string DisplayVariable = "DISPLAY";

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
}
