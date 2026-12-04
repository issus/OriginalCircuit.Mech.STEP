using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>
/// One piece of a profile boundary: a straight line or a circular arc, traversed from
/// <see cref="Start"/> to <see cref="End"/>. An optional <see cref="Name"/> flows into the
/// <see cref="Lineage.Segment"/> of every face swept from the segment, so features can select
/// those faces later.
/// </summary>
/// <param name="Start">The start point.</param>
/// <param name="End">The end point.</param>
/// <param name="Name">An optional name for the segment.</param>
public abstract record ProfileSegment(Vec2 Start, Vec2 End, string? Name)
{
    /// <summary>The length along the segment.</summary>
    public abstract double Length { get; }

    /// <summary>The point at fraction <paramref name="f"/> ∈ [0, 1] along the segment.</summary>
    public abstract Vec2 PointAt(double f);

    /// <summary>The unit tangent (direction of travel) at fraction <paramref name="f"/>.</summary>
    public abstract Vec2 TangentAt(double f);

    /// <summary>The same segment traversed the other way.</summary>
    public abstract ProfileSegment Reversed();

    /// <summary>The segment mapped by a similarity transform.</summary>
    public abstract ProfileSegment Transformed(Transform2 transform);

    /// <summary>The segment's unit tangent at its start.</summary>
    public Vec2 StartTangent => TangentAt(0);

    /// <summary>The segment's unit tangent at its end.</summary>
    public Vec2 EndTangent => TangentAt(1);

    /// <summary>This segment's contribution ½∫(x dy − y dx) to the enclosed area of a closed contour.</summary>
    internal abstract double AreaTerm { get; }

    /// <summary>The axis-aligned extent of the segment.</summary>
    internal abstract (Vec2 Min, Vec2 Max) Extent { get; }

    /// <summary>
    /// The fraction along the segment's carrier (infinite line or full circle) of a point on it;
    /// 0 at <see cref="Start"/>, 1 at <see cref="End"/>. Values outside [0, 1] lie beyond the ends.
    /// </summary>
    internal abstract double FractionOf(Vec2 point);

    /// <summary>A copy on the same carrier with new end points (trimmed or extended).</summary>
    internal abstract ProfileSegment WithEnds(Vec2 start, Vec2 end);

    /// <summary>The distance from a point to the segment (not its carrier).</summary>
    internal abstract double DistanceTo(Vec2 point);
}

/// <summary>A straight profile segment.</summary>
/// <param name="Start">The start point.</param>
/// <param name="End">The end point.</param>
/// <param name="Name">An optional name for the segment.</param>
public sealed record LineSegment(Vec2 Start, Vec2 End, string? Name = null) : ProfileSegment(Start, End, Name)
{
    /// <summary>The unit direction from start to end.</summary>
    public Vec2 Direction => (End - Start).Normalized();

    /// <inheritdoc/>
    public override double Length => Start.DistanceTo(End);

    /// <inheritdoc/>
    public override Vec2 PointAt(double f) => Vec2.Lerp(Start, End, f);

    /// <inheritdoc/>
    public override Vec2 TangentAt(double f) => Direction;

    /// <inheritdoc/>
    public override ProfileSegment Reversed() => new LineSegment(End, Start, Name);

    /// <inheritdoc/>
    public override ProfileSegment Transformed(Transform2 transform) =>
        new LineSegment(transform.Apply(Start), transform.Apply(End), Name);

    /// <inheritdoc/>
    internal override double AreaTerm => Start.Cross(End) / 2;

    /// <inheritdoc/>
    internal override (Vec2 Min, Vec2 Max) Extent =>
        (new Vec2(SMath.Min(Start.X, End.X), SMath.Min(Start.Y, End.Y)),
         new Vec2(SMath.Max(Start.X, End.X), SMath.Max(Start.Y, End.Y)));

    /// <inheritdoc/>
    internal override double FractionOf(Vec2 point)
    {
        Vec2 d = End - Start;
        return (point - Start).Dot(d) / d.LengthSquared;
    }

    /// <inheritdoc/>
    internal override ProfileSegment WithEnds(Vec2 start, Vec2 end) => this with { Start = start, End = end };

    /// <inheritdoc/>
    internal override double DistanceTo(Vec2 point) =>
        point.DistanceTo(PointAt(SMath.Clamp(FractionOf(point), 0, 1)));
}

