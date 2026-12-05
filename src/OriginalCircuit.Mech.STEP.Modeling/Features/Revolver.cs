using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>
/// Builds a solid of revolution from a profile lying on one side of an axis in its workplane.
/// </summary>
/// <remarks>
/// <para>
/// Each profile point is described in the meridian half-plane by its axial coordinate h (along
/// the axis direction from the axis point) and its radius ρ ≥ 0. Rotating by θ about the axis
/// places it at A + h·Z + ρ·(cos θ·X + sin θ·Y), with Z the axis and X the direction from the axis
/// towards the profile, so the profile itself is the meridian at θ = 0.
/// </para>
/// <para>
/// A line segment sweeps a plane (perpendicular to the axis), a cylinder (parallel) or a cone; an
/// arc sweeps a sphere (centre on the axis) or a torus. Faces are split into sectors of at most π
/// so no face closes on itself (the kernel's seam-free rule); a full revolution makes two half
/// faces per segment, or three if the profile touches the axis (see the constructor). Points on the axis become single pole vertices shared by every sector;
/// segments lying on the axis make no faces (in a partial revolve they are the edge where the
/// two end caps meet).
/// </para>
/// <para>
/// Orientation: the profile region lies to the left of each contour. Mapping the workplane to
/// the (h, ρ) half-plane preserves that when ρ is measured to the left of the axis direction and
/// mirrors it otherwise. With the region to the left of a meridian segment of direction t, the
/// outward normal is t turned clockwise, and the loop "segment at θₖ forward, circle at the end
/// point θₖ → θₖ₊₁, segment at θₖ₊₁ backward, circle at the start point backward" runs
/// counter-clockwise about it (t × θ̂ = t_h·(−ρ̂) + t_ρ·ẑ, whose dot with the outward normal
/// (t_ρ, −t_h) is |t|² &gt; 0).
/// </para>
/// </remarks>
internal sealed class Revolver
{
    private readonly Profile _profile;
    private readonly string _name;
    private readonly BrepBuilder _b;
    private readonly double _tol;

    // The revolve frame: origin on the axis, Z along it, X towards the profile.
    private readonly Vec3 _origin;
    private readonly Vec3 _z;
    private readonly Vec3 _x;
    private readonly Vec3 _y;

    // Workplane → meridian half-plane: h = (p − a)·d, ρ = (p − a)·e.
    private readonly Vec2 _a;
    private readonly Vec2 _d;
    private readonly Vec2 _e;
    private readonly bool _mirrored; // e is d turned clockwise: the map reverses orientation

    private readonly double _sweep;
    private readonly bool _full;
    private readonly double[] _angles; // sector boundaries θ₀ … θ_K (θ_K = 2π ≡ θ₀ when full)

    public Revolver(Profile profile, Workplane wp, Vec2 axisPoint, Vec2 axisDirection, double sweep, string? name, ModelingTolerance? tolerance)
    {
        _profile = profile;
        _name = name ?? "revolve";
        _b = new BrepBuilder(tolerance);
        _tol = _b.Tolerance.Linear;
        _a = axisPoint;
        _d = axisDirection.Normalized();
        _sweep = sweep;
        _full = sweep >= (2 * SMath.PI) - 1e-12;

        // Which side of the axis is the profile on? Measure ρ to the left of d and check signs.
        (double lo, double hi) = RadialExtent(_d.Perp);
        if (lo < -_tol && hi > _tol)
        {
            throw new ModelingException("The profile crosses the revolve axis; it must lie on one side of it.");
        }

        if (hi <= _tol && lo >= -_tol)
        {
            throw new ModelingException("The profile lies on the revolve axis.");
        }

        _mirrored = hi <= _tol;
        _e = _mirrored ? -_d.Perp : _d.Perp;

        _origin = wp.PointAt(_a);
        _z = wp.DirectionOf(_d);
        _x = wp.DirectionOf(_e);
        _y = _z.Cross(_x);

        // Sectors span at most π (no face closes on itself), or at most 2π/3 if the profile
        // touches the axis: a face's boundary then jumps in u across the pole by the sector span,
        // and parameter-space unwrapping can only tell which way if that is under π.
        bool poles = profile.Segments.Any(seg => SMath.Abs(Meridian(seg.Start).R) <= _tol);
        double maxSpan = poles ? 2 * SMath.PI / 3 : SMath.PI;
        int sectors = SMath.Max(_full ? 2 : 1, (int)SMath.Ceiling((sweep / maxSpan) - 1e-9));
        _angles = [.. Enumerable.Range(0, sectors + 1).Select(k => sweep * k / sectors)];
    }

