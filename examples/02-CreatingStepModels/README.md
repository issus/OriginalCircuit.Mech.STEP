# 02 · Creating STEP models from scratch

Build valid STEP files programmatically — from a coloured component body to hand-wired geometry.

## What it shows

- **The modelling kernel** (`OriginalCircuit.Mech.STEP.Modeling`): `Primitives.Box`, `Prism` and
  `Cylinder` build exact, validated solids. Faces carry lineage, so `Solid.Paint` can colour a
  chosen face (the LED's phosphor window). `MassProperties` and `Bounds` are exact, computed
  from the B-rep without meshing.
- **Sketch-based features**: a `Profile` of lines and arcs is extruded (with draft both ways from
  a parting line and a filleted top edge), revolved, or swept along a `PlanarPath` of straight
  runs and bends; `Mirrored` and `Pattern.Linear`/`Grid` place copies. The example builds an
  SOIC-8 with gull-wing leads, an axial resistor whose colour bands are named profile segments
  painted by lineage, and a BGA with an 8 × 8 ball grid.
- **`Part` + `StepExporter.Export`**: named bodies with colours become a complete AP214 file
  (product structure, units, one `MANIFOLD_SOLID_BREP` per body, colour styling) that CAD
  tools import directly.
- **`StepBuilder.NewModel(name)`**: start a valid, empty STEP file (header + `DATA` section).
- **`builder.AddBox(w, h, d, origin)` / `builder.AddSolid(solid)`**: append a solid's
  `MANIFOLD_SOLID_BREP` to that file. Call them repeatedly to lay out a scene.
- The **geometry primitives** (`Point`, `Direction`, `Axis2Placement`, `Plane`, `Vertex`) for
  wiring your own topology.
- The **raw entity API** (`file.AddEntity(keyword, params…)`, `StepValue.Ref/Text/Real/…`) to add
  any entity, including custom/annotation types.
- Reloading the result with `StepModel` to confirm it parses back into typed solids and faces.

## Run it

```bash
dotnet run --project examples/02-CreatingStepModels
```

It writes seven files into `output/`:

| File | Contents |
| --- | --- |
| `led-2835.step` | A 2835 LED body: white housing with a phosphor top and two tin pads, as one product |
| `soic-8.step` | SOIC-8: drafted, rounded body with a filleted top and eight gull-wing leads |
| `resistor-axial.step` | Axial resistor with brown-black-red-gold bands and bent leads |
| `bga-64.step` | 7 × 7 BGA: substrate, drafted mould cap and 64 solder balls |
| `single-box.step` | One 10×6×2 box solid |
| `board-with-parts.step` | A board plus two chips and a cylindrical capacitor |
| `hand-built.step` | A placed circle + a custom note entity, built with the raw API |

You can feed any of them straight into the rendering examples
([04](../04-RenderingRealistic), [05](../05-RenderingOutline)) or the tessellation example
([06](../06-TessellationToObj)).

## How it works

Model in the component convention (origin at the body centre, Z = 0 on the seating plane, +Z up,
millimetres), assemble bodies into a `Part`, and export:

```csharp
Solid housing = Primitives.Box(new Vec3(-1.75, -1.40, 0.05), new Vec3(1.75, 1.40, 0.70), name: "housing")
    .Paint(face => face.Lineage?.Role == FaceRole.EndCap, phosphor);

Part led = new Part("LED-2835")
    .Add("housing", housing, white)
    .Add("anode", anode, tin)
    .Add("cathode", cathode, tin);

StepExporter.Export(led).Save("led-2835.step");
```

`StepExportOptions` selects AP242 instead of AP214, an assembly with one product per body, and
the header text. Export validates every body first and throws a `ValidationException` naming
the body if one is not a closed, consistently oriented solid. Output is deterministic, so the
same part always produces the same bytes.

`StepBuilder` is the lower-level route when you manage the file yourself:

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
