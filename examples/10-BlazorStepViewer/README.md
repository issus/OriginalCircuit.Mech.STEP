# 10 · Blazor STEP viewer (3-view + isometric)

A small **ASP.NET Core Blazor Server** web app: drop a STEP file in the browser and instantly get
its **three orthographic views** (front, top, right) plus an **isometric view** — as either clean
**outline** drawings or shaded **realistic** renders, switchable with a toggle. Both styles are
**SVG** (resolution-independent vector). All server-side, pure-managed, no GPU.

| Outline | Realistic |
| --- | --- |
| ![outline mode](docs/screenshot.png) | ![realistic mode](docs/screenshot-realistic.png) |

## What it shows

- A complete **Blazor Web App** (Interactive Server render mode) consuming the library.
- **Drag-and-drop / file-picker upload** with `<InputFile>` (styled as a drop zone).
- A **render-style toggle** (Outline ↔ Realistic) that re-renders the already-loaded model with no
  re-upload.
- A **level-of-detail slider** (Low → Ultra) that feeds a tighter `TessellationOptions`
  (`ChordTolerance` + `MinCurveSegments`) into the tessellator, so curved surfaces get smoother as
  you raise it. The triangle-count stat updates to show the effect.
- Parsing uploaded bytes with **`StepFile.ParseBytes`**, tessellating once, and rendering four
  SVG views per style (see `Services/StepViewService.cs`):
  - **Outline** → `OutlineRenderer.RenderSvg` (feature edges, hidden-line removed).
  - **Realistic** → `SvgExporter.Render` (shaded, back-to-front filled triangles).
- Reporting model metadata (schema, entity count, meshed/skipped faces, triangle count, size).
- Showing SVGs inline (`MarkupString`) with per-view **download** links (data URIs).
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
SceneNode scene = tess.TessellateScene();          // tessellate once, reuse for all views

// Each view is the same scene from a different direction. Front = +Y, top = -Z, right = -X,
// isometric = (-1,-1,-0.8). Then, per the chosen style:

// Outline → vector SVG with hidden-line removal:
var outline = new OutlineOptions { Orthographic = true, ViewDirection = dir, Up = up,
                                   Background = new Rgba(0, 0, 0, 0) };
string svg = OutlineRenderer.RenderSvg(scene, outline);

// Realistic → shaded vector SVG (painter's algorithm; perspective for the isometric view):
var shaded = new RenderOptions { Width = w, Height = h, Orthographic = !isometric,
                                 ViewDirection = dir, Up = up, Ambient = 0.35 };
string shadedSvg = SvgExporter.Render(scene, shaded);
```

The **level-of-detail** slider picks the tessellation tolerance before meshing:

```csharp
var options = new TessellationOptions { ChordTolerance = 0.01, MinCurveSegments = 24 }; // "High"
var scene = new Tessellator(model, options).TessellateScene();
```

Lower `ChordTolerance` and a higher `MinCurveSegments` floor mean more segments per arc, so
cylinders/spheres look smoother (at the cost of more triangles).

The page ([`Components/Pages/Home.razor`](Components/Pages/Home.razor)) reads the uploaded stream,
calls the service off the UI thread with `Task.Run`, keeps the uploaded bytes so the **Outline /
Realistic** toggle and the **detail** slider can re-render instantly, and shows each view inline
with `MarkupString`.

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
│  └─ Pages/Home.razor              # the drop-zone UI + style toggle (interactive server)
├─ Services/StepViewService.cs      # STEP bytes -> four SVG views (outline or shaded)
└─ wwwroot/app.css                  # styling
```
