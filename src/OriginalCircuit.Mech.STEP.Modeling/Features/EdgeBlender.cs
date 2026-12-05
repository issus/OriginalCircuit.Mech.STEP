using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling.Analysis;
using OriginalCircuit.Mech.STEP.Modeling.Boolean;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>
/// Rounds (fillets) or bevels (chamfers) selected edges of a solid by rebuilding the B-rep
/// locally: each treated edge is replaced by a blend face, the two faces it separated are trimmed
/// back to the blend's spring curves, and every vertex at the end of a treated edge is resolved
/// by one of a few exact corner constructions.
/// </summary>
/// <remarks>
/// <para>
/// <b>The blend in section.</b> A treated edge is either a straight line between two planes or a
/// circle between two surfaces of revolution about the circle's axis (a plane perpendicular to it,
/// a cylinder or a cone). In both cases every section across the edge (a plane perpendicular to a
/// straight edge, a half-plane through the axis of a circular one) is the same picture: two
/// straight lines meeting at the edge point P, with outward normals n₁ and n₂. A fillet of radius
/// r is the circle tangent to both lines, centred at distance r from each on the material side
/// for a convex edge (σ = −1) and on the air side for a concave one (σ = +1):
/// c = P + σ·r·(n₁ + n₂) / (1 + n₁·n₂), touching the faces at the spring points sᵢ = c − σ·r·nᵢ.
/// Swept along the edge the circle is a cylinder (straight edge) or a torus (circular edge). A
/// chamfer joins the points at distances d₁ and d₂ from P along the faces, which sweeps a plane, or
/// for a circular edge a plane, cylinder or cone.
/// </para>
/// <para>
/// A straight edge may also run along a ruling of a cylinder (where an arc of an extruded outline
/// meets a side at a corner). The section is then a line and a circle, or two circles: the fillet's
/// centre is where the curves offset by r meet, its springs are the centre's feet on the faces,
/// and a chamfer's setback on the cylinder is measured as arc length round it.
/// </para>
/// <para>
/// <b>Trimming.</b> A face keeps its surface and loses a strip along the treated edge: the edge is
/// replaced by the spring curve (a line, or a circle about the axis), and the neighbouring edges of
/// the face are cut where the spring curve crosses them. Each spring curve is the zero set on its
/// face of a function g(p) = (S(p) − S(s))·m that measures, in the section, how far p lies past the
/// spring point s along the face's in-section direction m; the face's other edges are trimmed at
/// the roots of g along them.
/// </para>
/// <para>
/// <b>Corners.</b> Vertices where three edges meet are handled as follows (and where four meet, at
/// the parting line of a body drafted both ways, see <see cref="FourWay"/>; four fillets there
/// close in a sphere patch of four sides):
/// <list type="bullet">
/// <item>One treated edge: the blend runs out on the third face C, ending on the curve where the
/// blend surface cuts it (a circle or ellipse on a plane), which is inserted into C's loop.</item>
/// <item>Two treated edges sharing a face: the two blends meet in a mitre. Where the other two faces
/// meet smoothly (a straight top edge running into a rounded corner) the mitre is the section plane
/// at the vertex; at a sharp corner between planes it is the plane through the meeting point of the
/// two fillet axes that bisects their directions, since two cylinders of equal radius whose axes
/// meet intersect in the planes (x − O)·(d₁ ± d₂) = 0. Where the two blends do not reach the
/// third edge together (outer faces at different angles, unequal chamfers), the one that reaches
/// its outer spring first ends there and the other runs on over that blend's outer face.</item>
/// <item>Three filleted edges between planes and cylinders: a sphere about the point at distance r
/// from all three faces, bounded by the three fillets' end circles. Three chamfers
/// meet at the common point of their planes, each ending in two segments from it to the points
/// where its spring lines cross the neighbouring chamfers' on each face.</item>
/// </list>
/// Any other configuration raises <see cref="UnsupportedGeometryException"/> rather than producing
/// an approximate result; the solid is always validated before it is returned.
/// </para>
/// </remarks>
internal sealed class EdgeBlender
{
    private const int TrimSamples = 64;

    private readonly Solid _solid;
    private readonly bool _fillet;
    private readonly double _r, _d1, _d2;
    private readonly HashSet<Face>? _d1Faces;
    private readonly string _name;
    private readonly double _tol;
    private readonly Dictionary<Edge, Blend> _blends = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<Vertex, List<Edge>> _edgesAt = new(ReferenceEqualityComparer.Instance);

    // Vertex resolutions: where unselected edges are cut back, where spring curves end, curves
    // inserted into a run-out face's loop, and the chain of curves that closes each blend's end
    // (from its spring end on face A to its spring end on face B, or the reverse).
    private readonly Dictionary<(Vertex, Edge), Vertex> _trim = [];
    private readonly Dictionary<(Vertex, Edge, Face), Vertex> _springEnd = [];
    private readonly Dictionary<(Vertex, Face), Edge> _inserted = [];
    private readonly Dictionary<(Vertex, Edge), List<Edge>> _endEdge = [];
    private readonly Dictionary<(Edge, Face), Edge> _springs = [];
    private readonly Dictionary<Edge, Edge> _trimmed = new(ReferenceEqualityComparer.Instance);
    private readonly List<Face> _cornerFaces = [];

    private EdgeBlender(Solid solid, bool fillet, double r, double d1, double d2, IEnumerable<Face>? d1Faces, string name)
    {
        _solid = solid;
        _fillet = fillet;
        _r = r;
        _d1 = d1;
        _d2 = d2;
        _d1Faces = d1Faces is null ? null : new HashSet<Face>(d1Faces, ReferenceEqualityComparer.Instance);
        _name = name;
        _tol = solid.Tolerance.Linear;
    }

    private string Op => _fillet ? $"Fillet (r = {_r})" : $"Chamfer ({_d1}, {_d2})";

    /// <summary>Rounds the edges with radius <paramref name="r"/>.</summary>
    public static Solid Fillet(Solid solid, IReadOnlyList<Edge> edges, double r, string name) =>
        new EdgeBlender(solid, true, r, 0, 0, null, name).Run(edges);

    /// <summary>Bevels the edges, <paramref name="d1"/> along the face in <paramref name="d1Faces"/> (else the edge's first face) and <paramref name="d2"/> along the other.</summary>
    public static Solid Chamfer(Solid solid, IReadOnlyList<Edge> edges, double d1, double d2, IEnumerable<Face>? d1Faces, string name) =>
        new EdgeBlender(solid, false, 0, d1, d2, d1Faces, name).Run(edges);

    /// <summary>
    /// The selection grown along tangent chains: an edge joins when, at a vertex it shares with a
    /// selected edge, its tangent carries straight on from that edge's (the unit tangents pointing
    /// away from the vertex are opposite) and its dihedral has the same sign (both convex or both
    /// concave). Smooth edges never join. The selected edges keep their order; added ones follow.
    /// </summary>
    public static IReadOnlyList<Edge> TangentChains(Solid solid, IReadOnlyList<Edge> edges)
    {
        var edgesAt = new Dictionary<Vertex, List<Edge>>(ReferenceEqualityComparer.Instance);
        foreach (Edge e in solid.Edges)
        {
            foreach (Vertex v in (ReadOnlySpan<Vertex>)[e.Start, e.End])
            {
                if (!edgesAt.TryGetValue(v, out List<Edge>? list))
                {
                    edgesAt[v] = list = [];
                }

                list.Add(e);
            }
        }

        var result = new List<Edge>();
        var seen = new HashSet<Edge>(ReferenceEqualityComparer.Instance);
        var queue = new Queue<Edge>();
        foreach (Edge e in edges)
        {
            if (seen.Add(e))
            {
                result.Add(e);
                queue.Enqueue(e);
            }
        }

        while (queue.Count > 0)
        {
            Edge e = queue.Dequeue();
            double sign = SMath.Sign(EdgeQuery.Dihedral(solid, e));
            if (sign == 0)
            {
                continue;
            }

            foreach (Vertex v in (ReadOnlySpan<Vertex>)[e.Start, e.End])
            {
                Vec3 out0 = AwayFrom(e, v);
                foreach (Edge next in edgesAt[v])
                {
                    if (!seen.Contains(next) && out0.Dot(AwayFrom(next, v)) < -1 + 1e-9 && SMath.Sign(EdgeQuery.Dihedral(solid, next)) == sign)
                    {
                        seen.Add(next);
                        result.Add(next);
                        queue.Enqueue(next);
                    }
                }
            }
        }

        return result;
    }

