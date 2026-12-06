# Contributing to OriginalCircuit.Mech.STEP

Thanks for helping build a clean, pure-managed STEP toolkit. A few project-specific rules
keep the architecture honest — please read these before submitting changes.

## The two non-negotiables

### 1. Near-exact round-trip is sacred

Parse → (modify nothing) → write **must** reproduce the original file byte-for-byte (after
line-ending normalisation at most). This is the project's defining test.

- Entity ids (`#10`, `#2775`, …) are preserved exactly.
- `DATA`-section ordering is preserved exactly.
- Entities the library cannot yet interpret still round-trip **verbatim** — tessellation may
  say "I can't mesh type X yet", but the parser must never drop or alter X.
- The **ordered, ID-keyed entity table is the source of truth for serialization.** The typed
  object graph is a *view* over it and must never drive output ordering or formatting.

Never merge a change that breaks `dotnet test` (especially `RoundTripTests`).

### 2. Clean-room implementation

You may **read** open-source kernels in other languages (OpenCASCADE, stepcode, IfcOpenShell,
CadQuery/OCP, …) to learn algorithms. You may **not** copy their code. Everything here must be
an original, MIT-compatible, pure-C# implementation. Before adding any NuGet dependency, verify
it is pure-managed (no native assets, cross-platform) **and** that its license is compatible
with MIT redistribution. When in doubt, hand-roll it and note the decision in a comment.

## Architecture: the Core ⇄ Schema split

The most important boundary in the codebase:

- **`OriginalCircuit.Mech.STEP.Core`** is the lossless Part 21 *syntactic* layer: a tokenizer,
  an ordered/ID-keyed entity table, the parsed header, and a byte-faithful re-serializer. It
  knows **nothing** about AP214 semantics — no entity-specific meaning, no geometry. Someone
  must be able to depend on Core alone to losslessly read/edit STEP with zero geometry code.

- **`OriginalCircuit.Mech.STEP.Schema`** is the *typed* layer: C# classes **generated from the
  EXPRESS schema** (the schema is data, not hand-written code), exposing `#id` references as
  resolved object properties. It is a typed **view** built on top of Core's entity table; it
  does not own the bytes.

Keep these cleanly separable. Geometry, topology, tessellation, assembly, and rendering sit
above Schema. Do **not** leak AP214 assumptions into Core, and do **not** make Core depend on
Schema.

### Modelling vs reading

`OriginalCircuit.Mech.STEP.Modeling` is a separate, exact B-rep kernel for *creating* solids. It
has its own immutable topology (`Vertex`, `Edge`, `Coedge`, `Loop`, `Face`, `Solid`) and does
not touch the STEP entity table; `StepExporter` in `OriginalCircuit.Mech.STEP.Build` is the only
place a modelled `Part` becomes STEP entities. Several Modeling type names (`Face`, `Edge`,
`Vertex`, `Loop`) also exist as generated Schema entities, so code that uses both namespaces
needs a using alias (for example `using Face = OriginalCircuit.Mech.STEP.Modeling.Face;`).
Every solid the kernel produces must pass `Solid.Validate()`; add a validator check before
adding a construction that could break one.

Features (`Feature.Extrude`, `Revolve`, `Sweep`, `RoundedBox`) build their topology directly,
with exact surfaces, and never close a face on itself: a periodic surface is always split into
faces that each span less than a full turn (at most 2π/3 where a face reaches a pole). Keep that
rule for new features; the tessellator and the UV analysis rely on it. A construction the kernel
cannot represent exactly throws `UnsupportedGeometryException` rather than approximating.

Solid booleans live in `Modeling/Boolean`. `BooleanEngine` splits both bodies' faces along their
mutual intersections (sharing vertices through a tolerance-merged pool), `BooleanOperation`
classifies each fragment as inside, outside or on a coincident face of the other body and keeps
the ones the operation needs, and `ShellBuilder` sews them into validated lumps, merging
neighbouring faces that share a plane, colour and lineage. Coincident faces are a first-class
case, not a perturbation. Faces keep their lineage through booleans (tool faces of a cut take a
role such as `Wall` or `Floor`), which is what the `Faces`/`Edges` selectors query. The fuzz
tests check the volume identities V(A∪B) + V(A∩B) = V(A) + V(B) and V(A−B) = V(A) − V(A∩B) on
thousands of random solids; set `STEP_FUZZ_CASES` for a longer sweep, and add any failing case
as a fixed test when you fix it.

