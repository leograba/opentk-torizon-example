using OpentkApp.Runtime;
using System.Runtime.InteropServices;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;
using OpenTK.Graphics.ES30;

namespace OpentkApp.Rendering;

public sealed class OpenTkAppHost
{
    private static readonly GLFWCallbacks.ErrorCallback WaylandAwareErrorCallback = HandleGlfwError;
    private static bool _glfwErrorCallbackConfigured;

    public void Run(CancellationToken cancellationToken)
    {
        ConfigureGlfwErrorHandling();

        var selection = GraphicsBackendSelector.Select();
        var nativeSettings = BuildNativeWindowSettings(selection, IsWaylandSession());

        Console.WriteLine(
            $"[OpenTK] Backend: {selection.Api} - Version {selection.Version}");

        var gameWindowSettings = GameWindowSettings.Default;

        using var window = new DemoWindow(gameWindowSettings, nativeSettings, selection.Api);

        using var registration = cancellationToken.Register(window.Close);

        window.Run();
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

    private static void HandleGlfwError(OpenTK.Windowing.GraphicsLibraryFramework.ErrorCode errorCode, string description)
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
        private readonly GraphicsApiKind _api;
        private CubeRenderer? _renderer;
        private double _elapsedSeconds;
        private float _rotationX;
        private float _rotationY;
        private bool _isDragging;

        public DemoWindow(
            GameWindowSettings gameWindowSettings,
            NativeWindowSettings nativeWindowSettings,
            GraphicsApiKind api)
            : base(gameWindowSettings, nativeWindowSettings)
        {
            _api = api;
        }

        protected override void OnLoad()
        {
            base.OnLoad();

            switch (_api)
            {
                case GraphicsApiKind.OpenGl:
                    OpenTK.Graphics.OpenGL4.GL.LoadBindings(new GLFWBindingsContext());
                    break;
                case GraphicsApiKind.OpenGles:
                    OpenTK.Graphics.ES30.GL.LoadBindings(new GLFWBindingsContext());
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(_api), _api, null);
            }

            GL.Enable(EnableCap.DepthTest);
            GL.Enable(EnableCap.CullFace);
            GL.CullFace(CullFaceMode.Back);

            _renderer = new CubeRenderer(Size);
        }

        protected override void OnRenderFrame(FrameEventArgs args)
        {
            base.OnRenderFrame(args);

            _elapsedSeconds += args.Time;

            _rotationY += (float)(MathHelper.DegreesToRadians(20f) * args.Time);
            var model = Matrix4.CreateRotationX(_rotationX) * Matrix4.CreateRotationY(_rotationY);

            GL.ClearColor(0.02f, 0.05f, 0.1f, 1f);
            GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

            _renderer?.Render(model);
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

        protected override void OnResize(ResizeEventArgs e)
        {
            base.OnResize(e);
            GL.Viewport(0, 0, e.Width, e.Height);
            _renderer?.UpdateViewport(new Vector2i(e.Width, e.Height));
        }

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            base.OnMouseDown(e);

            if (e.Button == MouseButton.Left)
            {
                _isDragging = true;
            }
        }

        protected override void OnMouseUp(MouseButtonEventArgs e)
        {
            base.OnMouseUp(e);

            if (e.Button == MouseButton.Left)
            {
                _isDragging = false;
            }
        }

        protected override void OnMouseMove(MouseMoveEventArgs e)
        {
            base.OnMouseMove(e);

            if (_isDragging)
            {
                var delta = e.Delta;
                _rotationX += MathHelper.DegreesToRadians(-delta.Y * 0.5f);
                _rotationY += MathHelper.DegreesToRadians(-delta.X * 0.5f);
            }
        }

        protected override void OnUnload()
        {
            _renderer?.Dispose();
            _renderer = null;
            base.OnUnload();
        }
    }
}
