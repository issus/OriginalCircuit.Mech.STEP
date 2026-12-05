using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>
/// A closed chain of line and arc segments: each segment starts where the previous one ends and
/// the last ends at the first's start. Construction snaps the joints (within the sketch
/// tolerance) so the chain closes exactly.
/// </summary>
public sealed class Contour
{
    /// <summary>Creates a contour from a closed chain of segments.</summary>
    /// <exception cref="InvalidProfileException">Fewer than two segments, a gap between segments, a degenerate segment, or zero area.</exception>
    public Contour(IEnumerable<ProfileSegment> segments)
    {
        ArgumentNullException.ThrowIfNull(segments);
        List<ProfileSegment> list = [.. segments];
        if (list.Count < 2)
        {
            throw new InvalidProfileException("A contour needs at least two segments.");
        }

        double scale = 1;
        foreach (ProfileSegment s in list)
        {
            scale = SMath.Max(scale, SMath.Max(s.Start.Length, s.End.Length));
        }

        double gapTol = 1e-7 * scale;
        for (int i = 0; i < list.Count; i++)
        {
            ProfileSegment prev = list[(i + list.Count - 1) % list.Count];
            ProfileSegment cur = list[i];
            if (prev.End.DistanceTo(cur.Start) > gapTol)
            {
                throw new InvalidProfileException($"Segment {i} starts at {cur.Start} but the previous segment ends at {prev.End}.");
            }

            if (cur.Start.DistanceTo(cur.End) <= gapTol)
            {
                throw new InvalidProfileException($"Segment {i} has zero length.");
            }

            if (cur is ArcSegment arc && SMath.Abs(arc.End.DistanceTo(arc.Center) - arc.Radius) > gapTol)
            {
                throw new InvalidProfileException($"Arc segment {i} ends are not equidistant from its centre {arc.Center}.");
            }

            // Snap the joint exactly so downstream vertices are shared, not merely close.
            list[i] = cur.WithEnds(prev.End, cur.End);
        }

        // Re-snap the last segment's end to the (possibly snapped) first start.
        list[^1] = list[^1].WithEnds(list[^1].Start, list[0].Start);
        Segments = list;
        SignedArea = list.Sum(s => s.AreaTerm);
        if (SMath.Abs(SignedArea) <= 1e-12 * scale * scale)
        {
            throw new InvalidProfileException("A contour must enclose a non-zero area.");
        }
    }

    private Contour(List<ProfileSegment> segments, double signedArea)
    {
        Segments = segments;
        SignedArea = signedArea;
    }

    /// <summary>The segments, in traversal order.</summary>
    public IReadOnlyList<ProfileSegment> Segments { get; }

    /// <summary>The enclosed area, positive when the contour runs counter-clockwise.</summary>
    public double SignedArea { get; }

    /// <summary>True if the contour runs counter-clockwise.</summary>
    public bool IsCounterClockwise => SignedArea > 0;

    /// <summary>The total boundary length.</summary>
    public double Length => Segments.Sum(s => s.Length);

    /// <summary>The axis-aligned bounds.</summary>
    public (Vec2 Min, Vec2 Max) Bounds
    {
        get
        {
            double minX = double.PositiveInfinity, minY = double.PositiveInfinity;
            double maxX = double.NegativeInfinity, maxY = double.NegativeInfinity;
            foreach (ProfileSegment s in Segments)
            {
                (Vec2 lo, Vec2 hi) = s.Extent;
                minX = SMath.Min(minX, lo.X);
                minY = SMath.Min(minY, lo.Y);
                maxX = SMath.Max(maxX, hi.X);
                maxY = SMath.Max(maxY, hi.Y);
            }

            return (new Vec2(minX, minY), new Vec2(maxX, maxY));
        }
    }

    /// <summary>The same contour traversed the other way (segment order and directions reversed).</summary>
    public Contour Reversed()
    {
        var list = new List<ProfileSegment>(Segments.Count);
        for (int i = Segments.Count - 1; i >= 0; i--)
        {
            list.Add(Segments[i].Reversed());
        }

        return new Contour(list, -SignedArea);
    }

    /// <summary>The contour mapped by a similarity transform (a reflection reverses its direction).</summary>
    public Contour Transformed(Transform2 transform) =>
        new(Segments.Select(s => s.Transformed(transform)).ToList(), SignedArea * transform.Determinant);

    /// <summary>
    /// True if <paramref name="point"/> is strictly inside the contour (even–odd rule with exact
    /// arc crossings). Points on the boundary give an unspecified answer.
    /// </summary>
    public bool Contains(Vec2 point) => Crossings(point) % 2 == 1;

