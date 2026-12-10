using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Modeling.Tests;

public class SweepTests
{
    private const double Rel = 1e-9;

    private static void AssertValid(Solid s)
    {
        ValidationReport r = s.Validate();
        Assert.True(r.IsValid, r.ToString());
    }

    private static void AssertClose(double expected, double actual, double rel = Rel) =>
        Assert.True(Math.Abs(expected - actual) <= rel * Math.Abs(expected), $"expected {expected}, got {actual}");

    [Fact]
    public void A_straight_sweep_is_a_prism()
    {
        PlanarPath path = PlanarPath.Begin(Workplane.XY, new Vec2(1, 2), Vec2.UnitX).Line(3);
        Solid s = Feature.Sweep(Profile.Rect(0.4, 0.2), path);
        AssertValid(s);
        AssertClose(0.4 * 0.2 * 3, s.MassProperties.Volume);

        // Section x is left of travel (+Y here), section y the plane normal (+Z).
        Box3 b = s.Bounds;
        Assert.True(b.Min.ApproximatelyEquals(new Vec3(1, 1.8, -0.1), 1e-12), b.Min.ToString());
        Assert.True(b.Max.ApproximatelyEquals(new Vec3(4, 2.2, 0.1), 1e-12), b.Max.ToString());
        Assert.Single(s.Faces, f => f.Lineage!.Role == FaceRole.StartCap);
        Assert.Equal(4, s.Faces.Count(f => f.Lineage!.Role == FaceRole.Swept));
    }

    [Theory]
    [InlineData(90)]
    [InlineData(-90)]
    [InlineData(270)]
    [InlineData(-200)]
    public void A_bend_obeys_pappus(double degrees)
    {
        // Section centroid at x = 0.1 (left of travel): it runs on radius R − 0.1 for a left turn
        // and R + 0.1 for a right turn.
        double radius = 1, turn = degrees * Math.PI / 180;
        Profile section = Profile.Rect(0.3, 0.2, new Vec2(0.1, 0));
        Solid s = Feature.Sweep(section, PlanarPath.Begin(Workplane.XY, Vec2.Zero, Vec2.UnitX).Arc(radius, Angle.Deg(degrees)));
        AssertValid(s);
        double centroidRadius = radius - (Math.Sign(turn) * 0.1);
        AssertClose(section.Area * centroidRadius * Math.Abs(turn), s.MassProperties.Volume);
    }

    [Fact]
    public void A_round_wire_bends_into_torus_faces()
    {
        PlanarPath path = PlanarPath.Begin(Workplane.XZ, Vec2.Zero, Vec2.UnitX).Line(1).Arc(0.5, Angle.Deg(90)).Line(1);
        Solid s = Feature.Sweep(Profile.Circle(0.1), path);
        AssertValid(s);
        AssertClose(Math.PI * 0.01 * path.Length, s.MassProperties.Volume);
        Assert.Equal(2, s.Faces.Count(f => f.Surface is TorusGeom));
        Assert.Equal(4, s.Faces.Count(f => f.Surface is CylinderGeom));
    }

    [Fact]
    public void A_gull_wing_lead_has_the_section_area_times_the_path_length()
    {
        // 0.4 wide × 0.15 thick lead leaving a body side at height 0.35, bending down to the
        // seating plane and out into a foot. Drawn in XZ, so the width runs along Y.
        double t = 0.15, w = 0.4, r = 0.1;
        PlanarPath path = PlanarPath.Begin(Workplane.XZ, new Vec2(0, 0.35), Vec2.UnitX)
            .Line(0.15).Arc(r + (t / 2), Angle.Deg(-70)).Line(0.12).Arc(r + (t / 2), Angle.Deg(70)).Line(0.3);
        Solid lead = Feature.Sweep(Profile.Rect(t, w), path, name: "lead");
        AssertValid(lead);
        AssertClose(t * w * path.Length, lead.MassProperties.Volume);
        Assert.All(lead.Faces, f => Assert.Equal("lead", f.Lineage!.Feature));

        // The foot ends level: its underside is the lowest point.
        Box3 b = lead.Bounds;
        Assert.Equal(-w / 2, b.Min.Y, 12);
        Assert.Equal(w / 2, b.Max.Y, 12);
        Assert.Equal(path.End.Y - (t / 2), b.Min.Z, 12);
    }

    [Fact]
    public void A_section_with_a_hole_sweeps_into_a_tube()
    {
        Profile ring = Profile.Circle(0.2).WithHole(Profile.Circle(0.1));
        PlanarPath path = PlanarPath.Begin(Workplane.XY, Vec2.Zero, Vec2.UnitY).Line(0.5).Arc(1, Angle.Deg(-60)).Line(0.5);
        Solid s = Feature.Sweep(ring, path);
        AssertValid(s);
        AssertClose(ring.Area * path.Length, s.MassProperties.Volume);
    }

    [Fact]
    public void A_path_back_to_its_start_sweeps_a_closed_ring()
    {
        // A turn of wire round a 1 × 0.6 former: four runs and four quarter bends, in the YZ plane,
        // its centreline (a, b) out from the middle.
        double d = 0.1, r = 0.15, a = 0.5 + (d / 2), b = 0.3 + (d / 2);
        PlanarPath loop = PlanarPath.Begin(Workplane.YZ, new Vec2(0, -b), Vec2.UnitX)
            .Line(a - r).Arc(r, Angle.Deg(90)).Line((2 * b) - (2 * r)).Arc(r, Angle.Deg(90)).Line((2 * a) - (2 * r)).Arc(r, Angle.Deg(90))
            .Line((2 * b) - (2 * r)).Arc(r, Angle.Deg(90)).Line(a - r);
        Solid s = Feature.Sweep(Profile.Circle(d / 2), loop, name: "turn");
        AssertValid(s);
        Assert.DoesNotContain(s.Faces, f => f.Lineage!.Role is FaceRole.StartCap or FaceRole.EndCap);
        AssertClose(Math.PI * (d / 2) * (d / 2) * loop.Length, s.MassProperties.Volume);
        Assert.True(s.Bounds.Max.ApproximatelyEquals(new Vec3(d / 2, a + (d / 2), b + (d / 2)), 1e-12), s.Bounds.Max.ToString());

        // A square section too, and a path that stops short stays open.
        AssertValid(Feature.Sweep(Profile.Rect(d, d), loop));
        PlanarPath open = PlanarPath.Begin(Workplane.YZ, Vec2.Zero, Vec2.UnitX).Arc(0.5, Angle.Deg(180)).Arc(0.5, Angle.Deg(170));
        Assert.Equal(2, Feature.Sweep(Profile.Circle(d / 2), open).Faces.Count(f => f.Lineage!.Role is FaceRole.StartCap or FaceRole.EndCap));
    }

    [Fact]
    public void Bends_tighter_than_the_section_are_refused()
    {
        PlanarPath tight = PlanarPath.Begin(Workplane.XY, Vec2.Zero, Vec2.UnitX).Arc(0.1, Angle.Deg(90));
        Assert.Throws<ModelingException>(() => Feature.Sweep(Profile.Rect(0.3, 0.3), tight));
        Assert.Throws<ArgumentException>(() => Feature.Sweep(Profile.Rect(0.3, 0.3), PlanarPath.Begin(Workplane.XY, Vec2.Zero, Vec2.UnitX)));
        Assert.Throws<ArgumentException>(() => PlanarPath.Begin(Workplane.XY, Vec2.Zero, Vec2.UnitX).Arc(1, Angle.Deg(0)));
    }
}
