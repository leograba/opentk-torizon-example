using OpenTK.Graphics.ES30;
using OpentkApp.Runtime;

namespace OpentkApp.Rendering;

internal sealed class GlInfoReporter
{
    private readonly Func<StringName, string?> _getString;
    private readonly Func<GetPName, int?> _getInteger;

    public GlInfoReporter()
        : this(
            name => GL.GetString(name),
            pname =>
            {
                try
                {
                    GL.GetInteger(pname, out var value);
                    return value;
                }
                catch
                {
                    return null;
                }
            })
    {
    }

    internal GlInfoReporter(
        Func<StringName, string?> getString,
        Func<GetPName, int?> getInteger)
    {
        _getString = getString;
        _getInteger = getInteger;
    }

    public void Report()
    {
        var snapshot = CollectSnapshot();
        foreach (var line in GlInfoFormatter.Format(snapshot))
        {
            AppLogger.Info("GL", line);
        }
    }

    private GlInfoSnapshot CollectSnapshot()
    {
        var vendor = SafeString(StringName.Vendor);
        var renderer = SafeString(StringName.Renderer);
        var version = SafeString(StringName.Version);
        var shadingLanguage = SafeString(StringName.ShadingLanguageVersion);

        var major = SafeInt(GetPName.MajorVersion);
        var minor = SafeInt(GetPName.MinorVersion);
        var maxTextureSize = SafeInt(GetPName.MaxTextureSize);
        var maxSamples = SafeInt(GetPName.MaxSamples);

        var extensions = ParseExtensions(SafeString(StringName.Extensions));

        return new GlInfoSnapshot(
            vendor,
            renderer,
            version,
            shadingLanguage,
            major,
            minor,
            maxTextureSize,
            maxSamples,
            extensions);
    }

    private string SafeString(StringName name)
    {
        try
        {
            return _getString(name) ?? "unknown";
        }
        catch
        {
            return "unknown";
        }
    }

    private int SafeInt(GetPName name)
    {
        try
        {
            return _getInteger(name) ?? 0;
        }
        catch
        {
            return 0;
        }
    }

    private static IReadOnlyList<string> ParseExtensions(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Array.Empty<string>();
        }

        return raw
            .Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries)
            .Distinct()
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
    }
}
