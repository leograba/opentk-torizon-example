using System;

namespace OpentkApp.Runtime;

public static class WindowModeSelector
{
    public static WindowMode Select()
    {
        return Select(Environment.GetEnvironmentVariable);
    }

    public static WindowMode Select(Func<string, string?> environmentProvider)
    {
        var raw = environmentProvider(RuntimeEnvironmentVariableNames.WindowMode);
        if (string.IsNullOrWhiteSpace(raw))
        {
            return WindowMode.Windowed;
        }

        var normalized = raw.Trim().ToLowerInvariant();
        if (IsFullscreen(normalized))
        {
            return WindowMode.Fullscreen;
        }

        if (IsWindowed(normalized))
        {
            return WindowMode.Windowed;
        }

        return WindowMode.Windowed;
    }

    private static bool IsFullscreen(string value)
    {
        return value switch
        {
            "fullscreen" => true,
            "full" => true,
            "kiosk" => true,
            "fs" => true,
            _ => false
        };
    }

    private static bool IsWindowed(string value)
    {
        return value switch
        {
            "windowed" => true,
            "window" => true,
            "w" => true,
            _ => false
        };
    }
}
