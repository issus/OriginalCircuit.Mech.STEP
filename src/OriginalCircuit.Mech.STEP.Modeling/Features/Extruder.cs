using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>
/// Builds an extrusion with optional draft, parting line and constructive cap-edge treatments.
/// </summary>
/// <remarks>
/// <para>
/// The solid is a stack of <em>levels</em>: horizontal cross-sections at height z whose contour is
/// the profile offset inwards by δ (with mitred corners, so every level has the same segments).
/// With draft angle α and neutral height n, the wall's inset is δ(z) = |z − n|·tan α. Between
/// consecutive levels lies a <em>band</em>; each profile segment sweeps one face per band:
/// </para>
/// <list type="bullet">
/// <item>wall and chamfer bands are ruled between their two level segments: a line gives a plane,
/// an arc a cylinder (no slope) or cone;</item>
/// <item>a fillet band rolls a ball of radius r between wall and cap: a line gives a cylinder, an
/// arc a torus coaxial with the arc.</item>
/// </list>
/// <para>
/// In the meridian plane a wall is the line w = w₀ − δ(z) with outward normal (cos α, σ sin α),
/// σ = ±1 the sign of dδ/dz in the band. A fillet of radius r against a cap at height z_c is
/// centred r inside the cap at inset δ(z_centre) + r / cos α, touching the wall r·(cos α, σ sin α)
/// from its centre. A chamfer cuts back d₁ across the cap and d₂ along the wall.
/// </para>
/// <para>
/// Vertical edges between neighbouring faces of a band: tangent profile corners give the shared
/// ruling (a line) or, in a fillet band, the shared meridian circle; two lines give a line, or an
/// ellipse where two fillet cylinders mitre; a drafted line/arc or arc/arc corner gives the conic in
/// which the plane (or the cones' radical plane) cuts the cone.
/// </para>
/// </remarks>
internal sealed class Extruder
{
    private enum BandKind
    {
        Wall,
        Fillet,
        Chamfer,
    }

    private readonly Profile _profile;
    private readonly Workplane _wp;
    private readonly double _height;
    private readonly double _tan;
    private readonly double _cos;
    private readonly double _sin;
    private readonly double _neutral;
    private readonly EdgeTreatment? _start;
    private readonly EdgeTreatment? _end;
    private readonly string _name;
    private readonly BrepBuilder _b;

    public Extruder(Profile profile, Workplane wp, double height, ExtrudeOptions options, ModelingTolerance? tolerance)
    {
        _profile = profile;
        _wp = wp;
        _height = height;
        double alpha = options.Draft.Radians;
        _tan = SMath.Tan(alpha);
        _cos = SMath.Cos(alpha);
        _sin = SMath.Sin(alpha);
        _neutral = options.NeutralOffset;
        _start = options.StartEdges;
        _end = options.EndEdges;
        _name = options.Name ?? "extrude";
        _b = new BrepBuilder(tolerance);
    }

    private sealed record Level(double Z, double Delta, IReadOnlyList<Contour> Contours);

    private sealed record Band(BandKind Kind, int Lower, int Upper, Level? Spine, double Radius);

