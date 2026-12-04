using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>
/// A closed planar region bounded by lines and arcs: one outer contour (counter-clockwise) and
/// any number of holes (clockwise). Profiles are immutable; every operation returns a new one.
/// Features sweep profiles into solids, one face per segment, so the region's geometry stays
/// exact all the way to the STEP file.
/// </summary>
/// <remarks>
/// Segments are numbered across the whole profile, outer contour first, then each hole in order.
/// That number becomes the <see cref="Lineage.Index"/> of the faces swept from the segment, and a
/// segment's <see cref="ProfileSegment.Name"/> becomes their <see cref="Lineage.Segment"/>.
/// </remarks>
public sealed partial class Profile
{
    /// <summary>Creates a profile from an outer contour and optional holes, in any orientation.</summary>
    /// <exception cref="InvalidProfileException">A hole lies outside the outer contour, or contours cross themselves or each other.</exception>
    public Profile(Contour outer, IEnumerable<Contour>? holes = null)
    {
        ArgumentNullException.ThrowIfNull(outer);
        Outer = outer.IsCounterClockwise ? outer : outer.Reversed();
        Holes = holes is null ? [] : [.. holes.Select(h => h.IsCounterClockwise ? h.Reversed() : h)];
        foreach (Contour h in Holes)
        {
            if (!Outer.Contains(h.Segments[0].PointAt(0.5)))
            {
                throw new InvalidProfileException("A hole must lie inside the outer contour.");
            }
        }

        if (FindCrossing() is { } crossing)
        {
            throw new InvalidProfileException($"The profile boundary crosses itself near {crossing}.");
        }
    }

    /// <summary>The outer contour (counter-clockwise).</summary>
    public Contour Outer { get; }

    /// <summary>The hole contours (clockwise).</summary>
    public IReadOnlyList<Contour> Holes { get; }

    /// <summary>The outer contour followed by the holes.</summary>
    public IReadOnlyList<Contour> Contours => [Outer, .. Holes];

    /// <summary>Every segment, outer contour first; a segment's position here is its index.</summary>
    public IReadOnlyList<ProfileSegment> Segments => [.. Contours.SelectMany(c => c.Segments)];

    /// <summary>The region's area (outer minus holes).</summary>
    public double Area => Outer.SignedArea + Holes.Sum(h => h.SignedArea);

    /// <summary>The axis-aligned bounds of the region.</summary>
    public (Vec2 Min, Vec2 Max) Bounds => Outer.Bounds;

    /// <summary>Every corner of every contour (tangent joints included; see <see cref="ProfileCorner.IsTangent"/>).</summary>
    public IReadOnlyList<ProfileCorner> Corners =>
        [.. Contours.SelectMany((c, i) => c.CornersOf(i))];

    // ------------------------------------------------------------------------------------------
    // Constructors
    // ------------------------------------------------------------------------------------------

    /// <summary>
    /// A <paramref name="width"/> (X) × <paramref name="height"/> (Y) rectangle centred on
    /// <paramref name="centre"/>. Its segments are named by the side they lie on: "-Y", "+X",
    /// "+Y", "-X" (in that order, counter-clockwise from the bottom-left corner).
    /// </summary>
    /// <exception cref="ArgumentException">A non-positive size.</exception>
    public static Profile Rect(double width, double height, Vec2? centre = null)
    {
        if (!(width > 0) || !(height > 0))
        {
            throw new ArgumentException($"Rectangle size must be positive (got {width} × {height}).");
        }

        Vec2 c = centre ?? Vec2.Zero;
        double hw = width / 2, hh = height / 2;
        var bl = new Vec2(c.X - hw, c.Y - hh);
        var br = new Vec2(c.X + hw, c.Y - hh);
        var tr = new Vec2(c.X + hw, c.Y + hh);
        var tl = new Vec2(c.X - hw, c.Y + hh);
        return new Profile(new Contour(
        [
            new LineSegment(bl, br, "-Y"),
            new LineSegment(br, tr, "+X"),
            new LineSegment(tr, tl, "+Y"),
            new LineSegment(tl, bl, "-X"),
        ]));
    }

    /// <summary>
    /// A rectangle with an individual treatment (round or bevel) on each corner. Corner arcs and
    /// bevels are named after their corner ("-X-Y", "+X-Y", "+X+Y", "-X+Y").
    /// </summary>
    public static Profile Rect(double width, double height, CornerSpec corners, Vec2? centre = null)
    {
        ArgumentNullException.ThrowIfNull(corners);
        Profile p = Rect(width, height, centre);
        EdgeTreatment?[] treatments = [corners.BottomLeft, corners.BottomRight, corners.TopRight, corners.TopLeft];
        string[] names = ["-X-Y", "+X-Y", "+X+Y", "-X+Y"];
        var map = new Dictionary<int, (EdgeTreatment, string?)>();
        for (int i = 0; i < 4; i++)
        {
            if (treatments[i] is { } t)
            {
                map[i] = (t, names[i]);
            }
        }

        return p.TreatCorners(c => c.Contour == 0 && map.ContainsKey(c.Index) ? map[c.Index] : null);
    }

