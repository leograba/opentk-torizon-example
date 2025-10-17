# OpentkApp Workspace

This repository contains a multi-container Torizon application that renders an OpenTK scene on a Wayland compositor. The solution is structured for the Toradex VS Code Extension workflows and targets both the current AMD64 QEMU device and future ARM64 hardware in the i.MX8 family.

## Repository Layout

| Path | Description |
| --- | --- |
| `OpentkApp/` | .NET 8 console project that hosts the OpenTK rendering loop. |
| (Wayland runtime) | The stack depends on the upstream `torizon/weston` container declared in `docker-compose.yml`; no standalone Weston workspace is required. |
| `OpentkApp.Tests/` | xUnit-based unit tests covering runtime, selector, and rendering helpers. |
| `Dockerfile`, `Dockerfile.debug` | Multi-stage images for release and debug deployments (Wayland/EGL ready). |
| `docker-compose.yml` | Declares the `weston` compositor sidecar and application services for debug/release profiles. |
| `.conf/` | Torizon automation scripts (tasks orchestrated by the VS Code extension). |
| `.vscode/` | Task and launch definitions used by the extension to build, deploy, and debug. |

## Prerequisites

- Docker engine accessible from the host (the VS Code extension sets `DOCKER_HOST` when targeting remote devices).
- .NET SDK 8.0+ for local builds and tests.
- Toradex VS Code Extension (`toradex.apollox-vscode`) for integrated tasks and device management.
- Target device running Torizon OS with Wayland support. The default development path uses the AMD64 QEMU image.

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

Preferred: use the VS Code command palette tasks (e.g. **Run Container (release, amd64)**). The sequence:

1. Ensure the device is registered in the Torizon extension and reachable at `DOCKER_HOST`.
2. Execute the `run-container-torizon-release-amd64` task (or the architecture-specific variant).  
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

## Cleaning Up

Use the provided scripts/tasks to prune or tear down containers:

- `docker --host=<device-ip>:2375 compose -p torizon down` to remove the stack.
- `.conf/remove-dangling-images.xsh <DEVICE_IP>:2375` ensures remote images are cleaned when storage is tight.

## Conventional Commits & Testing

All commits should follow the Conventional Commits specification and include body text explaining the **what** and **why**. Run `dotnet test` before pushing changes to keep unit coverage healthy, and re-run the deployment task when modifying Dockerfiles or runtime behavior.
