namespace OpentkApp.Rendering;

internal static class GlInfoFormatter
{
    private const int ExtensionPreviewCount = 10;

    public static IEnumerable<string> Format(GlInfoSnapshot snapshot)
    {
        yield return $"Vendor: {snapshot.Vendor}";
        yield return $"Renderer: {snapshot.Renderer}";
        yield return $"Version: {snapshot.Version} (major={snapshot.MajorVersion}, minor={snapshot.MinorVersion})";
        yield return $"Shading Language: {snapshot.ShadingLanguageVersion}";
        yield return $"Max Texture Size: {snapshot.MaxTextureSize}";
        yield return $"Max Samples: {snapshot.MaxSamples}";

        yield return FormatExtensions(snapshot.Extensions);
    }

    private static string FormatExtensions(IReadOnlyList<string> extensions)
    {
        if (extensions.Count == 0)
        {
            return "Extensions (0): none";
        }

        var preview = extensions
            .Take(ExtensionPreviewCount)
            .ToList();

        var suffix = extensions.Count > ExtensionPreviewCount
            ? ", ..., " + extensions[^1]
            : string.Empty;

        var list = string.Join(", ", preview) + suffix;
        return $"Extensions ({extensions.Count}): {list}";
    }
}