    private Solid Run(IReadOnlyList<Edge> edges)
    {
        if (edges.Count == 0)
        {
            return _solid;
        }

        foreach (Edge e in _solid.Edges)
        {
            foreach (Vertex v in (ReadOnlySpan<Vertex>)[e.Start, e.End])
            {
                if (!_edgesAt.TryGetValue(v, out List<Edge>? list))
                {
                    _edgesAt[v] = list = [];
                }

                list.Add(e);
            }
        }

        int index = 0;
        foreach (Edge e in edges)
        {
            if (!_blends.ContainsKey(e))
            {
                _blends[e] = MakeBlend(e, index++);
            }
        }

        var vertices = new HashSet<Vertex>(ReferenceEqualityComparer.Instance);
        foreach (Edge e in _blends.Keys)
        {
            vertices.Add(e.Start);
            vertices.Add(e.End);
        }

        foreach (Vertex v in vertices)
        {
            ResolveVertex(v);
        }

        var faces = new List<Face>();
        var touchedFaces = new HashSet<Face>(ReferenceEqualityComparer.Instance);
        foreach (Edge e in _blends.Keys)
        {
            foreach (Face f in _solid.FacesOf(e))
            {
                touchedFaces.Add(f);
            }
        }

        foreach ((Vertex v, Face f) in _inserted.Keys)
        {
            touchedFaces.Add(f);
        }

        var touchedEdges = new HashSet<Edge>(_trim.Keys.Select(k => k.Item2), ReferenceEqualityComparer.Instance);
        foreach (Face f in _solid.Faces)
        {
            bool touched = touchedFaces.Contains(f) || f.Loops.SelectMany(l => l.Coedges).Any(c => touchedEdges.Contains(c.Edge));
            if (!touched)
            {
                faces.Add(f);
                continue;
            }

            Face rebuilt = Rebuild(f);
            if (rebuilt.Surface is PlaneGeom && CrossesItself(rebuilt))
            {
                throw new UnsupportedGeometryException($"{Op}: the treatment is too large for the face {f.Surface}; its spring runs across the face's other edges.");
            }

            faces.Add(rebuilt);
        }

        foreach (Blend b in _blends.Values)
        {
            faces.Add(BlendFace(b));
        }

        faces.AddRange(_cornerFaces);
        var result = new Solid(faces, _solid.Appearance, _solid.Tolerance);
        ValidationReport report = result.Validate();
        if (!report.IsValid)
        {
            throw new ValidationException(report, Op);
        }

        return result;
    }

    // ---------------------------------------------------------------- the blend of one edge

    /// <summary>The blend's geometry on one of the two faces of the treated edge.</summary>
    private sealed class Side
    {
        public required Face Face { get; init; }

        /// <summary>The spring point in the reference section.</summary>
        public required Vec3 Spring { get; init; }

        /// <summary>Zero on the spring curve, along the face (see the class remarks).</summary>
        public required Func<Vec3, double> Cutter { get; init; }

        /// <summary>The carrier of the spring curve.</summary>
        public required CurveGeom Curve { get; init; }

        /// <summary>The face's outward normal at the reference point.</summary>
        public required Vec3 Normal { get; init; }
    }

    private sealed class Blend
    {
        public required Edge Edge { get; init; }

        public required Side A { get; init; }

        public required Side B { get; init; }

        public required bool Convex { get; init; }

        public required SurfaceGeom Surface { get; init; }

        public required bool SameSense { get; init; }

        public required int Index { get; init; }

        public Side SideOf(Face f) => ReferenceEquals(A.Face, f) ? A : ReferenceEquals(B.Face, f) ? B : throw new InvalidOperationException("Face is not beside the edge.");
    }

    private Blend MakeBlend(Edge e, int index)
    {
        IReadOnlyList<Face> faces = _solid.FacesOf(e);
        if (faces.Count != 2)
        {
            throw new ModelingException($"{Op}: {e} is not shared by two faces.");
        }

        double dihedral = EdgeQuery.Dihedral(_solid, e);
        if (dihedral == 0)
        {
            throw new ModelingException($"{Op}: the faces at {e} meet smoothly; there is no corner to treat.");
        }

        bool convex = dihedral > 0;
        Face fa = faces[0], fb = faces[1];
        if (!_fillet && _d1Faces is not null && _d1Faces.Contains(fb) && !_d1Faces.Contains(fa))
        {
            (fa, fb) = (fb, fa);
        }

        // The reference section is at the edge's start; t is the edge's own direction there.
        Vec3 p = e.Start.Point;
        Vec3 t = e.Curve.Derivative(e.T0).Normalized();

        // Section coordinates: the point itself for a straight edge, (ρ, z) about the axis for a
        // circular one, both returned as a Vec3 so one cutter formula serves.
        Func<Vec3, Vec3> section;
        Vec3 axisOrigin = Vec3.Zero, axis = Vec3.Zero, radial = Vec3.Zero, xRef = Vec3.Zero;
        switch (e.Curve)
        {
            case LineGeom:
                foreach (Face f in (ReadOnlySpan<Face>)[fa, fb])
                {
                    if (f.Surface is not PlaneGeom && !(f.Surface is CylinderGeom cyl && cyl.Frame.Z.Cross(t).Length < 1e-9))
                    {
                        throw Unsupported(e, $"a straight edge on {Kind(f)} (only planes, and cylinders along their rulings, are supported)");
                    }
                }

                section = q => q;
                break;
            case CircleGeom circle:
                axisOrigin = circle.Frame.Origin;
                axis = circle.Frame.Z;
                xRef = circle.Frame.X;
                radial = (p - axisOrigin).Normalized();
                foreach (Face f in (ReadOnlySpan<Face>)[fa, fb])
                {
                    if (!Coaxial(f.Surface, axisOrigin, axis))
                    {
                        throw Unsupported(e, $"a circular edge on {Kind(f)} that is not a plane, cylinder or cone about the circle's axis");
                    }
                }

                Vec3 o = axisOrigin, a = axis;
                section = q =>
                {
                    Vec3 d = q - o;
                    double z = d.Dot(a);
                    return new Vec3((d - (a * z)).Length, z, 0);
                };
                break;
            default:
                throw Unsupported(e, $"a {e.Curve.GetType().Name.Replace("Geom", string.Empty, StringComparison.Ordinal).ToLowerInvariant()} edge");
        }

        // Outward normals and in-face directions (into each face, perpendicular to the edge): a
        // loop has its face on the left, so m = n × d with d the direction the face traverses e.
        Vec3 na = Normal(fa, p), nb = Normal(fb, p);
        Vec3 ma = na.Cross(t * (Traverses(fa, e) ? 1 : -1)).Normalized();
        Vec3 mb = nb.Cross(t * (Traverses(fb, e) ? 1 : -1)).Normalized();
        Vec3 nn = (na + nb).Normalized();

        bool ruled = e.Curve is LineGeom && (fa.Surface is CylinderGeom || fb.Surface is CylinderGeom);
        Vec3 sa, sb, mid;
        Vec3 centre = Vec3.Zero;
        if (_fillet)
        {
            double denom = 1 + na.Dot(nb);
            if (denom < 1e-9)
            {
                throw Unsupported(e, "faces that fold back on each other");
            }

            double sigma = convex ? -1 : 1;
            centre = p + ((na + nb) * (sigma * _r / denom));
            if (ruled)
            {
                // Along a cylinder's ruling the section is a circle, not a line: the centre is
                // where the two curves offset by r meet, and the springs are its feet on them.
                centre = RulingCentre(e, p, t, fa, fb, sigma, centre);
                sa = Foot(fa.Surface, centre);
                sb = Foot(fb.Surface, centre);
                nn = (Normal(fa, sa) + Normal(fb, sb)).Normalized();
            }
            else
            {
                sa = centre - (na * (sigma * _r));
                sb = centre - (nb * (sigma * _r));
            }

            mid = centre - (nn * (sigma * _r));
        }
        else
        {
            sa = ChamferSpring(e, fa, p, ma, _d1);
            sb = ChamferSpring(e, fb, p, mb, _d2);
            mid = (sa + sb) * 0.5;
        }

        SurfaceGeom surface;
        CurveGeom curveA, curveB;
        if (e.Curve is LineGeom)
        {
            surface = _fillet
                ? new CylinderGeom(Placements.BuildFrame(centre, t, mid - centre), _r)
                : new PlaneGeom(Placements.BuildFrame(sa, (sb - sa).Cross(t), t));
            curveA = new LineGeom(sa, t);
            curveB = new LineGeom(sb, t);
        }
        else
        {
            // (ρ, z) with ρ signed along the reference radial, so that crossing the axis shows.
            Vec3 Signed(Vec3 q) => new((q - axisOrigin).Dot(radial), (q - axisOrigin).Dot(axis), 0);
            Vec3 c2 = Signed(centre), a2 = Signed(sa), b2 = Signed(sb);
            if (_fillet)
            {
                if (!(c2.X > _r + _tol))
                {
                    throw Unsupported(e, $"a circular edge of radius {((CircleGeom)e.Curve).Radius} too tight for the radius");
                }

                surface = new TorusGeom(Placements.BuildFrame(axisOrigin + (axis * c2.Y), axis, xRef), c2.X, _r);
            }
            else if (SMath.Abs(a2.Y - b2.Y) < _tol)
            {
                surface = new PlaneGeom(Placements.BuildFrame(axisOrigin + (axis * a2.Y), axis, xRef));
            }
            else if (SMath.Abs(a2.X - b2.X) < _tol)
            {
                surface = new CylinderGeom(Placements.BuildFrame(axisOrigin + (axis * a2.Y), axis, xRef), a2.X);
            }
            else
            {
                // A cone's semi-angle is positive with its axis pointing towards increasing radius.
                double k = (b2.X - a2.X) / (b2.Y - a2.Y);
                surface = k > 0
                    ? new ConeGeom(Placements.BuildFrame(axisOrigin + (axis * a2.Y), axis, xRef), a2.X, SMath.Atan(k))
                    : new ConeGeom(Placements.BuildFrame(axisOrigin + (axis * a2.Y), -axis, xRef), a2.X, SMath.Atan(-k));
            }

            if (!(a2.X > _tol) || !(b2.X > _tol))
            {
                throw Unsupported(e, "a treatment that reaches the axis");
            }

            curveA = new CircleGeom(Placements.BuildFrame(axisOrigin + (axis * a2.Y), axis, xRef), a2.X);
            curveB = new CircleGeom(Placements.BuildFrame(axisOrigin + (axis * b2.Y), axis, xRef), b2.X);
        }

        (double u, double v) = surface.Project(mid);
        bool sameSense = surface.Normal(u, v).Dot(nn) > 0;

        Side MakeSide(Face f, Vec3 s, Vec3 n, CurveGeom curve)
        {
            // The in-section direction at the spring point (on a cylinder it turns with the face),
            // expressed in section coordinates.
            Vec3 m = Normal(f, s).Cross(t * (Traverses(f, e) ? 1 : -1)).Normalized();
            Vec3 ms = e.Curve is LineGeom ? m : new Vec3(m.Dot(radial), m.Dot(axis), 0);
            Vec3 ss = section(s);
            return new Side { Face = f, Spring = s, Cutter = q => (section(q) - ss).Dot(ms), Curve = curve, Normal = n };
        }

        return new Blend
        {
            Edge = e,
            A = MakeSide(fa, sa, na, curveA),
            B = MakeSide(fb, sb, nb, curveB),
            Convex = convex,
            Surface = surface,
            SameSense = sameSense,
            Index = index,
        };
    }

