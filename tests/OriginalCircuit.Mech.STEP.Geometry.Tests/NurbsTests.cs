using OriginalCircuit.Mech.STEP.Geometry;
using static OriginalCircuit.Mech.STEP.Geometry.Tests.MathTests;

namespace OriginalCircuit.Mech.STEP.Geometry.Tests;

public sealed class NurbsTests
{
    [Fact]
    public void Degree1_bspline_is_the_control_polyline()
    {
        // Linear B-spline through 3 points: evaluates to the polyline.
        Vec3[] cps = [new(0, 0, 0), new(2, 0, 0), new(2, 2, 0)];
        double[] knots = [0, 0, 1, 2, 2]; // degree 1, 3 control points
        var c = new NurbsCurve(1, cps, knots);

        AssertVec(new Vec3(0, 0, 0), c.Evaluate(0));
        AssertVec(new Vec3(1, 0, 0), c.Evaluate(0.5));
        AssertVec(new Vec3(2, 0, 0), c.Evaluate(1));
        AssertVec(new Vec3(2, 1, 0), c.Evaluate(1.5));
        AssertVec(new Vec3(2, 2, 0), c.Evaluate(2));
    }

    [Fact]
    public void Quadratic_bezier_matches_closed_form()
    {
        // Bezier (clamped knots) of degree 2.
        Vec3 p0 = new(0, 0, 0), p1 = new(1, 2, 0), p2 = new(2, 0, 0);
        double[] knots = [0, 0, 0, 1, 1, 1];
        var c = new NurbsCurve(2, [p0, p1, p2], knots);

        double t = 0.5;
        Vec3 expected = (p0 * 0.25) + (p1 * 0.5) + (p2 * 0.25); // (1-t)^2,2t(1-t),t^2 at t=.5
        AssertVec(expected, c.Evaluate(t));
    }

    [Fact]
    public void Rational_quadratic_bezier_reproduces_a_circular_arc()
    {
        // The classic rational quadratic Bezier for a 90° arc of the unit circle.
        Vec3[] cps = [new(1, 0, 0), new(1, 1, 0), new(0, 1, 0)];
        double w = System.Math.Sqrt(0.5);
        double[] weights = [1, w, 1];
        double[] knots = [0, 0, 0, 1, 1, 1];
        var c = new NurbsCurve(2, cps, knots, weights);

        // Endpoints on the circle.
        AssertVec(new Vec3(1, 0, 0), c.Evaluate(0));
        AssertVec(new Vec3(0, 1, 0), c.Evaluate(1));

        // Every sampled point lies on the unit circle, and the midpoint is at 45°.
        for (int i = 0; i <= 10; i++)
        {
            Vec3 p = c.Evaluate(i / 10.0);
            Assert.Equal(1.0, System.Math.Sqrt((p.X * p.X) + (p.Y * p.Y)), 6);
        }

        AssertVec(new Vec3(w, w, 0), c.Evaluate(0.5), 1e-9);
    }

    [Fact]
    public void Bilinear_bspline_surface_is_a_plane()
    {
        // Degree 1x1 surface over a flat square in the z=0 plane.
        Vec3[][] grid =
        [
            [new(0, 0, 0), new(0, 2, 0)],
            [new(2, 0, 0), new(2, 2, 0)],
        ];
        double[] knots = [0, 0, 1, 1];
        var s = new NurbsSurface(1, 1, grid, knots, knots);

        AssertVec(new Vec3(1, 1, 0), s.Evaluate(0.5, 0.5));
        AssertVec(new Vec3(2, 1, 0), s.Evaluate(1.0, 0.5));
        Vec3 n = s.Normal(0.5, 0.5);
        Assert.Equal(1.0, n.Length, 9);
        Assert.Equal(1.0, System.Math.Abs(n.Z), 6); // normal along Z
    }

    [Fact]
    public void Closed_flags_drive_per_direction_periodicity()
    {
        Vec3[][] grid =
        [
            [new(0, 0, 0), new(0, 2, 0)],
            [new(2, 0, 0), new(2, 2, 0)],
        ];
        double[] knots = [0, 0, 1, 1]; // domain [0, 1]

        var open = new NurbsSurface(1, 1, grid, knots, knots);
        Assert.False(open.IsPeriodicU(out _));
        Assert.False(open.IsPeriodicV(out _));

        // v_closed surfaces (e.g. a surface of revolution) are periodic in v over their v-domain.
        var vClosed = new NurbsSurface(1, 1, grid, knots, knots, uClosed: false, vClosed: true);
        Assert.False(vClosed.IsPeriodicU(out _));
        Assert.True(vClosed.IsPeriodicV(out double vPeriod));
        Assert.Equal(1.0, vPeriod, 9);

        var uClosed = new NurbsSurface(1, 1, grid, knots, knots, uClosed: true, vClosed: false);
        Assert.True(uClosed.IsPeriodicU(out double uPeriod));
        Assert.Equal(1.0, uPeriod, 9);
        Assert.False(uClosed.IsPeriodicV(out _));
    }

    [Fact]
    public void Surface_project_to_uv_round_trips()
    {
        // A gently curved bicubic-ish patch (degree 1x1 with a z bump via control points).
        Vec3[][] grid =
        [
            [new(0, 0, 0), new(0, 1, 0.2), new(0, 2, 0)],
            [new(1, 0, 0.3), new(1, 1, 1.0), new(1, 2, 0.3)],
            [new(2, 0, 0), new(2, 1, 0.2), new(2, 2, 0)],
        ];
        double[] knots = [0, 0, 0, 1, 1, 1];
        var s = new NurbsSurface(2, 2, grid, knots, knots);

        foreach (double u in new[] { 0.2, 0.5, 0.8 })
        {
            foreach (double v in new[] { 0.3, 0.6 })
            {
                Vec3 p = s.Evaluate(u, v);
                (double pu, double pv) = s.ProjectToUv(p);
                AssertVec(p, s.Evaluate(pu, pv), 1e-6); // inversion lands back on the same point
            }
        }
    }
}
