using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling.Analysis;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling.Boolean;

/// <summary>Where a fragment of one body's boundary lies relative to the other body.</summary>
internal enum Placement
{
    Outside,
    Inside,
    OnSame,
    OnOpposite,
}

/// <summary>
/// Splits the faces of two bodies along their mutual intersections so that every fragment lies
/// wholly inside, outside or on the other body, with topology shared between all fragments.
/// </summary>
/// <remarks>
/// <para>The work is done in phases, each over all faces before the next begins:</para>
/// <list type="number">
/// <item>Intersection: for every pair of faces whose boxes overlap, planar pairs give the
/// segments of their planes' common line that lie in both faces (cut curves); coplanar pairs
/// exchange their boundaries (imprints).</item>
/// <item>Crossings: in each face, the points where its curves (own edges, cut curves, imprints)
/// cross are added to the vertex pool.</item>
/// <item>Splitting: every curve is split at every pooled vertex that lies on it. Because this
/// is global, an edge shared by two faces, or a cut curve shared by the two faces it came from,
/// is split identically for both, and pieces that coincide are one edge.</item>
/// <item>Arrangement: each planar face is traced into fragments along its pieces.</item>
/// </list>
/// <para>
/// Every computed point goes through one vertex pool that merges points within the linear
/// tolerance, which is what makes coincident faces, shared edges and touching vertices
/// (flush lead frames, pads level with a base) resolve to one consistent topology.
/// </para>
/// </remarks>
internal sealed class BooleanEngine
{
    private readonly double _tol;
    private readonly VertexPool _pool;
    private readonly EdgeRegistry _registry;
    private readonly Dictionary<Edge, BCurve> _curves = new(ReferenceEqualityComparer.Instance);
    private readonly List<BCurve> _cutCurves = [];
    private readonly List<FaceInfo> _faces = [];
    private readonly Dictionary<Face, FaceInfo> _infoOf = new(ReferenceEqualityComparer.Instance);

    private BooleanEngine(double tolerance)
    {
        _tol = tolerance;
        _pool = new VertexPool(tolerance);
        _registry = new EdgeRegistry(tolerance);
    }

    public double Tolerance => _tol;

    public EdgeRegistry Registry => _registry;

    public VertexPool Pool => _pool;

    /// <summary>
    /// Splits both bodies' faces. With <paramref name="coplanarOnly"/> only coplanar faces
    /// exchange boundaries (an imprint); otherwise transverse intersections are cut too.
    /// </summary>
    public static (BooleanEngine Engine, List<BFace> A, List<BFace> B) Split(
        IReadOnlyList<Face> a, IReadOnlyList<Face> b, double tolerance, bool coplanarOnly)
    {
        var engine = new BooleanEngine(tolerance);
        engine.Load(a, 0);
        engine.Load(b, 1);
        engine.Intersect(coplanarOnly);
        engine.AddCrossings();
        engine.SplitCurves();
        var fragments = engine._faces.Select(f => (f.Body, Fragments: engine.Arrange(f))).ToList();
        return (engine,
            [.. fragments.Where(x => x.Body == 0).SelectMany(x => x.Fragments)],
            [.. fragments.Where(x => x.Body == 1).SelectMany(x => x.Fragments)]);
    }

    /// <summary>The other body's faces lying in the same plane as a face (for ON tests).</summary>
    public IReadOnlyList<Face> CoplanarWith(Face face) =>
        _infoOf.TryGetValue(face, out FaceInfo? info) ? info.Coplanar.Select(c => c.Face).ToList() : [];

    // ---- phase 0: load ---------------------------------------------------------------------------