    /// <summary>
    /// The fillet centre for a straight edge with a cylinder (along a ruling) on one side or both.
    /// In the section through P perpendicular to the edge each face is a line or a circle; offset
    /// by r towards the centre (into the material for a convex edge, σ = −1) they become a line
    /// n·(x − P) = σr, or a circle about the axis of radius R + ςσr, where ς = +1 if the face's
    /// outward normal points away from its axis (a boss) and −1 if towards it (a hole). Of their
    /// intersections the one nearest <paramref name="guess"/> (the centre for the tangent planes at
    /// P) is the fillet's.
    /// </summary>
    private Vec3 RulingCentre(Edge e, Vec3 p, Vec3 t, Face fa, Face fb, double sigma, Vec3 guess)
    {
        Frame frame = Placements.BuildFrame(p, t, Normal(fa, p));
        Vec3 e1 = frame.X, e2 = frame.Y;

        // Each offset curve in section coordinates (x, y) about P: a line N·x = h or a circle.
        (bool Line, double Nx, double Ny, double H, double Cx, double Cy, double Rad) Offset(Face f)
        {
            Vec3 n = Normal(f, p);
            if (f.Surface is CylinderGeom cyl)
            {
                Vec3 a = cyl.Frame.Origin - p;
                double cx = a.Dot(e1), cy = a.Dot(e2);
                Vec3 axisPoint = p + (e1 * cx) + (e2 * cy);
                double away = n.Dot(p - axisPoint) > 0 ? 1 : -1;
                double rad = cyl.Radius + (away * sigma * _r);
                if (!(rad > _tol))
                {
                    throw Unsupported(e, $"an edge on a cylinder of radius {cyl.Radius} too tight for the radius");
                }

                return (false, 0, 0, 0, cx, cy, rad);
            }

            return (true, n.Dot(e1), n.Dot(e2), sigma * _r, 0, 0, 0);
        }

        var o1 = Offset(fa);
        var o2 = Offset(fb);
        if (o1.Line && !o2.Line)
        {
            (o1, o2) = (o2, o1);
        }

        var candidates = new List<(double X, double Y)>();
        if (o1.Line)
        {
            double det = (o1.Nx * o2.Ny) - (o1.Ny * o2.Nx);
            if (SMath.Abs(det) > 1e-12)
            {
                candidates.Add((((o1.H * o2.Ny) - (o2.H * o1.Ny)) / det, ((o1.Nx * o2.H) - (o2.Nx * o1.H)) / det));
            }
        }
        else if (o2.Line)
        {
            // The foot of the circle's centre on the line, then half a chord either way along it.
            double off = o2.H - ((o2.Nx * o1.Cx) + (o2.Ny * o1.Cy));
            double fx = o1.Cx + (o2.Nx * off), fy = o1.Cy + (o2.Ny * off);
            double h2 = (o1.Rad * o1.Rad) - (off * off);
            if (h2 >= 0)
            {
                double h = SMath.Sqrt(h2);
                candidates.Add((fx - (o2.Ny * h), fy + (o2.Nx * h)));
                candidates.Add((fx + (o2.Ny * h), fy - (o2.Nx * h)));
            }
        }
        else
        {
            // Two circles: the radical line at a from the first centre, half chord h across it.
            double dx = o2.Cx - o1.Cx, dy = o2.Cy - o1.Cy, d = SMath.Sqrt((dx * dx) + (dy * dy));
            if (d > 1e-12)
            {
                double a = ((o1.Rad * o1.Rad) - (o2.Rad * o2.Rad) + (d * d)) / (2 * d);
                double h2 = (o1.Rad * o1.Rad) - (a * a);
                if (h2 >= 0)
                {
                    double h = SMath.Sqrt(h2), mx = o1.Cx + (dx * a / d), my = o1.Cy + (dy * a / d);
                    candidates.Add((mx - (dy * h / d), my + (dx * h / d)));
                    candidates.Add((mx + (dy * h / d), my - (dx * h / d)));
                }
            }
        }

        Vec3 g = guess - p;
        double gx = g.Dot(e1), gy = g.Dot(e2);
        if (candidates.Count == 0)
        {
            throw Unsupported(e, "an edge whose faces leave no room for the radius");
        }

        (double x, double y) = candidates.MinBy(c => ((c.X - gx) * (c.X - gx)) + ((c.Y - gy) * (c.Y - gy)));
        Vec3 centre = p + (e1 * x) + (e2 * y);
        foreach (Face f in (ReadOnlySpan<Face>)[fa, fb])
        {
            if (SMath.Abs((centre - Foot(f.Surface, centre)).Length - _r) > 1e-9 * SMath.Max(1, _r))
            {
                throw Unsupported(e, "an edge whose faces leave no room for the radius");
            }
        }

        return centre;
    }

