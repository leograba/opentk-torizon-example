using System.IO;
using OpenTK.Graphics.ES30;
using OpenTK.Mathematics;
using SkiaSharp;
using Svg.Skia;
using All = OpenTK.Graphics.ES30.All;
using BufferTarget = OpenTK.Graphics.ES30.BufferTarget;
using BufferUsageHint = OpenTK.Graphics.ES30.BufferUsageHint;
using PrimitiveType = OpenTK.Graphics.ES30.PrimitiveType;
using TextureTarget = OpenTK.Graphics.ES30.TextureTarget;
using TextureUnit = OpenTK.Graphics.ES30.TextureUnit;
using TextureParameterName = OpenTK.Graphics.ES30.TextureParameterName;
using TextureMinFilter = OpenTK.Graphics.ES30.TextureMinFilter;
using TextureMagFilter = OpenTK.Graphics.ES30.TextureMagFilter;
using TextureWrapMode = OpenTK.Graphics.ES30.TextureWrapMode;

namespace OpentkApp.Rendering;

internal sealed class CubeRenderer : IDisposable
{
    private const int TextureSize = 512;
    private const float LogoCoverage = 0.75f;
    private const float BorderRatio = 0.05f;

    private readonly int _vertexArray;
    private readonly int _vertexBuffer;
    private readonly int _shaderProgram;
    private readonly int[] _textures;
    private readonly int _mvpLocation;
    private readonly int _textureLocation;

    private Matrix4 _projection;
    private Matrix4 _view;

