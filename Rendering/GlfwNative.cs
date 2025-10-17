namespace OpentkApp.Rendering;

internal static class GlfwNative
{
    [System.Runtime.InteropServices.DllImport("libglfw.so.3", CallingConvention = System.Runtime.InteropServices.CallingConvention.Cdecl)]
    private static extern void glfwInitHint(int hint, int value);

    public static void SetPlatformHint(int hint, int value)
    {
        glfwInitHint(hint, value);
    }
}
