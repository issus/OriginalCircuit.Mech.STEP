using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Modeling.Tests;

public class BooleanTests
{
    private static Solid Box(double x0, double y0, double z0, double x1, double y1, double z1, string name = "box") =>
        Primitives.Box(new Vec3(x0, y0, z0), new Vec3(x1, y1, z1), name: name);

    private static void AssertValid(Solid s)
    {
        ValidationReport r = s.Validate();
        Assert.True(r.IsValid, r.ToString());
    }

    private static double Volume(IReadOnlyList<Solid> pieces) => pieces.Sum(p => p.MassProperties.Volume);

    [Fact]
    public void Overlapping_boxes_satisfy_the_volume_identities()
    {
        Solid a = Box(0, 0, 0, 2, 2, 2), b = Box(1, 0.5, -0.5, 3, 1.5, 1.5);
        Solid union = a.Union(b), inter = a.Intersect(b), diff = a.Subtract(b);
        AssertValid(union);
        AssertValid(inter);
        AssertValid(diff);
        Assert.Equal(1 * 1 * 1.5, inter.MassProperties.Volume, 1e-9);
        Assert.Equal(8 + 4 - 1.5, union.MassProperties.Volume, 1e-9);
        Assert.Equal(8 - 1.5, diff.MassProperties.Volume, 1e-9);
    }

    [Fact]
    public void Stacked_boxes_fuse_and_merge_their_side_faces()
    {
        Solid a = Box(0, 0, 0, 1, 1, 1), b = Box(0, 0, 1, 1, 1, 2);
        Solid union = a.Union(b);
        AssertValid(union);
        Assert.Equal(2, union.MassProperties.Volume, 1e-12);
        Assert.Equal(6, union.Faces.Count);
        Assert.Equal(12, union.Edges.Count);
    }

    [Fact]
    public void Flush_pad_on_a_base_fuses_its_contact_face()
    {
        Solid baseBox = Box(0, 0, 0, 4, 3, 1, "base"), pad = Box(1, 1, 1, 2, 2, 1.2, "pad");
        Solid union = baseBox.Union(pad);
        AssertValid(union);
        Assert.Equal(12 + 0.2, union.MassProperties.Volume, 1e-12);
        Assert.Equal(11, union.Faces.Count); // base top now has a hole where the pad stands
    }

    [Fact]
    public void A_through_cut_makes_a_hole()
    {
        Solid plate = Box(0, 0, 0, 4, 4, 1), peg = Box(1, 1, -1, 2, 2, 2);
        Solid holed = plate.Subtract(peg);
        AssertValid(holed);
        Assert.Equal(1, holed.Validate().Genus);
        Assert.Equal(16 - 1, holed.MassProperties.Volume, 1e-12);
        Assert.Equal(10, holed.Faces.Count);
        Assert.All(holed.Faces.Where(f => f.Lineage?.Feature == "box" && f.Lineage.Role == FaceRole.CutFace), f => Assert.Null(f.Appearance));
    }

    [Fact]
    public void A_flush_pocket_leaves_a_floor_and_walls()
    {
        Solid plate = Box(0, 0, 0, 4, 4, 1, "plate"), pocket = Box(1, 1, 0.5, 2, 3, 1, "pocket");
        Solid cut = plate.Subtract(pocket);
        AssertValid(cut);
        Assert.Equal(16 - 1, cut.MassProperties.Volume, 1e-12);
        Assert.Equal(11, cut.Faces.Count);
        Assert.Equal(5, cut.Faces.Count(f => f.Lineage?.Feature == "pocket"));
    }

    [Fact]
    public void Disjoint_and_edge_touching_unions_give_separate_pieces()
    {
        Solid a = Box(0, 0, 0, 1, 1, 1);
        IReadOnlyList<Solid> apart = Booleans.Union(a, Box(3, 0, 0, 4, 1, 1));
        Assert.Equal(2, apart.Count);
        Assert.Throws<ModelingException>(() => a.Union(Box(3, 0, 0, 4, 1, 1)));

        IReadOnlyList<Solid> edge = Booleans.Union(a, Box(1, 1, 0, 2, 2, 1));
        Assert.Equal(2, edge.Count);
        Assert.All(edge, AssertValid);
        Assert.Equal(2, Volume(edge), 1e-12);

        IReadOnlyList<Solid> corner = Booleans.Union(a, Box(1, 1, 1, 2, 2, 2));
        Assert.Equal(2, corner.Count);
        Assert.All(corner, AssertValid);
    }

    [Fact]
    public void Disjoint_intersection_is_empty_and_covering_subtraction_leaves_nothing()
    {
        Solid a = Box(0, 0, 0, 1, 1, 1);
        Assert.Empty(Booleans.Intersect(a, Box(2, 2, 2, 3, 3, 3)));
        Assert.Empty(Booleans.Subtract(a, Box(-1, -1, -1, 2, 2, 2)));
    }

    [Fact]
    public void A_buried_tool_would_leave_a_void_and_is_refused()
    {
        Solid a = Box(0, 0, 0, 3, 3, 3);
        Assert.Throws<UnsupportedGeometryException>(() => a.Subtract(Box(1, 1, 1, 2, 2, 2)));
    }

    [Fact]
    public void An_identical_copy_unions_and_intersects_to_itself()
    {
        Solid a = Box(0, 0, 0, 1, 2, 3);
        Solid u = a.Union(Box(0, 0, 0, 1, 2, 3)), i = a.Intersect(Box(0, 0, 0, 1, 2, 3));
        Assert.Equal(6, u.MassProperties.Volume, 1e-12);
        Assert.Equal(6, i.MassProperties.Volume, 1e-12);
        Assert.Equal(6, u.Faces.Count);
        Assert.Empty(Booleans.Subtract(a, Box(0, 0, 0, 1, 2, 3)));
    }
}
