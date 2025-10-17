using OpentkApp.Rendering;
namespace OpentkApp.Tests.Rendering;

public sealed class OpenTkAppHostTests
{
    [Fact]
    public void ShouldStartFocused_ReturnsTrue_WhenNotWayland()
    {
        Assert.True(OpenTkAppHost.ShouldStartFocused(isWaylandSession: false));
    }

    [Fact]
    public void ShouldStartFocused_ReturnsFalse_WhenWayland()
    {
        Assert.False(OpenTkAppHost.ShouldStartFocused(isWaylandSession: true));
    }
}
