using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling.Tests;

public sealed class PrimitiveTests
{
    internal static void AssertBox(Box3 expected, Box3 actual, double tol = 1e-9)
    {
        Assert.True(expected.Min.ApproximatelyEquals(actual.Min, tol), $"min: expected {expected.Min}, got {actual.Min}");
        Assert.True(expected.Max.ApproximatelyEquals(actual.Max, tol), $"max: expected {expected.Max}, got {actual.Max}");
    }

    internal static void AssertRel(double expected, double actual, double rel = 1e-10) =>
        Assert.True(SMath.Abs(expected - actual) <= rel * SMath.Max(1, SMath.Abs(expected)), $"expected {expected}, got {actual}");

    [Fact]
    public void Box_is_valid_with_exact_mass_properties_and_bounds()
    {
        Solid box = Primitives.Box(new Vec3(1, 2, 3), new Vec3(5, 8, 5));

        ValidationReport report = box.Validate();
        Assert.True(report.IsValid, report.ToString());
        Assert.Equal(0, report.Genus);
        Assert.Equal(6, box.Faces.Count);
        Assert.Equal(12, box.Edges.Count);
        Assert.Equal(8, box.Vertices.Count);

        AssertRel(4 * 6 * 2, box.MassProperties.Volume);
        AssertRel(2 * ((4 * 6) + (6 * 2) + (4 * 2)), box.MassProperties.SurfaceArea);
        Assert.True(new Vec3(3, 5, 4).ApproximatelyEquals(box.MassProperties.Centroid, 1e-9));
        AssertBox(new Box3(new Vec3(1, 2, 3), new Vec3(5, 8, 5)), box.Bounds);
    }

