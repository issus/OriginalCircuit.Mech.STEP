using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>Exact 2D helpers for line/arc sketches: angle normalisation and carrier intersections.</summary>
internal static class Geometry2D
{
    /// <summary>Points closer than this are the same sketch point.</summary>
    public const double Tolerance = 1e-9;

    /// <summary>Tangent directions whose cross product is below this meet smoothly (G1).</summary>
    public const double TangentTolerance = 1e-9;

    /// <summary>The angle reduced to [0, 2π).</summary>
    public static double NormalizePositive(double angle)
    {
        double twoPi = 2 * SMath.PI;
        double a = angle % twoPi;
        if (a < 0)
        {
            a += twoPi;
        }

        return a >= twoPi ? 0 : a;
    }

    /// <summary>The signed turn from direction <paramref name="a"/> to <paramref name="b"/> in (−π, π]; positive is a left turn.</summary>
    public static double Turn(Vec2 a, Vec2 b) => SMath.Atan2(a.Cross(b), a.Dot(b));

    /// <summary>
    /// The intersections of the carriers (infinite line or full circle) of two segments. Tangent
    /// contacts are returned once.
    /// </summary>
    public static List<Vec2> CarrierIntersections(ProfileSegment a, ProfileSegment b) => (a, b) switch
    {
        (LineSegment la, LineSegment lb) => LineLine(la.Start, la.End - la.Start, lb.Start, lb.End - lb.Start),
        (LineSegment la, ArcSegment cb) => LineCircle(la.Start, la.End - la.Start, cb.Center, cb.Radius),
        (ArcSegment ca, LineSegment lb) => LineCircle(lb.Start, lb.End - lb.Start, ca.Center, ca.Radius),
        (ArcSegment ca, ArcSegment cb) => CircleCircle(ca.Center, ca.Radius, cb.Center, cb.Radius),
        _ => [],
    };

    /// <summary>The intersection of two infinite lines (none if parallel).</summary>
    public static List<Vec2> LineLine(Vec2 p, Vec2 d, Vec2 q, Vec2 e)
    {
        double den = d.Cross(e);
        if (SMath.Abs(den) <= 1e-15 * d.Length * e.Length)
        {
            return [];
        }

        double t = (q - p).Cross(e) / den;
        return [p + (d * t)];
    }

    /// <summary>The intersections of an infinite line with a circle.</summary>
    public static List<Vec2> LineCircle(Vec2 p, Vec2 d, Vec2 c, double r)
    {
        Vec2 u = d.Normalized();
        double along = (c - p).Dot(u);
        Vec2 foot = p + (u * along);
        double h2 = (r * r) - (foot.DistanceTo(c) * foot.DistanceTo(c));
        if (h2 < -Tolerance * r)
        {
            return [];
        }

        if (h2 <= Tolerance * Tolerance)
        {
            return [foot];
        }

        double h = SMath.Sqrt(h2);
        return [foot - (u * h), foot + (u * h)];
    }

    /// <summary>The intersections of two circles (none if concentric).</summary>
    public static List<Vec2> CircleCircle(Vec2 c0, double r0, Vec2 c1, double r1)
    {
        Vec2 d = c1 - c0;
        double dist = d.Length;
        if (dist <= Tolerance)
        {
            return [];
        }

        // Radical line: the chord's foot lies a = (d² + r0² − r1²) / 2d from c0 along d.
        double a = ((dist * dist) + (r0 * r0) - (r1 * r1)) / (2 * dist);
        double h2 = (r0 * r0) - (a * a);
        Vec2 u = d / dist;
        Vec2 foot = c0 + (u * a);
        if (h2 < -Tolerance * SMath.Max(r0, r1))
        {
            return [];
        }

        if (h2 <= Tolerance * Tolerance)
        {
            return [foot];
        }

        double h = SMath.Sqrt(h2);
        return [foot - (u.Perp * h), foot + (u.Perp * h)];
    }

    /// <summary>The candidate nearest to <paramref name="target"/>, or null if there are none.</summary>
    public static Vec2? Nearest(List<Vec2> candidates, Vec2 target)
    {
        Vec2? best = null;
        double bestD = double.PositiveInfinity;
        foreach (Vec2 c in candidates)
        {
            double dd = c.DistanceTo(target);
            if (dd < bestD)
            {
                bestD = dd;
                best = c;
            }
        }

        return best;
    }

    /// <summary>
    /// The segment's carrier offset by <paramref name="distance"/> to its left (negative: right).
    /// A line shifts sideways; an arc changes radius about the same centre. Returns null if an
    /// arc's radius collapses to zero or below.
    /// </summary>
    public static ProfileSegment? OffsetLeft(ProfileSegment s, double distance)
    {
        switch (s)
        {
            case LineSegment l:
            {
                Vec2 n = l.Direction.Perp * distance;
                return l with { Start = l.Start + n, End = l.End + n };
            }

            case ArcSegment a:
            {
                // The left of a counter-clockwise arc is its centre side.
                double r = a.Radius + (a.Clockwise ? distance : -distance);
                if (r <= Tolerance)
                {
                    return null;
                }

                Vec2 s0 = a.Center + ((a.Start - a.Center).Normalized() * r);
                Vec2 s1 = a.Center + ((a.End - a.Center).Normalized() * r);
                return a with { Start = s0, End = s1 };
            }

            default:
                throw new NotSupportedException(s.GetType().Name);
        }
    }

    /// <summary>The point of a segment's carrier nearest <paramref name="p"/> (foot of the perpendicular / radial projection).</summary>
    public static Vec2 ProjectToCarrier(ProfileSegment s, Vec2 p) => s switch
    {
        LineSegment l => l.Start + (l.Direction * (p - l.Start).Dot(l.Direction)),
        ArcSegment a => a.Center + ((p - a.Center).Normalized() * a.Radius),
        _ => throw new NotSupportedException(s.GetType().Name),
    };
}
