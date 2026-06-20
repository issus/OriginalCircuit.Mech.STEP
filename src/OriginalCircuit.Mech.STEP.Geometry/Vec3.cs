using System.Globalization;

namespace OriginalCircuit.Mech.STEP.Geometry;

/// <summary>
/// A double-precision 3D vector / point. Double precision is used throughout the geometry
/// kernel because single precision is marginal for mm-scale parts with micron features and
/// for composing deep placement chains.
/// </summary>
public readonly struct Vec3 : IEquatable<Vec3>
{
    /// <summary>Creates a vector from its components.</summary>
    public Vec3(double x, double y, double z)
    {
        X = x;
        Y = y;
        Z = z;
    }

    /// <summary>The X component.</summary>
    public double X { get; }

    /// <summary>The Y component.</summary>
    public double Y { get; }

    /// <summary>The Z component.</summary>
    public double Z { get; }

    /// <summary>The zero vector.</summary>
    public static Vec3 Zero => default;

    /// <summary>The unit X axis.</summary>
    public static Vec3 UnitX => new(1, 0, 0);

    /// <summary>The unit Y axis.</summary>
    public static Vec3 UnitY => new(0, 1, 0);

    /// <summary>The unit Z axis.</summary>
    public static Vec3 UnitZ => new(0, 0, 1);

    /// <summary>Vector addition.</summary>
    public static Vec3 operator +(Vec3 a, Vec3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

    /// <summary>Vector subtraction.</summary>
    public static Vec3 operator -(Vec3 a, Vec3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    /// <summary>Negation.</summary>
    public static Vec3 operator -(Vec3 a) => new(-a.X, -a.Y, -a.Z);

    /// <summary>Scalar multiplication.</summary>
    public static Vec3 operator *(Vec3 a, double s) => new(a.X * s, a.Y * s, a.Z * s);

    /// <summary>Scalar multiplication.</summary>
    public static Vec3 operator *(double s, Vec3 a) => a * s;

    /// <summary>Scalar division.</summary>
    public static Vec3 operator /(Vec3 a, double s) => new(a.X / s, a.Y / s, a.Z / s);

    /// <summary>The dot product.</summary>
    public double Dot(Vec3 b) => (X * b.X) + (Y * b.Y) + (Z * b.Z);

    /// <summary>The cross product.</summary>
    public Vec3 Cross(Vec3 b) => new(
        (Y * b.Z) - (Z * b.Y),
        (Z * b.X) - (X * b.Z),
        (X * b.Y) - (Y * b.X));

    /// <summary>The Euclidean length.</summary>
    public double Length => System.Math.Sqrt(LengthSquared);

    /// <summary>The squared length (cheaper; no square root).</summary>
    public double LengthSquared => (X * X) + (Y * Y) + (Z * Z);

    /// <summary>The distance to another point.</summary>
    public double DistanceTo(Vec3 b) => (this - b).Length;

    /// <summary>
    /// Returns this vector scaled to unit length. If the vector is shorter than
    /// <paramref name="epsilon"/> it is returned unchanged (degenerate).
    /// </summary>
    public Vec3 Normalized(double epsilon = 1e-12)
    {
        double len = Length;
        return len < epsilon ? this : this / len;
    }

    /// <summary>Linear interpolation between two points (t in [0,1]).</summary>
    public static Vec3 Lerp(Vec3 a, Vec3 b, double t) => a + ((b - a) * t);

    /// <inheritdoc/>
    public bool Equals(Vec3 other) => X.Equals(other.X) && Y.Equals(other.Y) && Z.Equals(other.Z);

    /// <summary>True if all components are within <paramref name="tolerance"/> of the other's.</summary>
    public bool ApproximatelyEquals(Vec3 other, double tolerance = 1e-9) =>
        System.Math.Abs(X - other.X) <= tolerance &&
        System.Math.Abs(Y - other.Y) <= tolerance &&
        System.Math.Abs(Z - other.Z) <= tolerance;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is Vec3 v && Equals(v);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(X, Y, Z);

    /// <inheritdoc/>
    public override string ToString() =>
        string.Format(CultureInfo.InvariantCulture, "({0}, {1}, {2})", X, Y, Z);
}
