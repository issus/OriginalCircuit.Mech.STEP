using OriginalCircuit.Mech.STEP.Geometry;

namespace OriginalCircuit.Mech.STEP.Geometry.Tests;

public sealed class MathTests
{
    internal static void AssertVec(Vec3 expected, Vec3 actual, double tol = 1e-9) =>
        Assert.True(expected.ApproximatelyEquals(actual, tol), $"expected {expected}, got {actual}");

    [Fact]
    public void Vec3_dot_cross_length()
    {
        var a = new Vec3(1, 2, 3);
        var b = new Vec3(4, 5, 6);

        Assert.Equal(32.0, a.Dot(b), 12);
        AssertVec(new Vec3(-3, 6, -3), a.Cross(b));
        AssertVec(Vec3.UnitZ, Vec3.UnitX.Cross(Vec3.UnitY));
        Assert.Equal(5.0, new Vec3(3, 4, 0).Length, 12);
        AssertVec(new Vec3(1, 0, 0), new Vec3(7, 0, 0).Normalized());
    }

    [Fact]
    public void Vec3_normalize_degenerate_is_unchanged()
    {
        var tiny = new Vec3(0, 0, 0);
        AssertVec(tiny, tiny.Normalized());
    }

    [Fact]
    public void Matrix_from_frame_transforms_points_and_directions()
    {
        // 90° rotation about Z (x->+Y, y->-X) with a translation.
        var m = Matrix4.FromFrame(new Vec3(1, 2, 3), new Vec3(0, 1, 0), new Vec3(-1, 0, 0), Vec3.UnitZ);

        AssertVec(new Vec3(1, 3, 3), m.TransformPoint(Vec3.UnitX));   // origin + local +X
        AssertVec(new Vec3(1, 2, 4), m.TransformPoint(Vec3.UnitZ));   // origin + local +Z
        AssertVec(new Vec3(0, 1, 0), m.TransformDirection(Vec3.UnitX)); // direction ignores translation
    }

    [Fact]
    public void Matrix_identity_is_neutral()
    {
        var p = new Vec3(3, -4, 5);
        AssertVec(p, Matrix4.Identity.TransformPoint(p));
    }

    [Fact]
    public void Matrix_inverse_round_trips()
    {
        var m = Matrix4.FromFrame(new Vec3(5, -2, 7), new Vec3(0, 1, 0), new Vec3(-1, 0, 0), Vec3.UnitZ);
        Matrix4 id = m * m.Inverse();

        var p = new Vec3(2.5, -3.1, 4.2);
        AssertVec(p, id.TransformPoint(p), 1e-9);
        AssertVec(p, m.Inverse().TransformPoint(m.TransformPoint(p)), 1e-9);
    }

    [Fact]
    public void Matrix_multiply_composes_in_order()
    {
        // Apply rotation first, then translation by (10,0,0).
        var rot = Matrix4.FromFrame(Vec3.Zero, new Vec3(0, 1, 0), new Vec3(-1, 0, 0), Vec3.UnitZ);
        var trans = Matrix4.Translation(new Vec3(10, 0, 0));

        Matrix4 composed = trans * rot;
        AssertVec(new Vec3(10, 1, 0), composed.TransformPoint(Vec3.UnitX)); // rotate (1,0,0)->(0,1,0), then +x10
    }
}
