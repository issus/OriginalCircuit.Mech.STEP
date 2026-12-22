# OriginalCircuit.Mech.STEP

A pure-managed **C# / .NET 10** library for reading, modifying, creating, and rendering
**STEP** (ISO 10303-21) models. No native dependencies, no P/Invoke — it runs identically
on Windows, Linux, and macOS. MIT licensed.

It is designed to underpin 3D component-body generation and PCB visualisation, but is fully
generic and reusable by anyone working with STEP data.

> **Scope note:** glTF export lives in a separate library (`OriginalCircuit.Mech.GLTF`) and is
> intentionally *not* part of this repository. This library produces a clean public
> mesh/material/node tessellation contract for that external consumer to build on.

## Design principles

- **Lossless, near-exact round-trip is the defining guarantee.** Parsing a file and writing
  it back reproduces the original **byte-for-byte** (the file is treated as Latin-1 so any
  byte content survives). Entity ids and `DATA`-section ordering are preserved exactly, and
  entity types the library does not yet understand still round-trip verbatim. The ordered,
  ID-keyed entity table is the source of truth for serialization; the typed object graph is a
  *view* over it.
- **Pure managed, zero native dependencies.** All maths (linear algebra, NURBS) is
  hand-rolled or uses pure-managed BCL types.
- **The schema is data.** Typed AP214 entity classes are generated from the EXPRESS schema,
  not hand-written. AP203/AP242 can be added without rearchitecting.
- **Clean-room.** Algorithms may be learned from open-source kernels; no code is copied.

## Packages

The library ships as several NuGet packages so consumers take only what they need (for
example, lossless STEP editing with no geometry or renderer):

| Package | Responsibility |
| --- | --- | --- |
| `OriginalCircuit.Mech.STEP.Core` | Part 21 tokenizer + lossless, ordered, ID-keyed model + byte-faithful re-serializer + byte-stable mutation |
| `OriginalCircuit.Mech.STEP.Schema` | EXPRESS-generated typed entities + reference-resolving typed graph (view over Core) |
| `OriginalCircuit.Mech.STEP.Geometry` | Double-precision math, placement→matrix, analytic + B-spline/NURBS surface & curve evaluators | 
| `OriginalCircuit.Mech.STEP.Topology` | Shell/face/loop traversal, orientation resolution, watertight edge sampling | 
| `OriginalCircuit.Mech.STEP.Tessellation` | B-rep → triangle mesh + per-face colour + scene graph (the public mesh contract) | 
| `OriginalCircuit.Mech.STEP.Assembly` | Product graph, placement resolution to world transforms | 
| `OriginalCircuit.Mech.STEP.Render` | Pure-managed software raster → PNG, SVG, and hidden-line outline drawings (PNG + SVG) | 
| `OriginalCircuit.Mech.STEP.Modeling` | Exact B-rep modelling kernel: primitive solids, sketch profiles with 2D booleans, extrude (draft, filleted or chamfered caps), revolve, sweep, rounded boxes, mirror and patterns; solid booleans (union, subtract, intersect) on planes, cylinders, cones, spheres and tori, and cut, boss, plane-cut, spherical dimple, imprint and paint; fillets and chamfers on the edges of finished bodies (straight, circular and cylinder-ruling edges; mitred, ball, chamfer-point, unequal and four-edge corners, with traced B-spline seams where two blends have no closed-form intersection; whole tangent chains from one edge; soft-fail fallbacks for cosmetic rounds); face and edge selectors; validation, mass properties, bounds, per-face colour and lineage | 
| `OriginalCircuit.Mech.STEP.Build` | `StepExporter` (modelled part → complete AP214/AP242 file) and the low-level `StepBuilder` creation API | 
| `OriginalCircuit.Mech.STEP.Components` | Parametric templates for standard electronic packages, built from their drawing dimensions into exact multi-body parts, with an envelope check, seating-plane terminals and a build report | 

## Quick start (Core)

```csharp
using OriginalCircuit.Mech.STEP.Core;

// Parse (byte-exact, lossless).
StepFile model = StepFile.Load("part.step");

Console.WriteLine(model.Header.Name);                 // FILE_NAME
Console.WriteLine(model.Header.SchemaIdentifiers[0]); // e.g. AUTOMOTIVE_DESIGN { ... 214 ... }
Console.WriteLine(model.Entities.Count);              // ordered DATA-section instances

StepEntity? e = model.GetEntity(10);                  // O(1) id lookup
Console.WriteLine(e?.Keyword);                        // e.g. CARTESIAN_POINT

// Write it back — byte-for-byte identical to the original.
model.Save("part.out.step");
```

## Typed graph (Schema)

