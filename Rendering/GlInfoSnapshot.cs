namespace OpentkApp.Rendering;

internal sealed record GlInfoSnapshot(
    string Vendor,
    string Renderer,
    string Version,
    string ShadingLanguageVersion,
    int MajorVersion,
    int MinorVersion,
    int MaxTextureSize,
    int MaxSamples,
    IReadOnlyList<string> Extensions);
