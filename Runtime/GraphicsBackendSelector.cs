using System.Runtime.InteropServices;

namespace OpentkApp.Runtime;

public static class GraphicsBackendSelector
{
    private static readonly Version DefaultOpenGlVersion = new(4, 6);
    private static readonly Version DefaultOpenGlesVersion = new(3, 1);

    public static GraphicsBackendSelection Select()
        => Select(RuntimeInformation.ProcessArchitecture, Environment.GetEnvironmentVariable);

    internal static GraphicsBackendSelection Select(
        Architecture architecture,
        Func<string, string?> environmentProvider)
    {
        var forcedBackend = ParseForcedBackend(
            environmentProvider(RuntimeEnvironmentVariableNames.ForceBackend));

        var defaultBackend = InferDefaultBackend(architecture);

        if (!forcedBackend.HasValue && IsWaylandSession(environmentProvider))
        {
            defaultBackend = GraphicsApiKind.OpenGles;
        }

        var api = forcedBackend ?? defaultBackend;

        var versionOverride = ParseVersionOverride(
            environmentProvider(RuntimeEnvironmentVariableNames.ForceVersion));

        var version = versionOverride ?? GetDefaultVersion(api);

        return new GraphicsBackendSelection(api, version);
    }

    private static GraphicsApiKind InferDefaultBackend(Architecture architecture)
    {
        return architecture switch
        {
            Architecture.Arm => GraphicsApiKind.OpenGles,
            Architecture.Arm64 => GraphicsApiKind.OpenGles,
            _ => GraphicsApiKind.OpenGl
        };
    }

    private static GraphicsApiKind? ParseForcedBackend(string? rawValue)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return null;
        }

        var normalized = rawValue.Trim().ToLowerInvariant();

        return normalized switch
        {
            "gles" or "opengles" or "es" or "egl" => GraphicsApiKind.OpenGles,
            "gl" or "opengl" or "desktop" or "glcore" => GraphicsApiKind.OpenGl,
            _ => null
        };
    }

    private static Version? ParseVersionOverride(string? rawValue)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return null;
        }

        if (!Version.TryParse(rawValue.Trim(), out var parsed))
        {
            return null;
        }

        var minor = parsed.Minor;
        if (minor < 0)
        {
            minor = 0;
        }

        return new Version(parsed.Major, minor);
    }

    private static Version GetDefaultVersion(GraphicsApiKind api)
    {
        return api switch
        {
            GraphicsApiKind.OpenGl => DefaultOpenGlVersion,
            GraphicsApiKind.OpenGles => DefaultOpenGlesVersion,
            _ => throw new ArgumentOutOfRangeException(nameof(api), api, null)
        };
    }

    internal static bool IsWaylandSession(Func<string, string?> environmentProvider)
    {
        static bool Matches(string? value, string expected) =>
            !string.IsNullOrWhiteSpace(value) &&
            value.Trim().Equals(expected, StringComparison.OrdinalIgnoreCase);

        if (Matches(environmentProvider("XDG_SESSION_TYPE"), "wayland"))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(environmentProvider("WAYLAND_DISPLAY")))
        {
            return true;
        }

        if (Matches(environmentProvider("GLFW_PLATFORM"), "wayland"))
        {
            return true;
        }

        var runtimeDir = environmentProvider("XDG_RUNTIME_DIR");
        var display = environmentProvider("DISPLAY");

        return !string.IsNullOrWhiteSpace(runtimeDir) && string.IsNullOrWhiteSpace(display);
    }
}
