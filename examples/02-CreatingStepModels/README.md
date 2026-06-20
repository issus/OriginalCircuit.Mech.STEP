# 02 · Creating STEP models from scratch

Build valid STEP files programmatically — from a one-line box solid to hand-wired geometry.

## What it shows

- **`StepBuilder.NewModel(name)`** — start a valid, empty STEP file (header + `DATA` section).
- **`builder.AddBox(w, h, d, origin)`** — emit a complete box B-rep (points → vertices → edges →
  planar faces → closed shell → `MANIFOLD_SOLID_BREP`). Call it repeatedly to lay out a scene.
- The **geometry primitives** (`Point`, `Direction`, `Axis2Placement`, `Plane`, `Vertex`) for
  wiring your own topology.
- The **raw entity API** (`file.AddEntity(keyword, params…)`, `StepValue.Ref/Text/Real/…`) to add
  any entity, including custom/annotation types.
- Reloading the result with `StepModel` to confirm it parses back into typed solids and faces.

## Run it

```bash
dotnet run --project examples/02-CreatingStepModels
```

It writes three files into `output/`:

| File | Contents |
| --- | --- |
| `single-box.step` | One 10×6×2 box solid |
| `board-with-parts.step` | A board plus three "components" at different positions |
| `hand-built.step` | A placed circle + a custom note entity, built with the raw API |

You can feed any of them straight into the rendering examples
([04](../04-RenderingRealistic), [05](../05-RenderingOutline)) or the tessellation example
([06](../06-TessellationToObj)).

## How it works

`AddBox` is the worked example of building a watertight manifold by hand — read its source in
`src/OriginalCircuit.Mech.STEP.Build/StepBuilder.cs` to see how oriented edges, edge loops,
face bounds and an outward normal per face fit together.

```csharp
var builder = StepBuilder.NewModel("single-box");
StepEntity solid = builder.AddBox(width: 10, height: 6, depth: 2);
builder.File.Save("single-box.step");
```

Dropping to the raw layer, every entity is `keyword + ordered parameters`, and references are
just integer ids:

```csharp
long origin    = builder.Point(new Vec3(0, 0, 0));
long zAxis     = builder.Direction(new Vec3(0, 0, 1));
long xAxis     = builder.Direction(new Vec3(1, 0, 0));
long placement = builder.Axis2Placement(origin, zAxis, xAxis);

StepEntity circle = builder.File.AddEntity(
    "CIRCLE", StepValue.Text("guide-circle"), StepValue.Ref(placement), StepValue.Real(12.5));
```

## Next

- [03 · Modifying STEP models](../03-ModifyingStepModels) — edit an existing file in place.
- [06 · Tessellation → OBJ](../06-TessellationToObj) — mesh the solids you just built.
