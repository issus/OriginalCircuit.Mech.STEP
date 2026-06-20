# 07 · Assembly inspector

Resolve a STEP **assembly** into a component tree with world transforms, and find parts that are
placed many times (like a package's repeated leads).

## What it shows

- **`AssemblyModel.Build(model)`** — turn `NEXT_ASSEMBLY_USAGE_OCCURRENCE` edges into a tree.
- **`assembly.Roots` / `AllOccurrences` / `Leaves`** — navigate the structure.
- **`AssemblyOccurrence`** — `Component`, `Depth`, `Parent`, `Children`, `IsLeaf`, and the
  accumulated **`WorldTransform`**.
- Getting a world position with `WorldTransform.TransformPoint(Vec3.Zero)`.
- **`assembly.ShapeOf(productDefinition)`** — the shape representation for a component.
- Grouping occurrences by component to reveal repeated placements.

## Run it

```bash
dotnet run --project examples/07-AssemblyInspector
# or your own model:
dotnet run --project examples/07-AssemblyInspector -- "C:\path\to\assembly.step"
```

The default DFN-12 sample is a body plus a grid of repeated leads — perfect for showing one
geometry definition placed at many transforms.

## How it works

Each assembly-usage edge carries a relative placement (resolved through
`CONTEXT_DEPENDENT_SHAPE_REPRESENTATION` → `…WITH_TRANSFORMATION` →
`ITEM_DEFINED_TRANSFORMATION`). `AssemblyModel.Build` multiplies these down the tree so every
occurrence knows its full local→world transform:

```csharp
AssemblyModel asm = AssemblyModel.Build(model);

foreach (AssemblyOccurrence occ in asm.AllOccurrences)
{
    Vec3 worldPos = occ.WorldTransform.TransformPoint(Vec3.Zero);
    Representation? shape = asm.ShapeOf(occ.Component);   // null for pure sub-assemblies
    Console.WriteLine($"{new string(' ', occ.Depth * 2)}{occ.Component.Id_} @ {worldPos}");
}
```

This is exactly how [tessellation](../06-TessellationToObj) builds its scene graph: one node per
placed occurrence, carrying that `WorldTransform`.

## Next

- [06 · Tessellation → OBJ](../06-TessellationToObj) — meshes positioned by these transforms.
- [04 · Realistic rendering](../04-RenderingRealistic) — render the whole placed assembly.
