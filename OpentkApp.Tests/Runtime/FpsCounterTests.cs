using OpentkApp.Runtime;

namespace OpentkApp.Tests.Runtime;

public sealed class FpsCounterTests
{
    [Fact]
    public void Update_DoesNotReportBeforeWindowElapsed()
    {
        var counter = new FpsCounter();

        Assert.False(counter.Update(0.25));
        Assert.Equal(0, counter.LastFps);

        Assert.False(counter.Update(0.5));
        Assert.Equal(0, counter.LastFps);
    }

    [Fact]
    public void Update_ComputesRoundedFramesPerSecond()
    {
        var counter = new FpsCounter();

        counter.Update(0.4);
        counter.Update(0.4);
        var changed = counter.Update(0.4); // 3 frames over 1.2s => ~2.5 fps

        Assert.True(changed);
        Assert.Equal(2, counter.LastFps);
    }

    [Fact]
    public void Update_CarriesOverResidualTime()
    {
        var counter = new FpsCounter();

        counter.Update(0.6);
        counter.Update(0.6); // fps update here
        Assert.Equal(2, counter.LastFps);

        var changed = counter.Update(0.4); // leftover 0.2 + 0.4 = 0.6 (<1)
        Assert.False(changed);
        Assert.Equal(2, counter.LastFps);
    }
}
