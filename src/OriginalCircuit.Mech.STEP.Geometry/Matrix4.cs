namespace OriginalCircuit.Mech.STEP.Geometry;

/// <summary>
/// A 4×4 affine transform stored row-major. A point <c>p</c> is transformed as
/// <c>M · (p.x, p.y, p.z, 1)</c>; columns 0–2 are the mapped basis directions and column 3 is
/// the translation. Used for STEP placements and assembly world transforms.
/// </summary>
public readonly struct Matrix4 : IEquatable<Matrix4>
{
    // Row-major elements: m{row}{col}.
    private readonly double _m00, _m01, _m02, _m03;
    private readonly double _m10, _m11, _m12, _m13;
    private readonly double _m20, _m21, _m22, _m23;
    private readonly double _m30, _m31, _m32, _m33;

    /// <summary>Creates a matrix from all sixteen row-major elements.</summary>
    public Matrix4(
        double m00, double m01, double m02, double m03,
        double m10, double m11, double m12, double m13,
        double m20, double m21, double m22, double m23,
        double m30, double m31, double m32, double m33)
    {
        _m00 = m00; _m01 = m01; _m02 = m02; _m03 = m03;
        _m10 = m10; _m11 = m11; _m12 = m12; _m13 = m13;
        _m20 = m20; _m21 = m21; _m22 = m22; _m23 = m23;
        _m30 = m30; _m31 = m31; _m32 = m32; _m33 = m33;
    }

    /// <summary>The identity transform.</summary>
    public static Matrix4 Identity => new(
        1, 0, 0, 0,
        0, 1, 0, 0,
        0, 0, 1, 0,
        0, 0, 0, 1);

    /// <summary>
    /// Builds a rigid local→world transform from an origin and an orthonormal basis: a local
    /// point <c>(x, y, z)</c> maps to <c>origin + x·xAxis + y·yAxis + z·zAxis</c>.
    /// </summary>
    public static Matrix4 FromFrame(Vec3 origin, Vec3 xAxis, Vec3 yAxis, Vec3 zAxis) => new(
        xAxis.X, yAxis.X, zAxis.X, origin.X,
        xAxis.Y, yAxis.Y, zAxis.Y, origin.Y,
        xAxis.Z, yAxis.Z, zAxis.Z, origin.Z,
        0, 0, 0, 1);

    /// <summary>A pure translation.</summary>
    public static Matrix4 Translation(Vec3 t) => new(
        1, 0, 0, t.X,
        0, 1, 0, t.Y,
        0, 0, 1, t.Z,
        0, 0, 0, 1);

    /// <summary>
    /// A rotation by <paramref name="angle"/> about the axis through <paramref name="centre"/>
    /// (origin if null) along <paramref name="axis"/>, right-handed (counter-clockwise looking
    /// down the axis towards its origin). Rodrigues' formula: R = cos θ·I + sin θ·[k]ₓ + (1 − cos θ)·k·kᵀ.
    /// </summary>
    /// <exception cref="ArgumentException">The axis is zero.</exception>
    public static Matrix4 Rotation(Vec3 axis, Angle angle, Vec3? centre = null)
    {
        Vec3 k = axis.Normalized();
        if (k.LengthSquared == 0)
        {
            throw new ArgumentException("A rotation axis must be non-zero.", nameof(axis));
        }

        double c = angle.Cos, s = angle.Sin, v = 1 - c;
        var r = new Matrix4(
            c + (k.X * k.X * v), (k.X * k.Y * v) - (k.Z * s), (k.X * k.Z * v) + (k.Y * s), 0,
            (k.Y * k.X * v) + (k.Z * s), c + (k.Y * k.Y * v), (k.Y * k.Z * v) - (k.X * s), 0,
            (k.Z * k.X * v) - (k.Y * s), (k.Z * k.Y * v) + (k.X * s), c + (k.Z * k.Z * v), 0,
            0, 0, 0, 1);
        return AboutPoint(r, centre ?? Vec3.Zero);
    }

    /// <summary>A reflection in the plane through <paramref name="point"/> with normal <paramref name="normal"/> (Householder: I − 2·n·nᵀ).</summary>
    /// <exception cref="ArgumentException">The normal is zero.</exception>
    public static Matrix4 Reflection(Vec3 point, Vec3 normal)
    {
        Vec3 n = normal.Normalized();
        if (n.LengthSquared == 0)
        {
            throw new ArgumentException("A mirror plane needs a non-zero normal.", nameof(normal));
        }

        var r = new Matrix4(
            1 - (2 * n.X * n.X), -2 * n.X * n.Y, -2 * n.X * n.Z, 0,
            -2 * n.Y * n.X, 1 - (2 * n.Y * n.Y), -2 * n.Y * n.Z, 0,
            -2 * n.Z * n.X, -2 * n.Z * n.Y, 1 - (2 * n.Z * n.Z), 0,
            0, 0, 0, 1);
        return AboutPoint(r, point);
    }

    /// <summary>The determinant of the 3×3 linear part (negative for a transform that mirrors).</summary>
    public double Determinant3 =>
        (_m00 * ((_m11 * _m22) - (_m12 * _m21))) - (_m01 * ((_m10 * _m22) - (_m12 * _m20))) + (_m02 * ((_m10 * _m21) - (_m11 * _m20)));

    /// <summary>True if the linear part is orthonormal (a rotation, possibly with a reflection).</summary>
    public bool IsRigid(double tolerance = 1e-9)
    {
        Vec3 x = TransformDirection(Vec3.UnitX), y = TransformDirection(Vec3.UnitY), z = TransformDirection(Vec3.UnitZ);
        return System.Math.Abs(x.Length - 1) <= tolerance && System.Math.Abs(y.Length - 1) <= tolerance &&
               System.Math.Abs(z.Length - 1) <= tolerance && System.Math.Abs(x.Dot(y)) <= tolerance &&
               System.Math.Abs(y.Dot(z)) <= tolerance && System.Math.Abs(z.Dot(x)) <= tolerance &&
               _m30 == 0 && _m31 == 0 && _m32 == 0 && _m33 == 1;
    }

    /// <summary>The translation component (column 3).</summary>
    public Vec3 Translation_ => new(_m03, _m13, _m23);

    /// <summary>Transforms a point (applies translation).</summary>
    public Vec3 TransformPoint(Vec3 p) => new(
        (_m00 * p.X) + (_m01 * p.Y) + (_m02 * p.Z) + _m03,
        (_m10 * p.X) + (_m11 * p.Y) + (_m12 * p.Z) + _m13,
        (_m20 * p.X) + (_m21 * p.Y) + (_m22 * p.Z) + _m23);

    /// <summary>Transforms a direction (ignores translation; no renormalisation).</summary>
    public Vec3 TransformDirection(Vec3 d) => new(
        (_m00 * d.X) + (_m01 * d.Y) + (_m02 * d.Z),
        (_m10 * d.X) + (_m11 * d.Y) + (_m12 * d.Z),
        (_m20 * d.X) + (_m21 * d.Y) + (_m22 * d.Z));

    /// <summary>
    /// Transforms a point including the homogeneous w (uses the full 4×4, including the bottom
    /// row), for projection matrices where w ≠ 1. Caller performs the perspective divide.
    /// </summary>
    public (double X, double Y, double Z, double W) Transform4(Vec3 p) => (
        (_m00 * p.X) + (_m01 * p.Y) + (_m02 * p.Z) + _m03,
        (_m10 * p.X) + (_m11 * p.Y) + (_m12 * p.Z) + _m13,
        (_m20 * p.X) + (_m21 * p.Y) + (_m22 * p.Z) + _m23,
        (_m30 * p.X) + (_m31 * p.Y) + (_m32 * p.Z) + _m33);

    /// <summary>Matrix product. <c>(a * b)</c> applies <c>b</c> first, then <c>a</c>.</summary>
    public static Matrix4 operator *(Matrix4 a, Matrix4 b) => new(
        (a._m00 * b._m00) + (a._m01 * b._m10) + (a._m02 * b._m20) + (a._m03 * b._m30),
        (a._m00 * b._m01) + (a._m01 * b._m11) + (a._m02 * b._m21) + (a._m03 * b._m31),
        (a._m00 * b._m02) + (a._m01 * b._m12) + (a._m02 * b._m22) + (a._m03 * b._m32),
        (a._m00 * b._m03) + (a._m01 * b._m13) + (a._m02 * b._m23) + (a._m03 * b._m33),

        (a._m10 * b._m00) + (a._m11 * b._m10) + (a._m12 * b._m20) + (a._m13 * b._m30),
        (a._m10 * b._m01) + (a._m11 * b._m11) + (a._m12 * b._m21) + (a._m13 * b._m31),
        (a._m10 * b._m02) + (a._m11 * b._m12) + (a._m12 * b._m22) + (a._m13 * b._m32),
        (a._m10 * b._m03) + (a._m11 * b._m13) + (a._m12 * b._m23) + (a._m13 * b._m33),

        (a._m20 * b._m00) + (a._m21 * b._m10) + (a._m22 * b._m20) + (a._m23 * b._m30),
        (a._m20 * b._m01) + (a._m21 * b._m11) + (a._m22 * b._m21) + (a._m23 * b._m31),
        (a._m20 * b._m02) + (a._m21 * b._m12) + (a._m22 * b._m22) + (a._m23 * b._m32),
        (a._m20 * b._m03) + (a._m21 * b._m13) + (a._m22 * b._m23) + (a._m23 * b._m33),

        (a._m30 * b._m00) + (a._m31 * b._m10) + (a._m32 * b._m20) + (a._m33 * b._m30),
        (a._m30 * b._m01) + (a._m31 * b._m11) + (a._m32 * b._m21) + (a._m33 * b._m31),
        (a._m30 * b._m02) + (a._m31 * b._m12) + (a._m32 * b._m22) + (a._m33 * b._m32),
        (a._m30 * b._m03) + (a._m31 * b._m13) + (a._m32 * b._m23) + (a._m33 * b._m33));

    /// <summary>
    /// The inverse of this affine transform (the bottom row is assumed to be
    /// <c>0 0 0 1</c>). Inverts the 3×3 linear part and adjusts the translation. Throws if the
    /// linear part is singular.
    /// </summary>
    public Matrix4 Inverse()
    {
        // Cofactors of the upper-left 3×3.
        double c00 = (_m11 * _m22) - (_m12 * _m21);
        double c01 = (_m12 * _m20) - (_m10 * _m22);
        double c02 = (_m10 * _m21) - (_m11 * _m20);
        double det = (_m00 * c00) + (_m01 * c01) + (_m02 * c02);
        if (System.Math.Abs(det) < 1e-18)
        {
            throw new InvalidOperationException("Matrix4 linear part is singular; cannot invert.");
        }

        double inv = 1.0 / det;

        // Inverse of the 3×3 = adjugate / det (adjugate is the transposed cofactor matrix).
        double i00 = c00 * inv;
        double i01 = ((_m02 * _m21) - (_m01 * _m22)) * inv;
        double i02 = ((_m01 * _m12) - (_m02 * _m11)) * inv;
        double i10 = c01 * inv;
        double i11 = ((_m00 * _m22) - (_m02 * _m20)) * inv;
        double i12 = ((_m02 * _m10) - (_m00 * _m12)) * inv;
        double i20 = c02 * inv;
        double i21 = ((_m01 * _m20) - (_m00 * _m21)) * inv;
        double i22 = ((_m00 * _m11) - (_m01 * _m10)) * inv;

        // New translation = -inv3x3 * t.
        double tx = -((i00 * _m03) + (i01 * _m13) + (i02 * _m23));
        double ty = -((i10 * _m03) + (i11 * _m13) + (i12 * _m23));
        double tz = -((i20 * _m03) + (i21 * _m13) + (i22 * _m23));

        return new Matrix4(
            i00, i01, i02, tx,
            i10, i11, i12, ty,
            i20, i21, i22, tz,
            0, 0, 0, 1);
    }

    /// <summary>The linear map <paramref name="linear"/> applied about <paramref name="centre"/>: T(c)·L·T(−c).</summary>
    private static Matrix4 AboutPoint(Matrix4 linear, Vec3 centre) =>
        Translation(centre) * linear * Translation(-centre);

    /// <inheritdoc/>
    public bool Equals(Matrix4 other) =>
        _m00 == other._m00 && _m01 == other._m01 && _m02 == other._m02 && _m03 == other._m03 &&
        _m10 == other._m10 && _m11 == other._m11 && _m12 == other._m12 && _m13 == other._m13 &&
        _m20 == other._m20 && _m21 == other._m21 && _m22 == other._m22 && _m23 == other._m23 &&
        _m30 == other._m30 && _m31 == other._m31 && _m32 == other._m32 && _m33 == other._m33;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is Matrix4 m && Equals(m);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        var h = default(HashCode);
        h.Add(_m00); h.Add(_m01); h.Add(_m02); h.Add(_m03);
        h.Add(_m10); h.Add(_m11); h.Add(_m12); h.Add(_m13);
        h.Add(_m20); h.Add(_m21); h.Add(_m22); h.Add(_m23);
        h.Add(_m30); h.Add(_m31); h.Add(_m32); h.Add(_m33);
        return h.ToHashCode();
    }
}
