using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Modeling.Tests;

/// <summary>Booleans with cylinders, cones and spheres, checked against closed-form volumes.</summary>
public class CurvedBooleanTests
{
    private static Solid Box(double x0, double y0, double z0, double x1, double y1, double z1) =>
        Primitives.Box(new Vec3(x0, y0, z0), new Vec3(x1, y1, z1));

    private static Solid Cylinder(double r, double h, Vec3? at = null, Vec3? axis = null) =>
        Primitives.Cylinder(r, h, Placements.BuildFrame(at ?? Vec3.Zero, axis ?? Vec3.UnitZ, Vec3.UnitX));

    /// <summary>A whole sphere: a half-disc revolved about Z (three lunes).</summary>
    internal static Solid Sphere(double r, Vec3 centre) =>
        Feature.Revolve(Profile.Begin(new Vec2(0, -r)).ArcTo(new Vec2(0, r), Vec2.Zero, name: "ball").Close("axis"),
            Workplane.XZ, Vec2.Zero, Vec2.UnitY, name: "sphere").Translated(centre);

    private static Solid Valid(Solid s)
    {
        ValidationReport r = s.Validate();
        Assert.True(r.IsValid, r.ToString());
        return s;
    }

    /// <summary>The area of the part of a disc of radius r beyond a chord at distance d from the centre.</summary>
    private static double Cap(double r, double d) => (r * r * Math.Acos(d / r)) - (d * Math.Sqrt((r * r) - (d * d)));

    [Fact]
    public void A_box_cuts_a_cylinder_along_lines_and_circles()
    {
        // Cylinder r = 1 along Z (z 0..3); the box takes x ≥ −0.5 between z = 1 and 2.
        Solid cyl = Cylinder(1, 3), box = Box(-0.5, -2, 1, 2, 2, 2);
        double cylV = Math.PI * 3, inter = Math.PI - Cap(1, 0.5);
        Assert.Equal(inter, Valid(cyl.Intersect(box)).MassProperties.Volume, 1e-9);
        Assert.Equal(cylV - inter, Valid(cyl.Subtract(box)).MassProperties.Volume, 1e-9);
        Assert.Equal(cylV + (2.5 * 4) - inter, Valid(cyl.Union(box)).MassProperties.Volume, 1e-9);
    }

    [Fact]
    public void A_plane_cut_parallel_to_the_axis_leaves_a_flat()
    {
        Solid flat = Valid(Cylinder(2.4, 5).CutPlane(new Vec3(0, -1.6, 0), -Vec3.UnitY, "flat"));
        Assert.Equal((Math.PI * 2.4 * 2.4 - Cap(2.4, 1.6)) * 5, flat.MassProperties.Volume, 1e-9);
        Assert.Single(Faces.Of("flat").Select(flat));
    }

    [Fact]
    public void An_oblique_plane_cuts_a_cylinder_in_an_ellipse()
    {
        // Slicing at 45° through the middle: by symmetry the two halves are equal.
        Solid cut = Valid(Cylinder(1, 4).CutPlane(new Vec3(0, 0, 2), new Vec3(1, 0, 1)));
        Assert.Equal(2 * Math.PI, cut.MassProperties.Volume, 1e-9);
        Assert.Contains(cut.Edges, e => e.Curve is EllipseGeom);
    }

    [Fact]
    public void A_dome_on_a_body_of_its_own_radius_meets_it_tangentially()
    {
        Solid body = Cylinder(2.5, 6), dome = Sphere(2.5, new Vec3(0, 0, 6));
        Solid led = Valid(body.Union(dome));
        Assert.Equal((Math.PI * 2.5 * 2.5 * 6) + (2.0 / 3 * Math.PI * Math.Pow(2.5, 3)), led.MassProperties.Volume, 1e-8);
        Assert.Equal(6 + 2.5, led.Bounds.Max.Z, 1e-9);
    }

