using OriginalCircuit.Mech.STEP.Geometry;

namespace OriginalCircuit.Mech.STEP.Geometry.Tests;

public sealed class PrimitiveTypeTests
{
    [Fact]
    public void Vec2_cross_is_positive_for_counter_clockwise_turn()
    {
        Assert.Equal(1.0, Vec2.UnitX.Cross(Vec2.UnitY), 12);
        Assert.Equal(-1.0, Vec2.UnitY.Cross(Vec2.UnitX), 12);
        Assert.Equal(Vec2.UnitY, Vec2.UnitX.Perp);
        Assert.Equal(5.0, new Vec2(3, 4).Length, 12);
        Assert.True(new Vec2(0.6, 0.8).ApproximatelyEquals(new Vec2(3, 4).Normalized()));
    }

    [Fact]
    public void Box3_union_size_and_containment()
    {
        Assert.True(Box3.Empty.IsEmpty);
        Assert.Equal(Vec3.Zero, Box3.Empty.Size);

        Box3 b = Box3.Empty.Union(new Vec3(1, 2, 3)).Union(new Vec3(-1, 5, 0));
        Assert.Equal(new Vec3(-1, 2, 0), b.Min);
        Assert.Equal(new Vec3(1, 5, 3), b.Max);
        Assert.Equal(new Vec3(2, 3, 3), b.Size);
        Assert.Equal(new Vec3(0, 3.5, 1.5), b.Center);

        Assert.True(b.Contains(new Vec3(0, 3, 1)));
        Assert.False(b.Contains(new Vec3(1.001, 3, 1)));
        Assert.True(b.Contains(new Vec3(1.001, 3, 1), tolerance: 0.01));
        Assert.True(b.Contains(Box3.FromCenterSize(new Vec3(0, 3, 1), new Vec3(1, 1, 1))));
        Assert.Equal(b, b.Union(Box3.Empty));
    }

    [Fact]
    public void Angle_converts_between_degrees_and_radians()
    {
        Assert.Equal(System.Math.PI, 180.Deg().Radians, 12);
        Assert.Equal(90.0, Angle.Rad(System.Math.PI / 2).Degrees, 12);
        Assert.Equal(System.Math.Tan(System.Math.PI / 60), 3.0.Deg().Tan, 12);
        Assert.True(5.Deg() > 3.Deg());
        Assert.Equal(8.Deg().Radians, (5.Deg() + 3.Deg()).Radians, 12);
    }
}