Curved faces go through the same pipeline. `SurfaceIntersect` gives the intersection curves of
two surfaces in closed form for the pairs it supports: a plane with a cylinder (lines, circle,
ellipse), a cone (any conic, or lines through the apex), a sphere (circle) or a torus (circles,
perpendicular to or containing its axis); any two coaxial surfaces of revolution (circles);
parallel cylinders (lines) and equal crossing cylinders (two ellipses); two spheres (circle).
Tangent contact, such as a fillet resting on a plane or a dome on a body of its own radius, is
one curve, not two. `CurveIntersect` finds where curves on a common surface cross. Each face is
arranged in a `SurfaceChart`: its plane, its unwrapped (u, v) parameters, a stereographic
projection for a sphere face reaching a pole, or the view along the axis for a cone face
reaching its apex. Any other surface pair that actually meets throws
`UnsupportedGeometryException`; pairs whose faces provably stay apart (by box, plane side,
the ball of a sphere, or ranges of radius and height about an axis) are skipped first.

Fillets and chamfers on existing edges (`Features/EdgeBlender.cs`) do not use booleans: a fillet
tool would touch both faces tangentially along its whole length, the most fragile case a
boolean has. Instead the B-rep is rebuilt locally. Across a straight edge between two planes, or
a circle between coaxial planes, cylinders and cones, every section is two lines meeting at a
point, so the blend circle and its spring points come from one formula. A straight edge along
the rulings of a cylinder has a section of a line and a circle, or two circles; the blend centre
is where the faces' offset curves cross. The blend surface is the section swept along the edge
(cylinder or torus; plane, cylinder or cone for a chamfer). The faces are trimmed back to the
spring curves, and each corner is one of a few exact constructions:

- a run-out onto a third face;
- a mitre between two blends, symmetric or, when the treatments differ, with one blend running
  on past the other into its outer face. Where the blend surfaces have no closed-form
  intersection (a torus round an arc meeting a cylinder along a straight side, say),
  `IntersectionTracer` marches the curve both surfaces share, splitting branches where they
  touch, and fits it as a cubic `SplineGeom` within a thousandth of the tolerance; the edge is
  exported as a `B_SPLINE_CURVE_WITH_KNOTS`;
- at a smooth corner where unequal chamfers swap sides, each chamfer ends in the section plane
  through the seam and planar steps close the gap;
- a sphere patch closing three or four fillets (the ball's centre solved from the offset faces),
  or, where four offset faces miss a common point, two sphere patches joined by a cylinder round
  the ridge they share;
- the point where three chamfer planes meet, or the polyhedral corner four of them cut;
- at a four-edge corner with two treated edges that share no face, a mitre between them, the
  deeper blend running on over the shallower one's face when they differ.

Selecting one edge of a smooth chain treats every edge tangent to it (`followTangents`), so a
blend never stops part way round. Anything else throws `UnsupportedGeometryException`, for
example two treated edges sharing a face, or three, at a four-edge corner, or edges of mixed
convexity meeting at a corner. Booleans do not yet intersect traced spline edges, so a body with them should be
treated last. Each candidate construction is checked
(the blends must meet in one curve), and every rebuilt planar face is checked for a boundary
that crosses itself (a radius wider than the wall it runs along), before the solid is built and
validated. The tests compare chamfered bodies with the convex polyhedron cut by the chamfer
planes, filleted ones with the body less sampled wedges and balls, and fully rounded convex or
double-drafted bodies (drafted evenly or not) with Steiner's formula; the fuzz tests do the same
on random polyhedra and drafted prisms.

### Component templates

`OriginalCircuit.Mech.STEP.Components` sits on top of Modeling and Build and never touches the
STEP entity table. A package family is an immutable record deriving from `PackageTemplate`
(the sources live in `Templates/`; a folder named `Packages/` would be caught by the NuGet
rules in `.gitignore`). Its properties are the symbols on the family's JEDEC or IPC drawing,
each a `Dim` carrying the nominal value, tolerance and provenance. Its `Construct` method models
the bodies and returns them with their envelope and terminal specs. `ComponentBuilder` then
does the rest:

- validates every body;
- checks the envelope: exceeding it is an error, falling short of it a warning;
- finds each terminal's contact patch on the seating plane (a terminal that touches it only at
  a point, such as a solder ball, gives its outline in plan through `TerminalSpec.Contact`).