    private int Sectors => _angles.Length - 1;

    public Solid Build()
    {
        IReadOnlyList<Contour> contours = _profile.Contours;
        var capLoops = new List<List<(Edge Edge, bool SameSense)>>[2] { [], [] };
        int index0 = 0;
        foreach (Contour contour in contours)
        {
            IReadOnlyList<ProfileSegment> segs = contour.Segments;
            int n = segs.Count;

            // Vertices per profile corner and sector boundary (one shared vertex on the axis).
            var corners = new (double H, double R)[n];
            var vertices = new Vertex[n][];
            for (int i = 0; i < n; i++)
            {
                corners[i] = Meridian(segs[i].Start);
                if (corners[i].R <= _tol)
                {
                    corners[i].R = 0;
                    Vertex pole = _b.AddVertex(_origin + (_z * corners[i].H));
                    vertices[i] = [.. Enumerable.Repeat(pole, Sectors + 1)];
                }
                else
                {
                    vertices[i] = new Vertex[Sectors + 1];
                    for (int k = 0; k <= Sectors; k++)
                    {
                        vertices[i][k] = _full && k == Sectors ? vertices[i][0] : _b.AddVertex(At(corners[i], _angles[k]));
                    }
                }
            }

            // Circles traced by the corners, one per sector.
            var circles = new Edge?[n][];
            for (int i = 0; i < n; i++)
            {
                circles[i] = new Edge?[Sectors];
                if (corners[i].R == 0)
                {
                    continue;
                }

                for (int k = 0; k < Sectors; k++)
                {
                    circles[i][k] = _b.AddArc(vertices[i][k], vertices[i][k + 1], _origin + (_z * corners[i].H), _z);
                }
            }

            // The profile segments at each sector boundary (on-axis segments: one shared edge).
            var meridians = new Edge?[n][];
            for (int j = 0; j < n; j++)
            {
                int i0 = j, i1 = (j + 1) % n;
                meridians[j] = new Edge?[Sectors + 1];
                if (OnAxis(segs[j], corners[i0], corners[i1]))
                {
                    if (!_full)
                    {
                        Edge axisEdge = _b.AddLine(vertices[i0][0], vertices[i1][0]);
                        Array.Fill(meridians[j], axisEdge);
                    }

                    continue;
                }

                for (int k = 0; k <= Sectors; k++)
                {
                    meridians[j][k] = _full && k == Sectors
                        ? meridians[j][0]
                        : MeridianEdge(segs[j], vertices[i0][k], vertices[i1][k], _angles[k]);
                }
            }

            // One face per segment and sector.
            bool leftHanded = _mirrored; // the region lies right of the meridian segments
            for (int j = 0; j < n; j++)
            {
                int i0 = j, i1 = (j + 1) % n;
                if (OnAxis(segs[j], corners[i0], corners[i1]))
                {
                    continue;
                }

                (SurfaceGeom surface, bool sameSense) = Surface(segs[j], corners[i0], corners[i1]);
                var lineage = new Lineage(_name, FaceRole.Revolved, segs[j].Name, index0 + j);
                for (int k = 0; k < Sectors; k++)
                {
                    var loop = new List<(Edge Edge, bool SameSense)> { (meridians[j][k]!, true) };
                    if (circles[i1][k] is { } endCircle)
                    {
                        loop.Add((endCircle, true));
                    }

                    loop.Add((meridians[j][k + 1]!, false));
                    if (circles[i0][k] is { } startCircle)
                    {
                        loop.Add((startCircle, false));
                    }

                    _b.AddFace(surface, sameSense, leftHanded ? Reverse(loop) : loop, lineage: lineage);
                }
            }

            if (!_full)
            {
                // The contour at θ = 0 and at θ = sweep, for the end caps.
                for (int c = 0; c < 2; c++)
                {
                    int k = c == 0 ? 0 : Sectors;
                    capLoops[c].Add([.. Enumerable.Range(0, n).Select(j => (meridians[j][k]!, true))]);
                }
            }

            index0 += n;
        }

        if (!_full)
        {
            // Start cap: outward normal −θ̂(0) = −Y. Counter-clockwise in (h, ρ) is about Z × X = +Y, so
            // an unmirrored contour (CCW in (h, ρ)) runs backwards. End cap: outward +θ̂(sweep),
            // about which (h, ρ)-CCW is already counter-clockwise.
            Vec3 tangentEnd = Tangential(_sweep);
            for (int c = 0; c < 2; c++)
            {
                Vec3 normal = c == 0 ? -_y : tangentEnd;
                bool reverse = (c == 0) != _mirrored;
                List<List<(Edge Edge, bool SameSense)>> loops = [.. capLoops[c].Select(l => reverse ? Reverse(l) : l)];
                var plane = new PlaneGeom(Placements.BuildFrame(_origin, normal, _z));
                _b.AddFace(plane, true, loops[0], loops.Skip(1),
                    lineage: new Lineage(_name, c == 0 ? FaceRole.StartCap : FaceRole.EndCap));
            }
        }

        return _b.Build();
    }

