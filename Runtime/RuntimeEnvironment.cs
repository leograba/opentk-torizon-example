using System.Runtime.InteropServices;

namespace OpentkApp.Runtime;

public sealed class RuntimeEnvironment : IRuntimeEnvironment
{
    public Architecture Architecture => RuntimeInformation.ProcessArchitecture;

    public string? GetEnvironmentVariable(string name)
    {
        return Environment.GetEnvironmentVariable(name);
    }
}
