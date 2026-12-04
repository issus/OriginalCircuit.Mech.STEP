using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling;

public sealed partial class Profile
{
    private const double FractionTolerance = 1e-9;

    /// <summary>
    /// Rounds the selected sharp corners with arcs of radius <paramref name="radius"/>, tangent to
    /// both neighbouring segments (lines or arcs). Concave corners get a concave round.
    /// </summary>
    /// <exception cref="InvalidProfileException">The round does not fit (too large for a segment or arc).</exception>
    public Profile FilletCorners(CornerQuery corners, double radius, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(corners);
        var treatment = EdgeTreatment.Fillet(radius);
        return TreatCorners(c => corners.Matches(c) ? (treatment, name) : null);
    }

    /// <summary>Bevels the selected sharp corners, cutting back <paramref name="distance"/> along both segments.</summary>
    /// <exception cref="InvalidProfileException">A setback is longer than its segment.</exception>
    public Profile ChamferCorners(CornerQuery corners, double distance, string? name = null) =>
        ChamferCorners(corners, distance, distance, name);

    /// <summary>
    /// Bevels the selected sharp corners, cutting back <paramref name="distance1"/> along the
    /// incoming segment and <paramref name="distance2"/> along the outgoing one (arc length on arcs).
    /// </summary>
    public Profile ChamferCorners(CornerQuery corners, double distance1, double distance2, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(corners);
        var treatment = EdgeTreatment.Chamfer(distance1, distance2);
        return TreatCorners(c => corners.Matches(c) ? (treatment, name) : null);
    }

    /// <summary>
    /// The region grown by <paramref name="distance"/> (shrunk if negative). Lines move sideways
    /// and arcs change radius about their centres, so the result is exact. Where the offset opens
    /// a gap at a sharp corner, <paramref name="join"/> decides whether to extend the neighbours
    /// to meet (<see cref="OffsetJoin.Miter"/>) or fill with an arc (<see cref="OffsetJoin.Round"/>).
    /// </summary>
    /// <exception cref="InvalidProfileException">
    /// The offset collapses an arc or a segment, or makes the boundary cross itself.
    /// </exception>
    public Profile Offset(double distance, OffsetJoin join = OffsetJoin.Miter)
    {
        if (distance == 0)
        {
            return this;
        }

        try
        {
            List<Contour> result = [.. Contours.Select((c, i) => OffsetContour(c, i, distance, join))];
            return new Profile(result[0], result.Skip(1));
        }
        catch (InvalidProfileException ex) when (!ex.Message.StartsWith("Offset", StringComparison.Ordinal))
        {
            throw new InvalidProfileException($"Offset by {distance} is not possible: {ex.Message}");
        }
    }

    /// <summary>
    /// Applies a per-corner treatment: <paramref name="pick"/> returns the treatment and the name of
    /// the inserted segment for a corner, or null to leave it.
    /// </summary>
    internal Profile TreatCorners(Func<ProfileCorner, (EdgeTreatment Treatment, string? Name)?> pick)
    {
        var contours = new List<Contour>();
        IReadOnlyList<Contour> source = Contours;
        for (int ci = 0; ci < source.Count; ci++)
        {
            IReadOnlyList<ProfileSegment> segs = source[ci].Segments;
            IReadOnlyList<ProfileCorner> corners = source[ci].CornersOf(ci);
            int n = segs.Count;
            var starts = segs.Select(s => s.Start).ToArray();
            var ends = segs.Select(s => s.End).ToArray();
            var inserted = new ProfileSegment?[n];
            for (int i = 0; i < n; i++)
            {
                ProfileCorner corner = corners[i];
                if (corner.IsTangent || pick(corner) is not { } choice)
                {
                    continue;
                }

                ProfileSegment a = segs[(i + n - 1) % n], b = segs[i];
                (Vec2 ta, Vec2 tb, ProfileSegment insert) = choice.Treatment switch
                {
                    FilletTreatment f => Fillet(a, b, corner, f.Radius, choice.Name),
                    ChamferTreatment c => Chamfer(a, b, corner, c.Distance1, c.Distance2, choice.Name),
                    _ => throw new NotSupportedException(choice.Treatment.GetType().Name),
                };
                ends[(i + n - 1) % n] = ta;
                starts[i] = tb;
                inserted[i] = insert;
            }

            var list = new List<ProfileSegment>();
            for (int i = 0; i < n; i++)
            {
                if (inserted[i] is { } ins)
                {
                    list.Add(ins);
                }

                double fs = segs[i].FractionOf(starts[i]), fe = segs[i].FractionOf(ends[i]);
                if (fe - fs < -FractionTolerance)
                {
                    throw new InvalidProfileException(
                        $"Corner treatments at both ends of segment {i} ({segs[i].Start} → {segs[i].End}) overlap; they are too large for it.");
                }

                if (fe - fs > FractionTolerance && starts[i].DistanceTo(ends[i]) > 1e-9)
                {
                    list.Add(segs[i].WithEnds(starts[i], ends[i]));
                }
            }

            contours.Add(new Contour(list));
        }

        return new Profile(contours[0], contours.Skip(1));
    }

