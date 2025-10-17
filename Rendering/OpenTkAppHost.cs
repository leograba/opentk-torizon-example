using OpentkApp.Runtime;
using System.Runtime.InteropServices;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace OpentkApp.Rendering;

public sealed class OpenTkAppHost
{
    private static readonly GLFWCallbacks.ErrorCallback WaylandAwareErrorCallback = HandleGlfwError;
    private static bool _glfwErrorCallbackConfigured;

    public void Run(CancellationToken cancellationToken)
    {
        ConfigureGlfwErrorHandling();

        var selection = GraphicsBackendSelector.Select();
        var backend = CreateBackend(selection.Api);

        var nativeSettings = BuildNativeWindowSettings(selection, IsWaylandSession());

        Console.WriteLine(
            $"[OpenTK] Backend: {selection.Api} - Version {selection.Version}");

        var gameWindowSettings = GameWindowSettings.Default;

        using var window = new DemoWindow(gameWindowSettings, nativeSettings, backend.ClearColor, backend.Clear, backend.LoadBindings);

        using var registration = cancellationToken.Register(window.Close);

        window.Run();
    }

    private static (Action<float, float, float, float> ClearColor, Action Clear, Action LoadBindings) CreateBackend(GraphicsApiKind api)
    {
        return api switch
        {
            GraphicsApiKind.OpenGl => (
                OpenTK.Graphics.OpenGL4.GL.ClearColor,
                () => OpenTK.Graphics.OpenGL4.GL.Clear(OpenTK.Graphics.OpenGL4.ClearBufferMask.ColorBufferBit),
                () => OpenTK.Graphics.OpenGL4.GL.LoadBindings(new GLFWBindingsContext())),
            GraphicsApiKind.OpenGles => (
                OpenTK.Graphics.ES30.GL.ClearColor,
                () => OpenTK.Graphics.ES30.GL.Clear(OpenTK.Graphics.ES30.ClearBufferMask.ColorBufferBit),
                () => OpenTK.Graphics.ES30.GL.LoadBindings(new GLFWBindingsContext())),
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

        return Matches(Environment.GetEnvironmentVariable("XDG_SESSION_TYPE"), "wayland") ||
               !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY")) ||
               Matches(Environment.GetEnvironmentVariable("GLFW_PLATFORM"), "wayland");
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
        private readonly Action<float, float, float, float> _clearColor;
        private readonly Action _clear;
        private double _elapsedSeconds;

        public DemoWindow(
            GameWindowSettings gameWindowSettings,
            NativeWindowSettings nativeWindowSettings,
            Action<float, float, float, float> clearColor,
            Action clear,
            Action loadBindings)
            : base(gameWindowSettings, nativeWindowSettings)
        {
            _clearColor = clearColor;
            _clear = clear;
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

            _clearColor(red, green, blue, 1.0f);
            _clear();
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