```csharp
using OriginalCircuit.Mech.STEP.Schema;

StepModel model = StepModel.Load("part.step");

foreach (CartesianPoint p in model.OfType<CartesianPoint>())
    Console.WriteLine($"#{p.Id} {p.Name}: ({string.Join(", ", p.Coordinates)})");

foreach (ManifoldSolidBrep brep in model.OfType<ManifoldSolidBrep>())
foreach (Face face in brep.Outer!.CfsFaces)   // references resolve to typed instances
    Console.WriteLine(face.Keyword);
```

The typed entity classes are generated from the AP214 EXPRESS schema; the graph resolves
`#id` references to typed objects on demand. It is a read-only view, so `model.File` still
round-trips byte-for-byte.

## Create & modify

```csharp
using OriginalCircuit.Mech.STEP.Build;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

// Model a coloured component body and export it as a complete AP214 file.
Solid body = Primitives.Box(new Vec3(-1.75, -1.4, 0), new Vec3(1.75, 1.4, 0.7), name: "body")
    .Paint(face => face.Lineage?.Role == FaceRole.EndCap, Appearance.FromHex("#F2D45C"));
Part part = new Part("LED-2835").Add("body", body, Appearance.FromHex("#F4F4F0"));
Console.WriteLine(body.MassProperties.Volume);   // exact, from the B-rep
StepExporter.Export(part).Save("led.step");     // validated before writing

// Features build bodies from 2D profiles: a drafted IC body with a rounded top edge, a
// gull-wing lead swept along a bent path, and copies placed by pattern and mirror.
Solid ic = Feature.Extrude(Profile.RoundedRect(3.9, 4.9, 0.3), Workplane.XY.Offset(0.1), 1.45,
    new ExtrudeOptions(Draft: Angle.Deg(5), NeutralOffset: 0.6, EndEdges: EdgeTreatment.Fillet(0.1)));
Solid lead = Feature.Sweep(Profile.Rect(0.2, 0.41), PlanarPath.Begin(Workplane.XZ, new Vec2(1.9, 0.7), Vec2.UnitX)
    .Line(0.25).Arc(0.2, Angle.Deg(-80)).Line(0.27).Arc(0.2, Angle.Deg(80)).Line(0.46));
IReadOnlyList<Solid> leads = Pattern.Linear(lead.Translated(new Vec3(0, 1.905, 0)), new Vec3(0, -1.27, 0), 4);
Solid pin1 = leads[0].Mirrored(Vec3.Zero, Vec3.UnitX);

// Booleans: a drafted pocket cut into the top, then its faces found again by lineage.
Solid pocketed = ic.Cut(Profile.Circle(0.4, new Vec2(-1.2, 1.7)), Workplane.XY.Offset(1.55), 0.1,
    new ExtrudeOptions(Name: "pin1-dimple"));
IReadOnlyList<Face> floor = Faces.Of("pin1-dimple").Role(FaceRole.Floor).Single().Select(pocketed);

// Curved faces too: a spherical pin-1 dimple, and a round body cut by a plane in a hyperbola.
Solid dimpled = ic.Dimple(Workplane.XY.Offset(1.55).MovedTo(new Vec2(-1.1, 1.6)), 0.8, 0.05, "pin1");
Solid flat = Feature.Extrude(Profile.Circle(2.4), Workplane.XY, 5, new ExtrudeOptions(Draft: Angle.Deg(3), NeutralOffset: 2.5))
    .CutPlane(new Vec3(0, -1.6, 0), -Vec3.UnitY, "flat");

// Edge treatments on a finished body: round a housing's top edges (mitred at its corners) and
// bevel the rim of a hole into a cone.
Solid housing = Primitives.Box(new Vec3(-1.65, -1.4, 0), new Vec3(1.65, 1.4, 0.7))
    .Fillet(Edges.Of(Faces.Nearest(new Vec3(0, 0, 0.7))), 0.1);
Solid plate = Primitives.Box(new Vec3(-2, -2, 0), new Vec3(2, 2, 1))
    .Subtract(Primitives.Cylinder(0.8, 3, Placements.BuildFrame(new Vec3(0, 0, -1), Vec3.UnitZ, Vec3.UnitX)));
Solid countersunk = plate.Chamfer(Edges.All.Circular().Where(e => e.Start.Point.Z > 0.5), 0.2);

// Every edge at once: sphere patches close the corners. Picking one edge of a smooth chain
// rounds the whole chain (followTangents: false stops at the edge).
Solid chip = Primitives.Box(new Vec3(-1, -0.625, 0), new Vec3(1, 0.625, 1.25)).Fillet(Edges.All, 0.08);

// Or append raw solids to a file you control.
StepBuilder b = StepBuilder.NewModel("my part");
b.AddBox(width: 4, height: 6, depth: 2);
b.File.Save("box.step");

// Edit an existing model — only the touched instance is reserialized; every other
// instance keeps its exact original bytes.
StepFile f = StepFile.Load("part.step");
f.GetEntity(10)!.SetParameters([StepValue.Text(""),
    StepValue.List(StepValue.Real(1.0), StepValue.Real(2.0), StepValue.Real(3.0))]);
f.Save("part.edited.step");
```

