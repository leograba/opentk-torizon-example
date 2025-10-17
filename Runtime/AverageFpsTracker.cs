using System;

namespace OpentkApp.Runtime;

public sealed class AverageFpsTracker
{
    private readonly double _intervalSeconds;
    private readonly double _intervalTolerance;
    private double _accumulatedSeconds;
    private int _frameCount;

    public AverageFpsTracker(TimeSpan interval)
    {
        if (interval <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(interval), interval, "Interval must be positive.");
        }

        _intervalSeconds = interval.TotalSeconds;
        _intervalTolerance = Math.Max(1e-9, _intervalSeconds * 1e-9);
        LastAverage = double.NaN;
    }

    public double LastAverage { get; private set; }

    public bool AddFrame(double deltaSeconds, out double averageFps)
    {
        if (deltaSeconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Delta must be non-negative.");
        }

        _accumulatedSeconds += deltaSeconds;
        _frameCount++;

        if (_accumulatedSeconds + _intervalTolerance < _intervalSeconds)
        {
            averageFps = 0;
            return false;
        }

        var computedAverage = _frameCount / _accumulatedSeconds;
        LastAverage = computedAverage;
        averageFps = computedAverage;

        var overshoot = _accumulatedSeconds - _intervalSeconds;
        _accumulatedSeconds = overshoot > 0 ? overshoot : 0;

        if (_accumulatedSeconds > 0)
        {
            var estimatedFramesRemaining = (int)Math.Max(0, Math.Round(_accumulatedSeconds * computedAverage));
            _frameCount = estimatedFramesRemaining;
        }
        else
        {
            _frameCount = 0;
        }

        return true;
    }
}
