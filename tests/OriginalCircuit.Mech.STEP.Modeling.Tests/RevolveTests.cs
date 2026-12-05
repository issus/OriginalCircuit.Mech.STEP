using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Modeling.Tests;

public class RevolveTests
{
    private const double Rel = 1e-9;

    private static readonly Vec2 YAxis = Vec2.UnitY;

    private static void AssertValid(Solid s)
    {
        ValidationReport r = s.Validate();
        Assert.True(r.IsValid, r.ToString());
    }

    private static void AssertClose(double expected, double actual, double rel = Rel) =>
        Assert.True(Math.Abs(expected - actual) <= rel * Math.Abs(expected), $"expected {expected}, got {actual}");

    [Fact]
    public void Rectangle_off_the_axis_makes_a_tube()
    {
        // ρ ∈ [1.5, 2.5], h ∈ [−1, 1] about the workplane Y axis.
        Solid s = Feature.Revolve(Profile.Rect(1, 2, new Vec2(2, 0)), Workplane.XY, Vec2.Zero, YAxis);
        AssertValid(s);
        AssertClose(Math.PI * ((2.5 * 2.5) - (1.5 * 1.5)) * 2, s.MassProperties.Volume);
        AssertClose((2 * Math.PI * (2.5 + 1.5) * 2) + (2 * Math.PI * ((2.5 * 2.5) - (1.5 * 1.5))), s.MassProperties.SurfaceArea);
        Assert.Equal(8, s.Faces.Count);
        Assert.All(s.Faces, f => Assert.Equal(FaceRole.Revolved, f.Lineage!.Role));
        Assert.Equal(4, s.Faces.Count(f => f.Surface is CylinderGeom));
        Assert.True(s.Bounds.Min.ApproximatelyEquals(new Vec3(-2.5, -1, -2.5), 1e-12), s.Bounds.Min.ToString());
    }

    [Fact]
    public void Rectangle_on_the_axis_makes_a_cylinder_with_pole_vertices()
    {
        Solid s = Feature.Revolve(Profile.Rect(1, 2, new Vec2(0.5, 0)), Workplane.XY, Vec2.Zero, YAxis);
        AssertValid(s);
        AssertClose(2 * Math.PI, s.MassProperties.Volume);
        AssertClose((2 * Math.PI * 2) + (2 * Math.PI), s.MassProperties.SurfaceArea);
        Assert.Equal(9, s.Faces.Count); // touching the axis: three 120° sectors of cylinder and two discs
        Assert.Equal(2, s.Vertices.Count(v => Math.Abs(v.Point.X) < 1e-12 && Math.Abs(v.Point.Z) < 1e-12));
    }

    [Fact]
    public void Semicircle_on_the_axis_makes_a_sphere()
    {
        Profile d = Profile.Begin(new Vec2(0, -1)).ArcTo(new Vec2(0, 1), Vec2.Zero).Close();
        Solid s = Feature.Revolve(d, Workplane.XY, Vec2.Zero, YAxis);
        AssertValid(s);
        AssertClose(4.0 / 3 * Math.PI, s.MassProperties.Volume);
        AssertClose(4 * Math.PI, s.MassProperties.SurfaceArea);
        Assert.Equal(3, s.Faces.Count);
        Assert.All(s.Faces, f => Assert.IsType<SphereGeom>(f.Surface));
    }

    [Fact]
    public void Circle_off_the_axis_makes_a_torus_by_pappus()
    {
        double big = 2, small = 0.5;
        Solid s = Feature.Revolve(Profile.Circle(small, new Vec2(big, 0)), Workplane.XY, Vec2.Zero, YAxis);
        AssertValid(s);
        AssertClose(2 * Math.PI * Math.PI * big * small * small, s.MassProperties.Volume);
        AssertClose(4 * Math.PI * Math.PI * big * small, s.MassProperties.SurfaceArea);
        Assert.Equal(4, s.Faces.Count);
    }

    [Fact]
    public void Triangle_on_the_axis_makes_a_cone_with_its_apex_on_the_axis()
    {
        Solid s = Feature.Revolve(Profile.Polygon([new(0, 0), new(1, 0), new(0, 2)]), Workplane.XY, Vec2.Zero, YAxis);
        AssertValid(s);
        AssertClose(Math.PI * 2 / 3, s.MassProperties.Volume);
        AssertClose(Math.PI + (Math.PI * Math.Sqrt(5)), s.MassProperties.SurfaceArea);
        Assert.Equal(3, s.Faces.Count(f => f.Surface is ConeGeom));
    }

    [Theory]
    [InlineData(90)]
    [InlineData(180)]
    [InlineData(270)]
    [InlineData(-120)]
    public void Partial_revolves_have_caps_and_pappus_volume(double degrees)
    {
        double big = 2, small = 0.5;
        Solid s = Feature.Revolve(Profile.Circle(small, new Vec2(big, 0)), Workplane.XY, Vec2.Zero, YAxis, Angle.Deg(degrees));
        AssertValid(s);
        double sweep = Math.Abs(degrees) * Math.PI / 180;
        AssertClose(sweep * big * Math.PI * small * small, s.MassProperties.Volume);
        Assert.Single(s.Faces, f => f.Lineage!.Role == FaceRole.StartCap);
        Assert.Single(s.Faces, f => f.Lineage!.Role == FaceRole.EndCap);

        // The start cap is the profile in place.
        Face start = s.Faces.Single(f => f.Lineage!.Role == FaceRole.StartCap);
        Assert.True(start.Surface.DistanceTo(new Vec3(big, 0, 0)) < 1e-12);
    }

