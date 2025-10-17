using OpentkApp.Rendering;

namespace OpentkApp.Tests.Rendering;

public sealed class GlInfoFormatterTests
{
    [Fact]
    public void Format_ReturnsDetailedLines()
    {
        var snapshot = new GlInfoSnapshot(
            Vendor: "VendorX",
            Renderer: "RendererY",
            Version: "OpenGL ES 3.2",
            ShadingLanguageVersion: "ESSL 3.20",
            MajorVersion: 3,
            MinorVersion: 2,
            MaxTextureSize: 8192,
            MaxSamples: 4,
            Extensions: new[]
            {
                "GL_EXT_color_buffer_float",
                "GL_EXT_disjoint_timer_query",
                "GL_EXT_texture_filter_anisotropic"
            });

        var lines = GlInfoFormatter.Format(snapshot).ToArray();

        Assert.Equal("Vendor: VendorX", lines[0]);
        Assert.Equal("Renderer: RendererY", lines[1]);
        Assert.Equal("Version: OpenGL ES 3.2 (major=3, minor=2)", lines[2]);
        Assert.Equal("Shading Language: ESSL 3.20", lines[3]);
        Assert.Equal("Max Texture Size: 8192", lines[4]);
        Assert.Equal("Max Samples: 4", lines[5]);
        Assert.Equal("Extensions (3): GL_EXT_color_buffer_float, GL_EXT_disjoint_timer_query, GL_EXT_texture_filter_anisotropic", lines[6]);
    }

    [Fact]
    public void Format_TruncatesExtensionList()
    {
        var extensions = Enumerable.Range(0, 15)
            .Select(i => $"GL_EXT_dummy_{i}")
            .ToArray();

        var snapshot = new GlInfoSnapshot(
            "A", "B", "C", "D", 3, 1, 4096, 2, extensions);

        var lines = GlInfoFormatter.Format(snapshot).ToArray();
        Assert.EndsWith("..., GL_EXT_dummy_14", lines[6]);
        Assert.Contains("Extensions (15):", lines[6]);
    }
}
