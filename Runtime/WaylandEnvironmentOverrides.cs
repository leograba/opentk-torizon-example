namespace OpentkApp.Runtime;

public sealed record WaylandEnvironmentOverrides(
    IReadOnlyDictionary<string, string> VariablesToSet,
    IReadOnlyCollection<string> VariablesToUnset)
{
    public static WaylandEnvironmentOverrides Empty { get; } = new(
        new Dictionary<string, string>(StringComparer.Ordinal),
        Array.Empty<string>());
}