    /// <summary>A rectangle with every corner rounded to <paramref name="radius"/> (up to half the smaller side).</summary>
    public static Profile RoundedRect(double width, double height, double radius, Vec2? centre = null) =>
        Rect(width, height, CornerSpec.All(EdgeTreatment.Fillet(radius)), centre);

    /// <summary>A rectangle with every corner bevelled by <paramref name="chamfer"/> along both sides.</summary>
    public static Profile ChamferedRect(double width, double height, double chamfer, Vec2? centre = null) =>
        Rect(width, height, CornerSpec.All(EdgeTreatment.Chamfer(chamfer)), centre);

    /// <summary>A rectangle with per-corner bevels or rounds (for example a pin-1 marker corner).</summary>
    public static Profile ChamferedRect(double width, double height, CornerSpec corners, Vec2? centre = null) =>
        Rect(width, height, corners, centre);

    /// <summary>A circle of the given radius, as two half-circle arcs (split at ±X of the centre).</summary>
    /// <exception cref="ArgumentException">A non-positive radius.</exception>
    public static Profile Circle(double radius, Vec2? centre = null, string? name = null)
    {
        if (!(radius > 0))
        {
            throw new ArgumentException($"Circle radius must be positive (got {radius}).", nameof(radius));
        }

        Vec2 c = centre ?? Vec2.Zero;
        var east = new Vec2(c.X + radius, c.Y);
        var west = new Vec2(c.X - radius, c.Y);
        return new Profile(new Contour([new ArcSegment(east, west, c, false, name), new ArcSegment(west, east, c, false, name)]));
    }

    /// <summary>A stadium (rectangle with semicircular ends) <paramref name="length"/> long in X and <paramref name="width"/> wide in Y.</summary>
    public static Profile Obround(double length, double width, Vec2? centre = null)
    {
        if (!(length > 0) || !(width > 0))
        {
            throw new ArgumentException($"Obround size must be positive (got {length} × {width}).");
        }

        return length > width
            ? RoundedRect(length, width, width / 2, centre)
            : length < width ? RoundedRect(length, width, length / 2, centre) : Circle(width / 2, centre);
    }

    /// <summary>A slot of the given <paramref name="width"/> whose centreline runs from <paramref name="from"/> to <paramref name="to"/>.</summary>
    public static Profile Slot(Vec2 from, Vec2 to, double width)
    {
        Vec2 d = to - from;
        double len = d.Length;
        if (len <= Geometry2D.Tolerance)
        {
            return Circle(width / 2, from);
        }

        Profile o = Obround(len + width, width);
        return o.Transformed(Transform2.Translate((from + to) / 2) * Transform2.Rotate(Angle.Rad(SMath.Atan2(d.Y, d.X))));
    }

    /// <summary>A polygon through the given points (either winding).</summary>
    public static Profile Polygon(IEnumerable<Vec2> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        List<Vec2> pts = [.. points];
        while (pts.Count > 1 && pts[0].DistanceTo(pts[^1]) <= Geometry2D.Tolerance)
        {
            pts.RemoveAt(pts.Count - 1);
        }

        if (pts.Count < 3)
        {
            throw new InvalidProfileException("A polygon needs at least three points.");
        }

        return new Profile(new Contour(pts.Select((p, i) => (ProfileSegment)new LineSegment(p, pts[(i + 1) % pts.Count]))));
    }

    /// <summary>Starts a profile at <paramref name="start"/>; chain lines and arcs, then <see cref="ProfileBuilder.Close"/>.</summary>
    public static ProfileBuilder Begin(Vec2 start) => new(start);

    // ------------------------------------------------------------------------------------------
    // Queries and simple transforms
    // ------------------------------------------------------------------------------------------

    /// <summary>True if the point is strictly inside the region (inside the outer contour, outside every hole).</summary>
    public bool Contains(Vec2 point) => Outer.Contains(point) && !Holes.Any(h => h.Contains(point));

    /// <summary>The profile with another profile's outer contour added as a hole.</summary>
    public Profile WithHole(Profile hole)
    {
        ArgumentNullException.ThrowIfNull(hole);
        return new Profile(Outer, [.. Holes, hole.Outer]);
    }

    /// <summary>The profile mapped by a similarity transform.</summary>
    public Profile Transformed(Transform2 transform) =>
        new(Outer.Transformed(transform), Holes.Select(h => h.Transformed(transform)));

