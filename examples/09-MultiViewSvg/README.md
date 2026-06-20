# 09 · Multi-view SVG generator (headless)

Generate the four standard engineering views — **front, top, right, isometric** — of any STEP
model as outline SVGs, plus a single combined **2×2 sheet**. This is the command-line sibling of
the [Blazor viewer](../10-BlazorStepViewer): identical idea, no browser required.

## What it shows

- A small, copy-pasteable **`MultiViewRenderer`** helper (`MultiViewRenderer.cs`) built only on the
  public Render API:
  - `RenderView(scene, view, w, h)` — one outline SVG for a named view.
  - `RenderAll(scene, w, h)` — all four as a `name → svg` map.
  - `RenderSheet(scene, w, h, title)` — a labelled 2×2 sheet that embeds the views as nested
    `<svg>` elements.
- Tessellating once and **reusing the `SceneNode`** for every view.
- Standard Z-up view directions for front/top/right and a 3/4 isometric.

## Run it

```bash
dotnet run --project examples/09-MultiViewSvg
# or your own model:
dotnet run --project examples/09-MultiViewSvg -- "C:\path\to\part.step"
```

Writes to `output/`: `<model>-front.svg`, `-top.svg`, `-right.svg`, `-iso.svg`, and the combined
`<model>-views.svg`. Open any of them in a browser.

## How it works

Each view is just an orthographic outline render with a different camera direction:

```csharp
SceneNode scene = new Tessellator(model).TessellateScene();   // tessellate once

var opts = new OutlineOptions
{
    Width = 600, Height = 450,
    Orthographic = true,                 // parallel projection = true engineering view
    ViewDirection = new Vec3(0, 1, 0),   // "front" looks along +Y
    Up = new Vec3(0, 0, 1),
};
string frontSvg = OutlineRenderer.RenderSvg(scene, opts);
```

The combined sheet composes the four transparent views into one parent `<svg>` by injecting
`x`/`y` onto each nested `<svg>` — a handy trick for laying out vector tiles without a templating
engine.

## Next

- [10 · Blazor STEP viewer](../10-BlazorStepViewer) — the same output, served interactively when
  you drop a file in the browser.
