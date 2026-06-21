# 04 · Realistic (shaded) rendering to PNG

Turn a STEP model into shaded PNG images with a **pure-managed software renderer** — no GPU and
no native image library (the PNG bytes are encoded by hand). Ideal for servers, CI, and batch
thumbnails.

## What it shows

- **`Renderer.RenderModel(model, options)`** — the whole pipeline (tessellate → project →
  z-buffer → shade) in one call, with an auto-fitted camera.
- **`RenderOptions`** — image size, `ViewDirection`/`Up`, `Orthographic`, `Background`,
  `LightDirection`, `Ambient`.
- Orthographic **top / front / right** views vs. a perspective **isometric** view.
- Driving the **`Camera`** directly (`Camera.LookAt` + `Camera.Perspective`) and fitting it to
  `Renderer.Bounds(scene)` for full manual control.
- Saving with **`Image.SavePng(path)`**.

## Run it

```bash
dotnet run --project examples/04-RenderingRealistic
# or your own model:
dotnet run --project examples/04-RenderingRealistic -- "C:\path\to\part.step"
```

Writes to `output/`:

| File | View |
| --- | --- |
| `realistic-iso.png` | Perspective 3/4 view |
| `realistic-top/front/right.png` | Orthographic engineering views |
| `realistic-studio.png` | Light background, softer lighting |
| `realistic-custom-camera.png` | Explicit `Camera` (LookAt + perspective) |

## How it works

```csharp
StepModel model = StepModel.Load("part.step");

Image img = Renderer.RenderModel(model, new RenderOptions
{
    Width = 1200, Height = 900,
    ViewDirection = new Vec3(-1, -1, -0.6),  // eye looks toward the model along this
    Up = new Vec3(0, 0, 1),
    Ambient = 0.3,
});
img.SavePng("iso.png");
```

When you need precise framing, tessellate once and reuse the scene across several cameras:

```csharp
SceneNode scene = new Tessellator(model).TessellateScene();
(Vec3 min, Vec3 max) = Renderer.Bounds(scene);
var cam = new Camera(Camera.LookAt(eye, target: (min + max) * 0.5, up), Camera.Perspective(...));
Image img = Renderer.Render(scene, new RenderOptions { Camera = cam });
```

> Both analytic (plane/cylinder/cone/sphere/torus) and B-spline/NURBS surfaces are meshed, so all
> the bundled samples render. Any face the mesher can't handle is counted, never dropped.

## Next

- [05 · Outline / hidden-line rendering](../05-RenderingOutline) — clean 2D line drawings.
- [09 · Multi-view SVG](../09-MultiViewSvg) — front/top/right/iso as scalable vectors.