    private void Load(IReadOnlyList<Face> faces, int body)
    {
        foreach (Face face in faces)
        {
            var info = new FaceInfo(face, body, FaceBounds.Of(face));
            foreach (Loop loop in face.Loops)
            {
                var entries = new List<(BCurve, bool)>(loop.Coedges.Count);
                foreach (Coedge ce in loop.Coedges)
                {
                    if (!_curves.TryGetValue(ce.Edge, out BCurve? c))
                    {
                        Edge e = ce.Edge;
                        c = new BCurve(e.Curve, _pool.Add(e.Start.Point), _pool.Add(e.End.Point), e.T0, e.T1, e.Lineage);
                        _curves[e] = c;
                    }

                    entries.Add((c, ce.SameSense));
                }

                info.Loops.Add(entries);
            }

            if (face.Surface is PlaneGeom plane)
            {
                info.Plane = plane;
                info.Polygons = FaceUv.LoopPolygons(face, 512);
            }

            _faces.Add(info);
            _infoOf[face] = info;
        }
    }

    // ---- phase 1: face–face intersections --------------------------------------------------------

    private void Intersect(bool coplanarOnly)
    {
        List<FaceInfo> aFaces = [.. _faces.Where(f => f.Body == 0)];
        List<FaceInfo> bFaces = [.. _faces.Where(f => f.Body == 1)];
        foreach (FaceInfo fa in aFaces)
        {
            foreach (FaceInfo fb in bFaces)
            {
                if (!Overlap(fa.Box, fb.Box, _tol, out bool thin))
                {
                    continue;
                }

                if (fa.Plane is PlaneGeom pa && fb.Plane is PlaneGeom pb)
                {
                    IntersectPlanes(fa, pa, fb, pb, coplanarOnly);
                    continue;
                }

                if (coplanarOnly || thin || Separated(fa, fb) || Separated(fb, fa))
                {
                    continue;
                }

                FaceInfo curved = fa.Plane is null ? fa : fb;
                throw new UnsupportedGeometryException(
                    $"Boolean: {fa.Face} meets {fb.Face}; intersections involving {curved.Face.Surface.GetType().Name.Replace("Geom", string.Empty, StringComparison.Ordinal).ToLowerInvariant()} faces are not supported yet.");
            }
        }
    }

    /// <summary>True when one face is planar and the other face's box lies on one side of its plane.</summary>
    private bool Separated(FaceInfo planar, FaceInfo other)
    {
        if (planar.Plane is not PlaneGeom p)
        {
            return false;
        }

        Vec3 n = p.Frame.Z;
        Vec3 o = p.Frame.Origin;
        Box3 box = other.Box;
        bool above = true, below = true;
        for (int i = 0; i < 8; i++)
        {
            var corner = new Vec3((i & 1) == 0 ? box.Min.X : box.Max.X, (i & 2) == 0 ? box.Min.Y : box.Max.Y, (i & 4) == 0 ? box.Min.Z : box.Max.Z);
            double d = (corner - o).Dot(n);
            above &= d >= -_tol;
            below &= d <= _tol;
        }

        return above || below;
    }

    private void IntersectPlanes(FaceInfo fa, PlaneGeom pa, FaceInfo fb, PlaneGeom pb, bool coplanarOnly)
    {
        Vec3 na = pa.Frame.Z, nb = pb.Frame.Z;
        Vec3 cross = na.Cross(nb);
        bool coplanar = Coplanar(fa, pb) && Coplanar(fb, pa);
        if (cross.Length <= 1e-9 || coplanar)
        {
            if (coplanar)
            {
                fa.Coplanar.Add(fb);
                fb.Coplanar.Add(fa);
                fa.Imprints.AddRange(fb.Loops.SelectMany(l => l).Select(x => x.Curve));
                fb.Imprints.AddRange(fa.Loops.SelectMany(l => l).Select(x => x.Curve));
            }

            return;
        }

        if (coplanarOnly)
        {
            return;
        }

        // The planes' common line: for unit normals n₁, n₂ with c = n₁·n₂ and offsets dᵢ = nᵢ·Oᵢ,
        // the point ((d₁ − d₂c)·n₁ + (d₂ − d₁c)·n₂) / (1 − c²) lies on both.
        Vec3 u = cross.Normalized();
        double c = na.Dot(nb);
        double d1 = na.Dot(pa.Frame.Origin), d2 = nb.Dot(pb.Frame.Origin);
        Vec3 p0 = ((na * (d1 - (d2 * c))) + (nb * (d2 - (d1 * c)))) / (1 - (c * c));
        Vec3 centre = fa.Box.Center;
        p0 += u * (centre - p0).Dot(u);

        List<(double S0, double S1)> ia = Intervals(fa, p0, u);
        if (ia.Count == 0)
        {
            return;
        }

        List<(double S0, double S1)> ib = Intervals(fb, p0, u);
        foreach ((double a0, double a1) in ia)
        {
            foreach ((double b0, double b1) in ib)
            {
                double s0 = SMath.Max(a0, b0), s1 = SMath.Min(a1, b1);
                if (s1 < s0 - _tol)
                {
                    continue;
                }

                BVertex v0 = _pool.Add(p0 + (u * s0));
                BVertex v1 = _pool.Add(p0 + (u * SMath.Max(s0, s1)));
                if (ReferenceEquals(v0, v1))
                {
                    continue; // a touching point: pooled, so it still splits any edge it lies on
                }

                double len = v0.P.DistanceTo(v1.P);
                var cut = new BCurve(new LineGeom(v0.P, v1.P - v0.P), v0, v1, 0, len, null);
                _cutCurves.Add(cut);
                fa.Cuts.Add(cut);
                fb.Cuts.Add(cut);
            }
        }
    }

