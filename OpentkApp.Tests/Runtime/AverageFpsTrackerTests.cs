using OpentkApp.Runtime;

namespace OpentkApp.Tests.Runtime;

public sealed class AverageFpsTrackerTests
{
    [Fact]
    public void AddFrame_DoesNotReportBeforeInterval()
    {
        var tracker = new AverageFpsTracker(TimeSpan.FromSeconds(30));

        var reported = tracker.AddFrame(0.5, out var average);

        Assert.False(reported);
        Assert.Equal(0d, average);
        Assert.Equal(double.NaN, tracker.LastAverage);
    }

    [Fact]
    public void AddFrame_ReportsAverageAfterInterval()
    {
        var tracker = new AverageFpsTracker(TimeSpan.FromSeconds(30));
        var delta = 1d / 60d;
        var frameCount = (int)Math.Ceiling(30d / delta);

        var reported = false;
        for (var i = 0; i < frameCount; i++)
        {
            if (tracker.AddFrame(delta, out var average))
            {
                reported = true;
                Assert.InRange(average, 59.5, 60.5);
            }
        }

        Assert.True(reported);
        Assert.InRange(tracker.LastAverage, 59.5, 60.5);
    }

    [Fact]
    public void AddFrame_CarriesOverRemainderForNextWindow()
    {
        var tracker = new AverageFpsTracker(TimeSpan.FromSeconds(30));
        var fastDelta = 1d / 120d;
        var slowDelta = 1d / 30d;
        var averages = new List<double>();
        var totalFrames = 3600 + 900;

        for (var i = 0; i < totalFrames; i++)
        {
            var delta = i < 3600 ? fastDelta : slowDelta;
            if (tracker.AddFrame(delta, out var average))
            {
                averages.Add(average);
            }
        }

        Assert.Equal(2, averages.Count);
        Assert.InRange(averages[0], 119.0, 121.0);
        Assert.InRange(averages[1], 29.0, 31.0);
    }
}