    public Solid Build()
    {
        (List<Level> levels, List<Band> bands) = Plan();
        int nc = _profile.Contours.Count;

        // Vertices and level edges.
        var verts = new Vertex[levels.Count][][];
        var ledges = new Edge[levels.Count][][];
        for (int l = 0; l < levels.Count; l++)
        {
            verts[l] = new Vertex[nc][];
            ledges[l] = new Edge[nc][];
            for (int c = 0; c < nc; c++)
            {
                IReadOnlyList<ProfileSegment> segs = levels[l].Contours[c].Segments;
                verts[l][c] = [.. segs.Select(s => _b.AddVertex(_wp.PointAt(s.Start, levels[l].Z)))];
                ledges[l][c] = new Edge[segs.Count];
                for (int i = 0; i < segs.Count; i++)
                {
                    Vertex v0 = verts[l][c][i], v1 = verts[l][c][(i + 1) % segs.Count];
                    ledges[l][c][i] = segs[i] switch
                    {
                        ArcSegment a => _b.AddArc(v0, v1, _wp.PointAt(a.Center, levels[l].Z), a.Clockwise ? -_wp.Normal : _wp.Normal),
                        _ => _b.AddLine(v0, v1),
                    };
                }
            }
        }

        // Band faces and their corner edges.
        int index0 = 0;
        for (int c = 0; c < nc; c++)
        {
            int n = _profile.Contours[c].Segments.Count;
            IReadOnlyList<ProfileCorner> corners = _profile.Contours[c].CornersOf(c);
            foreach (Band band in bands)
            {
                Level lo = levels[band.Lower], hi = levels[band.Upper];
                var corner = new Edge[n];
                for (int i = 0; i < n; i++)
                {
                    corner[i] = CornerEdge(band, lo, hi, c, i, corners[i], verts[band.Lower][c][i], verts[band.Upper][c][i]);
                }

                for (int i = 0; i < n; i++)
                {
                    ProfileSegment seg = _profile.Contours[c].Segments[i];
                    (SurfaceGeom surface, bool sense) = BandSurface(band, lo.Contours[c].Segments[i], lo.Z, hi.Contours[c].Segments[i], hi.Z, band.Spine?.Contours[c].Segments[i]);
                    FaceRole role = band.Kind switch
                    {
                        BandKind.Fillet => FaceRole.Fillet,
                        BandKind.Chamfer => FaceRole.Chamfer,
                        _ => FaceRole.Side,
                    };
                    _b.AddFace(
                        surface,
                        sense,
                        [(ledges[band.Lower][c][i], true), (corner[(i + 1) % n], true), (ledges[band.Upper][c][i], false), (corner[i], false)],
                        lineage: new Lineage(_name, role, seg.Name, index0 + i));
                }
            }

            index0 += n;
        }

        // Caps: the base faces −normal, the top +normal; each contour is one loop.
        Frame f = _wp.Frame;
        Vec3 baseOrigin = _wp.PointAt(Vec2.Zero, levels[0].Z);
        Vec3 topOrigin = _wp.PointAt(Vec2.Zero, levels[^1].Z);
        var baseLoops = Enumerable.Range(0, nc)
            .Select(c => Enumerable.Range(0, ledges[0][c].Length).Reverse().Select(i => (ledges[0][c][i], false)))
            .ToList();
        var topLoops = Enumerable.Range(0, nc)
            .Select(c => Enumerable.Range(0, ledges[^1][c].Length).Select(i => (ledges[^1][c][i], true)))
            .ToList();
        _b.AddFace(new PlaneGeom(new Frame(baseOrigin, f.X, -f.Y, -f.Z)), true, baseLoops[0], baseLoops.Skip(1),
            lineage: new Lineage(_name, FaceRole.StartCap));
        _b.AddFace(new PlaneGeom(new Frame(topOrigin, f.X, f.Y, f.Z)), true, topLoops[0], topLoops.Skip(1),
            lineage: new Lineage(_name, FaceRole.EndCap));

        return _b.Build();
    }

    /// <summary>The wall inset at height z.</summary>
    private double Delta(double z) => SMath.Abs(z - _neutral) * _tan;

