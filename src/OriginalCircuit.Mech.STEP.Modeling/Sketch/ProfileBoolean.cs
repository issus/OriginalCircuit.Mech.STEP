using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>The 2D region boolean to perform.</summary>
public enum ProfileBooleanOp
{
    /// <summary>Points in either region.</summary>
    Union,

    /// <summary>Points in the first region but not the second.</summary>
    Subtract,

    /// <summary>Points in both regions.</summary>
    Intersect,
}

/// <summary>
/// Exact booleans on line/arc regions.
/// </summary>
/// <remarks>
/// The classic boundary-classification method: split both boundaries at every crossing, classify
/// each piece by whether its midpoint lies inside, outside or on the other region, keep the pieces
/// the operation needs (reversing the subtracted region's pieces), and chain them into closed
/// contours. Counter-clockwise results are outer contours; clockwise ones are holes assigned to
/// the smallest outer contour that contains them. Pieces stay on their original carriers (lines
/// and circles), so the result is exact, and keep their segment names.
/// </remarks>
internal static class ProfileBoolean
{
    private enum Where
    {
        Inside,
        Outside,
        OnSame,
        OnOpposite,
    }

    public static List<Profile> Apply(Profile a, Profile b, ProfileBooleanOp op)
    {
        List<ProfileSegment> sa = [.. a.Segments];
        List<ProfileSegment> sb = [.. b.Segments];
        double scale = SMath.Max(Extent(a), Extent(b));
        double tol = 1e-9 * SMath.Max(1, scale);

        // 1. Split points: every crossing of an A segment with a B segment, plus the ends of any
        //    overlapping stretch, recorded on both segments (as the same point).
        var splitsA = sa.Select(_ => new List<Vec2>()).ToList();
        var splitsB = sb.Select(_ => new List<Vec2>()).ToList();
        for (int i = 0; i < sa.Count; i++)
        {
            for (int j = 0; j < sb.Count; j++)
            {
                if (!ExtentsTouch(sa[i], sb[j], tol))
                {
                    continue;
                }

                foreach (Vec2 p in Geometry2D.CarrierIntersections(sa[i], sb[j]))
                {
                    if (OnSegment(sa[i], p, tol) && OnSegment(sb[j], p, tol))
                    {
                        splitsA[i].Add(p);
                        splitsB[j].Add(p);
                    }
                }

                // Coincident carriers do not intersect at isolated points; split each at the
                // other's ends instead.
                foreach (Vec2 p in (ReadOnlySpan<Vec2>)[sb[j].Start, sb[j].End])
                {
                    if (OnCarrier(sa[i], p, tol) && OnSegment(sa[i], p, tol))
                    {
                        splitsA[i].Add(p);
                    }
                }

                foreach (Vec2 p in (ReadOnlySpan<Vec2>)[sa[i].Start, sa[i].End])
                {
                    if (OnCarrier(sb[j], p, tol) && OnSegment(sb[j], p, tol))
                    {
                        splitsB[j].Add(p);
                    }
                }
            }
        }

        // 2. Pieces, classified against the other region.
        var kept = new List<ProfileSegment>();
        foreach ((ProfileSegment piece, Where where) in Pieces(sa, splitsA, tol).Select(p => (p, Classify(p, b, sb, tol))))
        {
            bool keep = op switch
            {
                ProfileBooleanOp.Union => where is Where.Outside or Where.OnSame,
                ProfileBooleanOp.Intersect => where is Where.Inside or Where.OnSame,
                _ => where is Where.Outside or Where.OnOpposite,
            };
            if (keep)
            {
                kept.Add(piece);
            }
        }

        foreach ((ProfileSegment piece, Where where) in Pieces(sb, splitsB, tol).Select(p => (p, Classify(p, a, sa, tol))))
        {
            switch (op)
            {
                case ProfileBooleanOp.Union when where == Where.Outside:
                case ProfileBooleanOp.Intersect when where == Where.Inside:
                    kept.Add(piece);
                    break;
                case ProfileBooleanOp.Subtract when where == Where.Inside:
                    kept.Add(piece.Reversed());
                    break;
            }
        }

        // 3. Chain into closed loops and sort them into regions.
        List<List<ProfileSegment>> loops = Chain(kept, tol);
        var outers = new List<Contour>();
        var holes = new List<Contour>();
        foreach (List<ProfileSegment> loop in loops)
        {
            Contour c = new(Merge(loop, tol));
            (c.IsCounterClockwise ? outers : holes).Add(c);
        }

        var holesOf = outers.Select(_ => new List<Contour>()).ToList();
        foreach (Contour h in holes)
        {
            Vec2 probe = h.Segments[0].PointAt(0.5);
            int best = -1;
            for (int i = 0; i < outers.Count; i++)
            {
                if (outers[i].Contains(probe) && (best < 0 || outers[i].SignedArea < outers[best].SignedArea))
                {
                    best = i;
                }
            }

            if (best < 0)
            {
                throw new InvalidProfileException("A boolean produced a hole outside every region (degenerate input).");
            }

            holesOf[best].Add(h);
        }

        return [.. outers.Select((o, i) => new Profile(o, holesOf[i]))];
    }

    private static double Extent(Profile p)
    {
        (Vec2 min, Vec2 max) = p.Bounds;
        return SMath.Max(SMath.Max(SMath.Abs(min.X), SMath.Abs(min.Y)), SMath.Max(SMath.Abs(max.X), SMath.Abs(max.Y)));
    }

