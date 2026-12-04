using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>
/// Chains lines and arcs into a closed contour, pen-plotter style: each call continues from where
/// the previous one ended. Start one with <see cref="Profile.Begin"/>.
/// </summary>
/// <example>
/// <code>
/// Profile tab = Profile.Begin(new Vec2(0, 0))
///     .LineTo(new Vec2(2, 0))
///     .TangentArcTo(new Vec2(2, 1))
///     .LineTo(new Vec2(0, 1), "top")
///     .Close();
/// </code>
/// </example>
public sealed class ProfileBuilder
{
    private readonly Vec2 _start;
    private readonly List<ProfileSegment> _segments = [];

    internal ProfileBuilder(Vec2 start)
    {
        _start = start;
        Current = start;
    }

    /// <summary>The current pen position.</summary>
    public Vec2 Current { get; private set; }

    /// <summary>A straight segment to <paramref name="end"/>.</summary>
    public ProfileBuilder LineTo(Vec2 end, string? name = null)
    {
        _segments.Add(new LineSegment(Current, end, name));
        Current = end;
        return this;
    }

    /// <summary>A straight segment by a relative offset.</summary>
    public ProfileBuilder LineBy(double dx, double dy, string? name = null) => LineTo(Current + new Vec2(dx, dy), name);

    /// <summary>An arc to <paramref name="end"/> about <paramref name="center"/>.</summary>
    /// <exception cref="InvalidProfileException">The end is not on the circle through the current point.</exception>
    public ProfileBuilder ArcTo(Vec2 end, Vec2 center, bool clockwise = false, string? name = null)
    {
        double r = Current.DistanceTo(center);
        if (SMath.Abs(end.DistanceTo(center) - r) > 1e-7 * SMath.Max(1, r))
        {
            throw new InvalidProfileException($"Arc end {end} is not on the circle of radius {r} about {center}.");
        }

        _segments.Add(new ArcSegment(Current, end, center, clockwise, name));
        Current = end;
        return this;
    }

    /// <summary>The arc from the current point through <paramref name="through"/> to <paramref name="end"/>.</summary>
    /// <exception cref="InvalidProfileException">The three points are collinear.</exception>
    public ProfileBuilder ArcThrough(Vec2 through, Vec2 end, string? name = null)
    {
        Vec2 a = Current;
        double d = 2 * (through - a).Cross(end - a);
        if (SMath.Abs(d) <= 1e-15)
        {
            throw new InvalidProfileException("An arc through three collinear points is not defined.");
        }

        // Circumcentre of (a, through, end), relative to a.
        Vec2 b = through - a, c = end - a;
        double bb = b.LengthSquared, cc = c.LengthSquared;
        var centre = a + new Vec2(((c.Y * bb) - (b.Y * cc)) / d, ((b.X * cc) - (c.X * bb)) / d);
        bool clockwise = (through - a).Cross(end - through) < 0;
        return ArcTo(end, centre, clockwise, name);
    }

    /// <summary>An arc to <paramref name="end"/> that leaves the current point tangent to the previous segment.</summary>
    /// <exception cref="InvalidOperationException">There is no previous segment.</exception>
    public ProfileBuilder TangentArcTo(Vec2 end, string? name = null)
    {
        if (_segments.Count == 0)
        {
            throw new InvalidOperationException("A tangent arc needs a previous segment to be tangent to.");
        }

        Vec2 t = _segments[^1].EndTangent;
        Vec2 n = t.Perp;
        Vec2 e = end - Current;
        double ne = n.Dot(e);
        if (SMath.Abs(ne) <= 1e-12 * e.Length)
        {
            return LineTo(end, name); // the end lies straight ahead
        }

        // The centre is on the normal at the current point, equidistant from both ends:
        // |Current + k·n − end|² = k²  ⇒  k = |e|² / (2 n·e). k > 0 turns left (counter-clockwise).
        double k = e.LengthSquared / (2 * ne);
        return ArcTo(end, Current + (n * k), k < 0, name);
    }

    /// <summary>Closes the contour (with a line back to the start if needed) and returns the profile.</summary>
    public Profile Close(string? name = null) => new(CloseContour(name));

    /// <summary>Closes the contour and returns it, for use as a hole or in a multi-contour profile.</summary>
    public Contour CloseContour(string? name = null)
    {
        if (Current.DistanceTo(_start) > 1e-9)
        {
            LineTo(_start, name);
        }

        return new Contour(_segments);
    }
}
