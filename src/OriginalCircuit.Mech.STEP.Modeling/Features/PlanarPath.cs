using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>
/// A tangent-continuous path in a workplane, made of straight runs and circular bends: the spine
/// for <see cref="Feature.Sweep"/>. Each call returns a new path with the piece appended.
/// </summary>
/// <example>
/// A gull-wing lead drawn in the XZ plane, leaving the body horizontally:
/// <code>
/// PlanarPath.Begin(Workplane.XZ, new Vec2(0, 0.35), Vec2.UnitX)
///     .Line(0.2).Arc(0.15, Angle.Deg(-75)).Line(0.25).Arc(0.15, Angle.Deg(75)).Line(0.4);
/// </code>
/// </example>
public sealed class PlanarPath
{
    private PlanarPath(Workplane plane, Vec2 start, Vec2 startDirection, IReadOnlyList<PathPiece> pieces, Vec2 end, Vec2 endDirection)
    {
        Plane = plane;
        Start = start;
        StartDirection = startDirection;
        Pieces = pieces;
        End = end;
        EndDirection = endDirection;
    }

    /// <summary>The plane the path lies in.</summary>
    public Workplane Plane { get; }

    /// <summary>The start point, in workplane coordinates.</summary>
    public Vec2 Start { get; }

    /// <summary>The unit direction of travel at the start.</summary>
    public Vec2 StartDirection { get; }

    /// <summary>The pieces, in order.</summary>
    public IReadOnlyList<PathPiece> Pieces { get; }

    /// <summary>The current end point.</summary>
    public Vec2 End { get; }

    /// <summary>The unit direction of travel at the end.</summary>
    public Vec2 EndDirection { get; }

    /// <summary>The total length along the path.</summary>
    public double Length => Pieces.Sum(p => p.Length);

    /// <summary>Starts a path at <paramref name="start"/> heading along <paramref name="direction"/>.</summary>
    /// <exception cref="ArgumentException">A zero direction.</exception>
    public static PlanarPath Begin(Workplane plane, Vec2 start, Vec2 direction)
    {
        if (direction.Length <= 1e-12)
        {
            throw new ArgumentException("The start direction must be non-zero.", nameof(direction));
        }

        Vec2 d = direction.Normalized();
        return new PlanarPath(plane, start, d, [], start, d);
    }

    /// <summary>Appends a straight run of <paramref name="length"/> in the current direction.</summary>
    /// <exception cref="ArgumentException">A length that is not positive.</exception>
    public PlanarPath Line(double length)
    {
        if (!(length > 0) || !double.IsFinite(length))
        {
            throw new ArgumentException("A straight run needs a positive length.", nameof(length));
        }

        Vec2 end = End + (EndDirection * length);
        return Append(new LinePiece(End, end), end, EndDirection);
    }

    /// <summary>
    /// Appends a circular bend of <paramref name="radius"/> (of the path itself) turning by
    /// <paramref name="turn"/>: positive turns left (counter-clockwise about the workplane normal),
    /// negative right.
    /// </summary>
    /// <exception cref="ArgumentException">A radius that is not positive, or a turn of zero or more than a full turn.</exception>
    public PlanarPath Arc(double radius, Angle turn)
    {
        if (!(radius > 0) || !double.IsFinite(radius))
        {
            throw new ArgumentException("A bend needs a positive radius.", nameof(radius));
        }

        double phi = turn.Radians;
        if (SMath.Abs(phi) <= 1e-12 || SMath.Abs(phi) >= 2 * SMath.PI)
        {
            throw new ArgumentException($"A bend must turn by more than 0° and less than 360° (got {turn}).", nameof(turn));
        }

        // The centre lies to the left of travel for a left turn, to the right for a right turn.
        Vec2 left = EndDirection.Perp;
        Vec2 centre = End + (left * (radius * SMath.Sign(phi)));
        Vec2 end = centre + Rotate(End - centre, phi);
        return Append(new BendPiece(End, end, centre, radius, phi), end, Rotate(EndDirection, phi));
    }

    private PlanarPath Append(PathPiece piece, Vec2 end, Vec2 direction) =>
        new(Plane, Start, StartDirection, [.. Pieces, piece], end, direction.Normalized());

    private static Vec2 Rotate(Vec2 v, double a) =>
        new((v.X * SMath.Cos(a)) - (v.Y * SMath.Sin(a)), (v.X * SMath.Sin(a)) + (v.Y * SMath.Cos(a)));
}

/// <summary>A piece of a <see cref="PlanarPath"/>, in workplane coordinates.</summary>
/// <param name="Start">Where the piece starts.</param>
/// <param name="End">Where it ends.</param>
public abstract record PathPiece(Vec2 Start, Vec2 End)
{
    /// <summary>The length along the piece.</summary>
    public abstract double Length { get; }
}

/// <summary>A straight run.</summary>
public sealed record LinePiece(Vec2 Start, Vec2 End) : PathPiece(Start, End)
{
    /// <inheritdoc/>
    public override double Length => Start.DistanceTo(End);
}

/// <summary>A circular bend about <paramref name="Center"/>, turning by <paramref name="Turn"/> radians (positive = left).</summary>
public sealed record BendPiece(Vec2 Start, Vec2 End, Vec2 Center, double Radius, double Turn) : PathPiece(Start, End)
{
    /// <inheritdoc/>
    public override double Length => Radius * SMath.Abs(Turn);
}