When adding or changing a template:

- Keep the convention: origin at the body centre, Z = 0 on the seating plane, pin 1 at the top
  left (IPC-7351 zero orientation), pins counted counter-clockwise. Through-hole parts put the
  origin midway between their holes, Z = 0 on the top of the board, with the leads below it. Dual-row packages run their
  rows along Y; two-terminal parts put pin 1 on the left; tab packages put their leads on the
  left and the tab on the right.
- Read every value through `BuildContext` (`Use`, `Positive`, `Derive`) so the report lists it.
  A value the drawing does not give is a nullable property with a default recorded as an
  assumption, with a note saying why the default was chosen.
- Reject impossible inputs with an `ArgumentException` that names the dimensions in conflict.
  Don't clip them silently. Build cosmetic details (rounds, dimples, printed marks) through
  `BuildContext.Cosmetic`, which degrades to a fallback or skips the detail, and records that.
- Reuse `Shapes` for leads, terminals, placement and marks before writing new geometry.
- Test each preset: it builds without warnings, fills its envelope, puts its pins where the
  drawing says, and has the contact areas you can work out by hand. A sample of sizes must
  also export, read back byte-identically, and mesh watertight (`Checks.AssertClean`).
- Document it in `documentation/templates/`. Its full-parameter example lives in
  `DocumentationExamples.cs` between `// example: Name` and `// end example`, and the document
  quotes it under `<!-- example: Name -->`. `DocumentationTests` builds every example, fails
  if any value is assumed, and checks each document quotes its example exactly.

### Generated code (the typed Schema layer)

The entity classes, enums, and registry under
`src/OriginalCircuit.Mech.STEP.Schema/Generated/*.g.cs` are **generated** from the committed
EXPRESS schema (`schemas/AP214E3_2010.exp`) by the `OriginalCircuit.Mech.STEP.SchemaGen` tool.
Do not hand-edit them. Add behaviour through the hand-written side of the `partial` classes.

These generated files are **deliberately committed** (with `// <auto-generated/>` headers) so a
plain `dotnet build` needs no code-generation step and CI is reproducible. The schema remains
the source of truth: a guard test (`GeneratedCodeUpToDateTests`) fails if the committed output
drifts from a fresh generation. After changing the schema or the generator, regenerate:

```bash
dotnet run --project tools/OriginalCircuit.Mech.STEP.SchemaGen -- \
    schemas/AP214E3_2010.exp --emit src/OriginalCircuit.Mech.STEP.Schema/Generated
```

The generator mirrors each entity's **first** EXPRESS supertype as the C# base class (so
single-inheritance chains like `Line : Curve` give real polymorphism) and maps attributes to
properties by their flattened Part 21 parameter index. Multiple-inheritance attributes are
declared on the leaf class.

### Out of scope

glTF export belongs to the separate `OriginalCircuit.Mech.GLTF` library. Do not add a glTF
project, dependency, or export path here. The Tessellation layer's public mesh/material/node
types are the contract that external library consumes — design them with that consumer in mind.

## Engineering standards

- **.NET 10**, `nullable` enabled, analyzers on, `.editorconfig` enforced. Take warnings
  seriously.
- Tests with **xUnit**; write them alongside (or before) the code. Evaluators and traversals
  get known-good expected values; tessellation gets manifold/normal-correctness tests.
- Reference resolution builds the id→entity index once — no O(n²) lookups.
- Comment the geometry maths with the underlying formula or spec reference.
- When a STEP-spec ambiguity arises, inspect the actual file bytes to decide, and record the
  finding as a code comment.

## Commits

- Concise, imperative subjects ("Add cylindrical surface evaluator"). Body only when needed.
- One logical change per commit; don't bundle unrelated refactors.
- Never commit with a failing build or failing tests.
- Do not commit generated build output, or planning/review/scratch markdown. The three STEP
  sample fixtures **are** committed.

## Build & test

```bash
dotnet build
dotnet test
```