    /// <summary>The profile moved by <paramref name="offset"/>.</summary>
    public Profile Translated(Vec2 offset) => Transformed(Transform2.Translate(offset));

    /// <summary>The profile rotated counter-clockwise by <paramref name="angle"/> about <paramref name="centre"/> (origin if null).</summary>
    public Profile Rotated(Angle angle, Vec2? centre = null) => Transformed(Transform2.Rotate(angle, centre));

    /// <summary>The profile reflected in the line through <paramref name="axisPoint"/> along <paramref name="axisDirection"/>.</summary>
    public Profile Mirrored(Vec2 axisPoint, Vec2 axisDirection) => Transformed(Transform2.Mirror(axisPoint, axisDirection));

    /// <summary>Names the segments with the given (profile-wide) indices.</summary>
    public Profile Named(string name, params int[] segmentIndices)
    {
        var set = new HashSet<int>(segmentIndices);
        return Named(name, (_, i) => set.Contains(i));
    }

    /// <summary>Names every segment matching <paramref name="which"/> (segment and its profile-wide index).</summary>
    public Profile Named(string name, Func<ProfileSegment, int, bool> which)
    {
        ArgumentNullException.ThrowIfNull(which);
        int index = 0;
        Contour Rename(Contour c) => Contour.Trusted(
            [.. c.Segments.Select(s => which(s, index++) ? s with { Name = name } : s)]);
        Contour outer = Rename(Outer);
        List<Contour> holes = [.. Holes.Select(Rename)];
        return new Profile(outer, holes);
    }

    /// <summary>
    /// The first point where two segments cross (other than at their shared joints), or null if
    /// the boundary is simple.
    /// </summary>
    private Vec2? FindCrossing()
    {
        var all = new List<(int Contour, int Index, ProfileSegment Segment)>();
        IReadOnlyList<Contour> contours = Contours;
        for (int c = 0; c < contours.Count; c++)
        {
            for (int i = 0; i < contours[c].Segments.Count; i++)
            {
                all.Add((c, i, contours[c].Segments[i]));
            }
        }

        for (int i = 0; i < all.Count; i++)
        {
            for (int j = i + 1; j < all.Count; j++)
            {
                (int ci, int ii, ProfileSegment a) = all[i];
                (int cj, int ij, ProfileSegment b) = all[j];
                (Vec2 amin, Vec2 amax) = a.Extent;
                (Vec2 bmin, Vec2 bmax) = b.Extent;
                if (amax.X < bmin.X - 1e-9 || bmax.X < amin.X - 1e-9 || amax.Y < bmin.Y - 1e-9 || bmax.Y < amin.Y - 1e-9)
                {
                    continue;
                }

                int n = contours[ci].Segments.Count;
                bool adjacent = ci == cj && ((ii + 1) % n == ij || (ij + 1) % n == ii);
                foreach (Vec2 p in Geometry2D.CarrierIntersections(a, b))
                {
                    double fa = a.FractionOf(p), fb = b.FractionOf(p);
                    const double e = 1e-9;
                    if (fa < -e || fa > 1 + e || fb < -e || fb > 1 + e)
                    {
                        continue;
                    }

                    if (adjacent && (p.DistanceTo(a.Start) <= 1e-7 || p.DistanceTo(a.End) <= 1e-7))
                    {
                        continue; // the shared joint
                    }

                    return p;
                }

                if (Overlaps(a, b))
                {
                    return a.PointAt(0.5);
                }
            }
        }

        return null;
    }

    /// <summary>True if two segments lie on the same carrier and share a stretch of non-zero length.</summary>
    private static bool Overlaps(ProfileSegment a, ProfileSegment b)
    {
        bool sameCarrier = (a, b) switch
        {
            (LineSegment la, LineSegment lb) => SMath.Abs(la.Direction.Cross(lb.Direction)) <= 1e-12 &&
                                                Geometry2D.ProjectToCarrier(la, lb.Start).DistanceTo(lb.Start) <= 1e-9,
            (ArcSegment ca, ArcSegment cb) => ca.Center.DistanceTo(cb.Center) <= 1e-9 && SMath.Abs(ca.Radius - cb.Radius) <= 1e-9,
            _ => false,
        };
        if (!sameCarrier)
        {
            return false;
        }

        foreach (double f in (ReadOnlySpan<double>)[0.25, 0.5, 0.75])
        {
            double g = b.FractionOf(a.PointAt(f));
            if (g is > 1e-9 and < 1 - 1e-9)
            {
                return true;
            }
        }

        foreach (double f in (ReadOnlySpan<double>)[0.25, 0.5, 0.75])
        {
            double g = a.FractionOf(b.PointAt(f));
            if (g is > 1e-9 and < 1 - 1e-9)
            {
                return true;
            }
        }

        return false;
    }
}
