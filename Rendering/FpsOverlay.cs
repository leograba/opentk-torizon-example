using System.IO;
using OpenTK.Graphics.ES30;
using OpenTK.Mathematics;
using SkiaSharp;
using BlendingFactorSrc = OpenTK.Graphics.ES30.BlendingFactorSrc;
using BlendingFactorDest = OpenTK.Graphics.ES30.BlendingFactorDest;

namespace OpentkApp.Rendering;

internal sealed class FpsOverlay : IDisposable
{
    private const int TextureWidth = 256;
    private const int TextureHeight = 64;
    private static readonly SKColor BackgroundColor = new SKColor(0x00, 0x00, 0x00, 180);

    private readonly int _vertexArray;
    private readonly int _vertexBuffer;
    private readonly int _texture;
    private readonly int _shaderProgram;
    private readonly int _mvpLocation;
    private readonly int _samplerLocation;

    private Matrix4 _projection;
    private readonly Vector2 _position = new(16f, 16f);
    private int _currentFps = -1;

    private static readonly float[] QuadVertices =
    {
        0f, 0f, 0f, 0f,
        TextureWidth, 0f, 1f, 0f,
        TextureWidth, TextureHeight, 1f, 1f,
        0f, 0f, 0f, 0f,
        TextureWidth, TextureHeight, 1f, 1f,
        0f, TextureHeight, 0f, 1f
    };

    public FpsOverlay(Vector2i viewportSize)
    {
        _shaderProgram = CreateProgram(VertexShaderSource, FragmentShaderSource);
        _mvpLocation = GL.GetUniformLocation(_shaderProgram, "uMvp");
        _samplerLocation = GL.GetUniformLocation(_shaderProgram, "uTexture0");

        _vertexArray = GL.GenVertexArray();
        _vertexBuffer = GL.GenBuffer();
        GL.BindVertexArray(_vertexArray);
        GL.BindBuffer(BufferTarget.ArrayBuffer, _vertexBuffer);
        GL.BufferData(BufferTarget.ArrayBuffer, QuadVertices.Length * sizeof(float), QuadVertices, BufferUsageHint.StaticDraw);

        const int stride = 4 * sizeof(float);
        GL.EnableVertexAttribArray(0);
        GL.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, stride, 0);
        GL.EnableVertexAttribArray(1);
        GL.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, stride, 2 * sizeof(float));

        GL.BindVertexArray(0);

        _texture = GL.GenTexture();
#pragma warning disable 0618
        GL.BindTexture(TextureTarget.Texture2D, _texture);
        GL.TexImage2D(All.Texture2D, 0, All.Rgba, TextureWidth, TextureHeight, 0, All.Rgba, All.UnsignedByte, IntPtr.Zero);