/// <summary>
/// A circular arc about <see cref="Center"/> from <see cref="Start"/> to <see cref="End"/>,
/// counter-clockwise unless <see cref="Clockwise"/>. An arc always sweeps less than a full turn;
/// a full circle is two arcs.
/// </summary>
/// <param name="Start">The start point.</param>
/// <param name="End">The end point.</param>
/// <param name="Center">The arc centre (equidistant from both ends).</param>
/// <param name="Clockwise">True to run clockwise from start to end.</param>
/// <param name="Name">An optional name for the segment.</param>
public sealed record ArcSegment(Vec2 Start, Vec2 End, Vec2 Center, bool Clockwise = false, string? Name = null)
    : ProfileSegment(Start, End, Name)
{
    /// <summary>The radius (distance from the centre to the start).</summary>
    public double Radius => Start.DistanceTo(Center);

    /// <summary>The polar angle of the start point about the centre.</summary>
    public double StartAngle => Angle2(Start - Center);

    /// <summary>
    /// The signed sweep from start to end: positive counter-clockwise, negative clockwise, with
    /// magnitude in (0, 2π).
    /// </summary>
    public double Sweep
    {
        get
        {
            double ccw = Geometry2D.NormalizePositive(Angle2(End - Center) - StartAngle);
            return Clockwise ? -(ccw <= 0 ? 2 * SMath.PI : (2 * SMath.PI) - ccw) : (ccw <= 0 ? 2 * SMath.PI : ccw);
        }
    }

    /// <inheritdoc/>
    public override double Length => Radius * SMath.Abs(Sweep);

    /// <inheritdoc/>
    public override Vec2 PointAt(double f)
    {
        double a = StartAngle + (Sweep * f);
        return Center + (new Vec2(SMath.Cos(a), SMath.Sin(a)) * Radius);
    }

    /// <inheritdoc/>
    public override Vec2 TangentAt(double f)
    {
        double a = StartAngle + (Sweep * f);
        var t = new Vec2(-SMath.Sin(a), SMath.Cos(a));
        return Clockwise ? -t : t;
    }

    /// <inheritdoc/>
    public override ProfileSegment Reversed() => new ArcSegment(End, Start, Center, !Clockwise, Name);

    /// <inheritdoc/>
    public override ProfileSegment Transformed(Transform2 transform) =>
        new ArcSegment(transform.Apply(Start), transform.Apply(End), transform.Apply(Center), Clockwise ^ transform.IsReflection, Name);

    /// <inheritdoc/>
    internal override double AreaTerm
    {
        get
        {
            // ½∫(x dy − y dx) over x = cx + R cos θ, y = cy + R sin θ, θ from θ₀ to θ₀ + Δ:
            // ½[R·(cx·(sin θ₁ − sin θ₀) − cy·(cos θ₁ − cos θ₀)) + R²·Δ].
            double r = Radius, a0 = StartAngle, d = Sweep, a1 = a0 + d;
            return ((r * ((Center.X * (SMath.Sin(a1) - SMath.Sin(a0))) - (Center.Y * (SMath.Cos(a1) - SMath.Cos(a0))))) + (r * r * d)) / 2;
        }
    }

    /// <inheritdoc/>
    internal override (Vec2 Min, Vec2 Max) Extent
    {
        get
        {
            double minX = SMath.Min(Start.X, End.X), minY = SMath.Min(Start.Y, End.Y);
            double maxX = SMath.Max(Start.X, End.X), maxY = SMath.Max(Start.Y, End.Y);
            double r = Radius;
            for (int q = 0; q < 4; q++)
            {
                double f = FractionOf(Center + (new Vec2(SMath.Cos(q * SMath.PI / 2), SMath.Sin(q * SMath.PI / 2)) * r));
                if (f is > 0 and < 1)
                {
                    switch (q)
                    {
                        case 0: maxX = Center.X + r; break;
                        case 1: maxY = Center.Y + r; break;
                        case 2: minX = Center.X - r; break;
                        default: minY = Center.Y - r; break;
                    }
                }
            }

            return (new Vec2(minX, minY), new Vec2(maxX, maxY));
        }
    }

    /// <inheritdoc/>
    internal override double FractionOf(Vec2 point)
    {
        // The angle travelled from the start in the arc's direction, in [0, 2π); points in the
        // gap beyond the end that are nearer the start map to negative fractions.
        double sweep = SMath.Abs(Sweep);
        double delta = Geometry2D.NormalizePositive((Angle2(point - Center) - StartAngle) * (Clockwise ? -1 : 1));
        if (delta > sweep + (((2 * SMath.PI) - sweep) / 2))
        {
            delta -= 2 * SMath.PI;
        }

        return delta / sweep;
    }

    /// <inheritdoc/>
    internal override ProfileSegment WithEnds(Vec2 start, Vec2 end) => this with { Start = start, End = end };

    /// <inheritdoc/>
    internal override double DistanceTo(Vec2 point)
    {
        double f = FractionOf(point);
        if (f is >= 0 and <= 1)
        {
            return SMath.Abs(point.DistanceTo(Center) - Radius);
        }

        return SMath.Min(point.DistanceTo(Start), point.DistanceTo(End));
    }

    private static double Angle2(Vec2 v) => SMath.Atan2(v.Y, v.X);
}
