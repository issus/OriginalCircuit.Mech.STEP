// Geometry & NURBS evaluation
// ===========================
// The Geometry package is a small, double-precision kernel: vectors/matrices, analytic curve and
// surface evaluators (line, circle, plane, cylinder, cone, sphere, torus), and (rational)
// B-spline/NURBS evaluation. This example evaluates geometry two ways:
//
//   A. Build evaluators by hand and sample them.
//   B. Pull real curves/surfaces out of a STEP file and evaluate those.
//
//   OriginalCircuit.Mech.STEP.Geometry — Vec3, Frame, ICurveEvaluator, ISurfaceEvaluator,
//                                        CurveEvaluators, SurfaceEvaluators, NurbsCurve, Placements
//   OriginalCircuit.Mech.STEP.Schema   — StepModel and typed entities

using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Schema;
using Path = System.IO.Path;

string sampleDir = SampleModelsDir();

// ===========================================================================
// A. Analytic & NURBS evaluators built by hand
// ===========================================================================
Console.WriteLine("== A. Hand-built evaluators ==\n");

// A line: point + direction. Evaluate(t) = origin + direction * t.
var line = new LineCurve(origin: new Vec3(0, 0, 0), direction: new Vec3(1, 0, 0));
Console.WriteLine("LINE through origin along +X:");
foreach (double t in new[] { 0.0, 5.0, 10.0 })
{
    Console.WriteLine($"   t={t,4}: point {line.Evaluate(t)}  tangent {line.Tangent(t).Normalized()}");
}

// A circle: an orthonormal Frame (origin + X/Y/Z axes) and a radius. Evaluate(angle) walks the
// circle; the parameter is the angle in radians.
var circle = new CircleCurve(new Frame(Vec3.Zero, Vec3.UnitX, Vec3.UnitY, Vec3.UnitZ), radius: 5);
Console.WriteLine("\nCIRCLE radius 5 in the XY plane:");
foreach (double a in new[] { 0.0, Math.PI / 2, Math.PI })
{
    Console.WriteLine($"   angle={a:0.00}: point {circle.Evaluate(a)}");
}

// A plane surface: parameters (u, v) are coordinates in the frame; the normal is constant.
var plane = new PlaneSurface(new Frame(new Vec3(0, 0, 2), Vec3.UnitX, Vec3.UnitY, Vec3.UnitZ));
Console.WriteLine("\nPLANE at z=2:");
Console.WriteLine($"   (u=3, v=4): point {plane.Evaluate(3, 4)}  normal {plane.Normal(3, 4)}");

// A cylinder surface: parameter u is the angle around the axis, v is height along it; the normal
// points radially outward.
var cylinder = new CylinderSurface(new Frame(Vec3.Zero, Vec3.UnitX, Vec3.UnitY, Vec3.UnitZ), radius: 3);
Console.WriteLine("\nCYLINDER radius 3 about +Z:");
foreach (double u in new[] { 0.0, Math.PI / 2 })
{
    Console.WriteLine($"   (u={u:0.00}, v=4): point {cylinder.Evaluate(u, 4)}  normal {cylinder.Normal(u, 4)}");
}

// A NURBS curve: a clamped quadratic B-spline through four control points. Because the knot
// vector is clamped, the curve interpolates its first and last control points.
var nurbs = new NurbsCurve(
    degree: 2,
    controlPoints: new[] { new Vec3(0, 0, 0), new Vec3(2, 4, 0), new Vec3(6, 4, 0), new Vec3(8, 0, 0) },
    knots: new[] { 0.0, 0, 0, 0.5, 1, 1, 1 });
(double min, double max) = nurbs.Domain;
Console.WriteLine($"\nNURBS quadratic B-spline, domain [{min}, {max}]:");
for (int i = 0; i <= 4; i++)
{
    double t = min + ((max - min) * i / 4);
    Console.WriteLine($"   t={t:0.00}: point {nurbs.Evaluate(t)}");
}

