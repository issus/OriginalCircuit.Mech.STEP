using System.Globalization;

namespace OriginalCircuit.Mech.STEP.Geometry;

/// <summary>An immutable double-precision 2D vector/point (sketch and surface-parameter space).</summary>
public readonly struct Vec2 : IEquatable<Vec2>
{
    /// <summary>Creates a vector from its components.</summary>
    public Vec2(double x, double y)
    {
        X = x;
        Y = y;
    }

    /// <summary>The X component.</summary>
    public double X { get; }

    /// <summary>The Y component.</summary>
    public double Y { get; }

    /// <summary>The zero vector.</summary>
    public static Vec2 Zero => default;

    /// <summary>The unit X vector.</summary>
    public static Vec2 UnitX => new(1, 0);

    /// <summary>The unit Y vector.</summary>
    public static Vec2 UnitY => new(0, 1);

    /// <summary>Component-wise addition.</summary>
    public static Vec2 operator +(Vec2 a, Vec2 b) => new(a.X + b.X, a.Y + b.Y);

    /// <summary>Component-wise subtraction.</summary>
    public static Vec2 operator -(Vec2 a, Vec2 b) => new(a.X - b.X, a.Y - b.Y);

    /// <summary>Negation.</summary>
    public static Vec2 operator -(Vec2 a) => new(-a.X, -a.Y);

    /// <summary>Scalar multiplication.</summary>
    public static Vec2 operator *(Vec2 a, double s) => new(a.X * s, a.Y * s);

    /// <summary>Scalar multiplication.</summary>
    public static Vec2 operator *(double s, Vec2 a) => a * s;

    /// <summary>Scalar division.</summary>
    public static Vec2 operator /(Vec2 a, double s) => new(a.X / s, a.Y / s);

    /// <summary>The dot product.</summary>
    public double Dot(Vec2 b) => (X * b.X) + (Y * b.Y);

    /// <summary>The scalar 2D cross product <c>a.X·b.Y − a.Y·b.X</c> (positive when b is counter-clockwise of a).</summary>
    public double Cross(Vec2 b) => (X * b.Y) - (Y * b.X);

    /// <summary>The vector rotated +90° (counter-clockwise).</summary>
    public Vec2 Perp => new(-Y, X);

    /// <summary>The Euclidean length.</summary>
    public double Length => System.Math.Sqrt(LengthSquared);

    /// <summary>The squared length.</summary>
    public double LengthSquared => (X * X) + (Y * Y);

    /// <summary>The distance to another point.</summary>
    public double DistanceTo(Vec2 b) => (this - b).Length;

    /// <summary>The unit vector in the same direction, or zero if the length is below <paramref name="epsilon"/>.</summary>
    public Vec2 Normalized(double epsilon = 1e-12)
    {
        double len = Length;
        return len < epsilon ? Zero : this / len;
    }

    /// <summary>Linear interpolation between two points.</summary>
    public static Vec2 Lerp(Vec2 a, Vec2 b, double t) => a + ((b - a) * t);

    /// <inheritdoc/>
    public bool Equals(Vec2 other) => X.Equals(other.X) && Y.Equals(other.Y);

    /// <summary>True if every component differs by at most <paramref name="tolerance"/>.</summary>
    public bool ApproximatelyEquals(Vec2 other, double tolerance = 1e-9) =>
        System.Math.Abs(X - other.X) <= tolerance && System.Math.Abs(Y - other.Y) <= tolerance;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is Vec2 v && Equals(v);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(X, Y);

    /// <summary>Equality.</summary>
    public static bool operator ==(Vec2 a, Vec2 b) => a.Equals(b);

    /// <summary>Inequality.</summary>
    public static bool operator !=(Vec2 a, Vec2 b) => !a.Equals(b);

    /// <inheritdoc/>
    public override string ToString() =>
        string.Create(CultureInfo.InvariantCulture, $"({X}, {Y})");
}
