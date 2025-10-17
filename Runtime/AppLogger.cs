using System;
using System.Globalization;

namespace OpentkApp.Runtime;

internal static class AppLogger
{
    public static void Info(string category, string message)
    {
        Console.WriteLine(FormattableString.Invariant($"[{category}] {message}"));
    }

    public static void Info(string category, FormattableString message)
    {
        Console.WriteLine(FormattableString.Invariant($"[{category}] {message}"));
    }
}
