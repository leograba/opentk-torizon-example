using System.Runtime.InteropServices;

namespace OpentkApp.Runtime;

public sealed class GraphicsBackendSelector
{
    private static readonly Version DefaultOpenGlVersion = new(4, 6);
    private static readonly Version DefaultOpenGlesVersion = new(3, 1);

    private readonly IRuntimeEnvironment _runtime;

    public GraphicsBackendSelector(IRuntimeEnvironment runtime)
    {
        _runtime = runtime;
    }

    public GraphicsBackendSelection Select()
    {
        var forcedBackend = ParseForcedBackend(
            _runtime.GetEnvironmentVariable(RuntimeEnvironmentVariableNames.ForceBackend));

        var api = forcedBackend ?? InferDefaultBackend(_runtime.Architecture);

        var versionOverride = ParseVersionOverride(
            _runtime.GetEnvironmentVariable(RuntimeEnvironmentVariableNames.ForceVersion));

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
}