## Component templates

`OriginalCircuit.Mech.STEP.Components` builds standard electronic packages from the dimensions
on their drawings. A template is a record whose properties carry the drawing's JEDEC or IPC
symbols; each value is a `Dim`, which can be a plain number, a `Dim.Range(min, max)` from the
drawing, or a `Dim.Assumed` value. `Build()` returns a `ComponentModel` in the component
convention:

- one part with a body per piece (moulding, leads, tab, pad);
- the origin at the body centre and Z = 0 on the seating plane;
- pin 1 at the top left (IPC-7351 zero orientation).

`Build()` also checks the part against its envelope and finds each terminal's contact patch on
the seating plane. Its report lists every value it used, and which of those it had to assume.

```csharp
using OriginalCircuit.Mech.STEP.Components;

ComponentModel soic = Soic.Narrow(8).Build();                 // JEDEC MS-012, nominal
ComponentModel worst = Soic.Narrow(8).Build(new ComponentBuildOptions(BuildVariant.MaxMaterial));
ComponentModel qfn = (FlatNoLead.Qfn(24, 4, 0.5) with { PullBack = 0.1 }).Build();
Console.WriteLine(qfn.Report.ToText());       // dimensions used, assumptions, warnings
qfn.ToStep().Save("qfn-24.step");
Terminal pin1 = qfn.Pin("1");                 // contact polygons, area and centre on Z = 0
```

| Family | Templates and presets |
| --- | --- |
| Chip passives | `ChipPassive.Resistor/Capacitor/Inductor("0402")` (01005 to 2512), `ChipPassive.SquareFuse("2410")` (end-block fuses); `ChipArray.Quad/Dual` (convex or concave) |
| Moulded capacitors | `MouldedCapacitor.Case("B", CapacitorDielectric.Tantalum)` (tantalum, niobium, polymer; J-bend or bottom-only terminations) |
| Aluminium electrolytics | `AluminiumElectrolytic.Can(6.3, 5.4)` (V-chip can on a seat plate, cross, Y or K top vent); `RadialCapacitor.Electrolytic(10, 20, RadialMounting.Left)` (through-hole radial, standing or lying left or right of its holes) |
| Wire-wound inductors | `WireWoundInductor.Shielded(size, height)`, `WireWoundInductor.Unshielded(l, w, h)`; `WireWoundChipInductor` (RF chip coils such as Murata LQW/JELF: ceramic former, cosmetic winding, optional top coat) |
| Diodes | `Sod.Sod123/Sod323/Sod523` (gull-wing), `Sod123F/Sod323F` (flat), `Sma/Smb/Smc` (J-bend) |
| SOT | `Sot23.Standard(3/5/6/8)`, `Sot23.Sc70`, `SotFlatLead.Sot563/Sot723/Sot23F`, `Sot143.Sot143B/Sot343`, `Sot223.Standard`, `Sot89.Standard` (and SOT-89-5 through `TabSideLeads`); any lead arrangement through `Omit` or `Leads` |
| Power tab | `PowerTabPackage.Dpak(3/5)`, `PowerTabPackage.D2pak(3/5/7)` (cut lead, tab terminal) |
| Flange mount | `To220.Standard/TiKv/TiNdh/TiNebE/TiNebB` (tab with mounting hole; straight, jogged into staggered rows, or bent over horizontal) |
| Metal can | `ToCan.To46/To18/To5/To39` (header with key tab, can on its rim, any number of leads on a circle) |
| Through-hole DIP | `Dip.Standard(8/14/16/18/20)` (300 mil), `Dip.Wide(24/28/40)` (600 mil): wide shoulders on narrow tails, pin-1 notch, omitted places keeping their numbers |
| Small outline | `Soic.Narrow/Wide`, `Sop.Tssop/Msop/Ssop/TsopII`, `Soj.Standard/Wide` (J-lead), `Cfp.W14` (ceramic flatpack, straight or formed leads) |
| Quad flat | `QuadFlatPack.Lqfp/Tqfp(pins, body, pitch)`, optional exposed pad and index chamfer |
| No-lead | `FlatNoLead.Qfn(pins, body, pitch)`, `FlatNoLead.Dfn(pins, d, e, pitch)`; pull-back and rounded terminals; terminals and off-centre, multiple, joined or turned pads placed one by one |
| Ceramic chip carrier | `Lccc.Standard(20/28/44/68/84)` (castellated terminals on four sides, gold lid, index chamfer) |
| Land grid | `Lga` with a BGA-named grid (rings, omitted lands), a perimeter row inset from the edge, or explicit lands; moulded block or substrate and cap |
| Ball grid | `Bga.Fbga/Pbga/FlipChip/Wlcsp`; moulded (sawn or overmoulded cap), lidded or bare-die flip chip, or wafer level; JEDEC-named grids with rings, stagger and omitted or repopulated blocks, or explicit balls; solder balls or copper pillars |
| Crystals and oscillators | `CrystalPackage.Oscillator("3225")`, `CrystalPackage.Crystal("5032", pads: 2)` (ceramic base, plated castellations, gold seal ring, metal lid) |
| LEDs | `PlccLed.Standard("2835")` (2835, 3030, 3528, 5050): moulded housing, reflector cavity with phosphor or silicone fill, flat pads of any outline or folded J-leads, cut-corner or dot polarity mark; `ChipLed.Standard("0603")` (0603, 0805, 1206): castellated wrap-round terminations or underside pads, two or more for multi-colour parts, under a block or domed lens, mounted top-emitting, reverse through the board or right-angle |

