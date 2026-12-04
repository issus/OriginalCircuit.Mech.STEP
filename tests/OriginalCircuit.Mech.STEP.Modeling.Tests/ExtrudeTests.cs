using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Modeling.Tests;

public class ExtrudeTests
{
    private const double Rel = 1e-9;

    /// <summary>
    /// The volume of a drafted extrusion between heights z0 and z0 + h (measured from the neutral
    /// plane) with draft tan t: ∫ A(|z|·t) dz over the exact offset section areas. The integrand is
    /// smooth (quadratic for lines and tangent arcs), so 24-point Gauss–Legendre is exact to
    /// rounding.
    /// </summary>
    private static double DraftedVolume(Profile p, double h, double t, double z0 = 0)
    {
        (double[] nodes, double[] weights) = Analysis.GaussLegendre.Rule(24);
        double sum = 0;
        for (int i = 0; i < nodes.Length; i++)
        {
            double z = z0 + (h / 2 * (1 + nodes[i]));
            sum += weights[i] * p.Offset(-Math.Abs(z) * t).Area;
        }

        return sum * h / 2;
    }

    private static void AssertValid(Solid s)
    {
        ValidationReport r = s.Validate();
        Assert.True(r.IsValid, r.ToString());
    }

    [Fact]
    public void Straight_extrusion_of_a_rectangle_is_a_box()
    {
        Solid s = Feature.Extrude(Profile.Rect(3.5, 2.8), Workplane.XY, 0.7, new ExtrudeOptions(Name: "body"));
        AssertValid(s);
        Assert.Equal(3.5 * 2.8 * 0.7, s.MassProperties.Volume, 1e-12);
        Assert.Equal(6, s.Faces.Count);
        Assert.Equal(new Vec3(3.5, 2.8, 0.7), s.Bounds.Size);
        Assert.Single(s.Faces, f => f.Lineage == new Lineage("body", FaceRole.EndCap));
        Assert.Single(s.Faces, f => f.Lineage is { Role: FaceRole.Side, Segment: "+X" });
    }

    [Fact]
    public void Drafted_rectangle_is_a_frustum_with_exact_volume_and_bounds()
    {
        double w = 3.5, d = 2.8, h = 0.7, t = Math.Tan(Angle.Deg(5).Radians);
        Solid s = Feature.Extrude(Profile.Rect(w, d), Workplane.XY, h, new ExtrudeOptions(Draft: Angle.Deg(5)));
        AssertValid(s);
        double expected = (w * d * h) - ((w + d) * t * h * h) + (4.0 / 3 * t * t * h * h * h);
        Assert.Equal(expected, s.MassProperties.Volume, expected * Rel);
        Assert.Equal(new Vec3(w, d, h), s.Bounds.Size); // the base is the widest section
    }

    [Fact]
    public void Drafted_circle_is_a_cone_frustum()
    {
        double r = 1.2, h = 2, t = Math.Tan(Angle.Deg(4).Radians);
        Solid s = Feature.Extrude(Profile.Circle(r), Workplane.XY, h, new ExtrudeOptions(Draft: Angle.Deg(4)));
        AssertValid(s);
        Assert.Equal(Math.PI * h * ((r * r) - (r * t * h) + (t * t * h * h / 3)), s.MassProperties.Volume, 1e-10);
        Assert.Contains(s.Faces, f => f.Surface is ConeGeom);
    }

    [Fact]
    public void Drafted_rounded_rectangle_matches_simpson_volume()
    {
        Profile p = Profile.RoundedRect(3.5, 2.8, 0.4);
        Solid s = Feature.Extrude(p, Workplane.XY, 0.7, new ExtrudeOptions(Draft: Angle.Deg(3)));
        AssertValid(s);
        Assert.Equal(DraftedVolume(p, 0.7, Math.Tan(Angle.Deg(3).Radians)), s.MassProperties.Volume, 1e-10);
        Assert.Equal(4, s.Faces.Count(f => f.Surface is ConeGeom));
    }

    [Fact]
    public void Parting_line_drafts_both_ways_from_the_neutral_plane()
    {
        Profile p = Profile.RoundedRect(3, 2, 0.3);
        double t = Math.Tan(Angle.Deg(5).Radians);
        Solid s = Feature.Extrude(p, Workplane.XY, 1, new ExtrudeOptions(Draft: Angle.Deg(5), NeutralOffset: 0.4));
        AssertValid(s);
        double expected = DraftedVolume(p, 0.4, t, -0.4) + DraftedVolume(p, 0.6, t);
        Assert.Equal(expected, s.MassProperties.Volume, 1e-10);
        Assert.Equal(16, s.Faces.Count(f => f.Lineage?.Role == FaceRole.Side));
        Assert.Equal(3, s.Bounds.Size.X, 1e-12); // widest at the parting line
    }