    /// <summary>The edge along a profile segment rotated to θ.</summary>
    private Edge MeridianEdge(ProfileSegment seg, Vertex start, Vertex end, double theta)
    {
        if (seg is ArcSegment arc)
        {
            (double hc, double rc) = Meridian(arc.Center);
            Vec3 centre = _origin + (_z * hc) + (Radial(theta) * rc);

            // Counter-clockwise in (h, ρ) is about ẑ × ρ̂ = θ̂; mirroring the map reverses the sense.
            bool ccw = !arc.Clockwise != _mirrored;
            return _b.AddArc(start, end, centre, ccw ? Tangential(theta) : -Tangential(theta));
        }

        return _b.AddLine(start, end);
    }

    /// <summary>The surface swept by a segment, and whether its natural normal points outward.</summary>
    private (SurfaceGeom Surface, bool SameSense) Surface(ProfileSegment seg, (double H, double R) p0, (double H, double R) p1) =>
        RevolvedSurface(seg, p0, p1, seg is ArcSegment arc ? Meridian(arc.Center) : default, _origin, _z, _x, _mirrored, _tol);

    /// <summary>
    /// The surface a profile segment sweeps when turned about the axis through
    /// <paramref name="origin"/> along unit <paramref name="z"/>, with meridian coordinates (h, ρ)
    /// measured along <paramref name="z"/> and towards <paramref name="x"/>; and whether its natural
    /// normal points out of the region (which lies left of the segment in (h, ρ), or right if
    /// <paramref name="mirrored"/>).
    /// </summary>
    internal static (SurfaceGeom Surface, bool SameSense) RevolvedSurface(
        ProfileSegment seg, (double H, double R) p0, (double H, double R) p1, (double H, double R) centre,
        Vec3 origin, Vec3 z, Vec3 x, bool mirrored, double tol)
    {
        if (seg is ArcSegment arc)
        {
            (double hc, double rc) = centre;
            Frame frame = Placements.BuildFrame(origin + (z * hc), z, x);

            // The region is inside a counter-clockwise arc, so the outward normal points away from
            // its centre, as both the sphere's and the torus's natural normals do. Mirroring flips
            // both the arc's sense and the region's side, so this holds either way.
            bool sameSense = !arc.Clockwise;
            if (SMath.Abs(rc) <= tol)
            {
                return (new SphereGeom(frame, arc.Radius), sameSense);
            }

            if (rc <= arc.Radius + tol)
            {
                throw new UnsupportedGeometryException(
                    $"Revolving an arc whose centre is {rc} from the axis with radius {arc.Radius} would need a self-intersecting torus.");
            }

            return (new TorusGeom(frame, rc, arc.Radius), sameSense);
        }

        // Outward normal of the meridian line: its direction turned clockwise (region to the
        // left), or anticlockwise when the map is mirrored.
        double th = p1.H - p0.H, tr = p1.R - p0.R;
        double len = SMath.Sqrt((th * th) + (tr * tr));
        th /= len;
        tr /= len;
        (double nh, double nr) = mirrored ? (-tr, th) : (tr, -th);

        if (SMath.Abs(tr) <= 1e-12)
        {
            return (new CylinderGeom(Placements.BuildFrame(origin, z, x), p0.R), nr > 0);
        }

        if (SMath.Abs(th) <= 1e-12)
        {
            Vec3 normal = nh > 0 ? z : -z;
            return (new PlaneGeom(Placements.BuildFrame(origin + (z * p0.H), normal, x)), true);
        }

        // A cone: axis towards increasing radius, origin at the wider end (radius > 0).
        double slope = tr / th; // dρ/dh
        Vec3 axis = slope > 0 ? z : -z;
        (double H, double R) wide = p0.R >= p1.R ? p0 : p1;
        var cone = new ConeGeom(Placements.BuildFrame(origin + (z * wide.H), axis, x), wide.R, SMath.Atan(SMath.Abs(slope)));
        return (cone, nr > 0);
    }

