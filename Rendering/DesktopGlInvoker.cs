using OpenTK.Graphics.OpenGL4;

namespace OpentkApp.Rendering;

public sealed class DesktopGlInvoker : IGlInvoker
{
    public void ClearColor(float red, float green, float blue, float alpha)
    {
        GL.ClearColor(red, green, blue, alpha);
    }

    public void Clear()
    {
        GL.Clear(ClearBufferMask.ColorBufferBit);
    }
}