    [Fact]
    public void Drafted_line_arc_corners_meet_in_parabolas()
    {
        // A "D": the line and the half circle meet at sharp corners.
        Profile d = Profile.Begin(new Vec2(0, -1)).ArcTo(new Vec2(0, 1), Vec2.Zero).Close();
        Solid s = Feature.Extrude(d, Workplane.XY, 0.8, new ExtrudeOptions(Draft: Angle.Deg(6)));
        AssertValid(s);
        Assert.Equal(2, s.Edges.Count(e => e.Curve is ParabolaGeom));
        Assert.Equal(DraftedVolume(d, 0.8, Math.Tan(Angle.Deg(6).Radians)), s.MassProperties.Volume, 1e-10);
    }

    [Fact]
    public void Drafted_arc_arc_and_concave_corners_meet_in_exact_conics()
    {
        double t = Math.Tan(Angle.Deg(5).Radians);
        Profile lens = Profile.Circle(1, new Vec2(-0.5, 0)).Intersect(Profile.Circle(1, new Vec2(0.5, 0)));
        Solid a = Feature.Extrude(lens, Workplane.XY, 0.5, new ExtrudeOptions(Draft: Angle.Deg(5)));
        AssertValid(a);
        Assert.Equal(DraftedVolume(lens, 0.5, t), a.MassProperties.Volume, 1e-10);

        Profile notched = Profile.Rect(3, 2).Subtract(Profile.Circle(0.5, new Vec2(1.5, 0)));
        Solid b = Feature.Extrude(notched, Workplane.XY, 1, new ExtrudeOptions(Draft: Angle.Deg(5)));
        AssertValid(b);
        Assert.Equal(DraftedVolume(notched, 1, t), b.MassProperties.Volume, 1e-10);
        Assert.Contains(b.Edges, e => e.Curve is HyperbolaGeom or ParabolaGeom or EllipseGeom);
    }

    [Fact]
    public void Profiles_with_holes_extrude_into_tubes()
    {
        Profile ring = Profile.Rect(4, 4).WithHole(Profile.Circle(1));
        Solid s = Feature.Extrude(ring, Workplane.XY, 1, new ExtrudeOptions(Draft: Angle.Deg(2)));
        AssertValid(s);
        Assert.Equal(DraftedVolume(ring, 1, Math.Tan(Angle.Deg(2).Radians)), s.MassProperties.Volume, 1e-10);
        Assert.Equal(2, s.Faces.Single(f => f.Lineage?.Role == FaceRole.EndCap).Loops.Count);
    }

    [Fact]
    public void Top_fillet_on_a_box_removes_the_pappus_volume()
    {
        double w = 3, d = 2, h = 1, r = 0.25;
        Solid s = Feature.Extrude(Profile.Rect(w, d), Workplane.XY, h, new ExtrudeOptions(EndEdges: EdgeTreatment.Fillet(r)));
        AssertValid(s);

        // The removed spandrel (area (1 − π/4)r², centroid c from each wall) swept along a mitred
        // path: Pappus with the centroid path's perimeter.
        double area = (1 - (Math.PI / 4)) * r * r;
        double c = r * (10 - (3 * Math.PI)) / (3 * (4 - Math.PI));
        double expected = (w * d * h) - (area * ((2 * (w + d)) - (8 * c)));
        Assert.Equal(expected, s.MassProperties.Volume, 1e-10);
        Assert.Equal(4, s.Faces.Count(f => f.Surface is CylinderGeom));
        Assert.Equal(4, s.Edges.Count(e => e.Curve is EllipseGeom)); // mitred corners
        Assert.Equal(new Vec3(w, d, h), s.Bounds.Size);
    }

    [Fact]
    public void Top_chamfer_on_a_box_removes_a_mitred_triangle()
    {
        double w = 3, d = 2, h = 1, c = 0.2;
        Solid s = Feature.Extrude(Profile.Rect(w, d), Workplane.XY, h, new ExtrudeOptions(EndEdges: EdgeTreatment.Chamfer(c)));
        AssertValid(s);
        double expected = (w * d * h) - (c * c / 2 * ((2 * (w + d)) - (8 * c / 3)));
        Assert.Equal(expected, s.MassProperties.Volume, 1e-10);
    }

