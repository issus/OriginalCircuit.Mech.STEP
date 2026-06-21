# 06 · Tessellation → OBJ (the public mesh contract)

Mesh a STEP model into triangles and export a **Wavefront OBJ + MTL** — using only the public
tessellation contract. This is the same mesh/material/scene output the external
`OriginalCircuit.Mech.GLTF` library consumes, so this example doubles as a template for any
mesh exporter.

## What it shows

- **`Tessellator.TessellateScene()`** → a `SceneNode` tree, and the diagnostics
  `TriangulatedFaceCount` / `UnsupportedFaceCount`.
- **`TessellationOptions.ChordTolerance`** to control mesh fineness.
- The mesh contract:
  - `TriangleMesh` — parallel `Positions` / `Normals`, an `Indices` buffer, and `Parts`.
  - `MeshPart` — a run of triangles sharing one `Material`, with `SourceFaceId` traceability
    back to the originating STEP face.
  - `Material` / `Rgba` — per-face colour resolved from the STEP styling.
  - `SceneNode` — a transform + optional mesh + children (the assembly hierarchy).
- Flattening the node tree to world space and writing OBJ faces + an MTL palette.

## Run it

```bash
dotnet run --project examples/06-TessellationToObj
# or your own model:
dotnet run --project examples/06-TessellationToObj -- "C:\path\to\part.step"
```

Writes `output/<model>.obj` and `output/<model>.mtl`. Open the `.obj` in Blender, MeshLab,
Windows 3D Viewer, etc.

## How it works

The mesh is the stable boundary between this library and any downstream renderer/exporter:

```csharp
var tess = new Tessellator(model, new TessellationOptions { ChordTolerance = 0.02 });
SceneNode scene = tess.TessellateScene();

foreach ((TriangleMesh mesh, Matrix4 world) in Flatten(scene))
foreach (MeshPart part in mesh.Parts)
{
    Rgba colour = part.Material?.Color ?? default;   // per-face colour
    for (int i = part.IndexOffset; i < part.IndexOffset + part.IndexCount; i += 3)
    {
        // mesh.Positions[mesh.Indices[i]] ... transformed by `world`
    }
}
```

Because `Parts` partition the index buffer by material and every part records its
`SourceFaceId`, you can map any triangle back to the exact STEP face it came from — useful for
selection, per-face colouring, and debugging tessellation.

> Analytic and B-spline/NURBS surfaces are tessellated. Any face the mesher can't handle is
> counted in `UnsupportedFaceCount`, never silently dropped.

## Next

- [07 · Assembly inspector](../07-AssemblyInspector) — the node hierarchy and world transforms.
- [04 · Realistic rendering](../04-RenderingRealistic) — render the same meshes to PNG.
