# 08 · Geometry & NURBS evaluation

Evaluate the geometry kernel directly: analytic curves/surfaces and (rational) B-spline/NURBS —
both hand-built and pulled straight out of a STEP file.

## What it shows

- Building evaluators by hand: **`LineCurve`**, **`CircleCurve`**, **`PlaneSurface`**,
  **`CylinderSurface`**, and a clamped **`NurbsCurve`**; sampling points, tangents, and normals.
- The evaluator interfaces **`ICurveEvaluator`** (`Evaluate`, `Tangent`) and
  **`ISurfaceEvaluator`** (`Evaluate`, `Normal`, `ProjectToUv`, `IsPeriodicU`).
- The factories **`CurveEvaluators.Create(entity, model)`** and
  **`SurfaceEvaluators.Create(entity)`** that turn STEP curve/surface entities into evaluators
  (handling analytic and B-spline cases, including rational complex instances).
- **`Placements.ToFrame` / `ToMatrix`** — convert an `AXIS2_PLACEMENT_3D` to an orthonormal frame.

## Run it

```bash
dotnet run --project examples/08-GeometryAndNurbs
```

(No arguments — it reads the bundled BGA and B-spline samples.)

## How it works

The geometry kernel is pure, double-precision, and independent of how the entities were loaded:

```csharp
// Analytic, by hand:
var circle = new CircleCurve(new Frame(Vec3.Zero, Vec3.UnitX, Vec3.UnitY, Vec3.UnitZ), radius: 5);
Vec3 p = circle.Evaluate(Math.PI / 2);   // a quarter way around

// A clamped quadratic NURBS interpolates its end control points:
var n = new NurbsCurve(degree: 2,
    controlPoints: new[] { a, b, c, d },
    knots: new[] { 0.0, 0, 0, 0.5, 1, 1, 1 });
Vec3 mid = n.Evaluate((n.Domain.Min + n.Domain.Max) / 2);

// From a file:
StepModel model = StepModel.Load("part.step");
var cyl = model.OfType<CylindricalSurface>().First();
ISurfaceEvaluator s = SurfaceEvaluators.Create(cyl)!;
Vec3 normal = s.Normal(u: 0, v: 0);
```

These are the very evaluators the [topology](../../src/OriginalCircuit.Mech.STEP.Topology) and
[tessellation](../06-TessellationToObj) layers use to walk edges and triangulate faces.

## Next

- [06 · Tessellation → OBJ](../06-TessellationToObj) — evaluators put to work meshing a solid.
