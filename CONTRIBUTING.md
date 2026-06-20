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
