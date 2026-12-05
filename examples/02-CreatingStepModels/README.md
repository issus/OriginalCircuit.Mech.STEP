# 02 · Creating STEP models from scratch

Build valid STEP files programmatically — from a coloured component body to hand-wired geometry.

## What it shows

- **The modelling kernel** (`OriginalCircuit.Mech.STEP.Modeling`): `Primitives.Box`, `Prism` and
  `Cylinder` build exact, validated solids. Faces carry lineage (feature name and role), so
  selectors such as `Faces.Of("cup").Role(FaceRole.Wall)` find them after later operations.
  `MassProperties` and `Bounds` are exact, computed from the B-rep without meshing.
- **Booleans and feature operations**: `Boss`, `Cut` (pockets with drafted walls), `Subtract`,
  `Union`, `Intersect`, `CutPlane`, `Imprint` and `Paint`, and `Fillet`/`Chamfer` on the edges
  of a finished body. The LED is built this way: a drafted housing on a base band with its top
  edges rounded, a chamfered-octagon reflector cup filled flush with phosphor, a stepped cathode
  marker, pockets for the lead frame and side notches.
- **Sketch-based features**: a `Profile` of lines and arcs is extruded (with draft both ways from
  a parting line and a filleted top edge), revolved, or swept along a `PlanarPath` of straight
  runs and bends; `Mirrored` and `Pattern.Linear`/`Grid` place copies. The example builds an
  SOIC-8 with gull-wing leads, an axial resistor whose colour bands are named profile segments
  painted by lineage, and a BGA with an 8 × 8 ball grid.
- **Booleans with curved faces**: two packages from manufacturers' outline drawings. A TSSOP-20
  (TI PW0020A) takes a spherical pin-1 `Dimple` in its drafted, filleted top; a VSON-10
  (TI DRC0010K) has round-ended terminals and an exposed pad subtracted from the sawn body, so
  the metal sits exactly flush in cylindrical-walled pockets.
- **Edge treatments on a finished body**: an 0805 MLCC is a block with `Fillet(Edges.All, r)`
  (sphere patches close the corners) split by `CutPlane` into the ceramic and two terminations.
  Selecting one edge of a smooth chain treats the whole chain unless `followTangents: false`
  is passed; a radius the body cannot take throws instead of building a bad solid.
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

It writes ten files into `output/`:

| File | Contents |
| --- | --- |
| `led-2835.step` | A 2835 LED: drafted housing, phosphor-filled cup, cathode step, lead frame in pockets, side notches |
| `soic-8.step` | SOIC-8: drafted, rounded body with a filleted top and eight gull-wing leads |
| `resistor-axial.step` | Axial resistor with brown-black-red-gold bands and bent leads |
| `bga-64.step` | 7 × 7 BGA: substrate, drafted mould cap and 64 solder balls |
| `tssop-20.step` | TSSOP-20 (TI PW0020A): drafted body with a pin-1 dimple and twenty gull-wing leads |
| `vson-10.step` | VSON-10 (TI DRC0010K): round-ended terminals and a chamfered exposed pad flush in the body |
| `mlcc-0805.step` | 0805 MLCC: a block rounded on every edge, split into ceramic and two tin terminations |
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
Solid housing = Feature.Extrude(Profile.Rect(3.50, 2.80), Workplane.XY, 0.20)
    .Boss(Profile.Rect(3.30, 2.80), Workplane.XY.Offset(0.20), 0.50, new ExtrudeOptions(Draft: Angle.Deg(3)));

// A drafted cup; the phosphor is the same drafted extrusion, so it fills the cup exactly.
Profile cup = Profile.ChamferedRect(2.85, 2.33, 0.46);
var cupOptions = new ExtrudeOptions(Draft: Angle.Deg(20), Name: "cup");
housing = housing.Cut(cup, Workplane.XY.Offset(0.70), 0.40, cupOptions);
Solid phosphor = Feature.Extrude(cup, Workplane.XY.Offset(0.30), 0.40, cupOptions with { NeutralOffset = 0.40 });

// The lead frame sits flush in pockets in the underside.
housing = housing.Subtract(cathode).Subtract(anode);

Part led = new Part("LED-2835")
    .Add("housing", housing, white)
    .Add("phosphor", phosphor, phosphorYellow)
    .Add("anode", anode, silver)
    .Add("cathode", cathode, silver);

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
