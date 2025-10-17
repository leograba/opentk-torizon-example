using OpenTK.Graphics.ES30;
using OpenTK.Mathematics;

namespace OpentkApp.Rendering;

internal sealed class CubeRenderer : IDisposable
{
    private readonly int _vertexArray;
    private readonly int _vertexBuffer;
    private readonly int _shaderProgram;

    private readonly int _mvpLocation;

    private Matrix4 _projection;
    private Matrix4 _view;

    public CubeRenderer(Vector2i viewportSize)
    {
        _shaderProgram = CreateProgram(VertexShaderSource, FragmentShaderSource);
        _vertexArray = GL.GenVertexArray();
        _vertexBuffer = GL.GenBuffer();

        GL.BindVertexArray(_vertexArray);
        GL.BindBuffer(BufferTarget.ArrayBuffer, _vertexBuffer);
        GL.BufferData(BufferTarget.ArrayBuffer, CubeVertices.Length * sizeof(float), CubeVertices, BufferUsageHint.StaticDraw);

        const int stride = 6 * sizeof(float);
        GL.EnableVertexAttribArray(0);
        GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, stride, 0);
        GL.EnableVertexAttribArray(1);
        GL.VertexAttribPointer(1, 3, VertexAttribPointerType.Float, false, stride, 3 * sizeof(float));

        GL.BindVertexArray(0);

        _mvpLocation = GL.GetUniformLocation(_shaderProgram, "uMvp");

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

        GL.BindVertexArray(_vertexArray);
        GL.DrawArrays(PrimitiveType.Triangles, 0, CubeVertices.Length / 6);
        GL.BindVertexArray(0);
    }

    public void Dispose()
    {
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

    private static readonly float[] CubeVertices =
    {
        // Front face (red)
        -0.5f, -0.5f,  0.5f, 1f, 0f, 0f,
         0.5f, -0.5f,  0.5f, 1f, 0f, 0f,
         0.5f,  0.5f,  0.5f, 1f, 0f, 0f,
        -0.5f, -0.5f,  0.5f, 1f, 0f, 0f,
         0.5f,  0.5f,  0.5f, 1f, 0f, 0f,
        -0.5f,  0.5f,  0.5f, 1f, 0f, 0f,

        // Back face (green)
        -0.5f, -0.5f, -0.5f, 0f, 1f, 0f,
         0.5f,  0.5f, -0.5f, 0f, 1f, 0f,
         0.5f, -0.5f, -0.5f, 0f, 1f, 0f,
        -0.5f, -0.5f, -0.5f, 0f, 1f, 0f,
        -0.5f,  0.5f, -0.5f, 0f, 1f, 0f,
         0.5f,  0.5f, -0.5f, 0f, 1f, 0f,

        // Left face (blue)
        -0.5f, -0.5f, -0.5f, 0f, 0f, 1f,
        -0.5f, -0.5f,  0.5f, 0f, 0f, 1f,
        -0.5f,  0.5f,  0.5f, 0f, 0f, 1f,
        -0.5f, -0.5f, -0.5f, 0f, 0f, 1f,
        -0.5f,  0.5f,  0.5f, 0f, 0f, 1f,
        -0.5f,  0.5f, -0.5f, 0f, 0f, 1f,

        // Right face (yellow)
         0.5f, -0.5f, -0.5f, 1f, 1f, 0f,
         0.5f,  0.5f,  0.5f, 1f, 1f, 0f,
         0.5f, -0.5f,  0.5f, 1f, 1f, 0f,
         0.5f, -0.5f, -0.5f, 1f, 1f, 0f,
         0.5f,  0.5f, -0.5f, 1f, 1f, 0f,
         0.5f,  0.5f,  0.5f, 1f, 1f, 0f,

        // Top face (magenta)
        -0.5f,  0.5f, -0.5f, 1f, 0f, 1f,
        -0.5f,  0.5f,  0.5f, 1f, 0f, 1f,
         0.5f,  0.5f,  0.5f, 1f, 0f, 1f,
        -0.5f,  0.5f, -0.5f, 1f, 0f, 1f,
         0.5f,  0.5f,  0.5f, 1f, 0f, 1f,
         0.5f,  0.5f, -0.5f, 1f, 0f, 1f,

        // Bottom face (cyan)
        -0.5f, -0.5f, -0.5f, 0f, 1f, 1f,
         0.5f, -0.5f,  0.5f, 0f, 1f, 1f,
        -0.5f, -0.5f,  0.5f, 0f, 1f, 1f,
        -0.5f, -0.5f, -0.5f, 0f, 1f, 1f,
         0.5f, -0.5f, -0.5f, 0f, 1f, 1f,
         0.5f, -0.5f,  0.5f, 0f, 1f, 1f
    };

    private const string VertexShaderSource = @"
#version 300 es
layout (location = 0) in vec3 aPosition;
layout (location = 1) in vec3 aColor;

uniform mat4 uMvp;

out vec3 vColor;

void main()
{
    vColor = aColor;
    gl_Position = uMvp * vec4(aPosition, 1.0);
}";

    private const string FragmentShaderSource = @"
#version 300 es
precision mediump float;

in vec3 vColor;
out vec4 FragColor;

void main()
{
    FragColor = vec4(vColor, 1.0);
}";
}
