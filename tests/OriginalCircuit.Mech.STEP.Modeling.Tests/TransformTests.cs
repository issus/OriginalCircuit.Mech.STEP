using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Modeling.Tests;

public class TransformTests
{
    private static void AssertValid(Solid s)
    {
        ValidationReport r = s.Validate();
        Assert.True(r.IsValid, r.ToString());
    }

    /// <summary>Solids covering every curve and surface kind the kernel has.</summary>
    public static TheoryData<string> Shapes => ["drafted", "filleted", "notched", "revolved", "swept", "rounded"];

    private static Solid Shape(string name) => name switch
    {
        // Planes, cones and the conic edges where they meet.
        "drafted" => Feature.Extrude(Profile.Begin(new Vec2(0, -1)).ArcTo(new Vec2(0, 1), Vec2.Zero).Close(), Workplane.XY, 0.8,
            new ExtrudeOptions(Draft: Angle.Deg(6))),

        // Drafted walls with a filleted top: cones, cylinders and tori.
        "filleted" => Feature.Extrude(Profile.RoundedRect(2, 1.4, 0.3), Workplane.XY, 0.8,
            new ExtrudeOptions(Draft: Angle.Deg(4), EndEdges: EdgeTreatment.Fillet(0.1))),

        // Spheres with poles, cones and partial caps.
        "revolved" => Feature.Revolve(Profile.Polygon([new(0, 0), new(1, 0), new(1, 0.5), new(0, 1.5)]), Workplane.XZ, Vec2.Zero, Vec2.UnitY, Angle.Deg(250)),

        // Planes and cylinders in a bent lead.
        "swept" => Feature.Sweep(Profile.Rect(0.15, 0.4), PlanarPath.Begin(Workplane.XZ, new Vec2(0, 0.35), Vec2.UnitX)
            .Line(0.15).Arc(0.175, Angle.Deg(-70)).Line(0.12).Arc(0.175, Angle.Deg(70)).Line(0.3)),

        // Hyperbolic corner edges where drafted walls meet a concave arc.
        "notched" => Feature.Extrude(Profile.Rect(3, 2).Subtract(Profile.Circle(0.5, new Vec2(1.5, 0))), Workplane.XY, 1,
            new ExtrudeOptions(Draft: Angle.Deg(5))),

        // Quarter cylinders and sphere octants.
        _ => Feature.RoundedBox(new Vec3(1.2, 0.8, 0.5), 0.1, new Vec3(0.3, 0, 0)),
    };

    [Theory]
    [MemberData(nameof(Shapes))]
    public void Rigid_motions_preserve_volume_and_move_the_centroid(string name)
    {
        Solid s = Shape(name);
        Matrix4 m = Matrix4.Translation(new Vec3(1, -2, 3)) * Matrix4.Rotation(new Vec3(1, 2, 2), Angle.Deg(37));
        Solid moved = s.Transformed(m);
        AssertValid(moved);
        Assert.Equal(s.MassProperties.Volume, moved.MassProperties.Volume, 1e-10);
        Assert.Equal(s.MassProperties.SurfaceArea, moved.MassProperties.SurfaceArea, 1e-10);
        Assert.True(moved.MassProperties.Centroid.ApproximatelyEquals(m.TransformPoint(s.MassProperties.Centroid), 1e-10));
        Assert.Equal(s.Faces.Count, moved.Faces.Count);
        Assert.Equal(s.Faces.Select(f => f.Lineage), moved.Faces.Select(f => f.Lineage));
    }

    [Theory]
    [MemberData(nameof(Shapes))]
    public void Mirror_images_are_valid_and_mirror_the_centroid(string name)
    {
        Solid s = Shape(name);
        Vec3 point = new(0.2, 0.1, 0), normal = new(1, 0.3, -0.2);
        Solid mirrored = s.Mirrored(point, normal);
        AssertValid(mirrored);
        Matrix4 m = Matrix4.Reflection(point, normal);
        Assert.Equal(s.MassProperties.Volume, mirrored.MassProperties.Volume, 1e-10);
        Assert.Equal(s.MassProperties.SurfaceArea, mirrored.MassProperties.SurfaceArea, 1e-10);
        Assert.True(mirrored.MassProperties.Centroid.ApproximatelyEquals(m.TransformPoint(s.MassProperties.Centroid), 1e-10));

        // Mirroring twice gives back the original vertices.
        Solid back = mirrored.Mirrored(point, normal);
        AssertValid(back);
        Assert.All(s.Vertices.Zip(back.Vertices), p => Assert.True(p.First.Point.ApproximatelyEquals(p.Second.Point, 1e-12)));
    }