    /// <summary>
    /// The chamfer's spring point on a face, <paramref name="d"/> from P along it: straight along
    /// a plane (and along the coaxial faces of a circular edge), round the circle on a cylinder
    /// crossed by a straight edge (arc length d, as profile chamfers measure along arcs).
    /// </summary>
    private Vec3 ChamferSpring(Edge e, Face f, Vec3 p, Vec3 m, double d)
    {
        if (e.Curve is LineGeom && f.Surface is CylinderGeom cyl)
        {
            Vec3 axisPoint = cyl.Frame.Origin + (cyl.Frame.Z * (p - cyl.Frame.Origin).Dot(cyl.Frame.Z));
            Vec3 u = (p - axisPoint).Normalized();
            double phi = d / cyl.Radius;
            if (phi > SMath.PI / 2)
            {
                throw Unsupported(e, $"an edge on a cylinder of radius {cyl.Radius} too tight for the distance {d}");
            }

            return axisPoint + (((u * SMath.Cos(phi)) + (m * SMath.Sin(phi))) * cyl.Radius);
        }

        return p + (m * d);
    }

    /// <summary>The point of a surface nearest <paramref name="x"/> (exact for planes and cylinders).</summary>
    private static Vec3 Foot(SurfaceGeom s, Vec3 x)
    {
        (double u, double v) = s.Project(x);
        return s.Evaluate(u, v);
    }

    // ---------------------------------------------------------------- corners

    private void ResolveVertex(Vertex v)
    {
        List<Edge> at = _edgesAt[v];
        List<Edge> sel = [.. at.Where(_blends.ContainsKey)];
        if (at.Count == 4)
        {
            // A parting-line corner: two treated edges with no face in common, or all four.
            bool apart = sel.Count == 2 && !_solid.FacesOf(sel[0]).Any(f => _solid.FacesOf(sel[1]).Contains(f));
            if (apart)
            {
                FourWay(v, _blends[sel[0]], _blends[sel[1]], [.. at.Where(e => !_blends.ContainsKey(e))]);
                return;
            }

            if (sel.Count == 4 && _fillet)
            {
                Ball(v, [.. sel.Select(e => _blends[e])]);
                return;
            }

            throw new UnsupportedGeometryException($"{Op}: the corner at {v.Point} joins four edges; only two treated edges with no face in common, or four filleted edges, are supported there.");
        }

        if (at.Count != 3)
        {
            throw new UnsupportedGeometryException($"{Op}: the corner at {v.Point} joins {at.Count} edges; only corners of three or four edges are supported.");
        }

        switch (sel.Count)
        {
            case 1:
                RunOut(v, _blends[sel[0]], at);
                break;
            case 2:
                Mitre(v, _blends[sel[0]], _blends[sel[1]], at.Single(e => !_blends.ContainsKey(e)));
                break;
            default:
                Ball(v, [.. sel.Select(e => _blends[e])]);
                break;
        }
    }

    /// <summary>One treated edge: the blend ends on the third face, which gains the end curve.</summary>
    private void RunOut(Vertex v, Blend b, List<Edge> at)
    {
        Edge e1 = at.Single(e => !ReferenceEquals(e, b.Edge) && _solid.FacesOf(e).Contains(b.A.Face));
        Edge e2 = at.Single(e => !ReferenceEquals(e, b.Edge) && _solid.FacesOf(e).Contains(b.B.Face));
        Face c = _solid.FacesOf(e1).Single(f => !ReferenceEquals(f, b.A.Face));
        Vertex va = new(TrimPoint(e1, v, b.A.Cutter)), vb = new(TrimPoint(e2, v, b.B.Cutter));
        _trim[(v, e1)] = va;
        _trim[(v, e2)] = vb;
        _springEnd[(v, b.Edge, b.A.Face)] = va;
        _springEnd[(v, b.Edge, b.B.Face)] = vb;

        Edge end;
        if (b.Surface is PlaneGeom && c.Surface is PlaneGeom)
        {
            end = ShortEdge(new LineGeom(va.Point, vb.Point - va.Point), va, vb);
        }
        else
        {
            CurveGeom curve = CurveThrough(b.Surface, c.Surface, va.Point, vb.Point)
                ?? throw new UnsupportedGeometryException($"{Op}: the blend of {b.Edge} cannot end on {Kind(c)} at {v.Point}.");
            end = ShortEdge(curve, va, vb);
        }

        _inserted[(v, c)] = end;
        _endEdge[(v, b.Edge)] = [end];
    }

    /// <summary>Two treated edges sharing a face: the blends meet along one curve.</summary>
    private void Mitre(Vertex v, Blend b0, Blend b1, Edge e2)
    {
        Face a = b0.A.Face == b1.A.Face || b0.A.Face == b1.B.Face ? b0.A.Face : b0.B.Face;
        Side s0a = b0.SideOf(a), s1a = b1.SideOf(a);
        Side s0b = ReferenceEquals(s0a, b0.A) ? b0.B : b0.A, s1b = ReferenceEquals(s1a, b1.A) ? b1.B : b1.A;
        if (b0.Convex != b1.Convex)
        {
            throw new UnsupportedGeometryException($"{Op}: a convex and a concave edge meet at {v.Point}.");
        }

        // p: where both blends reach the third edge (if they reach it together).
        Vec3 p = TrimPoint(e2, v, s0b.Cutter);
        double scale = SMath.Max(_r, SMath.Max(_d1, _d2));
        bool symmetric = SMath.Abs(s1b.Cutter(p)) <= 1e-7 * SMath.Max(1, scale);

        // q: where the two spring curves on the shared face meet. At a smooth corner they touch
        // (the straight spring is tangent to the circular one), so the crossing is not a sign
        // change: take the section plane through the corner instead, which both pass through.
        Vec3 u0 = AwayFrom(b0.Edge, v), u1 = AwayFrom(b1.Edge, v);
        bool smooth = Normal(s0b.Face, v.Point).Cross(Normal(s1b.Face, v.Point)).Length < 1e-7;
        Vec3 q = (smooth ? RootOnCurve(s0a.Curve, v.Point, x => (x - v.Point).Dot(u0)) : RootOnCurve(s0a.Curve, v.Point, s1a.Cutter))
            ?? throw new UnsupportedGeometryException($"{Op}: the spring curves at {v.Point} do not meet.");
        if (SMath.Abs(s1a.Cutter(q)) > 1e-7 * SMath.Max(1, scale))
        {
            throw new UnsupportedGeometryException($"{Op}: the spring curves at {v.Point} do not meet.");
        }

        if (!symmetric)
        {
            AsymmetricMitre(v, b0, b1, e2, a, s0b, s1b, q, smooth, scale);
            return;
        }

        var vq = new Vertex(q);
        var vp = new Vertex(p);

        Edge meet;
        if (!_fillet)
        {
            meet = ShortEdge(new LineGeom(q, p - q), vq, vp);
        }
        else
        {
            // The mitre plane: the section plane at a smooth corner, else the bisector of the
            // two fillet axes (unit tangents pointing away from the corner).
            Vec3 normal;
            if (smooth)
            {
                normal = u0;
            }
            else if (b0.Edge.Curve is LineGeom && b1.Edge.Curve is LineGeom)
            {
                normal = (u0 - u1).Normalized();
            }
            else
            {
                throw new UnsupportedGeometryException($"{Op}: a sharp corner at {v.Point} between curved faces.");
            }

            var plane = new PlaneGeom(Placements.BuildFrame(q, normal, Vec3.UnitX));
            CurveGeom curve = CurveThrough(b0.Surface, plane, q, p)
                ?? throw new UnsupportedGeometryException($"{Op}: no mitre curve for the corner at {v.Point}.");
            meet = ShortEdge(curve, vq, vp);
        }

        Vec3 m = meet.PointAtFraction(0.5);
        if (b0.Surface.DistanceTo(m) > 1e-7 * SMath.Max(1, scale) || b1.Surface.DistanceTo(m) > 1e-7 * SMath.Max(1, scale))
        {
            throw new UnsupportedGeometryException($"{Op}: the treatments at {v.Point} do not meet in a single curve.");
        }

        _trim[(v, e2)] = vp;
        _springEnd[(v, b0.Edge, a)] = vq;
        _springEnd[(v, b1.Edge, a)] = vq;
        _springEnd[(v, b0.Edge, s0b.Face)] = vp;
        _springEnd[(v, b1.Edge, s1b.Face)] = vp;
        _endEdge[(v, b0.Edge)] = [meet];
        _endEdge[(v, b1.Edge)] = [meet];
    }

