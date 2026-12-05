using OriginalCircuit.Mech.STEP.Geometry;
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
/// <b>Trimming.</b> A face keeps its surface and loses a strip along the treated edge: the edge is
/// replaced by the spring curve (a line, or a circle about the axis), and the neighbouring edges of
/// the face are cut where the spring curve crosses them. Each spring curve is the zero set on its
/// face of a function g(p) = (S(p) − S(s))·m that measures, in the section, how far p lies past the
/// spring point s along the face's in-section direction m; the face's other edges are trimmed at
/// the roots of g along them.
/// </para>
/// <para>
/// <b>Corners.</b> Only vertices where exactly three edges meet are handled:
/// <list type="bullet">
/// <item>One treated edge: the blend runs out on the third face C, ending on the curve where the
/// blend surface cuts it (a circle or ellipse on a plane), which is inserted into C's loop.</item>
/// <item>Two treated edges sharing a face: the two blends meet in a mitre. Where the other two faces
/// meet smoothly (a straight top edge running into a rounded corner) the mitre is the section plane
/// at the vertex; at a sharp corner between planes it is the plane through the meeting point of the
/// two fillet axes that bisects their directions, since two cylinders of equal radius whose axes
/// meet intersect in the planes (x − O)·(d₁ ± d₂) = 0. The construction is accepted only when both
/// blends' spring curves on the outer faces reach the third edge at one point, which holds for
/// the symmetric corners of drafted moulded bodies.</item>
/// <item>Three treated edges between planes, fillets of one radius: a sphere about the point at
/// distance r from all three planes, bounded by the three fillets' end circles.</item>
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
    // inserted into a run-out face's loop, and the end curve of each blend.
    private readonly Dictionary<(Vertex, Edge), Vertex> _trim = [];
    private readonly Dictionary<(Vertex, Edge, Face), Vertex> _springEnd = [];
    private readonly Dictionary<(Vertex, Face), Edge> _inserted = [];
    private readonly Dictionary<(Vertex, Edge), Edge> _endEdge = [];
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
            faces.Add(touched ? Rebuild(f) : f);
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
                if (fa.Surface is not PlaneGeom || fb.Surface is not PlaneGeom)
                {
                    throw Unsupported(e, $"a straight edge between {Kind(fa)} and {Kind(fb)} (only two planes are supported)");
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
            sa = centre - (na * (sigma * _r));
            sb = centre - (nb * (sigma * _r));
            mid = centre - (nn * (sigma * _r));
        }
        else
        {
            sa = p + (ma * _d1);
            sb = p + (mb * _d2);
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

        Side MakeSide(Face f, Vec3 s, Vec3 m, Vec3 n, CurveGeom curve)
        {
            // The in-section direction m, expressed in section coordinates.
            Vec3 ms = e.Curve is LineGeom ? m : new Vec3(m.Dot(radial), m.Dot(axis), 0);
            Vec3 ss = section(s);
            return new Side { Face = f, Spring = s, Cutter = q => (section(q) - ss).Dot(ms), Curve = curve, Normal = n };
        }

        return new Blend
        {
            Edge = e,
            A = MakeSide(fa, sa, ma, na, curveA),
            B = MakeSide(fb, sb, mb, nb, curveB),
            Convex = convex,
            Surface = surface,
            SameSense = sameSense,
            Index = index,
        };
    }

    // ---------------------------------------------------------------- corners

    private void ResolveVertex(Vertex v)
    {
        List<Edge> at = _edgesAt[v];
        List<Edge> sel = [.. at.Where(_blends.ContainsKey)];
        if (at.Count != 3)
        {
            throw new UnsupportedGeometryException($"{Op}: the corner at {v.Point} joins {at.Count} edges; only corners of three edges are supported.");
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
        _endEdge[(v, b.Edge)] = end;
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

        // p: where both blends reach the third edge.
        Vec3 p = TrimPoint(e2, v, s0b.Cutter);
        double scale = SMath.Max(_r, SMath.Max(_d1, _d2));
        if (SMath.Abs(s1b.Cutter(p)) > 1e-7 * SMath.Max(1, scale))
        {
            throw new UnsupportedGeometryException($"{Op}: the treatments of the two edges at {v.Point} do not meet on the edge between their other faces (an asymmetric corner).");
        }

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
        _endEdge[(v, b0.Edge)] = meet;
        _endEdge[(v, b1.Edge)] = meet;
    }

    /// <summary>Three filleted edges between planes: a sphere patch.</summary>
    private void Ball(Vertex v, Blend[] bs)
    {
        if (!_fillet)
        {
            throw new UnsupportedGeometryException($"{Op}: chamfering all three edges at the corner {v.Point} is not supported.");
        }

        if (bs.Any(b => b.Edge.Curve is not LineGeom) || bs.Any(b => b.Convex != bs[0].Convex))
        {
            throw new UnsupportedGeometryException($"{Op}: the corner at {v.Point} needs three straight edges of one kind (all convex or all concave).");
        }

        var faces = bs.SelectMany(b => (Face[])[b.A.Face, b.B.Face]).Distinct(ReferenceEqualityComparer.Instance).Cast<Face>().ToArray();
        Vec3[] n = [.. faces.Select(f => Normal(f, v.Point))];

        // The centre is at distance r from each plane on the same side: n_i·(O − V) = σr.
        double sigma = bs[0].Convex ? -1 : 1;
        double det = n[0].Dot(n[1].Cross(n[2]));
        if (SMath.Abs(det) < 1e-9)
        {
            throw new UnsupportedGeometryException($"{Op}: the three faces at {v.Point} do not make a corner.");
        }

        double k = sigma * _r;
        Vec3 o = v.Point + (((n[1].Cross(n[2]) * k) + (n[2].Cross(n[0]) * k) + (n[0].Cross(n[1]) * k)) * (1 / det));
        var feet = new Dictionary<Face, Vertex>(ReferenceEqualityComparer.Instance);
        for (int i = 0; i < 3; i++)
        {
            feet[faces[i]] = new Vertex(o - (n[i] * k));
        }

        Vec3 nn = (n[0] + n[1] + n[2]).Normalized();
        var arcs = new List<(Vertex, Vertex, Edge)>();
        foreach (Blend b in bs)
        {
            Vertex fa = feet[b.A.Face], fb = feet[b.B.Face];
            if (SMath.Abs(b.A.Cutter(fa.Point)) > 1e-9 * SMath.Max(1, _r) || SMath.Abs(b.B.Cutter(fb.Point)) > 1e-9 * SMath.Max(1, _r))
            {
                throw new UnsupportedGeometryException($"{Op}: the fillets at {v.Point} do not meet in a ball.");
            }

            Vec3 t = b.Edge.Curve.Derivative(b.Edge.T0).Normalized();
            Edge arc = ShortEdge(new CircleGeom(Placements.BuildFrame(o, t, fa.Point - o), _r), fa, fb);
            _springEnd[(v, b.Edge, b.A.Face)] = fa;
            _springEnd[(v, b.Edge, b.B.Face)] = fb;
            _endEdge[(v, b.Edge)] = arc;
            arcs.Add((fa, fb, arc));
        }

        // The patch: a triangle on the sphere, counter-clockwise about its outward normal nn.
        Vertex t0 = feet[faces[0]], t1 = feet[faces[1]], t2 = feet[faces[2]];
        if ((t1.Point - t0.Point).Cross(t2.Point - t0.Point).Dot(nn) < 0)
        {
            (t1, t2) = (t2, t1);
        }

        var loop = new List<Coedge>();
        foreach ((Vertex from, Vertex to) in (ReadOnlySpan<(Vertex, Vertex)>)[(t0, t1), (t1, t2), (t2, t0)])
        {
            Edge arc = arcs.Single(x => (x.Item1 == from && x.Item2 == to) || (x.Item1 == to && x.Item2 == from)).Item3;
            loop.Add(new Coedge(arc, ReferenceEquals(arc.Start, from)));
        }

        Vec3 zs = Placements.BuildFrame(o, nn, Vec3.UnitX).X;
        var sphere = new SphereGeom(Placements.BuildFrame(o, zs, nn), _r);
        Vec3 pole = o - (nn * k);
        (double su, double sv) = sphere.Project(pole);
        bool sameSense = sphere.Normal(su, sv).Dot(nn) > 0;
        Appearance? look = faces.Select(f => f.Appearance).Distinct().Count() == 1 ? faces[0].Appearance : null;
        _cornerFaces.Add(new Face(sphere, sameSense, [new Loop(loop, true)], look, new Lineage(_name, FaceRole.Blend, Index: _cornerFaces.Count)));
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
        Edge end0 = _endEdge[(e.Start, e)], end1 = _endEdge[(e.End, e)];
        Vertex a0 = _springEnd[(e.Start, e, fa)], a1 = _springEnd[(e.End, e, fa)];
        Vertex b0 = _springEnd[(e.Start, e, fb)], b1 = _springEnd[(e.End, e, fb)];

        // The blend face runs each spring curve the opposite way to the face it shares it with.
        List<Coedge> loop = Traverses(fa, e)
            ? [new(sa, false), new(end0, ReferenceEquals(end0.Start, a0)), new(sb, true), new(end1, ReferenceEquals(end1.Start, b1))]
            : [new(sa, true), new(end1, ReferenceEquals(end1.Start, a1)), new(sb, false), new(end0, ReferenceEquals(end0.Start, b0))];
        Appearance? look = Equals(fa.Appearance, fb.Appearance) ? fa.Appearance : null;
        var lineage = new Lineage(_name, _fillet ? FaceRole.Fillet : FaceRole.Chamfer, Index: b.Index);
        return new Face(b.Surface, b.SameSense, [new Loop(loop, true)], look, lineage);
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

    private UnsupportedGeometryException Unsupported(Edge e, string what) =>
        new($"{Op}: {e} is {what}.");
}