    /// <summary>
    /// A line with both ends on the axis lies along it and sweeps nothing. (An arc from axis to axis
    /// sweeps a sphere, or is refused as a self-intersecting torus.)
    /// </summary>
    private static bool OnAxis(ProfileSegment seg, (double H, double R) p0, (double H, double R) p1) =>
        seg is LineSegment && p0.R == 0 && p1.R == 0;

    /// <summary>The (h, ρ) meridian coordinates of a workplane point.</summary>
    private (double H, double R) Meridian(Vec2 p) => ((p - _a).Dot(_d), (p - _a).Dot(_e));

    private Vec3 At((double H, double R) m, double theta) => _origin + (_z * m.H) + (Radial(theta) * m.R);

    private Vec3 Radial(double theta) => (_x * SMath.Cos(theta)) + (_y * SMath.Sin(theta));

    private Vec3 Tangential(double theta) => (_y * SMath.Cos(theta)) - (_x * SMath.Sin(theta));

    /// <summary>The lowest and highest distance of the profile from the axis, measured along <paramref name="e"/>.</summary>
    private (double Lo, double Hi) RadialExtent(Vec2 e)
    {
        double lo = double.PositiveInfinity, hi = double.NegativeInfinity;
        void Take(Vec2 p)
        {
            double r = (p - _a).Dot(e);
            lo = SMath.Min(lo, r);
            hi = SMath.Max(hi, r);
        }

        foreach (ProfileSegment seg in _profile.Segments)
        {
            Take(seg.Start);
            Take(seg.End);
            if (seg is ArcSegment arc)
            {
                // The arc's extremes along ±e, if they fall within its sweep.
                foreach (Vec2 dir in new[] { e, -e })
                {
                    double angle = SMath.Atan2(dir.Y, dir.X);
                    double from = arc.Sweep >= 0 ? arc.StartAngle : arc.StartAngle + arc.Sweep;
                    if (Geometry2D.NormalizePositive(angle - from) <= SMath.Abs(arc.Sweep))
                    {
                        Take(arc.Center + (dir * arc.Radius));
                    }
                }
            }
        }

        return (lo, hi);
    }

    internal static List<(Edge Edge, bool SameSense)> Reverse(List<(Edge Edge, bool SameSense)> loop) =>
        [.. Enumerable.Reverse(loop).Select(c => (c.Edge, !c.SameSense))];
}
