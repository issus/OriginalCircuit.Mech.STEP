# 05 · Outline (hidden-line) rendering

Produce clean 2D line drawings — boundaries, edges between faces, and smooth silhouettes — with
hidden-line removal, as **PNG** or **SVG**. This is the format you want for PCB and component
documentation.

## What it shows

- **`OutlineRenderer.RenderRasterModel` / `RenderSvgModel`** — model → outline in one call.
- **`OutlineOptions`** — view direction, orthographic vs perspective, `HiddenLineRemoval`,
  `IncludeSilhouette`, `LineColor`, `Background` (incl. transparent), `StrokeWidth`,
  `CreaseAngleDegrees`.
- Reusing a tessellated **`SceneNode`** across passes via `RenderRaster` / `RenderSvg`.
- A side-by-side of **hidden-line removal on vs. off**.
- Styling: coloured ink on a transparent background.

## Run it

```bash
dotnet run --project examples/05-RenderingOutline
# or your own model:
dotnet run --project examples/05-RenderingOutline -- "C:\path\to\part.step"
```

Writes to `output/`: `outline-top.{png,svg}`, `outline-iso.{png,svg}`, `outline-hlr-on.png`,
`outline-hlr-off.png`, `outline-styled.png`.

## How it works

An outline edge is a *feature edge*: a triangle edge that is on the model boundary, lies between
two different B-rep faces, or is a front/back silhouette transition on a smooth surface. The
renderer welds all triangles in world space, classifies every shared edge, then walks each
feature edge in small steps against a depth buffer so only the *visible* portions are emitted —
giving true hidden-line removal that also works between separate components.

```csharp
StepModel model = StepModel.Load("part.step");

// Top-down, orthographic, hidden-line removed (all defaults):
var opts = new OutlineOptions { Width = 1200, Height = 900 };
OutlineRenderer.RenderRasterModel(model, opts).SavePng("top.png");
File.WriteAllText("top.svg", OutlineRenderer.RenderSvgModel(model, opts));

// Vector output scales losslessly and is tiny — ideal for docs and the web.
```

SVG is resolution-independent and compact (just `<line>` elements), which is exactly what the
[Blazor viewer](../10-BlazorStepViewer) and the [multi-view generator](../09-MultiViewSvg) emit.

## Next

- [09 · Multi-view SVG](../09-MultiViewSvg) — a ready-made front/top/right/iso sheet.
- [10 · Blazor STEP viewer](../10-BlazorStepViewer) — drop a file in the browser, get these views.