    /// <summary>
    /// Two treated edges sharing face <paramref name="a"/> whose blends do not reach the third edge
    /// together (the outer faces meet the shared face at different angles, or the chamfers set
    /// back by different distances). The blends meet from the crossing q of their springs on
    /// <paramref name="a"/> along their intersection (a line for two chamfer planes; for two
    /// fillet cylinders of one radius, whose axes meet at O, the ellipse in the plane through O
    /// bisecting the axes). The blend whose outer spring that curve reaches first ends there, at
    /// p₁; the other runs on over the first one's outer face, which it cuts in a curve from p₁ to
    /// p₀, where its own spring reaches the third edge.
    /// </summary>
    private void AsymmetricMitre(Vertex v, Blend b0, Blend b1, Edge e2, Face a, Side s0b, Side s1b, Vec3 q, bool smooth, double scale)
    {
        if (smooth)
        {
            throw new UnsupportedGeometryException($"{Op}: the treatments of the two edges at {v.Point} do not meet on the edge between their other faces.");
        }

        if (b0.Edge.Curve is not LineGeom || b1.Edge.Curve is not LineGeom || s0b.Curve is not LineGeom l0 || s1b.Curve is not LineGeom l1)
        {
            throw new UnsupportedGeometryException($"{Op}: the treatments of the two edges at {v.Point} meet asymmetrically between curved faces.");
        }

        // The mitre: for chamfers the line where their planes cross; for fillets the ellipse in
        // the plane through q bisecting the axes. Each blend's outer spring line meets it where
        // the line crosses the other chamfer's plane, or the mitre plane.
        CurveGeom mitre;
        Func<LineGeom, Blend, Vec3?> reach;
        if (!_fillet)
        {
            Vec3 n0 = ((PlaneGeom)b0.Surface).Frame.Z, n1 = ((PlaneGeom)b1.Surface).Frame.Z;
            Vec3 dir = n0.Cross(n1);
            if (dir.Length < 1e-9)
            {
                throw new UnsupportedGeometryException($"{Op}: the chamfers at {v.Point} are parallel.");
            }

            mitre = new LineGeom(q, dir.Normalized());
            reach = (line, other) => LinePlane(line, ((PlaneGeom)other.Surface).Frame.Origin, ((PlaneGeom)other.Surface).Frame.Z);
        }
        else
        {
            Vec3 normal = (AwayFrom(b0.Edge, v) - AwayFrom(b1.Edge, v)).Normalized();
            var plane = new PlaneGeom(Placements.BuildFrame(q, normal, Vec3.UnitX));
            mitre = SurfaceIntersect.Intersect(b0.Surface, plane, _tol)?.Curves.Where(c => c.DistanceTo(q) < 1e-7 * SMath.Max(1, scale)).MinBy(c => c.DistanceTo(q))
                ?? throw new UnsupportedGeometryException($"{Op}: no mitre curve for the corner at {v.Point}.");
            reach = (line, _) => LinePlane(line, q, normal);
        }

        if (reach(l0, b1) is not Vec3 x0 || reach(l1, b0) is not Vec3 x1)
        {
            throw new UnsupportedGeometryException($"{Op}: the treatments at {v.Point} do not meet.");
        }

        // The blend whose outer spring the mitre reaches first ends there: blend 1 does if, where
        // the mitre reaches its spring, blend 0 has not yet reached its own (blend 0's cutter has
        // the sign it has at q, on the shared face).
        bool oneEnds = SMath.Sign(s0b.Cutter(x1)) == SMath.Sign(s0b.Cutter(q));
        (Blend ends, Side endsB, Blend runs, Side runsB, Vec3 p1) = oneEnds ? (b1, s1b, b0, s0b, x1) : (b0, s0b, b1, s1b, x0);
        Vec3 p0 = TrimPoint(e2, v, runsB.Cutter);
        if ((p1 - p0).Length <= _tol || (p1 - q).Length <= _tol)
        {
            throw new UnsupportedGeometryException($"{Op}: the treatments at {v.Point} meet in a degenerate corner.");
        }

        Vertex vq = new(q), vp1 = new(p1), vp0 = new(p0);
        Edge meet = ShortEdge(mitre, vq, vp1);
        Face beyond = endsB.Face;
        Edge run = runs.Surface is PlaneGeom && beyond.Surface is PlaneGeom
            ? ShortEdge(new LineGeom(p1, p0 - p1), vp1, vp0)
            : ShortEdge(CurveThrough(runs.Surface, beyond.Surface, p1, p0)
                ?? throw new UnsupportedGeometryException($"{Op}: the blend of {runs.Edge} cannot end on {Kind(beyond)} at {v.Point}."), vp1, vp0);

        double tol = 1e-7 * SMath.Max(1, scale);
        Vec3 mm = meet.PointAtFraction(0.5), rm = run.PointAtFraction(0.5);
        if (b0.Surface.DistanceTo(mm) > tol || b1.Surface.DistanceTo(mm) > tol || runs.Surface.DistanceTo(rm) > tol || beyond.Surface.DistanceTo(rm) > tol
            || mitre.DistanceTo(p1) > tol || beyond.Surface.DistanceTo(p1) > tol || SMath.Abs(runsB.Cutter(p1)) < tol)
        {
            throw new UnsupportedGeometryException($"{Op}: the treatments at {v.Point} do not meet in a single curve.");
        }

        _trim[(v, e2)] = vp0;
        _springEnd[(v, b0.Edge, a)] = vq;
        _springEnd[(v, b1.Edge, a)] = vq;
        _springEnd[(v, ends.Edge, beyond)] = vp1;
        _springEnd[(v, runs.Edge, runsB.Face)] = vp0;
        _endEdge[(v, ends.Edge)] = [meet];
        _endEdge[(v, runs.Edge)] = [meet, run];
        _inserted[(v, beyond)] = run;
    }

    /// <summary>
    /// A corner of four edges where two treated edges have no face in common: the parting line of
    /// a body drafted both ways, where the corner edges above and below it are treated (or the
    /// parting-line edges either side of the corner). Each untreated edge separates a face of
    /// one blend from a face of the other; both blends must reach it at one point, as they do
    /// when the body is symmetric about the parting line. The blends then meet in one curve
    /// through those two points, in the plane they span with the corner: for two equal fillet
    /// cylinders whose axes meet that plane bisects the axes, and at a smooth seam it is the
    /// section plane; for chamfers the curve is the segment between the points.
    /// </summary>
    private void FourWay(Vertex v, Blend b0, Blend b1, Edge[] others)
    {
        double scale = SMath.Max(_r, SMath.Max(_d1, _d2)), tol = 1e-7 * SMath.Max(1, scale);
        var points = new Vertex[2];
        for (int i = 0; i < 2; i++)
        {
            Edge x = others[i];
            IReadOnlyList<Face> xf = _solid.FacesOf(x);
            Face? f0 = xf.FirstOrDefault(f => ReferenceEquals(f, b0.A.Face) || ReferenceEquals(f, b0.B.Face));
            Face? f1 = xf.FirstOrDefault(f => ReferenceEquals(f, b1.A.Face) || ReferenceEquals(f, b1.B.Face));
            if (f0 is null || f1 is null || ReferenceEquals(f0, f1))
            {
                throw new UnsupportedGeometryException($"{Op}: the corner at {v.Point} joins four edges in an unsupported arrangement.");
            }

            Vec3 pt = TrimPoint(x, v, b0.SideOf(f0).Cutter);
            if (SMath.Abs(b1.SideOf(f1).Cutter(pt)) > tol)
            {
                throw new UnsupportedGeometryException($"{Op}: the treatments at the four-edge corner {v.Point} do not reach {x} at one point (an asymmetric corner).");
            }

            points[i] = new Vertex(pt);
            _trim[(v, x)] = points[i];
            _springEnd[(v, b0.Edge, f0)] = points[i];
            _springEnd[(v, b1.Edge, f1)] = points[i];
        }

        Vec3 a = points[0].Point, b = points[1].Point;
        Edge meet;
        if (!_fillet)
        {
            meet = ShortEdge(new LineGeom(a, b - a), points[0], points[1]);
        }
        else
        {
            Vec3 normal = (a - v.Point).Cross(b - v.Point);
            if (normal.Length < 1e-12)
            {
                throw new UnsupportedGeometryException($"{Op}: the treatments at the four-edge corner {v.Point} do not span a mitre plane.");
            }

            var plane = new PlaneGeom(Placements.BuildFrame(v.Point, normal.Normalized(), a - v.Point));
            CurveGeom curve = CurveThrough(b0.Surface, plane, a, b)
                ?? throw new UnsupportedGeometryException($"{Op}: no mitre curve for the four-edge corner at {v.Point}.");
            meet = ShortEdge(curve, points[0], points[1]);
        }

        Vec3 m = meet.PointAtFraction(0.5);
        if (b0.Surface.DistanceTo(m) > tol || b1.Surface.DistanceTo(m) > tol)
        {
            throw new UnsupportedGeometryException($"{Op}: the treatments at the four-edge corner {v.Point} do not meet in a single curve.");
        }

        _endEdge[(v, b0.Edge)] = [meet];
        _endEdge[(v, b1.Edge)] = [meet];
    }

