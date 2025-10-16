using System.Runtime.InteropServices;

namespace OpentkApp.Runtime;

public interface IRuntimeEnvironment
{
    Architecture Architecture { get; }

    string? GetEnvironmentVariable(string name);
}
