using OpentkApp.Runtime;

namespace OpentkApp.Rendering;

public static class GlInvokerFactory
{
    public static IGlInvoker Create(GraphicsApiKind api)
    {
        return api switch
        {
            GraphicsApiKind.OpenGl => new DesktopGlInvoker(),
            GraphicsApiKind.OpenGles => new EmbeddedGlInvoker(),
            _ => throw new ArgumentOutOfRangeException(nameof(api), api, null)
        };
    }
}