    /// <summary>Three filleted edges between planes and cylinders (or four, meeting symmetrically): a sphere patch.</summary>
    private void Ball(Vertex v, Blend[] bs)
    {
        if (!_fillet)
        {
            ChamferCorner(v, bs);
            return;
        }

        if (bs.Any(b => b.Convex != bs[0].Convex))
        {
            throw new UnsupportedGeometryException($"{Op}: the corner at {v.Point} needs edges of one kind (all convex or all concave).");
        }

        var faces = bs.SelectMany(b => (Face[])[b.A.Face, b.B.Face]).Distinct(ReferenceEqualityComparer.Instance).Cast<Face>().ToArray();
        if (faces.Length != bs.Length || faces.Any(f => f.Surface is not (PlaneGeom or CylinderGeom)))
        {
            throw new UnsupportedGeometryException($"{Op}: the corner at {v.Point} needs one face between each pair of fillets, each a plane or a cylinder.");
        }

        Vec3[] n = [.. faces.Select(f => Normal(f, v.Point))];

        // The centre is at distance r from each face on the same side: dᵢ(O) = σr, with dᵢ the
        // signed distance along the outward normal. For planes this is linear, nᵢ·(O − V) = σr,
        // solved by Cramer's rule on three of the faces (the best-conditioned three where four
        // meet); a cylinder's distance is refined by Newton's method, the gradient of dᵢ being the
        // outward normal at the foot of O. With four faces the fourth must then agree, as it does
        // at the symmetric parting-line corner of a body drafted both ways.
        double sigma = bs[0].Convex ? -1 : 1;
        int[] tri = faces.Length == 3
            ? [0, 1, 2]
            : [.. new[] { new[] { 0, 1, 2 }, [0, 1, 3], [0, 2, 3], [1, 2, 3] }.MaxBy(c => SMath.Abs(n[c[0]].Dot(n[c[1]].Cross(n[c[2]]))))!];
        Vec3 n0 = n[tri[0]], n1 = n[tri[1]], n2 = n[tri[2]];
        double det = n0.Dot(n1.Cross(n2));
        if (SMath.Abs(det) < 1e-9)
        {
            throw new UnsupportedGeometryException($"{Op}: the faces at {v.Point} do not make a corner.");
        }

        double k = sigma * _r;
        Vec3 o = v.Point + (((n1.Cross(n2) * k) + (n2.Cross(n0) * k) + (n0.Cross(n1) * k)) * (1 / det));
        for (int iter = 0; iter < 50 && faces.Any(f => f.Surface is CylinderGeom); iter++)
        {
            var g = new Vec3[3];
            var res = new double[3];
            for (int i = 0; i < 3; i++)
            {
                Vec3 foot = Foot(faces[tri[i]].Surface, o);
                g[i] = Normal(faces[tri[i]], foot);
                res[i] = k - (o - foot).Dot(g[i]);
            }

            double dj = g[0].Dot(g[1].Cross(g[2]));
            if (SMath.Abs(dj) < 1e-12)
            {
                throw new UnsupportedGeometryException($"{Op}: the three faces at {v.Point} do not make a corner.");
            }

            Vec3 step = ((g[1].Cross(g[2]) * res[0]) + (g[2].Cross(g[0]) * res[1]) + (g[0].Cross(g[1]) * res[2])) * (1 / dj);
            o += step;
            if (step.Length < 1e-15 * SMath.Max(1, _r))
            {
                break;
            }
        }

        var feet = new Dictionary<Face, Vertex>(ReferenceEqualityComparer.Instance);
        for (int i = 0; i < faces.Length; i++)
        {
            Vec3 foot = Foot(faces[i].Surface, o);
            if (SMath.Abs((o - foot).Length - _r) > 1e-9 * SMath.Max(1, _r))
            {
                throw new UnsupportedGeometryException($"{Op}: the fillets at {v.Point} do not meet in a ball.");
            }

            feet[faces[i]] = new Vertex(foot);
        }

        Vec3 nn = n.Aggregate(Vec3.Zero, (a, x) => a + x).Normalized();
        var arcs = new List<(Vertex, Vertex, Edge)>();
        foreach (Blend b in bs)
        {
            Vertex fa = feet[b.A.Face], fb = feet[b.B.Face];
            if (SMath.Abs(b.A.Cutter(fa.Point)) > 1e-9 * SMath.Max(1, _r) || SMath.Abs(b.B.Cutter(fb.Point)) > 1e-9 * SMath.Max(1, _r))
            {
                throw new UnsupportedGeometryException($"{Op}: the fillets at {v.Point} do not meet in a ball.");
            }

            // The end arc lies in the plane through O across the fillet's spine (its axis, or the
            // torus's centre circle).
            Vec3 t = b.Surface switch
            {
                CylinderGeom c => c.Frame.Z,
                TorusGeom tor => tor.Frame.Z.Cross(o - tor.Frame.Origin).Normalized(),
                _ => throw new UnsupportedGeometryException($"{Op}: the fillets at {v.Point} do not meet in a ball."),
            };
            if (SMath.Abs((fa.Point - o).Dot(t)) > 1e-9 * SMath.Max(1, _r) || SMath.Abs((fb.Point - o).Dot(t)) > 1e-9 * SMath.Max(1, _r))
            {
                throw new UnsupportedGeometryException($"{Op}: the fillets at {v.Point} do not meet in a ball.");
            }

            Edge arc = ShortEdge(new CircleGeom(Placements.BuildFrame(o, t, fa.Point - o), _r), fa, fb);
            _springEnd[(v, b.Edge, b.A.Face)] = fa;
            _springEnd[(v, b.Edge, b.B.Face)] = fb;
            _endEdge[(v, b.Edge)] = [arc];
            arcs.Add((fa, fb, arc));
        }

        // The patch: a spherical triangle (or quadrilateral) whose sides are the arcs, followed
        // from foot to foot and run counter-clockwise about its outward normal nn.
        var cycle = new List<Vertex> { arcs[0].Item1 };
        var order = new List<Edge>();
        while (order.Count < arcs.Count)
        {
            Vertex at = cycle[^1];
            (Vertex, Vertex, Edge) next = arcs.FirstOrDefault(x => !order.Contains(x.Item3) && (x.Item1 == at || x.Item2 == at));
            if (next.Item3 is null)
            {
                throw new UnsupportedGeometryException($"{Op}: the fillets at {v.Point} do not close round the corner.");
            }

            order.Add(next.Item3);
            cycle.Add(next.Item1 == at ? next.Item2 : next.Item1);
        }

        Vec3 area = Vec3.Zero;
        for (int i = 0; i < arcs.Count; i++)
        {
            area += cycle[i].Point.Cross(cycle[i + 1].Point);
        }

        if (area.Dot(nn) < 0)
        {
            cycle.Reverse();
            order.Reverse();
        }

        var loop = new List<Coedge>();
        for (int i = 0; i < order.Count; i++)
        {
            loop.Add(new Coedge(order[i], ReferenceEquals(order[i].Start, cycle[i])));
        }

        Vec3 zs = Placements.BuildFrame(o, nn, Vec3.UnitX).X;
        var sphere = new SphereGeom(Placements.BuildFrame(o, zs, nn), _r);
        Vec3 pole = o - (nn * k);
        (double su, double sv) = sphere.Project(pole);
        bool sameSense = sphere.Normal(su, sv).Dot(nn) > 0;
        Appearance? look = faces.Select(f => f.Appearance).Distinct().Count() == 1 ? faces[0].Appearance : null;
        _cornerFaces.Add(new Face(sphere, sameSense, [new Loop(loop, true)], look, new Lineage(_name, FaceRole.Blend, Index: _cornerFaces.Count)));
    }