    /// <summary>The tangent points and arc of a round at a corner between segments <paramref name="a"/> and <paramref name="b"/>.</summary>
    private static (Vec2 Ta, Vec2 Tb, ProfileSegment Arc) Fillet(ProfileSegment a, ProfileSegment b, ProfileCorner corner, double r, string? name)
    {
        if (!(r > 0))
        {
            throw new InvalidProfileException($"A fillet radius must be positive (got {r}).");
        }

        // The round's centre is r from both segments on the side the corner turns towards: it is
        // an intersection of the two carriers offset by r to that side.
        double side = SMath.Sign(corner.Turn);
        ProfileSegment? oa = Geometry2D.OffsetLeft(a, side * r);
        ProfileSegment? ob = Geometry2D.OffsetLeft(b, side * r);
        if (oa is null || ob is null)
        {
            throw new InvalidProfileException($"A fillet of radius {r} does not fit the arc at corner {corner.Point}.");
        }

        Vec2? best = null;
        (Vec2 Ta, Vec2 Tb) bestTangents = default;
        double bestDistance = double.PositiveInfinity;
        foreach (Vec2 c in Geometry2D.CarrierIntersections(oa, ob))
        {
            Vec2 ta = Geometry2D.ProjectToCarrier(a, c), tb = Geometry2D.ProjectToCarrier(b, c);
            double fa = a.FractionOf(ta), fb = b.FractionOf(tb);
            if (fa < -FractionTolerance || fa > 1 + FractionTolerance || fb < -FractionTolerance || fb > 1 + FractionTolerance)
            {
                continue;
            }

            double d = c.DistanceTo(corner.Point);
            if (d < bestDistance)
            {
                bestDistance = d;
                best = c;
                bestTangents = (ta, tb);
            }
        }

        if (best is not { } centre)
        {
            throw new InvalidProfileException($"A fillet of radius {r} does not fit at corner {corner.Point}.");
        }

        return (bestTangents.Ta, bestTangents.Tb, new ArcSegment(bestTangents.Ta, bestTangents.Tb, centre, side < 0, name));
    }

    /// <summary>The cut points and bevel line at a corner.</summary>
    private static (Vec2 Ta, Vec2 Tb, ProfileSegment Line) Chamfer(ProfileSegment a, ProfileSegment b, ProfileCorner corner, double d1, double d2, string? name)
    {
        if (!(d1 > 0) || !(d2 > 0))
        {
            throw new InvalidProfileException($"Chamfer distances must be positive (got {d1}, {d2}).");
        }

        if (d1 > a.Length * (1 + 1e-12) || d2 > b.Length * (1 + 1e-12))
        {
            throw new InvalidProfileException($"A chamfer of {d1} × {d2} is longer than a segment at corner {corner.Point}.");
        }

        Vec2 ta = a.PointAt(1 - SMath.Min(1, d1 / a.Length));
        Vec2 tb = b.PointAt(SMath.Min(1, d2 / b.Length));
        return (ta, tb, new LineSegment(ta, tb, name));
    }

    private static Contour OffsetContour(Contour contour, int index, double distance, OffsetJoin join)
    {
        IReadOnlyList<ProfileSegment> segs = contour.Segments;
        IReadOnlyList<ProfileCorner> corners = contour.CornersOf(index);
        int n = segs.Count;

        // Every contour has the region on its left, so growing moves each segment to its right.
        var off = new ProfileSegment[n];
        for (int i = 0; i < n; i++)
        {
            off[i] = Geometry2D.OffsetLeft(segs[i], -distance)
                ?? throw new InvalidProfileException($"Offset by {distance} collapses the arc {segs[i].Start} → {segs[i].End}.");
        }

        var starts = off.Select(s => s.Start).ToArray();
        var ends = off.Select(s => s.End).ToArray();
        var inserted = new ProfileSegment?[n];
        for (int i = 0; i < n; i++)
        {
            int prev = (i + n - 1) % n;
            ProfileCorner corner = corners[i];
            if (corner.IsTangent)
            {
                Vec2 joint = Vec2.Lerp(off[prev].End, off[i].Start, 0.5);
                ends[prev] = joint;
                starts[i] = joint;
            }
            else if (join == OffsetJoin.Round && corner.Turn * distance > 0)
            {
                // The offset opens a gap at this corner: bridge it with an arc about the corner.
                inserted[i] = new ArcSegment(off[prev].End, off[i].Start, corner.Point, corner.Turn < 0);
            }
            else
            {
                Vec2 joint = Geometry2D.Nearest(Geometry2D.CarrierIntersections(off[prev], off[i]), corner.Point)
                    ?? throw new InvalidProfileException($"Offset by {distance}: the segments at corner {corner.Point} no longer meet.");
                ends[prev] = joint;
                starts[i] = joint;
            }
        }

        var list = new List<ProfileSegment>();
        for (int i = 0; i < n; i++)
        {
            if (inserted[i] is { } ins)
            {
                list.Add(ins);
            }

            double fs = off[i].FractionOf(starts[i]), fe = off[i].FractionOf(ends[i]);
            if (fe - fs <= FractionTolerance)
            {
                throw new InvalidProfileException(
                    $"Offset by {distance} collapses the segment {segs[i].Start} → {segs[i].End}.");
            }

            list.Add(off[i].WithEnds(starts[i], ends[i]));
        }

        return new Contour(list);
    }
}
