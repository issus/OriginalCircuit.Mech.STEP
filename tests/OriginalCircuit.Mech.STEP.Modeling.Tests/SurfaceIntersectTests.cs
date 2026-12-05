using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling.Boolean;

namespace OriginalCircuit.Mech.STEP.Modeling.Tests;

public class SurfaceIntersectTests
{
    private const double Tol = 1e-6;

    private static Frame At(Vec3 origin, Vec3 axis) => Placements.BuildFrame(origin, axis, Vec3.UnitX);

    private static PlaneGeom Plane(Vec3 origin, Vec3 normal) => new(At(origin, normal.Normalized()));

    /// <summary>Intersects, and checks every curve lies on both surfaces along its length.</summary>
    private static SurfaceIntersection Check(SurfaceGeom a, SurfaceGeom b, double lineStart = -1.5)
    {
        SurfaceIntersection? r = SurfaceIntersect.Intersect(a, b, Tol);
        Assert.NotNull(r);
        foreach (CurveGeom c in r.Curves)
        {
            (double t0, double t1) = c.Period > 0 ? (0, 2 * Math.PI) : (c is LineGeom ? lineStart : -1.5, 1.5);
            for (int i = 0; i <= 40; i++)
            {
                Vec3 p = c.Evaluate(t0 + ((t1 - t0) * i / 40));
                Assert.True(a.DistanceTo(p) <= 1e-9 && b.DistanceTo(p) <= 1e-9, $"{c} at {p}: {a.DistanceTo(p)}, {b.DistanceTo(p)}");
            }
        }

        return r;
    }

    private static readonly CylinderGeom Cyl = new(At(Vec3.Zero, Vec3.UnitZ), 2);

    [Fact]
    public void Planes_cut_a_cylinder_in_circles_lines_and_ellipses()
    {
        Assert.IsType<CircleGeom>(Assert.Single(Check(Plane(new Vec3(0, 0, 3), Vec3.UnitZ), Cyl).Curves));
        Assert.All(Assert.IsType<List<CurveGeom>>(Check(Plane(new Vec3(1, 0, 0), Vec3.UnitX), Cyl).Curves), c => Assert.IsType<LineGeom>(c));
        Assert.Equal(2, Check(Plane(new Vec3(1, 0, 0), Vec3.UnitX), Cyl).Curves.Count);
        Assert.IsType<LineGeom>(Assert.Single(Check(Plane(new Vec3(2, 0, 0), Vec3.UnitX), Cyl).Curves)); // tangent
        Assert.Empty(Check(Plane(new Vec3(2.1, 0, 0), Vec3.UnitX), Cyl).Curves);
        var e = Assert.IsType<EllipseGeom>(Assert.Single(Check(Plane(new Vec3(0, 0, 1), new Vec3(1, 0, 1)), Cyl).Curves));
        Assert.Equal(2 * Math.Sqrt(2), e.SemiAxis1, 1e-12);
        Assert.Equal(2, e.SemiAxis2, 1e-12);
    }

    [Fact]
    public void Planes_cut_a_cone_in_every_conic()
    {
        // Radius 1 at z = 0, opening upwards at 30°: the apex is at z = −√3.
        var cone = new ConeGeom(At(Vec3.Zero, Vec3.UnitZ), 1, Angle.Deg(30).Radians);
        Assert.IsType<CircleGeom>(Assert.Single(Check(Plane(new Vec3(0, 0, 2), Vec3.UnitZ), cone).Curves));
        Assert.IsType<EllipseGeom>(Assert.Single(Check(Plane(new Vec3(0, 0, 1), new Vec3(0.2, 0, 1)), cone).Curves));
        Assert.IsType<HyperbolaGeom>(Assert.Single(Check(Plane(new Vec3(0.5, 0, 0), Vec3.UnitX), cone).Curves));

        // Parallel to a generator (60° from the axis): a parabola.
        Vec3 n = new Vec3(Math.Cos(Angle.Deg(30).Radians), 0, -Math.Sin(Angle.Deg(30).Radians));
        Assert.IsType<ParabolaGeom>(Assert.Single(Check(Plane(new Vec3(0, 0, 1), n), cone).Curves));

        // Through the apex, containing the axis: two generators (each on the cone's nappe from
        // the apex on; the half beyond is trimmed away by the faces).
        SurfaceIntersection lines = Check(Plane(new Vec3(0, 0, -Math.Sqrt(3)), Vec3.UnitY), cone, lineStart: 0);
        Assert.Equal(2, lines.Curves.Count);
        Assert.All(lines.Curves, c => Assert.IsType<LineGeom>(c));

        // A drafted wall (3°) cut parallel to its axis, as a flat on a moulded round body.
        var drafted = new ConeGeom(At(Vec3.Zero, Vec3.UnitZ), 2.4, -Angle.Deg(3).Radians);
        Assert.IsType<HyperbolaGeom>(Assert.Single(Check(Plane(new Vec3(0, -1.6, 0), -Vec3.UnitY), drafted).Curves));
    }

