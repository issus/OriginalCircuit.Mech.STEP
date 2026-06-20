namespace OriginalCircuit.Mech.STEP.Geometry;

/// <summary>
/// An orthonormal right-handed coordinate frame: an origin and X/Y/Z unit axes. Surface and
/// curve evaluators work in this local frame and map results to world space.
/// </summary>
public readonly struct Frame
{
    /// <summary>Creates a frame from an origin and three axes (assumed orthonormal).</summary>
    public Frame(Vec3 origin, Vec3 x, Vec3 y, Vec3 z)
    {
        Origin = origin;
        X = x;
        Y = y;
        Z = z;
    }

    /// <summary>The frame origin in world space.</summary>
    public Vec3 Origin { get; }

    /// <summary>The local +X axis in world space.</summary>
    public Vec3 X { get; }

    /// <summary>The local +Y axis in world space.</summary>
    public Vec3 Y { get; }

    /// <summary>The local +Z axis in world space.</summary>
    public Vec3 Z { get; }

    /// <summary>The world point at local coordinates (x, y, z).</summary>
    public Vec3 PointAt(double x, double y, double z) => Origin + (X * x) + (Y * y) + (Z * z);

    /// <summary>The world direction for the local direction (x, y, z) (no translation).</summary>
    public Vec3 DirectionAt(double x, double y, double z) => (X * x) + (Y * y) + (Z * z);

    /// <summary>The equivalent local→world transform.</summary>
    public Matrix4 ToMatrix() => Matrix4.FromFrame(Origin, X, Y, Z);
}