#pragma warning restore 0618
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Linear);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToEdge);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);
        GL.BindTexture(TextureTarget.Texture2D, 0);

        UpdateViewport(viewportSize);
        Update(0);
    }

    public void UpdateViewport(Vector2i viewportSize)
    {
        _projection = Matrix4.CreateOrthographicOffCenter(0f, viewportSize.X, viewportSize.Y, 0f, -1f, 1f);
    }

    public void Update(int fps)
    {
        if (fps == _currentFps)
        {
            return;
        }

        _currentFps = fps;
        var text = $"FPS: {fps}";

        var info = new SKImageInfo(TextureWidth, TextureHeight, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        var canvas = surface.Canvas;
        canvas.Clear(BackgroundColor);

        using var typeface = SKTypeface.FromFamilyName(null, SKFontStyle.Bold);
        using var font = new SKFont(typeface, 36f) { Edging = SKFontEdging.Antialias };
        using var textPaint = new SKPaint
        {
            Color = SKColors.White,
            IsAntialias = true,
            IsStroke = false
        };

        var metrics = font.Metrics;
        var baseline = TextureHeight / 2f - (metrics.Ascent + metrics.Descent) * 0.5f;
        var textX = 16f;
        canvas.DrawText(text, textX, baseline, SKTextAlign.Left, font, textPaint);
        canvas.Flush();

        using var image = surface.Snapshot();
        using var pixels = image.PeekPixels();

        GL.BindTexture(TextureTarget.Texture2D, _texture);
        unsafe
        {
#pragma warning disable 0618
            GL.TexSubImage2D(All.Texture2D, 0, 0, 0, TextureWidth, TextureHeight, All.Rgba, All.UnsignedByte, pixels.GetPixels());
#pragma warning restore 0618
        }
        GL.BindTexture(TextureTarget.Texture2D, 0);
    }

    public void Render()
    {
        var model = Matrix4.CreateTranslation(new Vector3(_position.X, _position.Y, 0f));
        var mvp = model * _projection;

        GL.Disable(EnableCap.DepthTest);
        GL.Disable(EnableCap.CullFace);
        GL.Enable(EnableCap.Blend);
        GL.BlendFunc(BlendingFactorSrc.SrcAlpha, BlendingFactorDest.OneMinusSrcAlpha);
        GL.UseProgram(_shaderProgram);
        GL.UniformMatrix4(_mvpLocation, false, ref mvp);
        GL.Uniform1(_samplerLocation, 0);

        GL.ActiveTexture(TextureUnit.Texture0);
        GL.BindTexture(TextureTarget.Texture2D, _texture);
        GL.BindVertexArray(_vertexArray);
        GL.DrawArrays(PrimitiveType.Triangles, 0, 6);
        GL.BindVertexArray(0);
        GL.BindTexture(TextureTarget.Texture2D, 0);
        GL.UseProgram(0);
        GL.Disable(EnableCap.Blend);
        GL.Enable(EnableCap.CullFace);
        GL.Enable(EnableCap.DepthTest);
    }

    public void Dispose()
    {
        GL.DeleteTexture(_texture);
        GL.DeleteBuffer(_vertexBuffer);
        GL.DeleteVertexArray(_vertexArray);
        GL.DeleteProgram(_shaderProgram);
    }

    private static int CreateProgram(string vertexSource, string fragmentSource)
    {
        var vertex = CompileShader(ShaderType.VertexShader, vertexSource);
        var fragment = CompileShader(ShaderType.FragmentShader, fragmentSource);

        var program = GL.CreateProgram();
        GL.AttachShader(program, vertex);
        GL.AttachShader(program, fragment);
        GL.LinkProgram(program);

        GL.GetProgram(program, GetProgramParameterName.LinkStatus, out var status);
        if (status == 0)
        {
            var info = GL.GetProgramInfoLog(program);
            GL.DeleteShader(vertex);
            GL.DeleteShader(fragment);
            GL.DeleteProgram(program);
            throw new InvalidOperationException($"Failed to link overlay shader program: {info}");
        }

        GL.DetachShader(program, vertex);
        GL.DetachShader(program, fragment);
        GL.DeleteShader(vertex);
        GL.DeleteShader(fragment);

        return program;
    }

    private static int CompileShader(ShaderType type, string source)
    {
        var shader = GL.CreateShader(type);
        GL.ShaderSource(shader, source);
        GL.CompileShader(shader);

        GL.GetShader(shader, ShaderParameter.CompileStatus, out var status);
        if (status == 0)
        {
            var info = GL.GetShaderInfoLog(shader);
            GL.DeleteShader(shader);
            throw new InvalidOperationException($"Failed to compile overlay shader {type}: {info}");
        }

        return shader;
    }

    private const string VertexShaderSource = @"
#version 300 es
layout (location = 0) in vec2 aPosition;
layout (location = 1) in vec2 aTexCoord;

uniform mat4 uMvp;

out vec2 vTexCoord;

void main()
{
    vTexCoord = aTexCoord;
    gl_Position = uMvp * vec4(aPosition.xy, 0.0, 1.0);
}";

    private const string FragmentShaderSource = @"
#version 300 es
precision mediump float;

in vec2 vTexCoord;
out vec4 FragColor;

uniform sampler2D uTexture0;

void main()
{
    FragColor = texture(uTexture0, vTexCoord);
}";
}