    [Fact]
    public void Box_faces_carry_lineage()
    {
        Solid box = Primitives.Box(Vec3.Zero, new Vec3(1, 1, 1), name: "housing");
        Assert.All(box.Faces, f => Assert.Equal("housing", f.Lineage!.Feature));
        Assert.Single(box.Faces, f => f.Lineage!.Role == FaceRole.StartCap);
        Assert.Single(box.Faces, f => f.Lineage!.Role == FaceRole.EndCap);
        Assert.Equal([0, 1, 2, 3], box.Faces.Where(f => f.Lineage!.Role == FaceRole.Side).Select(f => f.Lineage!.Index));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Non_convex_prism_in_either_winding_is_valid(bool clockwise)
    {
        // An L shape: 3×1 bar plus 1×2 upright; area 5.
        Vec2[] l = [new(0, 0), new(3, 0), new(3, 1), new(1, 1), new(1, 3), new(0, 3)];
        if (clockwise)
        {
            Array.Reverse(l);
        }

        Solid prism = Primitives.Prism(l, 2);
        Assert.True(prism.Validate().IsValid, prism.Validate().ToString());
        AssertRel(10, prism.MassProperties.Volume);
        AssertRel((2 * 5) + (2 * 12), prism.MassProperties.SurfaceArea); // caps + perimeter·h
        AssertBox(new Box3(Vec3.Zero, new Vec3(3, 3, 2)), prism.Bounds);
    }

    [Fact]
    public void Prism_in_a_tilted_frame_keeps_volume_and_tight_bounds()
    {
        Frame f = Placements.BuildFrame(new Vec3(10, 0, 0), new Vec3(0, -1, 0), new Vec3(1, 0, 0));
        Solid prism = Primitives.Prism([new(0, 0), new(2, 0), new(2, 1), new(0, 1)], 3, f);
        Assert.True(prism.Validate().IsValid);
        AssertRel(6, prism.MassProperties.Volume);

        // Frame: X → world X, Z → world −Y, so Y → world Z. Extrusion runs along −Y.
        AssertBox(new Box3(new Vec3(10, -3, 0), new Vec3(12, 0, 1)), prism.Bounds);
    }

    [Fact]
    public void Cylinder_is_seam_free_with_exact_mass_properties()
    {
        const double r = 1.5, h = 4;
        Solid cyl = Primitives.Cylinder(r, h);

        ValidationReport report = cyl.Validate();
        Assert.True(report.IsValid, report.ToString());
        Assert.Equal(4, cyl.Faces.Count);
        Assert.Equal(6, cyl.Edges.Count);
        Assert.Equal(4, cyl.Vertices.Count);
        Assert.All(cyl.Edges, e => Assert.NotSame(e.Start, e.End));

        AssertRel(SMath.PI * r * r * h, cyl.MassProperties.Volume);
        AssertRel((2 * SMath.PI * r * r) + (2 * SMath.PI * r * h), cyl.MassProperties.SurfaceArea);
        Assert.True(new Vec3(0, 0, h / 2).ApproximatelyEquals(cyl.MassProperties.Centroid, 1e-9));
        AssertBox(new Box3(new Vec3(-r, -r, 0), new Vec3(r, r, h)), cyl.Bounds);
    }

    [Fact]
    public void Rotated_cylinder_bounds_come_from_arc_extremes()
    {
        // Axis along world X, seam split rotated 30° so no vertex sits on a bounding extreme.
        Frame f = Placements.BuildFrame(new Vec3(1, 2, 3), Vec3.UnitX, new Vec3(0, SMath.Cos(0.5), SMath.Sin(0.5)));
        Solid cyl = Primitives.Cylinder(2, 5, f);
        Assert.True(cyl.Validate().IsValid);
        AssertBox(new Box3(new Vec3(1, 0, 1), new Vec3(6, 4, 5)), cyl.Bounds);
        AssertRel(SMath.PI * 4 * 5, cyl.MassProperties.Volume);
    }

    [Fact]
    public void Ball_octant_has_exact_volume_area_and_centroid()
    {
        const double r = 2;
        Solid octant = TestSolids.BallOctant(r, TestSolids.World);
        Assert.True(octant.Validate().IsValid, octant.Validate().ToString());
        AssertRel(SMath.PI * r * r * r / 6, octant.MassProperties.Volume);
        AssertRel(5 * SMath.PI * r * r / 4, octant.MassProperties.SurfaceArea);
        Assert.True(new Vec3(0.75, 0.75, 0.75).ApproximatelyEquals(octant.MassProperties.Centroid, 1e-9));
        AssertBox(new Box3(Vec3.Zero, new Vec3(r, r, r)), octant.Bounds);
    }

    [Fact]
    public void Ball_octant_bounds_find_the_interior_sphere_extreme()
    {
        // Rotate so the octant's centre direction (1,1,1)/√3 points along world +X: max X = R is
        // then reached only at the centre of the spherical face, away from every edge (whose
        // largest X is R·√(2/3)).
        const double r = 2;
        double a = 1 / SMath.Sqrt(3), b = 1 / SMath.Sqrt(2), c = 1 / SMath.Sqrt(6);
        var f = new Frame(Vec3.Zero, new Vec3(a, b, c), new Vec3(a, -b, c), new Vec3(a, 0, -2 * c));
        Solid octant = TestSolids.BallOctant(r, f);
        Assert.True(octant.Validate().IsValid);
        Assert.Equal(r, octant.Bounds.Max.X, 9);
        Assert.True(octant.Edges.Max(e => e.PointAtFraction(0.5).X) < 0.9 * r);
        AssertRel(SMath.PI * r * r * r / 6, octant.MassProperties.Volume);
    }

    [Fact]
    public void Torus_quarter_has_exact_volume_and_area()
    {
        const double big = 3, small = 0.5;
        Solid ring = TestSolids.TorusQuarter(big, small, TestSolids.World);
        ValidationReport report = ring.Validate();
        Assert.True(report.IsValid, report.ToString());
        AssertRel(SMath.PI * SMath.PI * small * small * big / 2, ring.MassProperties.Volume);
        AssertRel((SMath.PI * SMath.PI * small * big) + (2 * SMath.PI * small * small), ring.MassProperties.SurfaceArea);
        AssertBox(new Box3(new Vec3(0, 0, -small), new Vec3(big + small, big + small, small)), ring.Bounds);
    }

    [Fact]
    public void Torus_quarter_bounds_find_the_interior_tube_extreme()
    {
        // Rotated −45°: the outer tube face now straddles world +X, so max X = R + r is interior.
        const double big = 3, small = 0.5;
        Solid ring = TestSolids.TorusQuarter(big, small, TestSolids.RotatedZ(-SMath.PI / 4));
        Assert.True(ring.Validate().IsValid);
        Assert.Equal(big + small, ring.Bounds.Max.X, 9);
    }

    [Fact]
    public void Invalid_primitive_arguments_are_rejected()
    {
        Assert.Throws<ArgumentException>(() => Primitives.Box(Vec3.Zero, new Vec3(1, 0, 1)));
        Assert.Throws<ArgumentException>(() => Primitives.Cylinder(0, 1));
        Assert.Throws<ArgumentException>(() => Primitives.Prism([new(0, 0), new(1, 1), new(2, 2)], 1));
        Assert.Throws<ArgumentException>(() => Primitives.Prism([new(0, 0), new(1, 0), new(1, 1)], 0));
    }
}