    [Fact]
    public void A_sphere_cut_through_its_centre_is_a_hemisphere()
    {
        Solid ball = Sphere(1.5, new Vec3(0.3, -0.2, 1));
        Solid half = Valid(ball.Subtract(Box(-3, -3, 1, 3, 3, 4)));
        Assert.Equal(2.0 / 3 * Math.PI * Math.Pow(1.5, 3), half.MassProperties.Volume, 1e-8);

        // A cap: height h of a sphere of radius R has V = πh²(3R − h)/3.
        Solid cap = Valid(ball.Intersect(Box(-3, -3, 2, 3, 3, 4)));
        double h = 0.5;
        Assert.Equal(Math.PI * h * h * ((3 * 1.5) - h) / 3, cap.MassProperties.Volume, 1e-8);
    }

    [Fact]
    public void Parallel_cylinders_overlap_in_a_lens()
    {
        Solid a = Cylinder(1, 2), b = Cylinder(1, 2, new Vec3(1, 0, 0));
        double lens = 2 * Cap(1, 0.5);
        Assert.Equal(lens * 2, Valid(a.Intersect(b)).MassProperties.Volume, 1e-9);
        Assert.Equal(((2 * Math.PI) - lens) * 2, Valid(a.Union(b)).MassProperties.Volume, 1e-9);
    }

    [Fact]
    public void A_pin_fills_a_hole_of_its_own_radius()
    {
        Solid plate = Box(-2, -2, 0, 2, 2, 1).Subtract(Cylinder(0.5, 3, new Vec3(0, 0, -1)));
        Valid(plate);
        Assert.Equal(16 - (Math.PI * 0.25), plate.MassProperties.Volume, 1e-9);
        Solid filled = Valid(plate.Union(Cylinder(0.5, 2, new Vec3(0, 0, 0.5))));
        Assert.Equal(16 + (Math.PI * 0.25 * 1), filled.MassProperties.Volume, 1e-9);
    }

    [Fact]
    public void Equal_cylinders_crossing_at_right_angles_make_a_bicylinder()
    {
        // The Steinmetz solid: V = 16R³/3.
        Solid a = Cylinder(1, 6, new Vec3(0, 0, -3)), b = Cylinder(1, 6, new Vec3(0, -3, 0), Vec3.UnitY);
        Assert.Equal(16.0 / 3, Valid(a.Intersect(b)).MassProperties.Volume, 1e-8);
    }

    [Fact]
    public void A_drafted_round_body_takes_a_flat()
    {
        // 3° draft both ways from a parting line: two cones, each cut in a hyperbola.
        Solid body = Feature.Extrude(Profile.Circle(2.4), Workplane.XY, 5, new ExtrudeOptions(Draft: Angle.Deg(3), NeutralOffset: 2.5));
        Solid cut = Valid(body.CutPlane(new Vec3(0, -1.6, 0), -Vec3.UnitY, "flat"));
        Solid rest = Valid(body.Intersect(Box(-3, -3, -1, 3, -1.6, 6)));
        Assert.Equal(body.MassProperties.Volume, cut.MassProperties.Volume + rest.MassProperties.Volume, 1e-9);
        Assert.Contains(cut.Edges, e => e.Curve is HyperbolaGeom);
    }

    [Fact]
    public void Overlapping_spheres_unite_and_intersect_in_a_lens()
    {
        // The lens of two spheres of radius R with centres d apart: V = π(4R + d)(2R − d)²/12.
        const double r = 1, d = 1.2;
        Solid a = Sphere(r, Vec3.Zero), b = Sphere(r, new Vec3(d, 0, 0));
        double ball = 4.0 / 3 * Math.PI, lens = Math.PI * ((4 * r) + d) * Math.Pow((2 * r) - d, 2) / 12;
        Assert.Equal(lens, Valid(a.Intersect(b)).MassProperties.Volume, 1e-8);
        Assert.Equal((2 * ball) - lens, Valid(a.Union(b)).MassProperties.Volume, 1e-8);
    }

