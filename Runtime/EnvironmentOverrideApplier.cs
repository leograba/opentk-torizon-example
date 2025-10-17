using System.IO;

namespace OpentkApp.Runtime;

public sealed class EnvironmentOverrideApplier
{
    private const string XdgRuntimeDirVariableName = "XDG_RUNTIME_DIR";

    public void Apply(WaylandEnvironmentOverrides overrides)
    {
        ArgumentNullException.ThrowIfNull(overrides);

        foreach (var variable in overrides.VariablesToUnset)
        {
            Environment.SetEnvironmentVariable(variable, null);
        }

        foreach (var pair in overrides.VariablesToSet)
        {
            Environment.SetEnvironmentVariable(pair.Key, pair.Value);

            if (pair.Key.Equals(XdgRuntimeDirVariableName, StringComparison.Ordinal))
            {
                EnsureRuntimeDirectory(pair.Value);
            }
        }
    }

    private static void EnsureRuntimeDirectory(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        Directory.CreateDirectory(path);

        if (!OperatingSystem.IsLinux())
        {
            return;
        }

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
            // Some platforms might not support changing permissions - ignore and proceed.
        }
        catch (UnauthorizedAccessException)
        {
            // Ignore permission adjustments if we lack rights; directory already exists.
        }
        catch (IOException)
        {
            // Ignore transient IO problems - directory is at least present.
        }
    }
}
