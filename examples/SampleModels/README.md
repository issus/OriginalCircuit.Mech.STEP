# Sample STEP models

These are small, real-world STEP (ISO 10303-21, AP214) files used by the examples so they run
out of the box. They are the same fixtures the library's own test suite exercises.

| File | What it is | Good for showing |
| --- | --- | --- |
| `bga-micron-96ball.step` | A 96-ball BGA package (one solid with many spherical solder balls) | Realistic & outline rendering, tessellation, lots of analytic faces |
| `connector-molex-734150963.step` | A Molex RF connector (metal + dielectric, coloured) | Per-face colours, silhouettes, isometric views |
| `dfn-assembly-ad-dfn12.step` | A DFN-12 package built as an **assembly** (body + a grid of repeated leads) | Assembly traversal, world transforms, multi-part scenes |
| `bspline-simple-keystone.step` | A part using B-spline (NURBS) curves/surfaces | Geometry/NURBS evaluation, round-trip of complex instances |
| `bspline-rational-mallory.step` | A part using **rational** B-spline geometry | Rational NURBS, lossless round-trip of unsupported-for-meshing geometry |

Every example accepts a path to your own `.step` file as its first command-line argument, e.g.:

```bash
dotnet run --project examples/04-RenderingRealistic -- "C:\path\to\your-part.step"
```

If you omit the argument, the example picks a sensible default from this folder.

> Note: tessellation and rendering currently mesh **analytic** faces (plane, cylinder, cone,
> sphere, torus). Faces on B-spline surfaces are skipped (and counted), so the two `bspline-*`
> models render sparsely — they are included mainly to demonstrate geometry evaluation and
> lossless round-tripping.
