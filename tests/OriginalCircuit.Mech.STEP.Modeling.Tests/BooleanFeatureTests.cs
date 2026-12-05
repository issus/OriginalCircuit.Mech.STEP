using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Modeling.Tests;

public class BooleanFeatureTests
{
    private static readonly Appearance Red = Appearance.FromHex("#C62828", "red");
    private static readonly Appearance White = Appearance.FromHex("#F4F4F0", "white");

    private static void AssertValid(Solid s)
    {
        ValidationReport r = s.Validate();
        Assert.True(r.IsValid, r.ToString());
    }

    private static Solid Block() => Feature.Extrude(Profile.Rect(4, 3), Workplane.XY, 1, new ExtrudeOptions(Name: "body"));

    [Fact]
    public void A_pocket_has_walls_and_a_floor_in_the_body_colour()
    {
        Solid body = Block().WithAppearance(White);
        Solid cut = body.Cut(Profile.Rect(2, 1), Workplane.XY.Offset(1), 0.4, new ExtrudeOptions(Name: "cup"));
        AssertValid(cut);
        Assert.Equal(12 - 0.8, cut.MassProperties.Volume, 1e-12);
        Assert.Equal(4, Faces.Of("cup").Role(FaceRole.Wall).Exactly(4).Select(cut).Count);
        Face floor = Faces.Of("cup").Role(FaceRole.Floor).Single().Select(cut)[0];
        Assert.Null(floor.Appearance);
        Assert.Equal(White, cut.EffectiveAppearance(floor));

        // The top keeps its lineage and now has the pocket as a hole.
        Face top = Faces.Of("body").Role(FaceRole.EndCap).Single().Select(cut)[0];
        Assert.Equal(2, top.Loops.Count);
    }

    [Fact]
    public void A_drafted_pocket_narrows_to_its_floor()
    {
        Solid cut = Block().Cut(Profile.Rect(2, 1), Workplane.XY.Offset(1), 0.4, new ExtrudeOptions(Draft: Angle.Deg(10), Name: "cup"));
        AssertValid(cut);

        // The opening is 2 × 1; the floor shrinks by 0.4·tan 10° on every side. A solid with two
        // parallel rectangular ends is a prismatoid: V = h/6·(A₀ + 4M + A₁), M the mid-section.
        double d = 0.4 * Math.Tan(Angle.Deg(10).Radians);
        double a0 = 2, b0 = 1, a1 = 2 - (2 * d), b1 = 1 - (2 * d);
        double prismatoid = 0.4 / 6 * ((a0 * b0) + (4 * ((a0 + a1) / 2) * ((b0 + b1) / 2)) + (a1 * b1));
        Assert.Equal(12 - prismatoid, cut.MassProperties.Volume, 1e-9);
    }

    [Fact]
    public void A_through_slot_cuts_a_hole_with_kept_tool_colour()
    {
        Solid cut = Block().Cut(Profile.Rect(1, 1), Workplane.XY.Offset(1), 5, new ExtrudeOptions(Name: "slot"), ToolFaces.KeepTool);
        AssertValid(cut);
        Assert.Equal(1, cut.Validate().Genus);
        Assert.Empty(Faces.Of("slot").Role(FaceRole.Floor).Select(cut));
    }

    [Fact]
    public void Marker_steps_cut_at_a_corner_flush_or_overhanging()
    {
        // Flush with two sides of the block: its outer walls lie in the block's sides and vanish.
        Solid flush = Block().Cut(Profile.Rect(1, 1, new Vec2(1.5, 1)), Workplane.XY.Offset(1), 0.2, new ExtrudeOptions(Name: "marker"));
        AssertValid(flush);
        Assert.Equal(12 - 0.2, flush.MassProperties.Volume, 1e-12);
        Assert.Single(Faces.Of("marker").Role(FaceRole.Floor).Select(flush));
        Assert.Equal(2, Faces.Of("marker").Role(FaceRole.Wall).Select(flush).Count);

        // Overhanging the corner.
        Solid over = Block().Cut(Profile.Rect(1, 1, new Vec2(1.75, 1.25)), Workplane.XY.Offset(1), 0.2, new ExtrudeOptions(Name: "marker"));
        AssertValid(over);
        Assert.Equal(12 - (0.75 * 0.75 * 0.2), over.MassProperties.Volume, 1e-12);
        Assert.Equal(2, Faces.Of("marker").Role(FaceRole.Wall).Select(over).Count);
    }

