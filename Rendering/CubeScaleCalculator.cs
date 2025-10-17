using OpenTK.Mathematics;

namespace OpentkApp.Rendering;

internal static class CubeScaleCalculator
{
    private const float ReferenceMinDimension = 480f;
    private const float ReferenceScale = 1.6f;
    private const float MinimumScale = 0.8f;

    public static float ComputeScale(Vector2i viewportSize)
    {
        var minDimension = MathF.Max(1f, MathF.Min(viewportSize.X, viewportSize.Y));
        var scale = ReferenceScale * (minDimension / ReferenceMinDimension);
        return MathF.Max(MinimumScale, scale);
    }
}