    /// <summary>
    /// The corners of the contour. Corner <c>i</c> is where segment <c>i − 1</c> meets segment
    /// <c>i</c> (the start of segment <c>i</c>).
    /// </summary>
    public IReadOnlyList<ProfileCorner> CornersOf(int contourIndex)
    {
        var corners = new List<ProfileCorner>(Segments.Count);
        for (int i = 0; i < Segments.Count; i++)
        {
            ProfileSegment prev = Segments[(i + Segments.Count - 1) % Segments.Count];
            double turn = Geometry2D.Turn(prev.EndTangent, Segments[i].StartTangent);
            corners.Add(new ProfileCorner(contourIndex, i, Segments[i].Start, turn));
        }

        return corners;
    }

    /// <summary>A contour with the given segments (already closed), skipping validation.</summary>
    internal static Contour Trusted(List<ProfileSegment> segments) => new(segments, segments.Sum(s => s.AreaTerm));

    /// <summary>The number of times a ray from <paramref name="p"/> towards +X crosses the contour.</summary>
    internal int Crossings(Vec2 p)
    {
        int count = 0;
        foreach (ProfileSegment s in Segments)
        {
            switch (s)
            {
                case LineSegment l:
                    if ((l.Start.Y > p.Y) != (l.End.Y > p.Y))
                    {
                        double x = l.Start.X + ((l.End.X - l.Start.X) * (p.Y - l.Start.Y) / (l.End.Y - l.Start.Y));
                        if (x > p.X)
                        {
                            count++;
                        }
                    }

                    break;

                case ArcSegment a:
                    count += ArcCrossings(a, p);
                    break;
            }
        }

        return count;
    }

    /// <summary>
    /// Ray crossings of one arc, with the same half-open rule as for lines: a crossing counts if it
    /// lies strictly right of <paramref name="p"/>, and an arc end exactly at the ray's height
    /// counts as "above".
    /// </summary>
    private static int ArcCrossings(ArcSegment a, Vec2 p)
    {
        double dy = p.Y - a.Center.Y;
        double r = a.Radius;

        // A ray at the circle's top or bottom only touches it, at x = centre. That touch is no
        // crossing, unless an arc end lies there: then the boundary may run on from a line that
        // ends at the same point, and the end rule below must see it. The comparison has a
        // tolerance because centre ± r and the end's stored Y need not round alike (0.75 − 0.15).
        double grazing = 1e-12 * SMath.Max(1, r);
        if (SMath.Abs(dy) > r + grazing)
        {
            return 0;
        }

        bool touches = SMath.Abs(dy) >= r - grazing;
        double dx = touches ? 0 : SMath.Sqrt((r * r) - (dy * dy));
        int count = 0;
        foreach (double x in touches ? (ReadOnlySpan<double>)[a.Center.X] : [a.Center.X - dx, a.Center.X + dx])
        {
            if (x <= p.X)
            {
                continue;
            }

            var q = new Vec2(x, p.Y);
            double f = a.FractionOf(q);
            if (f is > 1e-12 and < 1 - 1e-12)
            {
                if (!touches)
                {
                    count++;
                }
            }
            else if (SMath.Abs(f) <= 1e-12 || SMath.Abs(f - 1) <= 1e-12)
            {
                // The ray passes through an arc end. Count it only when the arc continues on the
                // "below" side there, matching the line rule (start.Y > p.Y) != (end.Y > p.Y).
                Vec2 inner = a.PointAt(f <= 0.5 ? 1e-6 : 1 - 1e-6);
                Vec2 endPoint = f <= 0.5 ? a.Start : a.End;
                if ((endPoint.Y > p.Y) != (inner.Y > p.Y))
                {
                    count++;
                }
            }
        }

        return count;
    }
}

/// <summary>
/// A corner of a profile contour: where one segment ends and the next begins.
/// </summary>
/// <param name="Contour">The contour index (0 = outer, then holes).</param>
/// <param name="Index">The index of the segment that starts at the corner.</param>
/// <param name="Point">The corner position.</param>
/// <param name="Turn">The signed turn angle in radians; positive turns left (into the region).</param>
public sealed record ProfileCorner(int Contour, int Index, Vec2 Point, double Turn)
{
    /// <summary>True if the segments meet smoothly (no corner to treat).</summary>
    public bool IsTangent => SMath.Abs(Turn) <= 1e-9;

    /// <summary>True for a convex corner of the region (a left turn when the region is on the left).</summary>
    public bool IsConvex => Turn > 1e-9;

    /// <summary>True for a concave (re-entrant) corner of the region.</summary>
    public bool IsConcave => Turn < -1e-9;
}
