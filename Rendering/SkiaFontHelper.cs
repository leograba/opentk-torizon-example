using SkiaSharp;

namespace OpentkApp.Rendering;

internal static class SkiaFontHelper
{
    private static readonly string[] PreferredFamilies =
    {
        "DejaVu Sans",
        "Liberation Sans",
        "Noto Sans",
        "Arial",
        "Sans"
    };

    public static SKTypeface CreateTypeface()
    {
        return CreateTypeface(SKTypeface.FromFamilyName);
    }

    public static SKTypeface CreateTypeface(Func<string?, SKFontStyle, SKTypeface?> factory)
    {
        foreach (var family in PreferredFamilies)
        {
            var typeface = factory(family, SKFontStyle.Bold);
            if (typeface is not null)
            {
                return typeface;
            }
        }

        var fallback = factory(null, SKFontStyle.Bold);
        if (fallback is not null)
        {
            return fallback;
        }

        return SKTypeface.Default;
    }
}