    [Theory]
    [MemberData(nameof(Shapes))]
    public void Uniform_scale_scales_volume_by_the_cube(string name)
    {
        Solid s = Shape(name);
        Solid big = s.Scaled(2.5, new Vec3(1, 1, 1));
        AssertValid(big);
        Assert.Equal(s.MassProperties.Volume * 2.5 * 2.5 * 2.5, big.MassProperties.Volume, 1e-9);
        Assert.Equal(s.MassProperties.SurfaceArea * 2.5 * 2.5, big.MassProperties.SurfaceArea, 1e-9);
    }

    [Fact]
    public void Mirroring_a_box_in_an_axis_plane_mirrors_its_bounds()
    {
        Solid box = Primitives.Box(new Vec3(1, 0, 0), new Vec3(2, 1, 1));
        Solid m = box.Mirrored(Vec3.Zero, Vec3.UnitX);
        AssertValid(m);
        Assert.True(m.Bounds.Min.ApproximatelyEquals(new Vec3(-2, 0, 0), 1e-12));
        Assert.True(m.Bounds.Max.ApproximatelyEquals(new Vec3(-1, 1, 1), 1e-12));
    }

    [Fact]
    public void Non_similar_transforms_are_refused()
    {
        Solid box = Primitives.Box(Vec3.Zero, new Vec3(1, 1, 1));
        var stretch = new Matrix4(2, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1);
        var shear = new Matrix4(1, 0.5, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1);
        Assert.Throws<ArgumentException>(() => box.Transformed(stretch));
        Assert.Throws<ArgumentException>(() => box.Transformed(shear));
        Assert.Throws<ArgumentException>(() => box.Scaled(0));
    }

    [Fact]
    public void Linear_and_grid_patterns_step_each_copy()
    {
        Solid ball = Feature.Revolve(Profile.Begin(new Vec2(0, -0.1)).ArcTo(new Vec2(0, 0.1), Vec2.Zero).Close(), Workplane.XZ, Vec2.Zero, Vec2.UnitY);
        IReadOnlyList<Solid> row = Pattern.Linear(ball, new Vec3(0.5, 0, 0), 4);
        Assert.Equal(4, row.Count);
        Assert.Same(ball, row[0]);
        Assert.True(row[3].MassProperties.Centroid.ApproximatelyEquals(new Vec3(1.5, 0, 0), 1e-10));

        IReadOnlyList<Solid> grid = Pattern.Grid(ball, new Vec3(0.5, 0, 0), 3, new Vec3(0, 0.5, 0), 2);
        Assert.Equal(6, grid.Count);
        Assert.True(grid[5].MassProperties.Centroid.ApproximatelyEquals(new Vec3(1, 0.5, 0), 1e-10));
        Assert.All(grid, AssertValid);
    }

    [Fact]
    public void Circular_patterns_spread_round_a_full_turn_or_across_a_span()
    {
        Solid pin = Primitives.Box(new Vec3(1, -0.1, 0), new Vec3(1.2, 0.1, 0.5));
        Vec3 c0 = pin.MassProperties.Centroid;

        IReadOnlyList<Solid> ring = Pattern.Circular(pin, Vec3.Zero, Vec3.UnitZ, 4);
        Assert.Equal(4, ring.Count);
        Assert.True(ring[1].MassProperties.Centroid.ApproximatelyEquals(new Vec3(-c0.Y, c0.X, c0.Z), 1e-10));

        IReadOnlyList<Solid> fan = Pattern.Circular(pin, Vec3.Zero, Vec3.UnitZ, 3, Angle.Deg(90));
        Assert.True(fan[2].MassProperties.Centroid.ApproximatelyEquals(new Vec3(-c0.Y, c0.X, c0.Z), 1e-10));
        Assert.All(fan, AssertValid);
    }
}
