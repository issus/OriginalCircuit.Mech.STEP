# 01 · Loading STEP models

Read a STEP file and inspect it, then prove the parse → write round-trip is byte-exact.

## What it shows

- **`StepFile.Load(path)`** — parse a file into the lossless, ordered, ID-keyed entity table.
- Reading the **header** (`Header.Name`, `Header.SchemaIdentifiers`, author, originating system…).
- **O(1) lookup** with `file.GetEntity(id)` and iterating `file.Entities`.
- Building a quick **entity-type histogram** to understand a file's contents.
- The **typed layer**: wrap the file in a `StepModel`, then `model.OfType<CartesianPoint>()` and
  walk a solid's topology through resolved references (`ManifoldSolidBrep.Outer.CfsFaces`).
- **Lossless round-trip**: `file.ToBytes()` reproduces the original bytes exactly.

## Run it

```bash
# default model (the BGA package)
dotnet run --project examples/01-LoadingStepModels

# your own file
dotnet run --project examples/01-LoadingStepModels -- "C:\path\to\part.step"
```

## How it works

Two layers, two NuGet packages:

| Layer | Package | Type | Role |
| --- | --- | --- | --- |
| Lossless | `OriginalCircuit.Mech.STEP.Core` | `StepFile`, `StepEntity`, `StepValue` | The ordered, ID-keyed table of raw instances — the source of truth for serialization. |
| Typed | `OriginalCircuit.Mech.STEP.Schema` | `StepModel`, `CartesianPoint`, … | A read-only graph that resolves `#id` references to typed objects on demand. |

The typed graph never drives serialization, which is *why* round-tripping stays byte-exact even
after you read (or, in [example 03](../03-ModifyingStepModels), surgically edit) a file.

```csharp
StepFile file = StepFile.Load(path);          // lossless
var model = new StepModel(file);              // typed view over the same table

foreach (CartesianPoint p in model.OfType<CartesianPoint>())
    Console.WriteLine($"#{p.Id} ({string.Join(", ", p.Coordinates)})");

byte[] roundTripped = file.ToBytes();          // == original bytes
```

## Next

- [02 · Creating STEP models](../02-CreatingStepModels) — build a solid from scratch.
- [03 · Modifying STEP models](../03-ModifyingStepModels) — edit and save with byte stability.
