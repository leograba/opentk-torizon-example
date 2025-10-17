namespace OpentkApp.Runtime;

public sealed class FpsCounter
{
    private const double SamplePeriodSeconds = 1.0;

    private double _accumulatedSeconds;
    private int _frameCount;

    public int LastFps { get; private set; }

    public bool Update(double deltaSeconds)
    {
        _accumulatedSeconds += deltaSeconds;
        _frameCount++;

        if (_accumulatedSeconds < SamplePeriodSeconds)
        {
            return false;
        }

        var fps = (int)Math.Round(_frameCount / _accumulatedSeconds, MidpointRounding.AwayFromZero);
        LastFps = Math.Max(0, fps);

        _accumulatedSeconds -= SamplePeriodSeconds;
        _frameCount = 0;

        return true;
    }
}