    [Fact]
    public void A_boss_adds_material_and_can_have_its_own_colour()
    {
        Solid body = Block().WithAppearance(White);
        Solid bossed = body.Boss(Profile.Circle(0.5), Workplane.XY.Offset(1), 0.3, new ExtrudeOptions(Name: "lens"), Red);
        AssertValid(bossed);
        Assert.Equal(12 + (Math.PI * 0.25 * 0.3), bossed.MassProperties.Volume, 1e-9);
        Assert.All(Faces.Of("lens").AtLeast(3).Select(bossed), f => Assert.Equal(Red, bossed.EffectiveAppearance(f)));
        Assert.Equal(2, Faces.Of("body").Role(FaceRole.EndCap).Single().Select(bossed)[0].Loops.Count);
    }

    [Fact]
    public void A_plane_cut_leaves_a_flat_face()
    {
        Solid cut = Block().CutPlane(new Vec3(0, 0, 0.6), Vec3.UnitZ, "trim");
        AssertValid(cut);
        Assert.Equal(12 * 0.6, cut.MassProperties.Volume, 1e-12);
        Face face = Faces.Of("trim").Single().Select(cut)[0];
        Assert.Equal(FaceRole.CutFace, face.Lineage!.Role);

        Solid slanted = Block().CutPlane(new Vec3(0, 0, 0.5), new Vec3(1, 0, 1));
        AssertValid(slanted);
        Assert.True(slanted.MassProperties.Volume < 12);
    }

    [Fact]
    public void An_imprint_splits_the_top_for_painting_without_changing_the_shape()
    {
        Solid body = Block().WithAppearance(White);
        Solid imprinted = body.Imprint(Profile.Circle(0.8), Workplane.XY.Offset(1), "window");
        AssertValid(imprinted);
        Assert.Equal(12, imprinted.MassProperties.Volume, 1e-9);
        Solid painted = imprinted.Paint(Faces.Of("window").Single(), Red);
        Assert.Equal(Red, painted.Faces.Single(f => f.Lineage?.Feature == "window").Appearance);
        Assert.Equal(7, painted.Faces.Count);
        Assert.Throws<ModelingException>(() => body.Imprint(Profile.Circle(0.8), Workplane.XY.Offset(0.5)));
    }

    [Fact]
    public void Selectors_assert_their_cardinality()
    {
        Solid body = Block();
        Assert.Single(Faces.Planar().Normal(Vec3.UnitZ).Select(body));
        Assert.Throws<SelectorException>(() => Faces.Of("body").Role(FaceRole.Side).Single().Select(body));
        Assert.Equal(4, Faces.Of("body").Role(FaceRole.Side).Exactly(4).Select(body).Count);
        Assert.Equal(FaceRole.EndCap, Faces.Nearest(new Vec3(0.1, 0.1, 1.2)).Single().Select(body)[0].Lineage!.Role);

        Assert.Equal(12, Edges.All.Convex().Select(body).Count);
        Assert.Equal(4, Edges.Of(Faces.Of("body").Role(FaceRole.EndCap)).Select(body).Count);
        Assert.Equal(4, Edges.Between(Faces.Of("body").Role(FaceRole.Side), Faces.Of("body").Role(FaceRole.StartCap)).Select(body).Count);
        Edge e = Edges.Nearest(new Vec3(2, 0, 1)).Single().Select(body)[0];
        Assert.True(SolidClassifierDistance(e, new Vec3(2, 0, 1)) < 1e-12);

        Solid pocketed = body.Cut(Profile.Rect(2, 1), Workplane.XY.Offset(1), 0.4);
        Assert.Equal(4, Edges.Between(Faces.Of("cut").Role(FaceRole.Wall), Faces.Of("cut").Role(FaceRole.Floor)).Concave().Select(pocketed).Count);
        Assert.Equal(8, Edges.Of(Faces.Of("cut").Role(FaceRole.Wall)).Straight().Concave().Select(pocketed).Count);
        Assert.Equal(4, Edges.Of(Faces.Of("cut").Role(FaceRole.Wall)).Convex().Select(pocketed).Count);
    }

    private static double SolidClassifierDistance(Edge e, Vec3 p) => Boolean.SolidClassifier.DistanceToEdge(e, p);
}
