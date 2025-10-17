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

    private static readonly GLFWCallbacks.ErrorCallback WaylandAwareErrorCallback = HandleGlfwError;
    private static bool _glfwErrorCallbackConfigured;

    public OpenTkAppHost(IRuntimeEnvironment runtime)
    {
        _runtime = runtime;
        _selector = new GraphicsBackendSelector(runtime);
    }

    public void Run(CancellationToken cancellationToken)
    {
        ConfigureGlfwErrorHandling();

        var selection = _selector.Select();
        var backend = CreateBackend(selection.Api);

        var nativeSettings = BuildNativeWindowSettings(selection, IsWaylandSession());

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

    private static void ConfigureGlfwErrorHandling()
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            return;
        }

        if (_glfwErrorCallbackConfigured)
        {
            return;
        }

        GLFWProvider.SetErrorCallback(WaylandAwareErrorCallback);
        _glfwErrorCallbackConfigured = true;
    }

    internal static NativeWindowSettings BuildNativeWindowSettings(GraphicsBackendSelection selection, bool isWaylandSession)
    {
        var nativeSettings = new NativeWindowSettings
        {
            Size = new Vector2i(800, 480),
            Title = "OpenTK on Torizon",
            Flags = ContextFlags.ForwardCompatible,
            StartVisible = true,
            StartFocused = ShouldStartFocused(isWaylandSession),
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

    internal static bool ShouldStartFocused(bool isWaylandSession)
    {
        return !isWaylandSession;
    }

    private bool IsWaylandSession()
    {
        static bool Matches(string? value, string expected) =>
            !string.IsNullOrWhiteSpace(value) &&
            value.Trim().Equals(expected, StringComparison.OrdinalIgnoreCase);

        if (Matches(_runtime.GetEnvironmentVariable("XDG_SESSION_TYPE"), "wayland"))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(_runtime.GetEnvironmentVariable("WAYLAND_DISPLAY")))
        {
            return true;
        }

        if (Matches(_runtime.GetEnvironmentVariable("GLFW_PLATFORM"), "wayland"))
        {
            return true;
        }

        return false;
    }

    private static void HandleGlfwError(ErrorCode errorCode, string description)
    {
        if (!string.IsNullOrWhiteSpace(description) &&
            description.Contains("Wayland", StringComparison.OrdinalIgnoreCase))
        {
            if (description.Contains("Window position retrieval not supported", StringComparison.OrdinalIgnoreCase) ||
                description.Contains("Focusing a window requires user interaction", StringComparison.OrdinalIgnoreCase) ||
                description.Contains("Standard cursor shape unavailable", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine($"[GLFW] {description} (ignored)");
                return;
            }
        }

        throw new GLFWException(description, errorCode);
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

            if (KeyboardState.IsKeyPressed(Keys.Escape))
            {
                Close();
            }
        }
    }
}
