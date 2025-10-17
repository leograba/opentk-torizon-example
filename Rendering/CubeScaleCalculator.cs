using OpenTK.Mathematics;

namespace OpentkApp.Rendering;

internal static class CubeScaleCalculator
{
    private const float TargetCoverage = 0.5f;
    private const float MinimumCoverage = 0.4f;
    private const float CameraDistance = 4f;
    private const float VerticalFovDegrees = 60f;

    public static float ComputeScale(Vector2i viewportSize)
    {
        var minDimension = MathF.Max(1f, MathF.Min(viewportSize.X, viewportSize.Y));
        var halfFov = MathHelper.DegreesToRadians(VerticalFovDegrees) * 0.5f;
        var m11 = 1f / MathF.Tan(halfFov);
        var coveragePerUnit = m11 / (2f * CameraDistance);

        var targetScale = TargetCoverage / coveragePerUnit;

        var referenceSize = 480f;
        var normalized = MathF.Cbrt(minDimension / referenceSize);
        var scaledCoverage = TargetCoverage * normalized;
        var clampedCoverage = MathF.Min(TargetCoverage, MathF.Max(MinimumCoverage, scaledCoverage));
        var scale = clampedCoverage / coveragePerUnit;

        return scale;
    }
}
