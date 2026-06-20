# 10 · Blazor STEP viewer (3-view + isometric SVGs)

A small **ASP.NET Core Blazor Server** web app: drop a STEP file in the browser and instantly get
its **three orthographic views** (front, top, right) plus an **isometric view**, rendered as
outline SVGs — all server-side, pure-managed, no GPU.

![what it looks like](docs/screenshot.png)

## What it shows

- A complete **Blazor Web App** (Interactive Server render mode) consuming the library.
- **Drag-and-drop / file-picker upload** with `<InputFile>` (styled as a drop zone).
- Parsing uploaded bytes with **`StepFile.ParseBytes`**, tessellating once, and rendering four
  outline SVGs with **`OutlineRenderer.RenderSvg`** (see `Services/StepViewService.cs`).
- Reporting model metadata (schema, entity count, meshed/skipped faces, triangle count, size).
- Showing SVGs inline (`MarkupString`) and offering per-view **download** links via data URIs.
- "Try a sample" buttons backed by the bundled sample models.

## Run it

```bash
dotnet run --project examples/10-BlazorStepViewer
```

Then open <http://localhost:5080>. Drop a `.step`/`.stp` file onto the page, or click a sample.

## How it works

All the interesting work is in [`Services/StepViewService.cs`](Services/StepViewService.cs):

```csharp
StepFile file = StepFile.ParseBytes(stepBytes);   // parse uploaded bytes (lossless)
var model = new StepModel(file);

var tess = new Tessellator(model);
SceneNode scene = tess.TessellateScene();          // tessellate once...

// ...then render four outline SVGs, one per view direction:
var opts = new OutlineOptions
{
    Orthographic = true,
    ViewDirection = new Vec3(0, 1, 0),   // front (top = (0,0,-1), right = (-1,0,0))
    Up = new Vec3(0, 0, 1),
    Background = new Rgba(0, 0, 0, 0),   // transparent
};
string svg = OutlineRenderer.RenderSvg(scene, opts);
```

The page ([`Components/Pages/Home.razor`](Components/Pages/Home.razor)) reads the uploaded stream,
calls the service off the UI thread with `Task.Run`, and renders the returned SVG strings inline.

Because rendering is pure-managed and deterministic, this same code runs unchanged in a container,
behind a queue, or as a batch job — see the headless equivalent in
[example 09](../09-MultiViewSvg).

## Project layout

```
10-BlazorStepViewer/
├─ Program.cs                       # host + Blazor wiring
├─ Components/
│  ├─ App.razor / Routes.razor      # document + router
│  ├─ Layout/MainLayout.razor
│  └─ Pages/Home.razor              # the drop-zone UI (interactive server)
├─ Services/StepViewService.cs      # STEP bytes -> four view SVGs
└─ wwwroot/app.css                  # styling
```
