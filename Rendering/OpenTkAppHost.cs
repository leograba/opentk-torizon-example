using System.Runtime.InteropServices;
using System.Threading;
using OpentkApp.Runtime;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;
using GL = OpenTK.Graphics.ES30.GL;
using GL4 = OpenTK.Graphics.OpenGL4.GL;
using EnableCap = OpenTK.Graphics.ES30.EnableCap;
using CullFaceMode = OpenTK.Graphics.ES30.CullFaceMode;
using ClearBufferMask = OpenTK.Graphics.ES30.ClearBufferMask;

namespace OpentkApp.Rendering;

public sealed class OpenTkAppHost
{
    private static readonly GLFWCallbacks.ErrorCallback WaylandAwareErrorCallback = HandleGlfwError;
    private static bool _glfwErrorCallbackConfigured;

    public void Run(CancellationToken cancellationToken)
    {
        ConfigureGlfwErrorHandling();

        var selection = GraphicsBackendSelector.Select();
        var windowMode = WindowModeSelector.Select();
        var nativeSettings = BuildNativeWindowSettings(selection, IsWaylandSession(), windowMode);

        AppLogger.Info("OpenTK", $"Backend: {selection.Api} - Version {selection.Version}");
        var gameWindowSettings = GameWindowSettings.Default;
        var showFps = IsFpsOverlayEnabled();
        AppLogger.Info("FPS", $"Counter: {(showFps ? "enabled" : "disabled")}");
        AppLogger.Info("Window", $"Mode: {(windowMode == WindowMode.Fullscreen ? "fullscreen" : "windowed")}");

        using var window = new DemoWindow(gameWindowSettings, nativeSettings, selection.Api, showFps, windowMode, cancellationToken);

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

    internal static NativeWindowSettings BuildNativeWindowSettings(GraphicsBackendSelection selection, bool isWaylandSession, WindowMode windowMode)
    {
        var nativeSettings = new NativeWindowSettings
        {
            Size = new Vector2i(800, 480),
            Title = "OpenTK on Torizon",
            Flags = ContextFlags.ForwardCompatible,
            StartVisible = true,
            StartFocused = ShouldStartFocused(isWaylandSession),
            WindowBorder = windowMode == WindowMode.Fullscreen ? WindowBorder.Hidden : WindowBorder.Fixed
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

    private static bool IsWaylandSession()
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
                AppLogger.Info("GLFW", $"{description} (ignored)");
                return;
            }
        }

        throw new GLFWException(description, errorCode);
    }

    private sealed class DemoWindow : GameWindow
    {
        private readonly GraphicsApiKind _api;
        private CubeRenderer? _renderer;
        private readonly bool _showFps;
        private readonly WindowMode _windowMode;
        private readonly FpsCounter _fpsCounter = new();
        private readonly AverageFpsTracker _fpsLogTracker = new(TimeSpan.FromSeconds(30));
        private readonly CancellationToken _cancellationToken;
        private FpsOverlay? _fpsOverlay;
        private Vector2 _angularVelocity;
        private float _rotationX;
        private float _rotationY;
        private bool _isDragging;
        private float _cubeScale = 1f;

        private const float DragSensitivity = 0.005f;
        private const float SpinSpeedDegrees = 10f;
        private const float InertiaDamping = 3f;

        public DemoWindow(
            GameWindowSettings gameWindowSettings,
            NativeWindowSettings nativeWindowSettings,
            GraphicsApiKind api,
            bool showFps,
            WindowMode windowMode,
            CancellationToken cancellationToken)
            : base(gameWindowSettings, nativeWindowSettings)
        {
            _api = api;
            _showFps = showFps;
            _windowMode = windowMode;
            _cancellationToken = cancellationToken;
        }