// ===========================================================================
// B. Evaluate real geometry from a STEP file
// ===========================================================================
Console.WriteLine("\n\n== B. Geometry from a STEP file ==\n");

StepModel analytic = StepModel.Load(Path.Combine(sampleDir, "bga-micron-96ball.step"));

// CurveEvaluators.Create turns any supported curve entity (analytic or B-spline) into an
// ICurveEvaluator. Here we grab the first CIRCLE in the file.
if (analytic.OfType<Circle>().FirstOrDefault() is { } stepCircle &&
    CurveEvaluators.Create(stepCircle, analytic) is { } curveEval)
{
    Console.WriteLine($"First CIRCLE #{stepCircle.Id}, radius {stepCircle.Radius:0.###}:");
    Console.WriteLine($"   point at angle 0   : {curveEval.Evaluate(0)}");
    Console.WriteLine($"   point at angle π/2 : {curveEval.Evaluate(Math.PI / 2)}");
}

// SurfaceEvaluators.Create does the same for surfaces. Grab the first CYLINDRICAL_SURFACE.
if (analytic.OfType<CylindricalSurface>().FirstOrDefault() is { } stepCyl &&
    SurfaceEvaluators.Create(stepCyl) is { } surfEval)
{
    Console.WriteLine($"\nFirst CYLINDRICAL_SURFACE #{stepCyl.Id}, radius {stepCyl.Radius:0.###}:");
    Console.WriteLine($"   point  at (u=0, v=0): {surfEval.Evaluate(0, 0)}");
    Console.WriteLine($"   normal at (u=0, v=0): {surfEval.Normal(0, 0)}");
    Console.WriteLine($"   periodic in u       : {surfEval.IsPeriodicU(out double period)} (period {period:0.###})");
}

// Placements: convert an AXIS2_PLACEMENT_3D to an orthonormal Frame / Matrix4.
if (analytic.OfType<Axis2Placement3d>().FirstOrDefault() is { } placement)
{
    Frame frame = Placements.ToFrame(placement);
    Console.WriteLine($"\nFirst AXIS2_PLACEMENT_3D #{placement.Id} as a frame:");
    Console.WriteLine($"   origin {frame.Origin}");
    Console.WriteLine($"   X {frame.X}   Y {frame.Y}   Z {frame.Z}");
}

// Finally, find a real B-spline curve in the NURBS sample and evaluate it.
StepModel nurbsModel = StepModel.Load(Path.Combine(sampleDir, "bspline-simple-keystone.step"));
ICurveEvaluator? fileNurbs = null;
foreach (StepInstance inst in nurbsModel.Instances)
{
    if (CurveEvaluators.Create(inst, nurbsModel) is NurbsCurve nc)
    {
        fileNurbs = nc;
        Console.WriteLine($"\nReal B-spline curve #{inst.Id} from bspline-simple-keystone.step:");
        (double lo, double hi) = nc.Domain;
        Console.WriteLine($"   domain [{lo:0.###}, {hi:0.###}]");
        Console.WriteLine($"   start {nc.Evaluate(lo)}");
        Console.WriteLine($"   mid   {nc.Evaluate((lo + hi) / 2)}");
        Console.WriteLine($"   end   {nc.Evaluate(hi)}");
        break;
    }
}

if (fileNurbs is null)
{
    Console.WriteLine("\n(No standalone B-spline curve instance found to evaluate.)");
}

Console.WriteLine("\nDone.");

static string SampleModelsDir()
{
    for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
    {
        string candidate = Path.Combine(dir.FullName, "SampleModels");
        if (Directory.Exists(candidate) && Directory.GetFiles(candidate, "*.step").Length > 0)
        {
            return candidate;
        }
    }

    throw new DirectoryNotFoundException(
        "Could not find the examples/SampleModels folder.");
}
