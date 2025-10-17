using OpentkApp.Runtime;

namespace OpentkApp.Tests.Runtime;

public sealed class WindowModeSelectorTests
{
    [Fact]
    public void Select_DefaultsToWindowedWhenUnset()
    {
        var mode = WindowModeSelector.Select(_ => null);

        Assert.Equal(WindowMode.Windowed, mode);
    }

    [Theory]
    [InlineData("fullscreen")]
    [InlineData("FULLSCREEN")]
    [InlineData("Full")]
    [InlineData("kiosk")]
    public void Select_AllowsFullscreenAliases(string value)
    {
        var mode = WindowModeSelector.Select(_ => value);

        Assert.Equal(WindowMode.Fullscreen, mode);
    }

    [Theory]
    [InlineData("windowed")]
    [InlineData("WINDOW")]
    [InlineData("w")]
    public void Select_AllowsWindowedAliases(string value)
    {
        var mode = WindowModeSelector.Select(_ => value);

        Assert.Equal(WindowMode.Windowed, mode);
    }

    [Fact]
    public void Select_IgnoresUnknownValues()
    {
        var mode = WindowModeSelector.Select(_ => "banana");

        Assert.Equal(WindowMode.Windowed, mode);
    }
}
