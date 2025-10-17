using System.Runtime.InteropServices;
using OpentkApp.Runtime;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace OpentkApp.Rendering;

public sealed class OpenTkAppHost
{
    private readonly IRuntimeEnvironment _runtime;
    private readonly GraphicsBackendSelector _selector;

    // GLFW init hint constant values sourced from glfw3.h
    private const int GlfwPlatformHint = 0x0005000C;
    private const int GlfwPlatformWayland = 0x00060003;

    public OpenTkAppHost(IRuntimeEnvironment runtime)
    {
        _runtime = runtime;
        _selector = new GraphicsBackendSelector(runtime);
    }

    public void Run(CancellationToken cancellationToken)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            GlfwNative.SetPlatformHint(GlfwPlatformHint, GlfwPlatformWayland);
        }

        var selection = _selector.Select();
        var backend = CreateBackend(selection.Api);

        var nativeSettings = BuildNativeWindowSettings(selection);

        Console.WriteLine(
            $"[OpenTK] Backend: {selection.Api} - Version {selection.Version}");

        var gameWindowSettings = GameWindowSettings.Default;

        using var window = new DemoWindow(gameWindowSettings, nativeSettings, backend.Invoker, backend.LoadBindings);

        using var registration = cancellationToken.Register(window.Close);

        window.Run();
    }

    private static (IGlInvoker Invoker, Action LoadBindings) CreateBackend(GraphicsApiKind api)
    {
        return api switch
        {
            GraphicsApiKind.OpenGl => (new DesktopGlInvoker(), () =>
            {
                OpenTK.Graphics.OpenGL4.GL.LoadBindings(new GLFWBindingsContext());
            }),
            GraphicsApiKind.OpenGles => (new EmbeddedGlInvoker(), () =>
            {
                OpenTK.Graphics.ES30.GL.LoadBindings(new GLFWBindingsContext());
            }),
            _ => throw new ArgumentOutOfRangeException(nameof(api), api, null)
        };
    }

    private static NativeWindowSettings BuildNativeWindowSettings(GraphicsBackendSelection selection)
    {
        var nativeSettings = new NativeWindowSettings
        {
            Size = new Vector2i(800, 480),
            Title = "OpenTK on Torizon",
            Flags = ContextFlags.ForwardCompatible,
            StartVisible = true,
            StartFocused = true,
            WindowBorder = WindowBorder.Fixed
        };

        switch (selection.Api)
        {
            case GraphicsApiKind.OpenGl:
                nativeSettings.API = ContextAPI.OpenGL;
                nativeSettings.Profile = ContextProfile.Core;
                break;
            case GraphicsApiKind.OpenGles:
                nativeSettings.API = ContextAPI.OpenGLES;
                nativeSettings.Profile = ContextProfile.Core;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(selection.Api), selection.Api, null);
        }

        nativeSettings.APIVersion = selection.Version;

        return nativeSettings;
    }

    private sealed class DemoWindow : GameWindow
    {
        private readonly Action _loadBindings;
        private readonly IGlInvoker _gl;
        private double _elapsedSeconds;

        public DemoWindow(
            GameWindowSettings gameWindowSettings,
            NativeWindowSettings nativeWindowSettings,
            IGlInvoker gl,
            Action loadBindings)
            : base(gameWindowSettings, nativeWindowSettings)
        {
            _gl = gl;
            _loadBindings = loadBindings;
        }

        protected override void OnLoad()
        {
            base.OnLoad();
            _loadBindings();
        }

        protected override void OnRenderFrame(FrameEventArgs args)
        {
            base.OnRenderFrame(args);

            _elapsedSeconds += args.Time;

            var red = (float)((Math.Sin(_elapsedSeconds) + 1.0) * 0.5);
            var green = (float)((Math.Sin(_elapsedSeconds + 2.0) + 1.0) * 0.5);
            var blue = (float)((Math.Sin(_elapsedSeconds + 4.0) + 1.0) * 0.5);

            _gl.ClearColor(red, green, blue, 1.0f);
            _gl.Clear();
            SwapBuffers();
        }

        protected override void OnUpdateFrame(FrameEventArgs args)
        {
            base.OnUpdateFrame(args);

            if (KeyboardState.IsAnyKeyDown)
            {
                Close();
            }
        }
    }
}