    [Fact]
    public void A_pointed_cone_halved_through_its_apex()
    {
        Solid cone = Feature.Revolve(Profile.Polygon([Vec2.Zero, new Vec2(1, 0), new Vec2(0, 2)]), Workplane.XZ, Vec2.Zero, Vec2.UnitY, name: "cone");
        Solid half = Valid(cone.CutPlane(Vec3.Zero, Vec3.UnitY));
        Assert.Equal(Math.PI * 2 / 3 / 2, half.MassProperties.Volume, 1e-9);
    }

    [Fact]
    public void A_pocket_inside_a_filleted_top_keeps_clear_of_the_corner_rounds()
    {
        Solid block = Feature.Extrude(Profile.RoundedRect(4, 3, 0.5), Workplane.XY, 1, new ExtrudeOptions(EndEdges: EdgeTreatment.Fillet(0.2), Name: "body"));
        Solid pocket = Valid(block.Cut(Profile.Rect(2, 1), Workplane.XY.Offset(1), 0.3));
        Assert.Equal(block.MassProperties.Volume - 0.6, pocket.MassProperties.Volume, 1e-9);
    }

    [Fact]
    public void A_half_buried_cylinder_and_one_resting_on_a_box()
    {
        Solid box = Box(-2, -2, 0, 2, 2, 1);
        Solid buried = Valid(box.Union(Cylinder(0.5, 3, new Vec3(-1.5, 0, 1), Vec3.UnitX)));
        Assert.Equal(16 + (Math.PI * 0.25 * 3 / 2), buried.MassProperties.Volume, 1e-9);

        // Resting on the top: the two touch along a line only, so they stay two pieces.
        IReadOnlyList<Solid> resting = Booleans.Union(box, Cylinder(0.5, 3, new Vec3(-1.5, 0, 1.5), Vec3.UnitX));
        Assert.Equal(2, resting.Count);
        Assert.Equal(16 + (Math.PI * 0.25 * 3), resting.Sum(s => Valid(s).MassProperties.Volume), 1e-9);
    }

    [Fact]
    public void A_dimple_beside_a_rounded_edge_is_a_spherical_cap()
    {
        // The dimple's rim comes within 0.01 of the fillet: the fillet (a cylinder) and the
        // dimple (a sphere) are no supported pair, but the fillet lies wholly outside the ball.
        Solid block = Feature.Extrude(Profile.Rect(4, 3), Workplane.XY, 1, new ExtrudeOptions(EndEdges: EdgeTreatment.Fillet(0.2), Name: "body"));
        Solid dimpled = Valid(block.Dimple(Workplane.XY.Offset(1).MovedTo(new Vec2(-1.29, 0)), 1.0, 0.06, "pin1"));

        // A cap of rim radius a and depth d: V = πd(3a² + d²)/6.
        Assert.Equal(block.MassProperties.Volume - (Math.PI * 0.06 * ((3 * 0.25) + 0.0036) / 6), dimpled.MassProperties.Volume, 1e-9);
        Assert.IsType<SphereGeom>(Faces.Of("pin1").Role(FaceRole.Floor).AtLeast(1).Select(dimpled)[0].Surface);
        Assert.Throws<ArgumentOutOfRangeException>(() => block.Dimple(Workplane.XY.Offset(1), 1.0, 0.5));
    }

    [Fact]
    public void Unequal_crossing_cylinders_are_reported_as_unsupported()
    {
        Solid a = Cylinder(1, 6, new Vec3(0, 0, -3)), b = Cylinder(0.5, 6, new Vec3(0, -3, 0), Vec3.UnitY);
        UnsupportedGeometryException e = Assert.Throws<UnsupportedGeometryException>(() => a.Subtract(b));
        Assert.Contains("cylinder", e.Message, StringComparison.Ordinal);
    }
}