    [Fact]
    public void Planes_cut_spheres_and_tori_in_circles()
    {
        var sphere = new SphereGeom(At(new Vec3(1, 2, 3), Vec3.UnitZ), 2);
        var c = Assert.IsType<CircleGeom>(Assert.Single(Check(Plane(new Vec3(1, 2, 4), new Vec3(0, 0, 1)), sphere).Curves));
        Assert.Equal(Math.Sqrt(3), c.Radius, 1e-12);
        SurfaceIntersection touch = Check(Plane(new Vec3(1, 2, 5), Vec3.UnitZ), sphere);
        Assert.Empty(touch.Curves);
        Assert.True(Assert.Single(touch.Points).DistanceTo(new Vec3(1, 2, 5)) < 1e-12);

        var torus = new TorusGeom(At(Vec3.Zero, Vec3.UnitZ), 3, 1);
        Assert.Equal(2, Check(Plane(new Vec3(0, 0, 0.5), Vec3.UnitZ), torus).Curves.Count);
        Assert.Single(Check(Plane(new Vec3(0, 0, 1), Vec3.UnitZ), torus).Curves);
        Assert.Equal(2, Check(Plane(Vec3.Zero, Vec3.UnitY), torus).Curves.Count);
        Assert.Null(SurfaceIntersect.Intersect(Plane(new Vec3(0, 0, 0.2), new Vec3(0.3, 0, 1)), torus, Tol));
    }

    [Fact]
    public void Coaxial_surfaces_meet_in_circles_and_tangent_ones_once()
    {
        var sphere = new SphereGeom(At(new Vec3(0, 0, 5), Vec3.UnitZ), 2);
        Assert.Single(Check(Cyl, sphere).Curves); // the dome on a body of its own radius
        var small = new SphereGeom(At(new Vec3(0, 0, 5), Vec3.UnitZ), 3);
        Assert.Equal(2, Check(Cyl, small).Curves.Count);
        var cone = new ConeGeom(At(new Vec3(0, 0, 1), -Vec3.UnitZ), 2.5, Angle.Deg(20).Radians);
        var circle = Assert.IsType<CircleGeom>(Assert.Single(Check(Cyl, cone).Curves));
        Assert.Equal(2, circle.Radius, 1e-12);

        var other = new SphereGeom(At(new Vec3(3, 0, 5), Vec3.UnitZ), 2);
        Assert.Single(Check(sphere, other).Curves);
        var torus = new TorusGeom(At(new Vec3(0, 0, 2), Vec3.UnitZ), 2.5, 1);
        Assert.Equal(2, Check(Cyl, torus).Curves.Count);
    }

    [Fact]
    public void Cylinders_meet_in_lines_or_ellipses()
    {
        var parallel = new CylinderGeom(At(new Vec3(3, 0, 0), Vec3.UnitZ), 2);
        Assert.Equal(2, Check(Cyl, parallel).Curves.Count);
        var cross = new CylinderGeom(At(new Vec3(0, -5, 1), Vec3.UnitY), 2);
        SurfaceIntersection r = Check(Cyl, cross);
        Assert.Equal(2, r.Curves.Count);
        Assert.All(r.Curves, c => Assert.IsType<EllipseGeom>(c));
        Assert.Null(SurfaceIntersect.Intersect(Cyl, new CylinderGeom(At(new Vec3(0, -5, 1), Vec3.UnitY), 1), Tol));
    }

    [Fact]
    public void Same_surfaces_are_recognised()
    {
        Assert.True(SurfaceIntersect.SameSurface(Cyl, new CylinderGeom(At(new Vec3(0, 0, 7), -Vec3.UnitZ), 2), Tol));
        Assert.False(SurfaceIntersect.SameSurface(Cyl, new CylinderGeom(At(new Vec3(0.01, 0, 0), Vec3.UnitZ), 2), Tol));
        Assert.True(SurfaceIntersect.SameSurface(new SphereGeom(At(Vec3.Zero, Vec3.UnitZ), 1), new SphereGeom(At(Vec3.Zero, Vec3.UnitX), 1), Tol));
    }

    [Fact]
    public void Curves_cross_on_a_common_surface()
    {
        // On a cylinder: a generator and a cross-section circle; an ellipse and a circle.
        var line = new LineGeom(new Vec3(2, 0, -5), Vec3.UnitZ);
        var circle = new CircleGeom(At(new Vec3(0, 0, 1), Vec3.UnitZ), 2);
        Vec3 p = Assert.Single(CurveIntersect.Crossings(line, (double.NegativeInfinity, double.PositiveInfinity), circle, (0, 2 * Math.PI), Tol));
        Assert.True(p.DistanceTo(new Vec3(2, 0, 1)) < 1e-12);

        var ellipse = (EllipseGeom)SurfaceIntersect.Intersect(Plane(new Vec3(0, 0, 1), new Vec3(1, 0, 1)), Cyl, Tol)!.Curves[0];
        List<Vec3> both = CurveIntersect.Crossings(ellipse, (0, 2 * Math.PI), circle, (0, 2 * Math.PI), Tol);
        Assert.Equal(2, both.Count);
        Assert.All(both, q => Assert.True(Math.Abs(q.Z - 1) < 1e-9 && Math.Abs(q.X) < 1e-9));

        // Coplanar ellipse and circle, solved numerically.
        var flat = new EllipseGeom(At(Vec3.Zero, Vec3.UnitZ), 3, 1);
        var round = new CircleGeom(At(Vec3.Zero, Vec3.UnitZ), 2);
        List<Vec3> four = CurveIntersect.Crossings(flat, (0, 2 * Math.PI), round, (0, 2 * Math.PI), Tol);
        Assert.Equal(4, four.Count);
        Assert.All(four, q => Assert.True(Math.Abs(q.Length - 2) < 1e-9 && flat.DistanceTo(q) < 1e-9));

        // A hyperbola branch crossing a plane across its axis, at ±t.
        var h = new HyperbolaGeom(At(Vec3.Zero, Vec3.UnitZ), 1, 2);
        List<double>? ts = CurveIntersect.PlaneHits(h, new Vec3(2, 0, 0), Vec3.UnitX, Tol);
        Assert.Equal(2, ts!.Count);
        Assert.All(ts, t => Assert.Equal(2, h.Evaluate(t).X, 1e-12));
    }
}