    private bool Coplanar(FaceInfo f, PlaneGeom other)
    {
        foreach (List<(BCurve Curve, bool Sense)> loop in f.Loops)
        {
            foreach ((BCurve curve, _) in loop)
            {
                if (other.DistanceTo(curve.Start.P) > _tol || other.DistanceTo(curve.At((curve.T0 + curve.T1) / 2)) > _tol)
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>
    /// The stretches of the line p₀ + s·u (in the face's plane) that lie in the face, boundary
    /// included, in increasing s.
    /// </summary>
    private List<(double S0, double S1)> Intervals(FaceInfo f, Vec3 p0, Vec3 u)
    {
        var ss = new List<double>();
        foreach ((BCurve curve, _) in f.Loops.SelectMany(l => l))
        {
            foreach (double s in PlanarIntersect.LineCarrier(p0, u, curve.Curve, _tol))
            {
                if (curve.ParameterOn(p0 + (u * s), _tol * 10) is not null)
                {
                    ss.Add(s);
                }
            }

            foreach (BVertex v in (ReadOnlySpan<BVertex>)[curve.Start, curve.End])
            {
                double s = (v.P - p0).Dot(u);
                if ((p0 + (u * s)).DistanceTo(v.P) <= _tol)
                {
                    ss.Add(s);
                }
            }
        }

        ss.Sort();
        var distinct = new List<double>();
        foreach (double s in ss)
        {
            if (distinct.Count == 0 || s - distinct[^1] > _tol)
            {
                distinct.Add(s);
            }
        }

        var result = new List<(double, double)>();
        for (int i = 0; i + 1 < distinct.Count; i++)
        {
            Vec3 mid = p0 + (u * ((distinct[i] + distinct[i + 1]) / 2));
            if (OnBoundary(f, mid) || InsideFace(f, mid))
            {
                if (result.Count > 0 && SMath.Abs(result[^1].Item2 - distinct[i]) <= _tol)
                {
                    result[^1] = (result[^1].Item1, distinct[i + 1]);
                }
                else
                {
                    result.Add((distinct[i], distinct[i + 1]));
                }
            }
        }

        return result;
    }

    private bool OnBoundary(FaceInfo f, Vec3 p) =>
        f.Loops.SelectMany(l => l).Any(x => x.Curve.ParameterOn(p, _tol) is not null);

    private static bool InsideFace(FaceInfo f, Vec3 p)
    {
        (double u, double v) = f.Plane!.Project(p);
        return FaceUv.Contains(f.Polygons!, new Vec2(u, v));
    }

    // ---- phase 2: crossings ----------------------------------------------------------------------

    private void AddCrossings()
    {
        foreach (FaceInfo f in _faces)
        {
            if (f.Cuts.Count == 0 && f.Imprints.Count == 0)
            {
                continue;
            }

            List<BCurve> own = [.. f.Loops.SelectMany(l => l).Select(x => x.Curve)];
            List<BCurve> extra = [.. f.Cuts.Concat(f.Imprints).Distinct()];
            var boxes = new Dictionary<BCurve, Box3>(ReferenceEqualityComparer.Instance);
            Box3 BoxOf(BCurve c)
            {
                if (!boxes.TryGetValue(c, out Box3 b))
                {
                    b = c.Box(_tol);
                    boxes[c] = b;
                }

                return b;
            }

            void Cross(BCurve x, BCurve y)
            {
                if (ReferenceEquals(x, y) || !Overlap(BoxOf(x), BoxOf(y), 0, out _))
                {
                    return;
                }

                foreach (Vec3 p in PlanarIntersect.Crossings(x.Curve, y.Curve, _tol))
                {
                    if (x.ParameterOn(p, _tol * 10) is not null && y.ParameterOn(p, _tol * 10) is not null)
                    {
                        _pool.Add(p);
                    }
                }
            }

            for (int i = 0; i < extra.Count; i++)
            {
                foreach (BCurve o in own)
                {
                    Cross(extra[i], o);
                }

                for (int j = i + 1; j < extra.Count; j++)
                {
                    Cross(extra[i], extra[j]);
                }
            }
        }
    }

    // ---- phase 3: split every curve at the pooled vertices on it -------------------------------

    private void SplitCurves()
    {
        foreach (BCurve c in _curves.Values.Concat(_cutCurves))
        {
            var stops = new List<(double T, BVertex V)> { (c.T0, c.Start) };
            Box3 box = c.Box(_tol * 2);
            foreach (BVertex v in _pool.In(box))
            {
                if (ReferenceEquals(v, c.Start) || ReferenceEquals(v, c.End))
                {
                    continue;
                }

                if (c.ParameterOn(v.P, _tol) is double t)
                {
                    stops.Add((t, v));
                }
            }

            stops.Add((c.T1, c.End));
            stops.Sort((x, y) => x.T.CompareTo(y.T));
            for (int i = 0; i + 1 < stops.Count; i++)
            {
                if (ReferenceEquals(stops[i].V, stops[i + 1].V))
                {
                    continue;
                }

                BEdge piece = _registry.Get(c.Curve, stops[i].V, stops[i + 1].V, stops[i].T, stops[i + 1].T, c.Lineage);
                c.Pieces.Add((piece, ReferenceEquals(piece.Start, stops[i].V)));
            }
        }
    }

    // ---- phase 4: arrangement --------------------------------------------------------------------

    private List<BFace> Arrange(FaceInfo f)
    {
        var loops = new List<List<BCoedge>>(f.Loops.Count);
        var boundary = new HashSet<BEdge>(ReferenceEqualityComparer.Instance);
        foreach (List<(BCurve Curve, bool Sense)> loop in f.Loops)
        {
            var coedges = new List<BCoedge>();
            foreach ((BCurve curve, bool sense) in loop)
            {
                IEnumerable<(BEdge Edge, bool Forward)> pieces = sense ? curve.Pieces : Enumerable.Reverse(curve.Pieces);
                foreach ((BEdge piece, bool forward) in pieces)
                {
                    coedges.Add(new BCoedge(piece, sense == forward));
                    boundary.Add(piece);
                }
            }

            loops.Add(coedges);
        }

        var inner = new List<BEdge>();
        var seen = new HashSet<BEdge>(ReferenceEqualityComparer.Instance);
        foreach (BCurve cut in f.Cuts)
        {
            foreach ((BEdge piece, _) in cut.Pieces)
            {
                if (!boundary.Contains(piece) && seen.Add(piece))
                {
                    inner.Add(piece);
                }
            }
        }

        foreach (BCurve imprint in f.Imprints)
        {
            foreach ((BEdge piece, _) in imprint.Pieces)
            {
                if (boundary.Contains(piece) || !seen.Add(piece))
                {
                    continue;
                }

                Vec3 mid = piece.At(0.5);
                if (!OnBoundary(f, mid) && InsideFace(f, mid))
                {
                    inner.Add(piece);
                }
            }
        }

        List<BVertex> touching = f.Plane is null ? [] : [.. _pool.In(f.Box.Inflate(_tol)).Where(v =>
            !boundaryVertices(v) && f.Plane.DistanceTo(v.P) <= _tol && InsideFace(f, v.P) && !OnBoundary(f, v.P))];
        bool boundaryVertices(BVertex v) => loops.Any(l => l.Any(c => ReferenceEquals(c.From, v)));
        if (inner.Count == 0)
        {
            return [new BFace(f.Face, f.Body, f.Face.Surface, f.Face.SameSense, loops) { TouchingVertices = touching }];
        }

        // Drop dangling inner pieces (an end touching nothing else): they bound no region.
        var degree = new Dictionary<BVertex, int>();
        void Bump(BVertex v, int by) => degree[v] = degree.GetValueOrDefault(v) + by;
        foreach (BCoedge c in loops.SelectMany(l => l))
        {
            Bump(c.From, 1);
            Bump(c.To, 1);
        }

        foreach (BEdge e in inner)
        {
            Bump(e.Start, 1);
            Bump(e.End, 1);
        }

        var dangling = new List<BEdge>();
        bool pruned = true;
        while (pruned)
        {
            pruned = false;
            for (int i = inner.Count - 1; i >= 0; i--)
            {
                BEdge e = inner[i];
                if (degree[e.Start] <= 1 || degree[e.End] <= 1)
                {
                    Bump(e.Start, -1);
                    Bump(e.End, -1);
                    inner.RemoveAt(i);
                    dangling.Add(e);
                    pruned = true;
                }
            }
        }

        if (inner.Count == 0)
        {
            return [new BFace(f.Face, f.Body, f.Face.Surface, f.Face.SameSense, loops) { TouchingEdges = dangling, TouchingVertices = touching }];
        }

        var frame = new Frame2D(f.Plane!, f.Face.SameSense);
        var halfEdges = new List<BCoedge>(loops.SelectMany(l => l));
        foreach (BEdge e in inner)
        {
            halfEdges.Add(new BCoedge(e, true));
            halfEdges.Add(new BCoedge(e, false));
        }

        List<List<BCoedge>> cycles = LoopTracer.Trace(halfEdges, frame);
        return [.. LoopTracer.Regions(cycles, frame, f.Face.ToString()!)
            .Select(r => new BFace(f.Face, f.Body, f.Face.Surface, f.Face.SameSense, r) { TouchingEdges = dangling, TouchingVertices = touching })];
    }

    // ---- helpers ---------------------------------------------------------------------------------

    /// <summary>True when two boxes overlap within <paramref name="tol"/>; <paramref name="thin"/> when the overlap has no thickness in some axis.</summary>
    private static bool Overlap(Box3 a, Box3 b, double tol, out bool thin)
    {
        double ox = SMath.Min(a.Max.X, b.Max.X) - SMath.Max(a.Min.X, b.Min.X);
        double oy = SMath.Min(a.Max.Y, b.Max.Y) - SMath.Max(a.Min.Y, b.Min.Y);
        double oz = SMath.Min(a.Max.Z, b.Max.Z) - SMath.Max(a.Min.Z, b.Min.Z);
        thin = ox <= tol * 2 || oy <= tol * 2 || oz <= tol * 2;
        return ox >= -tol && oy >= -tol && oz >= -tol;
    }

    private sealed class FaceInfo(Face face, int body, Box3 box)
    {
        public Face Face { get; } = face;

        public int Body { get; } = body;

        public Box3 Box { get; } = box;

        public PlaneGeom? Plane { get; set; }

        public List<List<Vec2>>? Polygons { get; set; }

        public List<List<(BCurve Curve, bool Sense)>> Loops { get; } = [];

        public List<BCurve> Cuts { get; } = [];

        public List<BCurve> Imprints { get; } = [];

        public List<FaceInfo> Coplanar { get; } = [];
    }
}
