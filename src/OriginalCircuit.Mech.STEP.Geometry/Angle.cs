using System.Globalization;

namespace OriginalCircuit.Mech.STEP.Geometry;

/// <summary>
/// A plane angle. Stored in radians (STEP's angle unit); constructed from degrees with
/// <see cref="Deg"/> or the <c>30.Deg()</c> extension so modelling code can use the units found on
/// datasheet drawings without conversion mistakes.
/// </summary>
public readonly struct Angle : IEquatable<Angle>, IComparable<Angle>
{
    private Angle(double radians) => Radians = radians;

    /// <summary>The angle in radians.</summary>
    public double Radians { get; }

    /// <summary>The angle in degrees.</summary>
    public double Degrees => Radians * (180.0 / System.Math.PI);

    /// <summary>The zero angle.</summary>
    public static Angle Zero => default;

    /// <summary>An angle from degrees.</summary>
    public static Angle Deg(double degrees) => new(degrees * (System.Math.PI / 180.0));

    /// <summary>An angle from radians.</summary>
    public static Angle Rad(double radians) => new(radians);

    /// <summary>The tangent of the angle.</summary>
    public double Tan => System.Math.Tan(Radians);

    /// <summary>The sine of the angle.</summary>
    public double Sin => System.Math.Sin(Radians);

    /// <summary>The cosine of the angle.</summary>
    public double Cos => System.Math.Cos(Radians);

    /// <summary>Sum.</summary>
    public static Angle operator +(Angle a, Angle b) => new(a.Radians + b.Radians);

    /// <summary>Difference.</summary>
    public static Angle operator -(Angle a, Angle b) => new(a.Radians - b.Radians);

    /// <summary>Negation.</summary>
    public static Angle operator -(Angle a) => new(-a.Radians);

    /// <summary>Scaling.</summary>
    public static Angle operator *(Angle a, double s) => new(a.Radians * s);

    /// <inheritdoc/>
    public int CompareTo(Angle other) => Radians.CompareTo(other.Radians);

    /// <inheritdoc/>
    public bool Equals(Angle other) => Radians.Equals(other.Radians);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is Angle a && Equals(a);

    /// <inheritdoc/>
    public override int GetHashCode() => Radians.GetHashCode();

    /// <summary>Equality.</summary>
    public static bool operator ==(Angle a, Angle b) => a.Equals(b);

    /// <summary>Inequality.</summary>
    public static bool operator !=(Angle a, Angle b) => !a.Equals(b);

    /// <summary>Less than.</summary>
    public static bool operator <(Angle a, Angle b) => a.Radians < b.Radians;

    /// <summary>Greater than.</summary>
    public static bool operator >(Angle a, Angle b) => a.Radians > b.Radians;

    /// <summary>Less than or equal.</summary>
    public static bool operator <=(Angle a, Angle b) => a.Radians <= b.Radians;

    /// <summary>Greater than or equal.</summary>
    public static bool operator >=(Angle a, Angle b) => a.Radians >= b.Radians;

    /// <inheritdoc/>
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Degrees}°");
}

/// <summary>Literal helpers for <see cref="Angle"/>: <c>3.Deg()</c>, <c>0.5.Rad()</c>.</summary>
public static class AngleExtensions
{
    /// <summary>An angle of this many degrees.</summary>
    public static Angle Deg(this double degrees) => Angle.Deg(degrees);

    /// <summary>An angle of this many degrees.</summary>
    public static Angle Deg(this int degrees) => Angle.Deg(degrees);

    /// <summary>An angle of this many radians.</summary>
    public static Angle Rad(this double radians) => Angle.Rad(radians);
}