        protected override void OnLoad()
        {
            base.OnLoad();

            switch (_api)
            {
                case GraphicsApiKind.OpenGl:
                    GL4.LoadBindings(new GLFWBindingsContext());
                    break;
                case GraphicsApiKind.OpenGles:
                    GL.LoadBindings(new GLFWBindingsContext());
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(_api), _api, null);
            }

            AppLogger.Info("GL", "Collecting context information...");
            new GlInfoReporter().Report();

            GL.Enable(EnableCap.DepthTest);
            GL.Enable(EnableCap.CullFace);
            GL.CullFace(CullFaceMode.Back);

            _renderer = new CubeRenderer(Size);
            UpdateCubeScale(Size);

            if (_windowMode == WindowMode.Fullscreen)
            {
                WindowState = WindowState.Fullscreen;
            }
            else
            {
                WindowState = WindowState.Normal;
            }

            if (_showFps)
            {
                _fpsOverlay = new FpsOverlay(Size);
            }
        }

        protected override void OnRenderFrame(FrameEventArgs args)
        {
            if (_cancellationToken.IsCancellationRequested)
            {
                Close();
                return;
            }

            base.OnRenderFrame(args);

            _rotationX += _angularVelocity.X * (float)args.Time;
            _rotationY += _angularVelocity.Y * (float)args.Time;
            _rotationY += MathHelper.DegreesToRadians(SpinSpeedDegrees) * (float)args.Time;

            var decay = MathF.Exp(-InertiaDamping * (float)args.Time);
            _angularVelocity *= decay;

            var rotation = Matrix4.CreateRotationX(_rotationX) * Matrix4.CreateRotationY(_rotationY);
            var model = Matrix4.CreateScale(_cubeScale) * rotation;

            GL.ClearColor(0.02f, 0.05f, 0.1f, 1f);
            GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

            _renderer?.Render(model);

            if (_showFps)
            {
                if (_fpsCounter.Update(args.Time))
                {
                    _fpsOverlay?.Update(_fpsCounter.LastFps);
                }

                if (_fpsLogTracker.AddFrame(args.Time, out var averageFps))
                {
                    var roundedAverage = (int)Math.Round(averageFps, MidpointRounding.AwayFromZero);
                    AppLogger.Info("FPS", $"Average (30s): {roundedAverage}");
                }

                _fpsOverlay?.Render();
            }
            SwapBuffers();
        }

        protected override void OnResize(ResizeEventArgs e)
        {
            base.OnResize(e);
            GL.Viewport(0, 0, e.Width, e.Height);
            _renderer?.UpdateViewport(new Vector2i(e.Width, e.Height));
            _fpsOverlay?.UpdateViewport(new Vector2i(e.Width, e.Height));
            UpdateCubeScale(new Vector2i(e.Width, e.Height));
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
                var deltaRotation = new Vector2(-e.Delta.Y, -e.Delta.X) * DragSensitivity;
                _rotationX += deltaRotation.X;
                _rotationY += deltaRotation.Y;
                _angularVelocity = deltaRotation * 60f;
            }
        }

        protected override void OnUpdateFrame(FrameEventArgs args)
        {
            if (_cancellationToken.IsCancellationRequested)
            {
                Close();
                return;
            }

            base.OnUpdateFrame(args);

            if (KeyboardState.IsKeyPressed(Keys.Escape))
            {
                Close();
            }
        }

        protected override void OnUnload()
        {
            _renderer?.Dispose();
            _renderer = null;
            _fpsOverlay?.Dispose();
            _fpsOverlay = null;
            base.OnUnload();
        }

        private void UpdateCubeScale(Vector2i viewportSize)
        {
            _cubeScale = CubeScaleCalculator.ComputeScale(viewportSize);
        }
    }

    private static bool IsFpsOverlayEnabled()
    {
        var raw = Environment.GetEnvironmentVariable(RuntimeEnvironmentVariableNames.ShowFps);
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        var normalized = raw.Trim().ToLowerInvariant();
        return normalized is "1" or "true" or "yes" or "enabled";
    }
}
