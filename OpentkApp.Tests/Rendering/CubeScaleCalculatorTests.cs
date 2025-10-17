using System;
using OpenTK.Mathematics;
using OpentkApp.Rendering;

namespace OpentkApp.Tests.Rendering;

public sealed class CubeScaleCalculatorTests
{
    private const double CameraDistance = 4d;
    private const double VerticalFovDegrees = 60d;
    private const double TargetCoverage = 0.6d;
    private const double MinimumCoverage = 0.4d;
    private const double ReferenceSize = 480d;

    [Theory]
    [InlineData(800, 480)]
    [InlineData(1920, 1080)]
    [InlineData(640, 640)]
    public void ComputeScale_AchievesTargetCoverage(int width, int height)
    {
        var scale = CubeScaleCalculator.ComputeScale(new Vector2i(width, height));
        var coverage = CalculateCoverage(scale);
        var expected = ExpectedCoverage(width, height);

        Assert.InRange(coverage, expected - 0.02, expected + 0.02);
    }

    [Fact]
    public void ComputeScale_ClampsToMinimum()
    {
        var scale = CubeScaleCalculator.ComputeScale(new Vector2i(8, 8));
        var coverage = CalculateCoverage(scale);

        Assert.InRange(coverage, MinimumCoverage - 0.02, MinimumCoverage + 0.02);
    }

    private static double CalculateCoverage(float scale)
    {
        var halfFov = MathHelper.DegreesToRadians((float)VerticalFovDegrees) * 0.5d;
        var m11 = 1d / Math.Tan(halfFov);
        var coveragePerUnit = m11 / (2d * CameraDistance);
        return scale * coveragePerUnit;
    }

    private static double ExpectedCoverage(int width, int height)
    {
        var minDimension = Math.Max(1, Math.Min(width, height));
        var normalized = Math.Cbrt(minDimension / ReferenceSize);
        var scaled = TargetCoverage * normalized;
        return Math.Clamp(scaled, MinimumCoverage, TargetCoverage);
    }
}