    /// <summary>
    /// Three chamfered edges between planes: on each face the two spring lines cross at a point
    /// q, and the three chamfer planes meet at a point m. Each chamfer ends in the two segments
    /// from m to the crossings on its faces, and each segment is shared by the two chamfers that
    /// cross on that face; no corner face is needed.
    /// </summary>
    private void ChamferCorner(Vertex v, Blend[] bs)
    {
        if (bs.Length != 3)
        {
            throw new UnsupportedGeometryException($"{Op}: chamfering all four edges at the corner {v.Point} is not supported.");
        }

        if (bs.Any(b => b.Edge.Curve is not LineGeom || b.Surface is not PlaneGeom) || bs.Any(b => b.Convex != bs[0].Convex))
        {
            throw new UnsupportedGeometryException($"{Op}: the corner at {v.Point} needs three straight edges between planes, all convex or all concave.");
        }

        var faces = bs.SelectMany(b => (Face[])[b.A.Face, b.B.Face]).Distinct(ReferenceEqualityComparer.Instance).Cast<Face>().ToArray();
        if (faces.Length != 3)
        {
            throw new UnsupportedGeometryException($"{Op}: the three chamfers at {v.Point} do not join three faces.");
        }

        // m: the common point of the three chamfer planes, nᵢ·x = nᵢ·oᵢ (Cramer's rule).
        Frame[] fr = [.. bs.Select(b => ((PlaneGeom)b.Surface).Frame)];
        Vec3 n0 = fr[0].Z, n1 = fr[1].Z, n2 = fr[2].Z;
        double det = n0.Dot(n1.Cross(n2));
        if (SMath.Abs(det) < 1e-9)
        {
            throw new UnsupportedGeometryException($"{Op}: the chamfer planes at {v.Point} do not meet in a point.");
        }

        Vec3 m = ((n1.Cross(n2) * n0.Dot(fr[0].Origin)) + (n2.Cross(n0) * n1.Dot(fr[1].Origin)) + (n0.Cross(n1) * n2.Dot(fr[2].Origin))) * (1 / det);
        double sigma = bs[0].Convex ? -1 : 1;
        double scale = SMath.Max(_d1, _d2);
        var vm = new Vertex(m);
        var segment = new Dictionary<Face, Edge>(ReferenceEqualityComparer.Instance);
        var crossing = new Dictionary<Face, Vertex>(ReferenceEqualityComparer.Instance);
        foreach (Face f in faces)
        {
            // m must lie off every face on the side the chamfers cut into (material for convex
            // corners, air for concave ones), or the chamfers would fold through each other.
            if (!(sigma * Normal(f, v.Point).Dot(m - v.Point) > _tol))
            {
                throw new UnsupportedGeometryException($"{Op}: the chamfers at {v.Point} do not meet in a point beyond the faces.");
            }

            Blend[] on = [.. bs.Where(b => ReferenceEquals(b.A.Face, f) || ReferenceEquals(b.B.Face, f))];
            Vec3 q = RootOnCurve(on[0].SideOf(f).Curve, v.Point, on[1].SideOf(f).Cutter)
                ?? throw new UnsupportedGeometryException($"{Op}: the chamfer edges at {v.Point} do not cross on {Kind(f)}.");
            if (SMath.Abs(on[0].SideOf(f).Cutter(q)) > 1e-9 * SMath.Max(1, scale) || (q - m).Length <= _tol)
            {
                throw new UnsupportedGeometryException($"{Op}: the chamfer edges at {v.Point} do not cross on {Kind(f)}.");
            }

            var vq = new Vertex(q);
            crossing[f] = vq;
            segment[f] = new Edge(new LineGeom(q, m - q), vq, vm, null);
        }

        foreach (Blend b in bs)
        {
            _springEnd[(v, b.Edge, b.A.Face)] = crossing[b.A.Face];
            _springEnd[(v, b.Edge, b.B.Face)] = crossing[b.B.Face];
            _endEdge[(v, b.Edge)] = [segment[b.A.Face], segment[b.B.Face]];
        }
    }

    // ---------------------------------------------------------------- rebuilding faces

    private Face Rebuild(Face f)
    {
        var loops = new List<Loop>();
        foreach (Loop loop in f.Loops)
        {
            var coedges = new List<Coedge>();
            foreach (Coedge c in loop.Coedges)
            {
                Edge e = _blends.ContainsKey(c.Edge) ? Spring(c.Edge, f) : Trimmed(c.Edge);
                coedges.Add(new Coedge(e, c.SameSense));
                if (_inserted.TryGetValue((c.EndVertex, f), out Edge? inserted))
                {
                    Vertex endV = c.SameSense ? e.End : e.Start;
                    coedges.Add(new Coedge(inserted, ReferenceEquals(inserted.Start, endV)));
                }
            }

            loops.Add(new Loop(coedges, loop.IsOuter));
        }

        return new Face(f.Surface, f.SameSense, loops, f.Appearance, f.Lineage);
    }

    private Edge Spring(Edge e, Face f)
    {
        if (_springs.TryGetValue((e, f), out Edge? s))
        {
            return s;
        }

        Side side = _blends[e].SideOf(f);
        Vertex v0 = _springEnd[(e.Start, e, f)], v1 = _springEnd[(e.End, e, f)];
        s = new Edge(side.Curve, v0, v1, e.Lineage);
        double span = s.T1 - s.T0;
        bool ordered = side.Curve.Period > 0
            ? span < side.Curve.Period - 1e-9 && SMath.Abs(span - (e.T1 - e.T0)) < SMath.PI / 2
            : span > _tol;
        if (!ordered)
        {
            throw new UnsupportedGeometryException($"{Op}: {e} is too short for the treatment.");
        }

        _springs[(e, f)] = s;
        return s;
    }

    private Edge Trimmed(Edge e)
    {
        if (_trimmed.TryGetValue(e, out Edge? t))
        {
            return t;
        }

        Vertex s = _trim.GetValueOrDefault((e.Start, e)) ?? e.Start;
        Vertex n = _trim.GetValueOrDefault((e.End, e)) ?? e.End;
        if (ReferenceEquals(s, e.Start) && ReferenceEquals(n, e.End))
        {
            t = e;
        }
        else
        {
            t = new Edge(e.Curve, s, n, e.Lineage);
            double t0 = e.Curve.Period > 0 ? Unwrap(t.T0, e.T0, e.Curve.Period) : t.T0;
            if (t0 < e.T0 - 1e-12 || t0 + (t.T1 - t.T0) > e.T1 + 1e-12 || t.T1 - t.T0 <= 0 || (t.End.Point - t.Start.Point).Length <= _tol)
            {
                throw new UnsupportedGeometryException($"{Op}: the treatments at both ends of {e} overlap.");
            }
        }

        _trimmed[e] = t;
        return t;
    }

    private Face BlendFace(Blend b)
    {
        Edge e = b.Edge;
        Face fa = b.A.Face, fb = b.B.Face;
        Edge sa = Spring(e, fa), sb = Spring(e, fb);
        List<Edge> end0 = _endEdge[(e.Start, e)], end1 = _endEdge[(e.End, e)];
        Vertex a0 = _springEnd[(e.Start, e, fa)], a1 = _springEnd[(e.End, e, fa)];
        Vertex b0 = _springEnd[(e.Start, e, fb)], b1 = _springEnd[(e.End, e, fb)];

        // The blend face runs each spring curve the opposite way to the face it shares it with.
        var loop = new List<Coedge>();
        if (Traverses(fa, e))
        {
            loop.Add(new(sa, false));
            Walk(loop, end0, a0);
            loop.Add(new(sb, true));
            Walk(loop, end1, b1);
        }
        else
        {
            loop.Add(new(sa, true));
            Walk(loop, end1, a1);
            loop.Add(new(sb, false));
            Walk(loop, end0, b0);
        }

        Appearance? look = Equals(fa.Appearance, fb.Appearance) ? fa.Appearance : null;
        var lineage = new Lineage(_name, _fillet ? FaceRole.Fillet : FaceRole.Chamfer, Index: b.Index);
        return new Face(b.Surface, b.SameSense, [new Loop(loop, true)], look, lineage);
    }

    /// <summary>Where a line crosses the plane through <paramref name="o"/> with normal <paramref name="n"/>, or null if parallel.</summary>
    private static Vec3? LinePlane(LineGeom line, Vec3 o, Vec3 n)
    {
        double dn = line.Direction.Dot(n);
        return SMath.Abs(dn) < 1e-12 ? null : line.Origin + (line.Direction * ((o - line.Origin).Dot(n) / dn));
    }