    private static bool ExtentsTouch(ProfileSegment a, ProfileSegment b, double tol)
    {
        (Vec2 amin, Vec2 amax) = a.Extent;
        (Vec2 bmin, Vec2 bmax) = b.Extent;
        return !(amax.X < bmin.X - tol || bmax.X < amin.X - tol || amax.Y < bmin.Y - tol || bmax.Y < amin.Y - tol);
    }

    private static bool OnCarrier(ProfileSegment s, Vec2 p, double tol) => s switch
    {
        ArcSegment a => SMath.Abs(p.DistanceTo(a.Center) - a.Radius) <= tol,
        _ => Geometry2D.ProjectToCarrier(s, p).DistanceTo(p) <= tol,
    };

    private static bool OnSegment(ProfileSegment s, Vec2 p, double tol)
    {
        double f = s.FractionOf(p);
        double e = tol / SMath.Max(s.Length, tol);
        return f >= -e && f <= 1 + e;
    }

    /// <summary>Splits each segment at its split points (sorted along it), dropping slivers.</summary>
    private static IEnumerable<ProfileSegment> Pieces(List<ProfileSegment> segs, List<List<Vec2>> splits, double tol)
    {
        for (int i = 0; i < segs.Count; i++)
        {
            ProfileSegment s = segs[i];
            var points = new List<(double F, Vec2 P)> { (0, s.Start) };
            foreach (Vec2 p in splits[i])
            {
                double f = s.FractionOf(p);
                if (p.DistanceTo(s.Start) > tol && p.DistanceTo(s.End) > tol)
                {
                    points.Add((f, p));
                }
            }

            points.Add((1, s.End));
            points.Sort((x, y) => x.F.CompareTo(y.F));
            for (int k = 0; k + 1 < points.Count; k++)
            {
                if (points[k].P.DistanceTo(points[k + 1].P) > tol)
                {
                    yield return s.WithEnds(points[k].P, points[k + 1].P);
                }
            }
        }
    }

    /// <summary>Where a piece lies relative to the other region, judged at its midpoint.</summary>
    private static Where Classify(ProfileSegment piece, Profile other, List<ProfileSegment> otherSegments, double tol)
    {
        Vec2 mid = piece.PointAt(0.5);
        foreach (ProfileSegment s in otherSegments)
        {
            if (s.DistanceTo(mid) <= tol * 10)
            {
                Vec2 ts = s.TangentAt(SMath.Clamp(s.FractionOf(mid), 0, 1));
                return ts.Dot(piece.TangentAt(0.5)) > 0 ? Where.OnSame : Where.OnOpposite;
            }
        }

        return other.Contains(mid) ? Where.Inside : Where.Outside;
    }

    /// <summary>
    /// Links pieces end to start into closed loops. Where several pieces leave one point (regions
    /// touching at a vertex) the sharpest right turn is taken, which keeps the loops separate.
    /// </summary>
    private static List<List<ProfileSegment>> Chain(List<ProfileSegment> pieces, double tol)
    {
        var used = new bool[pieces.Count];
        var loops = new List<List<ProfileSegment>>();
        for (int first = 0; first < pieces.Count; first++)
        {
            if (used[first])
            {
                continue;
            }

            var loop = new List<ProfileSegment> { pieces[first] };
            used[first] = true;
            while (loop[^1].End.DistanceTo(loop[0].Start) > tol)
            {
                ProfileSegment last = loop[^1];
                int next = -1;
                double bestTurn = double.PositiveInfinity;
                for (int k = 0; k < pieces.Count; k++)
                {
                    if (used[k] || pieces[k].Start.DistanceTo(last.End) > tol)
                    {
                        continue;
                    }

                    double turn = Geometry2D.Turn(last.EndTangent, pieces[k].StartTangent);
                    if (turn < bestTurn)
                    {
                        bestTurn = turn;
                        next = k;
                    }
                }

                if (next < 0)
                {
                    throw new InvalidProfileException($"A boolean left an open boundary at {last.End} (degenerate or touching input).");
                }

                used[next] = true;
                loop.Add(pieces[next]);
            }

            loops.Add(loop);
        }

        return loops;
    }

    /// <summary>Re-joins consecutive pieces that lie on one carrier with the same name and direction.</summary>
    private static List<ProfileSegment> Merge(List<ProfileSegment> loop, double tol)
    {
        bool Joinable(ProfileSegment x, ProfileSegment y) => x.Name == y.Name && (x, y) switch
        {
            (LineSegment lx, LineSegment ly) => lx.Direction.Cross(ly.Direction) is var c && SMath.Abs(c) <= 1e-12 && lx.Direction.Dot(ly.Direction) > 0,
            (ArcSegment ax, ArcSegment ay) => ax.Clockwise == ay.Clockwise && ax.Center.DistanceTo(ay.Center) <= tol &&
                                              SMath.Abs(ax.Radius - ay.Radius) <= tol && SMath.Abs(ax.Sweep + ay.Sweep) < 2 * SMath.PI - 1e-6,
            _ => false,
        };

        var result = new List<ProfileSegment>(loop);
        bool changed = true;
        while (changed && result.Count > 2)
        {
            changed = false;
            for (int i = 0; i < result.Count && result.Count > 2; i++)
            {
                int j = (i + 1) % result.Count;
                if (Joinable(result[i], result[j]))
                {
                    ProfileSegment joined = result[i].WithEnds(result[i].Start, result[j].End);
                    if (j == 0)
                    {
                        result[0] = joined;
                        result.RemoveAt(i);
                    }
                    else
                    {
                        result[i] = joined;
                        result.RemoveAt(j);
                    }

                    changed = true;
                }
            }
        }

        return result;
    }
}
