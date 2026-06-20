using OriginalCircuit.Mech.STEP.Core;
using OriginalCircuit.Mech.STEP.Schema;

namespace OriginalCircuit.Mech.STEP.Geometry;

/// <summary>
/// Converts STEP placement and point/direction entities to the geometry kernel's
/// double-precision types.
/// </summary>
public static class Placements
{
    /// <summary>Reads a <c>CARTESIAN_POINT</c> as a <see cref="Vec3"/> (missing components are 0).</summary>
    public static Vec3 ToVec3(CartesianPoint? point)
    {
        if (point is null)
        {
            return Vec3.Zero;
        }

        IReadOnlyList<double> c = point.Coordinates;
        return new Vec3(
            c.Count > 0 ? c[0] : 0,
            c.Count > 1 ? c[1] : 0,
            c.Count > 2 ? c[2] : 0);
    }

    /// <summary>Reads a <c>DIRECTION</c> as a <see cref="Vec3"/> (not normalised).</summary>
    public static Vec3 ToVec3(Direction? direction)
    {
        if (direction is null)
        {
            return Vec3.Zero;
        }

        IReadOnlyList<double> r = direction.DirectionRatios;
        return new Vec3(
            r.Count > 0 ? r[0] : 0,
            r.Count > 1 ? r[1] : 0,
            r.Count > 2 ? r[2] : 0);
    }

    /// <summary>
    /// Builds the orthonormal frame of an <c>AXIS2_PLACEMENT_3D</c>. The placement's <c>axis</c>
    /// is the local +Z and <c>ref_direction</c> seeds the local +X (orthonormalised against Z);
    /// both default per ISO 10303-42 when absent.
    /// </summary>
    public static Frame ToFrame(Axis2Placement3d? placement)
    {
        if (placement is null)
        {
            return new Frame(Vec3.Zero, Vec3.UnitX, Vec3.UnitY, Vec3.UnitZ);
        }

        Vec3 origin = ToVec3(placement.Location);
        Vec3 axis = placement.Axis is { } a ? ToVec3(a) : Vec3.UnitZ;
        Vec3 refDir = placement.RefDirection is { } r ? ToVec3(r) : Vec3.UnitX;
        return BuildFrame(origin, axis, refDir);
    }

    /// <summary>Builds the local→world transform of an <c>AXIS2_PLACEMENT_3D</c>.</summary>
    public static Matrix4 ToMatrix(Axis2Placement3d? placement) => ToFrame(placement).ToMatrix();

    /// <summary>
    /// Resolves an <c>axis2_placement</c> SELECT value (as exposed on e.g. <c>conic.position</c>)
    /// to its 3D placement, or null if it is not a 3D placement reference.
    /// </summary>
    public static Axis2Placement3d? ResolvePlacement(StepValue? select, StepModel model) =>
        select is StepReference r ? model.Resolve<Axis2Placement3d>(r.Id) : null;

    /// <summary>
    /// Builds an orthonormal right-handed frame with +Z along <paramref name="axis"/> and +X the
    /// component of <paramref name="refDirection"/> orthogonal to Z, falling back to an arbitrary
    /// perpendicular if the two are parallel or degenerate.
    /// </summary>
    public static Frame BuildFrame(Vec3 origin, Vec3 axis, Vec3 refDirection)
    {
        const double eps = 1e-12;

        Vec3 z = axis.Normalized();
        if (z.LengthSquared < eps)
        {
            z = Vec3.UnitZ;
        }

        Vec3 x = Orthogonalize(refDirection, z);
        if (x.LengthSquared < eps)
        {
            // ref_direction was parallel to the axis (or zero): pick any perpendicular to Z.
            Vec3 seed = System.Math.Abs(z.X) < 0.9 ? Vec3.UnitX : Vec3.UnitY;
            x = Orthogonalize(seed, z);
        }

        x = x.Normalized();
        Vec3 y = z.Cross(x);
        return new Frame(origin, x, y, z);
    }

    private static Vec3 Orthogonalize(Vec3 v, Vec3 unitAxis) => v - (unitAxis * v.Dot(unitAxis));
}
