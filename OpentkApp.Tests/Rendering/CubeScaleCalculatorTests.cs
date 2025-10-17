using OpenTK.Mathematics;
using OpentkApp.Rendering;

namespace OpentkApp.Tests.Rendering;

public sealed class CubeScaleCalculatorTests
{
    [Theory]
    [InlineData(800, 480, 1.6)]
    [InlineData(1920, 1080, 3.6)]
    [InlineData(640, 640, 2.1333333333333333)]
    public void ComputeScale_ScalesWithSmallestDimension(int width, int height, double expected)
    {
        var scale = CubeScaleCalculator.ComputeScale(new Vector2i(width, height));

        Assert.Equal(expected, scale, 3);
    }

    [Fact]
    public void ComputeScale_ClampsToMinimum()
    {
        var scale = CubeScaleCalculator.ComputeScale(new Vector2i(240, 240));

        Assert.Equal(0.8, scale, 3);
    }
}