    /// <summary>Appends the coedges of an end chain, walked from whichever of its ends is <paramref name="from"/>.</summary>
    private static void Walk(List<Coedge> loop, List<Edge> chain, Vertex from)
    {
        bool forward = ReferenceEquals(chain[0].Start, from) || ReferenceEquals(chain[0].End, from);
        Vertex at = from;
        for (int i = 0; i < chain.Count; i++)
        {
            Edge c = chain[forward ? i : chain.Count - 1 - i];
            bool same = ReferenceEquals(c.Start, at);
            loop.Add(new Coedge(c, same));
            at = same ? c.End : c.Start;
        }
    }

    // ---------------------------------------------------------------- geometry helpers

    /// <summary>The point of edge <paramref name="e"/> nearest its end <paramref name="v"/> where <paramref name="g"/> vanishes, strictly inside the edge.</summary>
    private Vec3 TrimPoint(Edge e, Vertex v, Func<Vec3, double> g)
    {
        bool fromStart = ReferenceEquals(e.Start, v);
        double tv = fromStart ? e.T0 : e.T1, tf = fromStart ? e.T1 : e.T0;
        double? root = FirstRoot(t => g(e.PointAt(t)), tv, tf, TrimSamples);
        if (root is double r)
        {
            Vec3 p = e.PointAt(r);
            if ((p - v.Point).Length > _tol && (p - e.PointAt(tf)).Length > _tol)
            {
                return p;
            }
        }

        throw new UnsupportedGeometryException($"{Op}: the treatment does not fit along {e}.");
    }

    /// <summary>The root of <paramref name="g"/> on a spring carrier nearest the point closest to <paramref name="near"/>.</summary>
    private Vec3? RootOnCurve(CurveGeom curve, Vec3 near, Func<Vec3, double> g)
    {
        double t0 = curve.ParameterOf(near);
        double reach = curve.Period > 0 ? SMath.PI / 2 : 4 * SMath.Max(SMath.Max(_r, _d1), _d2) + _solid.Bounds.Size.Length;
        double? up = FirstRoot(t => g(curve.Evaluate(t)), t0, t0 + reach, 4 * TrimSamples);
        double? down = FirstRoot(t => g(curve.Evaluate(t)), t0, t0 - reach, 4 * TrimSamples);
        double? best = (up, down) switch
        {
            (double a, double b) => SMath.Abs(a - t0) <= SMath.Abs(b - t0) ? a : b,
            (double a, null) => a,
            (null, double b) => b,
            _ => null,
        };
        return best is double t ? curve.Evaluate(t) : null;
    }

    /// <summary>The first sign change of f walking from <paramref name="from"/> to <paramref name="to"/>, refined by bisection.</summary>
    private static double? FirstRoot(Func<double, double> f, double from, double to, int samples)
    {
        double ta = from, fa = f(from);
        if (fa == 0)
        {
            return from;
        }

        for (int i = 1; i <= samples; i++)
        {
            double tb = from + ((to - from) * i / samples), fb = f(tb);
            if (fb == 0)
            {
                return tb;
            }

            if ((fa < 0 && fb >= 0) || (fa > 0 && fb <= 0))
            {
                for (int k = 0; k < 200 && SMath.Abs(tb - ta) > 1e-15 * SMath.Max(1, SMath.Abs(ta)); k++)
                {
                    double tm = (ta + tb) / 2, fm = f(tm);
                    if ((fa < 0) == (fm < 0))
                    {
                        ta = tm;
                        fa = fm;
                    }
                    else
                    {
                        tb = tm;
                    }
                }

                return (ta + tb) / 2;
            }

            ta = tb;
            fa = fb;
        }

        return null;
    }

    /// <summary>The curve of the intersection of two surfaces that passes through both points.</summary>
    private CurveGeom? CurveThrough(SurfaceGeom s1, SurfaceGeom s2, Vec3 a, Vec3 b)
    {
        SurfaceIntersection? x = SurfaceIntersect.Intersect(s1, s2, _tol);
        double tol = 1e-7 * SMath.Max(1, (a - b).Length);
        return x?.Curves.Where(c => c.DistanceTo(a) < tol && c.DistanceTo(b) < tol).MinBy(c => c.DistanceTo(a) + c.DistanceTo(b));
    }

    /// <summary>An edge from <paramref name="a"/> to <paramref name="b"/> (or back) along the shorter way round a closed curve.</summary>
    private static Edge ShortEdge(CurveGeom curve, Vertex a, Vertex b)
    {
        if (curve.Period > 0)
        {
            var e = new Edge(curve, a, b, null);
            return e.T1 - e.T0 <= curve.Period / 2 ? e : new Edge(curve, b, a, null);
        }

        return curve.ParameterOf(b.Point) > curve.ParameterOf(a.Point) ? new Edge(curve, a, b, null) : new Edge(curve, b, a, null);
    }

    /// <summary>The unit tangent of an edge at one of its ends, pointing along the edge away from it.</summary>
    private static Vec3 AwayFrom(Edge e, Vertex v) =>
        ReferenceEquals(e.Start, v) ? e.Curve.Derivative(e.T0).Normalized() : -e.Curve.Derivative(e.T1).Normalized();

    private static double Unwrap(double t, double near, double period)
    {
        while (t < near - 1e-12)
        {
            t += period;
        }

        while (t >= near + period - 1e-12)
        {
            t -= period;
        }

        return t;
    }

    private static Vec3 Normal(Face f, Vec3 p)
    {
        (double u, double v) = f.Surface.Project(p);
        return f.OutwardNormal(u, v);
    }

    /// <summary>True if the face's loop runs along the edge's own direction.</summary>
    private static bool Traverses(Face f, Edge e) =>
        f.Loops.SelectMany(l => l.Coedges).First(c => ReferenceEquals(c.Edge, e)).SameSense;

    /// <summary>A plane perpendicular to the axis, or a cylinder or cone about it.</summary>
    private bool Coaxial(SurfaceGeom s, Vec3 o, Vec3 a)
    {
        bool OnAxis(Frame f) => f.Z.Cross(a).Length < 1e-9 && (f.Origin - o).Cross(a).Length < _tol;
        return s switch
        {
            PlaneGeom p => p.Frame.Z.Cross(a).Length < 1e-9,
            CylinderGeom c => OnAxis(c.Frame),
            ConeGeom c => OnAxis(c.Frame),
            _ => false,
        };
    }

    private static string Kind(Face f) => f.Surface switch
    {
        PlaneGeom => "a plane",
        CylinderGeom => "a cylinder",
        ConeGeom => "a cone",
        SphereGeom => "a sphere",
        TorusGeom => "a torus",
        _ => "a surface",
    };

    /// <summary>
    /// Whether a rebuilt face's boundary crosses itself: a spring that leaves its face (a radius
    /// or distance wider than a wall, say) cuts across the face's other edges, which validation
    /// of the topology alone cannot see. The loops are compared as polygons in the face's
    /// parameter plane, segment against segment, ignoring neighbours that share a point.
    /// </summary>
    private bool CrossesItself(Face f)
    {
        List<List<Vec2>> loops = FaceUv.LoopPolygons(f, 16);
        var segments = new List<(Vec2 A, Vec2 B, int Loop, int Index, int Count)>();
        for (int l = 0; l < loops.Count; l++)
        {
            for (int i = 0; i < loops[l].Count; i++)
            {
                segments.Add((loops[l][i], loops[l][(i + 1) % loops[l].Count], l, i, loops[l].Count));
            }
        }

        double eps = _tol;
        for (int i = 0; i < segments.Count; i++)
        {
            for (int j = i + 1; j < segments.Count; j++)
            {
                var (a, b, la, ia, na) = segments[i];
                var (c, d, lb, ib, _) = segments[j];
                if (la == lb && (ib == (ia + 1) % na || ia == (ib + 1) % na))
                {
                    continue; // neighbours meet at their shared corner
                }

                // A proper crossing: each segment's ends lie strictly on opposite sides of the other.
                double Side(Vec2 p, Vec2 q, Vec2 r) => (q - p).Cross(r - p) / SMath.Max((q - p).Length, 1e-300);
                if (Side(a, b, c) * Side(a, b, d) < 0 && SMath.Abs(Side(a, b, c)) > eps && SMath.Abs(Side(a, b, d)) > eps &&
                    Side(c, d, a) * Side(c, d, b) < 0 && SMath.Abs(Side(c, d, a)) > eps && SMath.Abs(Side(c, d, b)) > eps)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private UnsupportedGeometryException Unsupported(Edge e, string what) =>
        new($"{Op}: {e} is {what}.");
}
