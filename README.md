# OpenTK on Torizon PoC

This repository contains a Torizon application that renders an OpenTK scene on a Wayland compositor. The solution is structured for the Toradex VS Code Extension workflows and has been validated on both the AMD64 QEMU virtual target and a Verdin iMX8M Plus SoM.

## Repository Layout

| Path | Description |
| --- | --- |
| `OpentkApp/` | .NET 8 console project that hosts the OpenTK rendering loop. |
| `weston/` | Optional local Weston configuration helpers; the actual compositor runs from the container in `docker-compose.yml`. |
| `OpentkApp.Tests/` | xUnit-based unit tests covering runtime, selector, rendering helpers, and GL logging. |
| `Dockerfile`, `Dockerfile.debug` | Multi-stage images for release and debug deployments (Wayland/EGL ready and GPU-aware). |
| `docker-compose.yml` | Declares the `weston` compositor sidecar and application services for debug/release profiles. |
| `.conf/` | Torizon automation scripts (tasks orchestrated by the VS Code extension). |
| `.vscode/` | Task and launch definitions used by the extension to build, deploy, and debug. |

## Prerequisites

- Docker engine accessible from the host (the VS Code extension sets `DOCKER_HOST` when targeting remote devices).
- .NET SDK 8.0+ for local builds and tests.
- Toradex VS Code Extension (`toradex.apollox-vscode`) for integrated tasks and device management.
- Target device running Torizon OS with Wayland support. Use the `run-container-torizon-release-arm64` task for the Verdin iMX8M Plus, or the AMD64 variant for QEMU.

## Local Development

```bash
# Restore dependencies
dotnet restore OpentkApp/OpentkApp.csproj

# Build the application
dotnet build OpentkApp/OpentkApp.csproj -c Debug

# Execute unit tests
dotnet test OpentkApp.Tests/OpentkApp.Tests.csproj
```

The `bin/` and `obj/` directories are excluded from source control. Run builds from the repository root to keep outputs inside those folders.

## Running on a Torizon Target

Preferred: use the VS Code command palette tasks (e.g. **Run Container (release, arm64)** for Verdin, or the AMD64 option for QEMU). The sequence:

1. Ensure the device is registered in the Torizon extension and reachable at `DOCKER_HOST`.
2. Execute the `run-container-torizon-release-<arch>` task.  
   This builds the release image locally, pushes it to the device-side registry, pulls it on the board, and starts both `weston` and `opentk-app`.
3. Inspect runtime logs when needed:
   ```bash
   docker --host=<device-ip>:2375 logs torizon-opentk-app-1
   ```
4. Stop the application gracefully after observing output:
   ```bash
   docker --host=<device-ip>:2375 kill --signal=SIGINT torizon-opentk-app-1
   ```

For debug workflows, run the `run-container-torizon-debug` profile and attach via the VS Code debugger configuration.

## Wayland & Graphics Notes

- The app enforces Wayland-only operation. Environment overrides are applied on startup, `DISPLAY` is cleared, and OpenTK is instructed to use the Wayland backend.
- GLFW Wayland warnings about focus, cursor shapes, or window positioning are logged and ignored because they are benign on the compositor.
- Graphics backend selection defaults to OpenGL ES when Wayland indicators are present, regardless of CPU architecture. Override the backend by setting `OTK_FORCE_BACKEND` inside the container.

## OpenGL ES Context

The app logs the full OpenGL ES context information during startup so you can confirm driver and capability details on each platform.

Example running the release container on a Verdin iMX8M Plus SoM:

```yml
[OpenTK] Backend: OpenGles - Version 3.1
[FPS] Counter: enabled
[Window] Mode: fullscreen
[GLFW] Wayland: Window position retrieval not supported (ignored)
[GL] Collecting context information...
[GL] Vendor: Vivante Corporation
[GL] Renderer: Vivante GC7000UL
[GL] Version: OpenGL ES 3.1 V6.4.11.p2.745085 (major=3, minor=1)
[GL] Shading Language: OpenGL ES GLSL ES 3.10
[GL] Max Texture Size: 8192
[GL] Max Samples: 4
[GL] Extensions (64): GL_EXT_blend_minmax, GL_EXT_color_buffer_float, GL_EXT_color_buffer_half_float, GL_EXT_discard_framebuffer, GL_EXT_draw_buffers_indexed, GL_EXT_draw_elements_base_vertex, GL_EXT_frag_depth, GL_EXT_multi_draw_arrays, GL_EXT_multi_draw_indirect, GL_EXT_multisampled_render_to_texture, ..., GL_VIV_direct_texture
[GLFW] Wayland: Window position retrieval not supported (ignored)
```

Example running the release container on a QEMU x86 device with a video output enabled:

```yml
[OpenTK] Backend: OpenGles - Version 3.1
[FPS] Counter: enabled
[Window] Mode: fullscreen
[GLFW] Wayland: Window position retrieval not supported (ignored)
[GL] Collecting context information...
[GL] Vendor: Mesa/X.org
[GL] Renderer: llvmpipe (LLVM 15.0.6, 256 bits)
[GL] Version: OpenGL ES 3.2 Mesa 22.3.6 (major=3, minor=2)
[GL] Shading Language: OpenGL ES GLSL ES 3.20
[GL] Max Texture Size: 16384
[GL] Max Samples: 4
[GL] Extensions (144): GL_ANDROID_extension_pack_es31a, GL_ANGLE_pack_reverse_row_order, GL_ANGLE_texture_compression_dxt3, GL_ANGLE_texture_compression_dxt5, GL_APPLE_texture_max_level, GL_ARM_shader_framebuffer_fetch_depth_stencil, GL_EXT_EGL_image_storage, GL_EXT_base_instance, GL_EXT_blend_func_extended, GL_EXT_blend_minmax, ..., GL_OES_viewport_array
[GLFW] Wayland: Window position retrieval not supported (ignored)
```

Example running the release container on a host Linux x86 PC:

```yml
[OpenTK] Backend: OpenGles - Version 3.1
[FPS] Counter: enabled
[Window] Mode: windowed
[GL] Collecting context information...
[GL] Vendor: Intel
[GL] Renderer: Mesa Intel(R) Iris(R) Xe Graphics (ADL GT2)
[GL] Version: OpenGL ES 3.2 Mesa 25.0.7-0ubuntu0.24.04.2 (major=3, minor=2)
[GL] Shading Language: OpenGL ES GLSL ES 3.20
[GL] Max Texture Size: 16384
[GL] Max Samples: 16
[GL] Extensions (164): GL_AMD_performance_monitor, GL_ANDROID_extension_pack_es31a, GL_ANGLE_pack_reverse_row_order, GL_ANGLE_texture_compression_dxt3, GL_ANGLE_texture_compression_dxt5, GL_APPLE_sync, GL_APPLE_texture_max_level, GL_EXT_EGL_image_storage, GL_EXT_EGL_image_storage_compression, GL_EXT_base_instance, ..., GL_OES_viewport_array
```

## Cleaning Up

Use the provided scripts/tasks to prune or tear down containers:

- `docker --host=<device-ip>:2375 compose -p torizon down` to remove the stack.
- `.conf/remove-dangling-images.xsh <DEVICE_IP>:2375` ensures remote images are cleaned when storage is tight.

## Conventional Commits & Testing

All commits should follow the Conventional Commits specification and include body text explaining the **what** and **why**. Run `dotnet test` before pushing changes to keep unit coverage healthy, and re-run the deployment task when modifying Dockerfiles or runtime behavior.
