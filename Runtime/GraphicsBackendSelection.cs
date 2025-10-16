namespace OpentkApp.Runtime;

public enum GraphicsApiKind
{
    OpenGl,
    OpenGles
}

public sealed record GraphicsBackendSelection(GraphicsApiKind Api, Version Version);
