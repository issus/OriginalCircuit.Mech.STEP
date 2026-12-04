using System.Globalization;

namespace OriginalCircuit.Mech.STEP.Geometry;

/// <summary>
/// An immutable axis-aligned bounding box. <see cref="Empty"/> contains nothing and is the
/// identity for <see cref="Union(Vec3)"/>.
/// </summary>
public readonly struct Box3 : IEquatable<Box3>
{
    /// <summary>Creates a box from its minimum and maximum corners.</summary>
    public Box3(Vec3 min, Vec3 max)
    {
        Min = min;
        Max = max;
    }

    /// <summary>The empty box (min = +∞, max = −∞).</summary>
    public static Box3 Empty { get; } = new(
        new Vec3(double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity),
        new Vec3(double.NegativeInfinity, double.NegativeInfinity, double.NegativeInfinity));

    /// <summary>The minimum corner.</summary>
    public Vec3 Min { get; }

    /// <summary>The maximum corner.</summary>
    public Vec3 Max { get; }

    /// <summary>True if the box contains no points.</summary>
    public bool IsEmpty => Min.X > Max.X || Min.Y > Max.Y || Min.Z > Max.Z;

    /// <summary>The extents along each axis (zero for an empty box).</summary>
    public Vec3 Size => IsEmpty ? Vec3.Zero : Max - Min;

    /// <summary>The centre point.</summary>
    public Vec3 Center => (Min + Max) * 0.5;

    /// <summary>A box from a centre point and full extents.</summary>
    public static Box3 FromCenterSize(Vec3 center, Vec3 size) =>
        new(center - (size * 0.5), center + (size * 0.5));

    /// <summary>The smallest box containing this box and a point.</summary>
    public Box3 Union(Vec3 p) => new(
        new Vec3(System.Math.Min(Min.X, p.X), System.Math.Min(Min.Y, p.Y), System.Math.Min(Min.Z, p.Z)),
        new Vec3(System.Math.Max(Max.X, p.X), System.Math.Max(Max.Y, p.Y), System.Math.Max(Max.Z, p.Z)));

    /// <summary>The smallest box containing both boxes.</summary>
    public Box3 Union(Box3 other) => other.IsEmpty ? this : Union(other.Min).Union(other.Max);

    /// <summary>True if the point lies inside the box, expanded by <paramref name="tolerance"/>.</summary>
    public bool Contains(Vec3 p, double tolerance = 0) =>
        p.X >= Min.X - tolerance && p.X <= Max.X + tolerance &&
        p.Y >= Min.Y - tolerance && p.Y <= Max.Y + tolerance &&
        p.Z >= Min.Z - tolerance && p.Z <= Max.Z + tolerance;

    /// <summary>True if <paramref name="other"/> lies inside this box, expanded by <paramref name="tolerance"/>.</summary>
    public bool Contains(Box3 other, double tolerance = 0) =>
        other.IsEmpty || (Contains(other.Min, tolerance) && Contains(other.Max, tolerance));

    /// <summary>The box grown by <paramref name="amount"/> on every side.</summary>
    public Box3 Inflate(double amount)
    {
        var d = new Vec3(amount, amount, amount);
        return IsEmpty ? this : new Box3(Min - d, Max + d);
    }

    /// <inheritdoc/>
    public bool Equals(Box3 other) => Min.Equals(other.Min) && Max.Equals(other.Max);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is Box3 b && Equals(b);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Min, Max);

    /// <summary>Equality.</summary>
    public static bool operator ==(Box3 a, Box3 b) => a.Equals(b);

    /// <summary>Inequality.</summary>
    public static bool operator !=(Box3 a, Box3 b) => !a.Equals(b);

    /// <inheritdoc/>
    public override string ToString() =>
        IsEmpty ? "Box3.Empty" : string.Create(CultureInfo.InvariantCulture, $"[{Min} .. {Max}]");
}