`ComponentBuilder.Custom` wraps a body you model yourself in the same checks.

Each template has its own document in [documentation/templates](documentation/templates/README.md):
its parameters and defaults, its presets, what the build rejects, and an example that sets
every parameter, for entering a manufacturer's drawing in full.

## Outline / 2D documentation drawings

```csharp
using OriginalCircuit.Mech.STEP.Render;

StepModel model = StepModel.Load("part.step");
var opts = new OutlineOptions { Width = 1200, Height = 900, Orthographic = true }; // top-down by default

// Black feature edges (B-rep edges + silhouettes) with hidden-line removal.
OutlineRenderer.RenderRasterModel(model, opts).SavePng("part-outline.png");
File.WriteAllText("part-outline.svg", OutlineRenderer.RenderSvgModel(model, opts));
```

Outline rendering draws only feature edges — boundaries, edges between B-rep faces, and
smooth-surface silhouettes — and removes edges hidden from the view, so it produces clean
component outlines suitable for PCB documentation as raster or scalable vector.

## Examples

The [`examples/`](examples) folder has eleven runnable, self-contained projects — each with its own
README — covering the whole library, plus a drag-and-drop web app:

| # | Example | Shows |
| --- | --- | --- |
| 01 | [Loading STEP models](examples/01-LoadingStepModels) | Parse, inspect, typed queries, byte-exact round-trip |
| 02 | [Creating STEP models](examples/02-CreatingStepModels) | Model a coloured component body and export it, plus the low-level builder and raw entity API |
| 03 | [Modifying STEP models](examples/03-ModifyingStepModels) | Byte-stable editing (tiny edit → tiny diff) |
| 04 | [Realistic rendering](examples/04-RenderingRealistic) | Shaded PNGs with cameras and lighting |
| 05 | [Outline rendering](examples/05-RenderingOutline) | Hidden-line drawings as PNG and SVG |
| 06 | [Tessellation → OBJ](examples/06-TessellationToObj) | The public mesh contract; OBJ + MTL export |
| 07 | [Assembly inspector](examples/07-AssemblyInspector) | Product tree + world transforms |
| 08 | [Geometry & NURBS](examples/08-GeometryAndNurbs) | Curve/surface/NURBS evaluation |
| 09 | [Multi-view SVG](examples/09-MultiViewSvg) | Front/top/right/isometric SVG sheet (headless) |
| 10 | [Blazor STEP viewer](examples/10-BlazorStepViewer) | Drop a STEP file → 3-view + isometric (outline or realistic) in the browser |
| 11 | [Component templates](examples/11-ComponentTemplates) | Standard packages from their drawing dimensions, with build reports and a rendered gallery |

```bash
dotnet run --project examples/04-RenderingRealistic        # any console example
dotnet run --project examples/10-BlazorStepViewer          # web app at http://localhost:5080
dotnet build examples/OriginalCircuit.Mech.STEP.Examples.slnx   # build them all
```

## Build & test

```bash
dotnet build
dotnet test
```

The round-trip golden test (`tests/.../RoundTripTests.cs`) parses each committed fixture,
re-serializes it, and asserts byte equality. It is the project's defining test and is kept
green at every step.

## License

MIT. See [LICENSE](LICENSE).