    /// <summary>The levels (bottom to top) and the bands between them.</summary>
    private (List<Level> Levels, List<Band> Bands) Plan()
    {
        var specs = new List<(double Z, double Delta)>();
        var kinds = new List<(BandKind Kind, (double Z, double Delta)? Spine, double Radius)>();

        // Base cap and its treatment. Near the base dδ/dz has sign −1 if the neutral plane is
        // above it, +1 otherwise.
        double sigmaBase = _neutral > 0 ? -1 : 1;
        double sigmaTop = _neutral < _height ? 1 : -1;
        double wallBottom = 0, wallTop = _height;
        if (_start is { } st)
        {
            (var cap, var wall, var spine, double r) = Treatment(st, 0, +1, sigmaBase);
            specs.Add(cap);
            specs.Add(wall);
            kinds.Add((st is FilletTreatment ? BandKind.Fillet : BandKind.Chamfer, spine, r));
            wallBottom = wall.Z;
        }
        else
        {
            specs.Add((0, Delta(0)));
        }

        (double Z, double Delta)? topCap = null, topWall = null, topSpine = null;
        double topRadius = 0;
        if (_end is { } en)
        {
            (var cap, var wall, var spine, double r) = Treatment(en, _height, -1, sigmaTop);
            (topCap, topWall, topSpine, topRadius) = (cap, wall, spine, r);
            wallTop = wall.Z;
        }

        if (wallTop <= wallBottom + 1e-9)
        {
            throw new ModelingException(
                $"The cap treatments of '{_name}' overlap: they need more than its height {_height} of wall.");
        }

        if (_tan != 0 && _neutral > wallBottom + 1e-9 && _neutral < wallTop - 1e-9)
        {
            // A parting line inside the wall: the draft reverses there.
            kinds.Add((BandKind.Wall, null, 0));
            specs.Add((_neutral, 0));
        }
        else if (_tan != 0 && ((_neutral > 1e-9 && _neutral < wallBottom - 1e-9) || (_neutral > wallTop + 1e-9 && _neutral < _height - 1e-9)))
        {
            throw new UnsupportedGeometryException(
                $"The neutral plane of '{_name}' lies inside a cap treatment; move it onto the wall or a cap.");
        }

        kinds.Add((BandKind.Wall, null, 0));
        if (_end is { } en2)
        {
            specs.Add(topWall!.Value);
            specs.Add(topCap!.Value);
            kinds.Add((en2 is FilletTreatment ? BandKind.Fillet : BandKind.Chamfer, topSpine, topRadius));
        }
        else
        {
            specs.Add((_height, Delta(_height)));
        }

        var levels = specs.Select(s => new Level(s.Z, s.Delta, Section(s.Delta, s.Z))).ToList();
        var bands = kinds.Select((k, i) => new Band(
            k.Kind, i, i + 1,
            k.Spine is { } sp ? new Level(sp.Z, sp.Delta, Section(sp.Delta, sp.Z)) : null,
            k.Radius)).ToList();
        return (levels, bands);
    }

    /// <summary>
    /// The cap level, wall level and (for a fillet) spine level of a cap treatment at height
    /// <paramref name="zCap"/>; <paramref name="kappa"/> is +1 if the solid lies above the cap.
    /// </summary>
    private ((double Z, double Delta) Cap, (double Z, double Delta) Wall, (double Z, double Delta)? Spine, double Radius)
        Treatment(EdgeTreatment t, double zCap, double kappa, double sigma)
    {
        switch (t)
        {
            case FilletTreatment f:
            {
                double r = f.Radius;
                if (!(r > 0))
                {
                    throw new ModelingException($"A fillet radius must be positive (got {r}).");
                }

                double zc = zCap + (kappa * r);
                double deltaC = Delta(zc) + (r / _cos);
                double zw = zc + (sigma * r * _sin);
                return ((zCap, deltaC), (zw, Delta(zw)), (zc, deltaC), r);
            }

            case ChamferTreatment c:
            {
                if (!(c.Distance1 > 0) || !(c.Distance2 > 0))
                {
                    throw new ModelingException($"Chamfer distances must be positive (got {c.Distance1}, {c.Distance2}).");
                }

                double zw = zCap + (kappa * c.Distance2 * _cos);
                return ((zCap, Delta(zCap) + c.Distance1), (zw, Delta(zw)), null, 0);
            }

            default:
                throw new NotSupportedException(t.GetType().Name);
        }
    }

    /// <summary>The profile inset by <paramref name="delta"/> (mitred), as contours matching the profile's.</summary>
    private IReadOnlyList<Contour> Section(double delta, double z)
    {
        try
        {
            Profile p = SMath.Abs(delta) <= 1e-15 ? _profile : _profile.Offset(-delta, OffsetJoin.Miter);
            if (p.Contours.Count != _profile.Contours.Count ||
                p.Contours.Zip(_profile.Contours).Any(x => x.First.Segments.Count != x.Second.Segments.Count))
            {
                throw new InvalidProfileException("the section lost a segment");
            }

            return p.Contours;
        }
        catch (InvalidProfileException ex)
        {
            throw new ModelingException(
                $"The draft or edge treatment of '{_name}' collapses its profile at height {z:G6} (inset {delta:G6}): {ex.Message}", ex);
        }
    }

