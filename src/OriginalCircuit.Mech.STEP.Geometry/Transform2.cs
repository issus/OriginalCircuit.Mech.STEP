using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Geometry;

/// <summary>
/// A 2D similarity transform p ↦ A·p + t, where A is a rotation (optionally with a reflection)
/// times a uniform scale. Restricting to similarities keeps circles circles, so sketches built
/// from lines and arcs stay exact under every transform.
/// </summary>
public readonly struct Transform2 : IEquatable<Transform2>
{
    private Transform2(double m00, double m01, double m10, double m11, Vec2 translation)
    {
        M00 = m00;
        M01 = m01;
        M10 = m10;
        M11 = m11;
        Translation = translation;
    }

    /// <summary>The identity transform.</summary>
    public static Transform2 Identity => new(1, 0, 0, 1, Vec2.Zero);

    /// <summary>Row 0, column 0 of the linear part.</summary>
    public double M00 { get; }

    /// <summary>Row 0, column 1 of the linear part.</summary>
    public double M01 { get; }

    /// <summary>Row 1, column 0 of the linear part.</summary>
    public double M10 { get; }

    /// <summary>Row 1, column 1 of the linear part.</summary>
    public double M11 { get; }

    /// <summary>The translation applied after the linear part.</summary>
    public Vec2 Translation { get; }

    /// <summary>The determinant of the linear part (negative for a reflection).</summary>
    public double Determinant => (M00 * M11) - (M01 * M10);

    /// <summary>True if the transform reverses orientation (contains a reflection).</summary>
    public bool IsReflection => Determinant < 0;

    /// <summary>The uniform scale factor.</summary>
    public double Scale => SMath.Sqrt(SMath.Abs(Determinant));

    /// <summary>A translation by <paramref name="offset"/>.</summary>
    public static Transform2 Translate(Vec2 offset) => new(1, 0, 0, 1, offset);

    /// <summary>A rotation by <paramref name="angle"/> (counter-clockwise) about <paramref name="centre"/> (origin if null).</summary>
    public static Transform2 Rotate(Angle angle, Vec2? centre = null)
    {
        double c = angle.Cos, s = angle.Sin;
        Vec2 o = centre ?? Vec2.Zero;
        var r = new Transform2(c, -s, s, c, Vec2.Zero);
        return new Transform2(c, -s, s, c, o - r.ApplyLinear(o));
    }

    /// <summary>A uniform scale by <paramref name="factor"/> about <paramref name="centre"/> (origin if null).</summary>
    /// <exception cref="ArgumentOutOfRangeException">The factor is not positive.</exception>
    public static Transform2 Scaled(double factor, Vec2? centre = null)
    {
        if (!(factor > 0))
        {
            throw new ArgumentOutOfRangeException(nameof(factor), "A scale factor must be positive.");
        }

        Vec2 o = centre ?? Vec2.Zero;
        return new Transform2(factor, 0, 0, factor, o - (o * factor));
    }

    /// <summary>A reflection in the line through <paramref name="point"/> along <paramref name="direction"/>.</summary>
    /// <exception cref="ArgumentException">The direction is zero.</exception>
    public static Transform2 Mirror(Vec2 point, Vec2 direction)
    {
        Vec2 d = direction.Normalized();
        if (d == Vec2.Zero)
        {
            throw new ArgumentException("A mirror axis needs a non-zero direction.", nameof(direction));
        }

        // Reflection across a line through the origin with unit direction d: 2·d·dᵀ − I.
        double m00 = (2 * d.X * d.X) - 1, m01 = 2 * d.X * d.Y, m11 = (2 * d.Y * d.Y) - 1;
        var r = new Transform2(m00, m01, m01, m11, Vec2.Zero);
        return new Transform2(m00, m01, m01, m11, point - r.ApplyLinear(point));
    }

    /// <summary>Applies the transform to a point.</summary>
    public Vec2 Apply(Vec2 p) => ApplyLinear(p) + Translation;

    /// <summary>Applies only the linear part (for directions).</summary>
    public Vec2 ApplyLinear(Vec2 v) => new((M00 * v.X) + (M01 * v.Y), (M10 * v.X) + (M11 * v.Y));

    /// <summary>The transform that applies <paramref name="first"/> and then <paramref name="second"/>.</summary>
    public static Transform2 operator *(Transform2 second, Transform2 first) => new(
        (second.M00 * first.M00) + (second.M01 * first.M10),
        (second.M00 * first.M01) + (second.M01 * first.M11),
        (second.M10 * first.M00) + (second.M11 * first.M10),
        (second.M10 * first.M01) + (second.M11 * first.M11),
        second.Apply(first.Translation));

    /// <inheritdoc/>
    public bool Equals(Transform2 other) =>
        M00.Equals(other.M00) && M01.Equals(other.M01) && M10.Equals(other.M10) && M11.Equals(other.M11) &&
        Translation.Equals(other.Translation);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is Transform2 t && Equals(t);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(M00, M01, M10, M11, Translation);

    /// <summary>Equality.</summary>
    public static bool operator ==(Transform2 a, Transform2 b) => a.Equals(b);

    /// <summary>Inequality.</summary>
    public static bool operator !=(Transform2 a, Transform2 b) => !a.Equals(b);
}
