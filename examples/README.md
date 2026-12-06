# OriginalCircuit.Mech.STEP — Examples

Runnable, self-contained examples for the **OriginalCircuit.Mech.STEP** library — a pure-managed
C# / .NET 10 toolkit for reading, creating, editing, tessellating, and rendering STEP
(ISO 10303-21) models.

Every example is a standalone project with its own README, builds with `dotnet build`, and runs
with `dotnet run`. They reference the library projects directly (via `ProjectReference`), so they
always build against the current source.

## The examples

| # | Example | Package(s) shown | What you'll learn |
| --- | --- | --- | --- |
| 01 | [Loading STEP models](01-LoadingStepModels) | Core, Schema | Parse a file, read the header, query typed entities, verify the byte-exact round-trip |
| 02 | [Creating STEP models](02-CreatingStepModels) | Build, Core | Build solids from scratch (`StepBuilder.AddBox`) and wire entities by hand |
| 03 | [Modifying STEP models](03-ModifyingStepModels) | Core | Edit entities and save with **byte-stable** mutation (tiny edit → tiny diff) |
| 04 | [Realistic rendering](04-RenderingRealistic) | Render | Shaded PNGs: isometric, orthographic views, lighting, custom cameras |
| 05 | [Outline rendering](05-RenderingOutline) | Render | Hidden-line technical drawings as PNG **and** SVG |
| 06 | [Tessellation → OBJ](06-TessellationToObj) | Tessellation | The public mesh contract; export Wavefront OBJ + MTL |
| 07 | [Assembly inspector](07-AssemblyInspector) | Assembly | Walk the product tree and resolve world transforms |
| 08 | [Geometry & NURBS](08-GeometryAndNurbs) | Geometry | Evaluate analytic + B-spline curves/surfaces; placements |
| 09 | [Multi-view SVG](09-MultiViewSvg) | Render | Front/top/right/isometric SVGs + a combined sheet (headless) |
| 10 | [Blazor STEP viewer](10-BlazorStepViewer) | Render (web) | Drop a STEP file in the browser → 3-view + isometric, outline **or** realistic |
| 11 | [Component templates](11-ComponentTemplates) | Components, Render | Build standard packages (chip parts to QFN, LGA, BGA, D²PAK, crystal oscillators and LEDs) from their drawing dimensions; reports and a gallery |

## Quick start

```bash
# from the repository root

# run any console example (output is written to ./output)
dotnet run --project examples/01-LoadingStepModels
dotnet run --project examples/04-RenderingRealistic
dotnet run --project examples/09-MultiViewSvg
dotnet run --project examples/11-ComponentTemplates

# run the web app, then open http://localhost:5080
dotnet run --project examples/10-BlazorStepViewer
```

Every console example that reads a model accepts a path to **your own** `.step` file as the first argument:

```bash
dotnet run --project examples/05-RenderingOutline -- "C:\path\to\your-part.step"
```

If you omit it, the example uses a bundled model from [`SampleModels`](SampleModels) (the same
fixtures the library's test suite uses). Generated files land in an `output/` folder.

## Building all examples at once

```bash
dotnet build examples/OriginalCircuit.Mech.STEP.Examples.slnx
```

This solution includes the eleven examples and the library projects they reference.

## Which package do I need?

The library ships as several NuGet packages so you take only what you need:

```
Core ─ Schema ─ Geometry ─ Topology ─ Tessellation ─ Render
  │       │                              │
  └ Build └ Assembly ───────────────────┘
```

- Just **read/edit** STEP files losslessly? → `Core` (+ `Schema` for typed access).
- **Create** geometry? → `Build`.
- **Mesh** to triangles (e.g. to feed a glTF exporter)? → `Tessellation`.
- **Render** to PNG/SVG/outline? → `Render`.
- **Standard component bodies** (SOIC, QFN, chip parts, …) from drawing dimensions? → `Components`.

> Tessellation meshes both **analytic** surfaces (plane, cylinder, cone, sphere, torus) and
> **B-spline/NURBS** surfaces, so all five bundled samples tessellate and render. Any face the
> mesher can't handle is counted (reported as "skipped"), never silently dropped.

## Recommended path

New to the library? Read them in order: **01 → 02 → 03** for the data model, **04 → 05** for
rendering, **06 → 07 → 08** for the geometry/tessellation/assembly internals, then **09 → 10**
to put it all together into a multi-view drawing generator. **11** builds whole component
models from package drawings.