    public CubeRenderer(Vector2i viewportSize)
    {
        _shaderProgram = CreateProgram(VertexShaderSource, FragmentShaderSource);
        _vertexArray = GL.GenVertexArray();
        _vertexBuffer = GL.GenBuffer();
        _textures = LoadTextures();

        GL.BindVertexArray(_vertexArray);
        GL.BindBuffer(BufferTarget.ArrayBuffer, _vertexBuffer);
        GL.BufferData(BufferTarget.ArrayBuffer, CubeVertices.Length * sizeof(float), CubeVertices, BufferUsageHint.StaticDraw);

        const int stride = 5 * sizeof(float);
        GL.EnableVertexAttribArray(0);
        GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, stride, 0);
        GL.EnableVertexAttribArray(1);
        GL.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, stride, 3 * sizeof(float));

        GL.BindVertexArray(0);

        _mvpLocation = GL.GetUniformLocation(_shaderProgram, "uMvp");
        _textureLocation = GL.GetUniformLocation(_shaderProgram, "uTexture0");

        UpdateViewport(viewportSize);
    }

    public void UpdateViewport(Vector2i size)
    {
        _projection = Matrix4.CreatePerspectiveFieldOfView(MathHelper.DegreesToRadians(60f), size.X / (float)size.Y, 0.1f, 100f);
        _view = Matrix4.LookAt(new Vector3(0f, 0f, 4f), Vector3.Zero, Vector3.UnitY);
    }

    public void Render(Matrix4 model)
    {
        var mvp = model * _view * _projection;

        GL.UseProgram(_shaderProgram);
        GL.UniformMatrix4(_mvpLocation, false, ref mvp);
        GL.Uniform1(_textureLocation, 0);

        GL.ActiveTexture(TextureUnit.Texture0);
        GL.BindVertexArray(_vertexArray);

        for (var face = 0; face < FaceCount; face++)
        {
            GL.BindTexture(TextureTarget.Texture2D, _textures[face]);
            GL.DrawArrays(PrimitiveType.Triangles, face * 6, 6);
        }

        GL.BindVertexArray(0);
        GL.BindTexture(TextureTarget.Texture2D, 0);
    }

    public void Dispose()
    {
        foreach (var texture in _textures)
        {
            GL.DeleteTexture(texture);
        }

        GL.DeleteBuffer(_vertexBuffer);
        GL.DeleteVertexArray(_vertexArray);
        GL.DeleteProgram(_shaderProgram);
    }

    private int[] LoadTextures()
    {
        var basePath = Path.Combine(AppContext.BaseDirectory, "Assets", "Logos");
        var torizonPath = Path.Combine(basePath, "torizon-avatar.svg");
        var toradexPath = Path.Combine(basePath, "toradex-avatar.svg");

        var torizonBlue = SKColor.Parse("#00172E");
        var toradexBlue = SKColor.Parse("#00508C");

        var faces = new[]
        {
            (Path: torizonPath, Background: torizonBlue),   // Front
            (Path: torizonPath, Background: torizonBlue),   // Back
            (Path: torizonPath, Background: torizonBlue),   // Left
            (Path: toradexPath, Background: toradexBlue),   // Right
            (Path: toradexPath, Background: toradexBlue),   // Top
            (Path: toradexPath, Background: toradexBlue)    // Bottom
        };

        var textures = new int[FaceCount];
        for (var i = 0; i < FaceCount; i++)
        {
            textures[i] = CreateTextureFromSvg(faces[i].Path, faces[i].Background);
        }

        return textures;
    }

    private static int CreateTextureFromSvg(string svgPath, SKColor background)
    {
        using var svg = new SKSvg();
        using var stream = File.OpenRead(svgPath);
        svg.Load(stream);

        var imageInfo = new SKImageInfo(TextureSize, TextureSize, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(imageInfo);
        var canvas = surface.Canvas;
        canvas.Clear(background);

        var borderWidth = TextureSize * BorderRatio;
        using var borderPaint = new SKPaint
        {
            Color = SKColors.White,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = borderWidth
        };

        var borderInset = borderWidth * 0.5f;
        var borderRect = new SKRect(borderInset, borderInset, TextureSize - borderInset, TextureSize - borderInset);
        canvas.DrawRect(borderRect, borderPaint);

        if (svg.Picture is not null)
        {
            var pictureRect = svg.Picture.CullRect;
            var available = TextureSize * LogoCoverage;
            var scale = Math.Min(available / pictureRect.Width, available / pictureRect.Height);
            var offsetX = (TextureSize - pictureRect.Width * scale) * 0.5f;
            var offsetY = (TextureSize - pictureRect.Height * scale) * 0.5f;

            canvas.Save();
            canvas.Translate(offsetX - pictureRect.Left * scale, offsetY - pictureRect.Top * scale);
            canvas.Scale(scale);
            canvas.DrawPicture(svg.Picture);
            canvas.Restore();
        }

        canvas.Flush();

        using var image = surface.Snapshot();
        var pixels = new byte[imageInfo.BytesSize];

        var texture = GL.GenTexture();
        GL.BindTexture(TextureTarget.Texture2D, texture);
        unsafe
        {
            fixed (byte* ptr = pixels)
            {
                var pointer = (IntPtr)ptr;
                image.ReadPixels(imageInfo, pointer, imageInfo.RowBytes, 0, 0);
#pragma warning disable 0618
                GL.TexImage2D(All.Texture2D, 0, All.Rgba, TextureSize, TextureSize, 0, All.Rgba, All.UnsignedByte, pointer);
#pragma warning restore 0618
            }
        }
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Linear);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Linear);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToEdge);
        GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);
        GL.BindTexture(TextureTarget.Texture2D, 0);

        return texture;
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
            throw new InvalidOperationException($"Failed to link shader program: {info}");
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
            throw new InvalidOperationException($"Failed to compile {type}: {info}");
        }

        return shader;
    }

    private const int FaceCount = 6;

    private static readonly float[] CubeVertices =
    {
        // Front face
        -0.5f, -0.5f,  0.5f, 0f, 0f,
         0.5f, -0.5f,  0.5f, 1f, 0f,
         0.5f,  0.5f,  0.5f, 1f, 1f,
        -0.5f, -0.5f,  0.5f, 0f, 0f,
         0.5f,  0.5f,  0.5f, 1f, 1f,
        -0.5f,  0.5f,  0.5f, 0f, 1f,

        // Back face
        -0.5f, -0.5f, -0.5f, 1f, 0f,
        -0.5f,  0.5f, -0.5f, 1f, 1f,
         0.5f,  0.5f, -0.5f, 0f, 1f,
        -0.5f, -0.5f, -0.5f, 1f, 0f,
         0.5f,  0.5f, -0.5f, 0f, 1f,
         0.5f, -0.5f, -0.5f, 0f, 0f,

        // Left face
        -0.5f, -0.5f, -0.5f, 0f, 0f,
        -0.5f, -0.5f,  0.5f, 1f, 0f,
        -0.5f,  0.5f,  0.5f, 1f, 1f,
        -0.5f, -0.5f, -0.5f, 0f, 0f,
        -0.5f,  0.5f,  0.5f, 1f, 1f,
        -0.5f,  0.5f, -0.5f, 0f, 1f,

        // Right face
         0.5f, -0.5f, -0.5f, 1f, 0f,
         0.5f,  0.5f,  0.5f, 0f, 1f,
         0.5f, -0.5f,  0.5f, 0f, 0f,
         0.5f, -0.5f, -0.5f, 1f, 0f,
         0.5f,  0.5f, -0.5f, 1f, 1f,
         0.5f,  0.5f,  0.5f, 0f, 1f,

        // Top face
        -0.5f,  0.5f, -0.5f, 0f, 1f,
        -0.5f,  0.5f,  0.5f, 0f, 0f,
         0.5f,  0.5f,  0.5f, 1f, 0f,
        -0.5f,  0.5f, -0.5f, 0f, 1f,
         0.5f,  0.5f,  0.5f, 1f, 0f,
         0.5f,  0.5f, -0.5f, 1f, 1f,

        // Bottom face
        -0.5f, -0.5f, -0.5f, 1f, 1f,
         0.5f, -0.5f,  0.5f, 0f, 0f,
        -0.5f, -0.5f,  0.5f, 1f, 0f,
        -0.5f, -0.5f, -0.5f, 1f, 1f,
         0.5f, -0.5f, -0.5f, 0f, 1f,
         0.5f, -0.5f,  0.5f, 0f, 0f
    };

    private const string VertexShaderSource = @"
#version 300 es
layout (location = 0) in vec3 aPosition;
layout (location = 1) in vec2 aTexCoord;

uniform mat4 uMvp;

out vec2 vTexCoord;

void main()
{
    vTexCoord = aTexCoord;
    gl_Position = uMvp * vec4(aPosition, 1.0);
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