    /// <summary>The surface (and sense) of segment <c>i</c>'s face in a band.</summary>
    private (SurfaceGeom Surface, bool Sense) BandSurface(Band band, ProfileSegment lo, double zLo, ProfileSegment hi, double zHi, ProfileSegment? spine)
    {
        if (band.Kind == BandKind.Fillet)
        {
            double r = band.Radius;
            double zc = band.Spine!.Z;
            switch (spine)
            {
                case LineSegment l:
                {
                    Vec3 axis = _wp.DirectionOf(l.Direction);
                    Frame frame = Placements.BuildFrame(_wp.PointAt(l.Start, zc), axis, _wp.Normal);
                    return (new CylinderGeom(frame, r), true);
                }

                case ArcSegment a:
                {
                    double major = a.Radius;
                    if (major <= r + 1e-9)
                    {
                        throw new UnsupportedGeometryException(
                            $"A fillet of radius {r} on '{_name}' meets a profile arc of radius {major:G6} at the fillet centre: " +
                            "the fillet must be smaller than the corner it rolls around.");
                    }

                    Frame frame = Placements.BuildFrame(_wp.PointAt(a.Center, zc), _wp.Normal, _wp.DirectionOf(a.Start - a.Center));
                    return (new TorusGeom(frame, major, r), true);
                }
            }
        }

        // Ruled between the two level segments.
        switch (lo)
        {
            case LineSegment l:
            {
                Vec3 p0 = _wp.PointAt(l.Start, zLo);
                Vec3 x = _wp.DirectionOf(l.Direction);
                Vec3 up = _wp.PointAt(hi.Start, zHi) - p0;
                Vec3 y = (up - (x * up.Dot(x))).Normalized();
                return (new PlaneGeom(new Frame(p0, x, y, x.Cross(y))), true);
            }

            case ArcSegment a:
            {
                var ah = (ArcSegment)hi;
                double rLo = a.Radius, rHi = ah.Radius;
                Vec3 refDir = _wp.DirectionOf(a.Start - a.Center);
                bool sense = !a.Clockwise; // convex arcs bound the solid from outside
                if (SMath.Abs(rHi - rLo) <= 1e-12 * SMath.Max(1, rLo))
                {
                    return (new CylinderGeom(Placements.BuildFrame(_wp.PointAt(a.Center, zLo), _wp.Normal, refDir), rLo), sense);
                }

                // A cone's semi-angle is positive with its axis pointing towards increasing radius.
                double k = (rHi - rLo) / (zHi - zLo);
                return k > 0
                    ? (new ConeGeom(Placements.BuildFrame(_wp.PointAt(a.Center, zLo), _wp.Normal, refDir), rLo, SMath.Atan(k)), sense)
                    : (new ConeGeom(Placements.BuildFrame(_wp.PointAt(ah.Center, zHi), -_wp.Normal, refDir), rHi, SMath.Atan(-k)), sense);
            }

            default:
                throw new NotSupportedException(lo.GetType().Name);
        }
    }

