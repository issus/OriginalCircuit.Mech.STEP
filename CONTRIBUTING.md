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
boolean has. Instead the B-rep is rebuilt locally. Every section across a treated edge (a
straight edge between two planes, or a circle between coaxial planes, cylinders and cones) is two
lines meeting at a point, so the blend circle and its spring points come from one formula, and
the blend surface is that section swept along the edge (cylinder or torus; plane, cylinder or
cone for a chamfer). The two faces are trimmed back to the spring curves, and each corner is one
of three exact constructions: a run-out onto a third face, a mitre between two blends, or a
sphere patch closing three fillets. Anything else throws `UnsupportedGeometryException`, and
each candidate construction is checked (the blends must meet in one curve) before the solid is
built and validated. The fuzz tests compare treated caps of random drafted prisms with the
extruder's own cap treatments, and fully rounded convex prisms with Steiner's formula.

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
