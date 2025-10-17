using OpentkApp.Rendering;
using SkiaSharp;

namespace OpentkApp.Tests.Rendering;

public sealed class SkiaFontHelperTests
{
    [Fact]
    public void CreateTypeface_FallsBackToDefaultWhenFactoryReturnsNull()
    {
        var typeface = SkiaFontHelper.CreateTypeface((_, _) => null);

        Assert.NotNull(typeface);
        Assert.Equal(SKTypeface.Default, typeface);
    }

    [Fact]
    public void CreateTypeface_UsesFactoryTypefaceWhenAvailable()
    {
        using var expected = SKTypeface.FromFamilyName(null, SKFontStyle.Bold);

        using var actual = SkiaFontHelper.CreateTypeface((_, _) => expected);

        Assert.Same(expected, actual);
    }
}