    [Fact]
    public void Rounded_rectangle_fillets_use_cylinders_and_tori()
    {
        double w = 3, d = 2, h = 1, R = 0.5, r = 0.2;
        Solid s = Feature.Extrude(Profile.RoundedRect(w, d, R), Workplane.XY, h,
            new ExtrudeOptions(StartEdges: EdgeTreatment.Fillet(r), EndEdges: EdgeTreatment.Fillet(r)));
        AssertValid(s);
        Assert.Equal(8, s.Faces.Count(f => f.Surface is TorusGeom));

        // Pappus at both caps: straight runs plus quarter turns at radius R − c about the corners.
        double area = (1 - (Math.PI / 4)) * r * r;
        double c = r * (10 - (3 * Math.PI)) / (3 * (4 - Math.PI));
        double path = (2 * (w - (2 * R))) + (2 * (d - (2 * R))) + (2 * Math.PI * (R - c));
        double expected = (Profile.RoundedRect(w, d, R).Area * h) - (2 * area * path);
        Assert.Equal(expected, s.MassProperties.Volume, 1e-10);
    }

    [Fact]
    public void Drafted_body_with_filleted_top_is_valid_and_keeps_its_envelope()
    {
        // The 2835 LED housing: 3.5 × 2.8 × 0.7, 0.4 corner radius, 5° draft, 0.1 top round.
        Solid s = Feature.Extrude(Profile.RoundedRect(3.5, 2.8, 0.4), Workplane.XY, 0.7,
            new ExtrudeOptions(Draft: Angle.Deg(5), EndEdges: EdgeTreatment.Fillet(0.1), Name: "housing"));
        AssertValid(s);
        Box3 b = s.Bounds;
        Assert.True(b.Min.ApproximatelyEquals(new Vec3(-1.75, -1.4, 0), 1e-12), b.Min.ToString());
        Assert.Equal(0.7, b.Max.Z, 1e-12);
        Assert.Equal(4, s.Faces.Count(f => f.Surface is TorusGeom));
        Assert.Equal(4, s.Faces.Count(f => f.Surface is ConeGeom));
        Assert.True(s.MassProperties.Volume < 3.5 * 2.8 * 0.7);
    }

    [Fact]
    public void Negative_distance_extrudes_below_the_plane()
    {
        Solid s = Feature.Extrude(Profile.Rect(2, 1, new Vec2(1, 0)), Workplane.XY, -0.5, new ExtrudeOptions(Draft: Angle.Deg(10)));
        AssertValid(s);
        Assert.Equal(new Vec3(0, -0.5, -0.5), s.Bounds.Min);
        Assert.Equal(new Vec3(2, 0.5, 0), s.Bounds.Max);
    }

    [Fact]
    public void Extrusion_on_a_rotated_workplane_is_placed_by_its_frame()
    {
        Solid s = Feature.Extrude(Profile.Circle(0.5), Workplane.YZ.Offset(1), 2);
        AssertValid(s);
        Assert.True(s.Bounds.Min.ApproximatelyEquals(new Vec3(1, -0.5, -0.5), 1e-12));
        Assert.True(s.Bounds.Max.ApproximatelyEquals(new Vec3(3, 0.5, 0.5), 1e-12));
    }

    [Fact]
    public void Impossible_and_unsupported_requests_are_refused()
    {
        // Draft that collapses the top.
        Assert.Throws<ModelingException>(() => Feature.Extrude(Profile.Rect(1, 1), Workplane.XY, 5, new ExtrudeOptions(Draft: Angle.Deg(10))));

        // Treatments taller than the body.
        Assert.Throws<ModelingException>(() => Feature.Extrude(Profile.Rect(4, 4), Workplane.XY, 0.3,
            new ExtrudeOptions(StartEdges: EdgeTreatment.Fillet(0.2), EndEdges: EdgeTreatment.Fillet(0.2))));

        // A cap fillet turning a sharp line/arc corner is a quartic: refused, not approximated.
        Profile d = Profile.Begin(new Vec2(0, -1)).ArcTo(new Vec2(0, 1), Vec2.Zero).Close();
        Assert.Throws<UnsupportedGeometryException>(() => Feature.Extrude(d, Workplane.XY, 1, new ExtrudeOptions(EndEdges: EdgeTreatment.Fillet(0.1))));

        // A fillet as large as the corner radius collapses the corner.
        Assert.ThrowsAny<ModelingException>(() => Feature.Extrude(Profile.RoundedRect(3, 2, 0.2), Workplane.XY, 1,
            new ExtrudeOptions(EndEdges: EdgeTreatment.Fillet(0.2))));
    }
}
