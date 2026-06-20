# 03 · Modifying & saving STEP models

Edit an existing file in place — and prove the change is *surgical*: only the entities you touch
are re-serialized; every other byte is preserved exactly.

## What it shows

- **`StepEntity.SetParameters(...)`** — change an entity's parameters (here, translate a
  `CARTESIAN_POINT`). The entity is marked `IsDirty` and only it gets re-emitted.
- Reading existing parameters via the `StepValue` hierarchy (`StepList`, `StepReal`, `StepString`).
- **`file.AddEntity(...)`** and **`file.RemoveEntity(id)`** to grow/shrink the `DATA` section.
- A **line-level diff** of the file before and after, demonstrating byte-stable editing.

## Run it

```bash
dotnet run --project examples/03-ModifyingStepModels
# or on your own file:
dotnet run --project examples/03-ModifyingStepModels -- "C:\path\to\part.step"
```

Output is written to `output/dfn-edited.step`.

## Why byte-stability matters

CAD files are large and full of entities this library (or yours) may not interpret. The ordered,
ID-keyed entity table is the source of truth for serialization, and each instance remembers its
original source span. When you edit one entity:

- that entity is re-serialized from its new parameters, and
- **every other entity is written back verbatim from its original bytes.**

So a tiny edit yields a tiny diff — friendly to version control, signatures, and downstream
diff tools — and unknown entity types survive untouched.

```csharp
StepFile file = StepFile.Load("part.step");

StepEntity p = file.Entities.First(e => e.Keyword == "CARTESIAN_POINT");
var xyz = (StepList)p.Parameters[1];
double x = ((StepReal)xyz.Items[0]).Value;
p.SetParameters(new[] { p.Parameters[0], StepValue.List(
    StepValue.Real(x + 100), xyz.Items[1], xyz.Items[2]) });

file.Save("part.edited.step");   // only p's line changed
```

## Next

- [01 · Loading STEP models](../01-LoadingStepModels) — the read side of the same model.
- [02 · Creating STEP models](../02-CreatingStepModels) — build new geometry to add.