    /// <summary>The edge up corner <c>i</c> of contour <c>c</c> through a band.</summary>
    private Edge CornerEdge(Band band, Level lo, Level hi, int c, int i, ProfileCorner corner, Vertex v0, Vertex v1)
    {
        IReadOnlyList<ProfileSegment> segs = _profile.Contours[c].Segments;
        int n = segs.Count;
        ProfileSegment prev = segs[(i + n - 1) % n], next = segs[i];
        Vec3 p0 = v0.Point, p1 = v1.Point;

        if (band.Kind == BandKind.Fillet)
        {
            Vec2 spine2 = band.Spine!.Contours[c].Segments[i].Start;
            Vec3 s = _wp.PointAt(spine2, band.Spine.Z);
            if (corner.IsTangent)
            {
                // The fillet faces share the meridian circle about the spine point.
                Vec3 axis = (p0 - s).Cross(p1 - s);
                return _b.AddArc(v0, v1, s, axis);
            }

            if (prev is LineSegment lp && next is LineSegment ln)
            {
                // Two fillet cylinders of radius r whose axes meet at s mitre in an ellipse in
                // the bisector plane: semi-axis r / cos(θ/2) along (d₁ − d₂), r along the normal.
                Vec3 d1 = _wp.DirectionOf(lp.Direction), d2 = _wp.DirectionOf(ln.Direction);
                Vec3 ex = (d1 - d2).Normalized();
                double half = SMath.Abs(corner.Turn) / 2;
                double a = band.Radius / SMath.Cos(half);
                EllipseGeom e = Conics.OrientEllipse(s, ex, _wp.Normal, a, band.Radius, p0, p1);
                return Checked(_b.AddEdge(e, v0, v1));
            }

            throw new UnsupportedGeometryException(
                $"'{_name}': a cap fillet cannot turn the sharp corner at {corner.Point} between a line and an arc " +
                "(the fillets would meet in a quartic). Round that profile corner first.");
        }

        if (corner.IsTangent || (prev is LineSegment && next is LineSegment))
        {
            return _b.AddLine(v0, v1);
        }

        // At least one arc, and a sharp corner: the faces are a plane and a cone or two cones.
        Conics.Cone? ca = AsCone(lo.Contours[c].Segments[(i + n - 1) % n], lo.Z, hi.Contours[c].Segments[(i + n - 1) % n], hi.Z);
        Conics.Cone? cb = AsCone(lo.Contours[c].Segments[i], lo.Z, hi.Contours[c].Segments[i], hi.Z);
        if (ca is { Slope: 0 } && (cb is null or { Slope: 0 }) || cb is { Slope: 0 } && ca is null)
        {
            return _b.AddLine(v0, v1); // vertical walls meet in a vertical line
        }

        CurveGeom? curve;
        if (ca is { } coneA && cb is { } coneB)
        {
            Vec3 normal = Conics.RadicalPlaneNormal(coneA, coneB)
                ?? throw new UnsupportedGeometryException($"'{_name}': concentric arcs meet at {corner.Point}.");
            curve = Conics.PlaneSection(p0, normal, coneA, p0, p1);
        }
        else
        {
            Conics.Cone cone = (ca ?? cb)!.Value;
            ProfileSegment line = ca is null ? lo.Contours[c].Segments[(i + n - 1) % n] : lo.Contours[c].Segments[i];
            ProfileSegment lineHi = ca is null ? hi.Contours[c].Segments[(i + n - 1) % n] : hi.Contours[c].Segments[i];
            Vec3 x = _wp.DirectionOf(((LineSegment)line).Direction);
            Vec3 up = _wp.PointAt(lineHi.Start, hi.Z) - _wp.PointAt(line.Start, lo.Z);
            Vec3 normal = x.Cross(up).Normalized();
            curve = Conics.PlaneSection(p0, normal, cone, p0, p1);
        }

        if (curve is null)
        {
            throw new UnsupportedGeometryException($"'{_name}': the walls at corner {corner.Point} meet in a degenerate section.");
        }

        return Checked(_b.AddEdge(curve, v0, v1));
    }

    /// <summary>The cone through two level arcs (null for a line segment).</summary>
    private Conics.Cone? AsCone(ProfileSegment lo, double zLo, ProfileSegment hi, double zHi)
    {
        if (lo is not ArcSegment a || hi is not ArcSegment ah)
        {
            return null;
        }

        double k = (ah.Radius - a.Radius) / (zHi - zLo);
        if (SMath.Abs(k) <= 1e-12)
        {
            k = 0;
        }

        return new Conics.Cone(_wp.PointAt(a.Center, zLo), _wp.Normal, a.Radius, k);
    }

    /// <summary>Confirms a computed conic edge passes through its vertices.</summary>
    private Edge Checked(Edge e)
    {
        double d0 = e.Curve.DistanceTo(e.Start.Point), d1 = e.Curve.DistanceTo(e.End.Point);
        double tol = _b.Tolerance.Linear;
        if (d0 > tol || d1 > tol || !(e.T1 > e.T0) || (e.Curve.Period > 0 && e.T1 - e.T0 > SMath.PI))
        {
            throw new ModelingException($"Internal error in '{_name}': corner curve {e.Curve.GetType().Name} misses its vertices by {d0:G3} / {d1:G3}.");
        }

        return e;
    }
}