    [Fact]
    public void Partial_revolve_of_a_profile_on_the_axis_shares_the_axis_edge_between_caps()
    {
        Solid s = Feature.Revolve(Profile.Rect(1, 2, new Vec2(0.5, 0)), Workplane.XY, Vec2.Zero, YAxis, Angle.Deg(90));
        AssertValid(s);
        AssertClose(2 * Math.PI / 4, s.MassProperties.Volume);
        AssertClose((2 * Math.PI * 2 / 4) + (2 * Math.PI / 4) + 4, s.MassProperties.SurfaceArea);
    }

    [Fact]
    public void A_profile_on_either_side_of_the_axis_revolves_the_same()
    {
        Solid right = Feature.Revolve(Profile.Rect(1, 2, new Vec2(2, 0)), Workplane.XY, Vec2.Zero, YAxis);
        Solid left = Feature.Revolve(Profile.Rect(1, 2, new Vec2(-2, 0)), Workplane.XY, Vec2.Zero, YAxis);
        AssertValid(left);
        AssertClose(right.MassProperties.Volume, left.MassProperties.Volume);
        Assert.True(left.Bounds.Min.ApproximatelyEquals(right.Bounds.Min, 1e-12));

        Solid leftQuarter = Feature.Revolve(Profile.Circle(0.5, new Vec2(-2, 0)), Workplane.XY, Vec2.Zero, YAxis, Angle.Deg(90));
        AssertValid(leftQuarter);
        AssertClose(Math.PI / 2 * 2 * Math.PI * 0.25, leftQuarter.MassProperties.Volume);
    }

    [Fact]
    public void A_ball_on_a_workplane_axis_is_a_truncated_sphere()
    {
        // A BGA ball: sphere of radius 0.25 centred 0.2 above the seating plane, cut flat at z = 0
        // (pad) and z = 0.4 (top). Profile in XZ, revolved about the workplane's Y (world Z).
        double r = 0.25, c = 0.2;
        double w0 = Math.Sqrt((r * r) - (c * c)), w1 = Math.Sqrt((r * r) - ((0.4 - c) * (0.4 - c)));
        Profile p = Profile.Begin(new Vec2(0, 0)).LineTo(new Vec2(w0, 0))
            .ArcTo(new Vec2(w1, 0.4), new Vec2(0, c)).LineTo(new Vec2(0, 0.4)).Close();
        Solid ball = Feature.Revolve(p, Workplane.XZ, Vec2.Zero, YAxis, name: "ball");
        AssertValid(ball);

        // Sphere segment between heights a and b from the centre: π(r²(b − a) − (b³ − a³)/3).
        double a = -c, b = 0.4 - c;
        AssertClose(Math.PI * ((r * r * (b - a)) - (((b * b * b) - (a * a * a)) / 3)), ball.MassProperties.Volume);
        Box3 box = ball.Bounds;
        Assert.True(box.Min.ApproximatelyEquals(new Vec3(-r, -r, 0), 1e-12), box.Min.ToString());
        Assert.True(box.Max.ApproximatelyEquals(new Vec3(r, r, 0.4), 1e-12), box.Max.ToString());
        Assert.All(ball.Faces, f => Assert.Equal("ball", f.Lineage!.Feature));
    }

    [Fact]
    public void Segment_names_flow_into_lineage()
    {
        Profile p = Profile.Rect(1, 2, new Vec2(2, 0)).Named("bore", (seg, _) => seg.Name == "-X");
        Solid s = Feature.Revolve(p, Workplane.XY, Vec2.Zero, YAxis);
        Assert.Equal(2, s.Faces.Count(f => f.Lineage!.Segment == "bore"));
        Assert.All(s.Faces.Where(f => f.Lineage!.Segment == "bore"), f => Assert.False(f.SameSense));
    }

    [Fact]
    public void Invalid_revolves_are_refused()
    {
        Assert.Throws<ModelingException>(() => Feature.Revolve(Profile.Rect(2, 2), Workplane.XY, Vec2.Zero, YAxis));
        Assert.Throws<ArgumentException>(() => Feature.Revolve(Profile.Rect(1, 1, new Vec2(2, 0)), Workplane.XY, Vec2.Zero, Vec2.Zero));
        Assert.Throws<ArgumentException>(() => Feature.Revolve(Profile.Rect(1, 1, new Vec2(2, 0)), Workplane.XY, Vec2.Zero, YAxis, Angle.Deg(400)));

        // An arc of radius 1 centred 0.5 from the axis would sweep a self-intersecting torus.
        Profile lens = Profile.Circle(1, new Vec2(0.5, 0)).Intersect(Profile.Rect(1, 4, new Vec2(1, 0)));
        Assert.Throws<UnsupportedGeometryException>(() => Feature.Revolve(lens, Workplane.XY, Vec2.Zero, YAxis));
    }
}
