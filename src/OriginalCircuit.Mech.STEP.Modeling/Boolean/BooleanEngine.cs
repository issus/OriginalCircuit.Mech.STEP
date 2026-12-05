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
/// <item>Intersection: for every pair of faces whose boxes overlap, the surfaces' exact
/// intersection curves (<see cref="SurfaceIntersect"/>; for two planes their common line) are
/// clipped to the stretches lying in both faces (cut curves); faces on one surface exchange their
/// boundaries (imprints).</item>
/// <item>Crossings: in each face, the points where its curves (own edges, cut curves, imprints)
/// cross are added to the vertex pool.</item>
/// <item>Splitting: every curve is split at every pooled vertex that lies on it. Because this
/// is global, an edge shared by two faces, or a cut curve shared by the two faces it came from,
/// is split identically for both, and pieces that coincide are one edge.</item>
/// <item>Arrangement: each face is traced into fragments along its pieces, in its
/// <see cref="SurfaceChart"/>.</item>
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

    /// <summary>The other body's faces lying on the same surface as a face (for ON tests).</summary>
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

            info.Plane = face.Surface as PlaneGeom;
            info.Chart = SurfaceChart.For(face);
            info.Polygons = ChartPolygons(face, info.Chart, 512);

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

                if (SurfaceIntersect.SameSurface(fa.Face.Surface, fb.Face.Surface, _tol))
                {
                    Cosurface(fa, fb);
                    continue;
                }

                if (coplanarOnly)
                {
                    continue;
                }

                SurfaceIntersection? ssi = SurfaceIntersect.Intersect(fa.Face.Surface, fb.Face.Surface, _tol);
                if (ssi is null)
                {
                    if (thin || Separated(fa, fb) || Separated(fb, fa) || EnvelopeSeparated(fa, fb) || EnvelopeSeparated(fb, fa))
                    {
                        continue;
                    }

                    throw new UnsupportedGeometryException(
                        $"Boolean: {fa.Face} meets {fb.Face}; intersections of {Kind(fa)} and {Kind(fb)} faces in this position are not supported yet.");
                }

                foreach (CurveGeom carrier in ssi.Curves)
                {
                    Clip(fa, fb, carrier);
                }

                foreach (Vec3 p in ssi.Points)
                {
                    if (InOrOn(fa, p) && InOrOn(fb, p))
                    {
                        _pool.Add(p);
                    }
                }
            }
        }
    }

    private static string Kind(FaceInfo f) =>
        f.Face.Surface.GetType().Name.Replace("Geom", string.Empty, StringComparison.Ordinal).ToLowerInvariant();

    /// <summary>Two faces on one surface: each splits the other along its boundary.</summary>
    private static void Cosurface(FaceInfo fa, FaceInfo fb)
    {
        fa.Coplanar.Add(fb);
        fb.Coplanar.Add(fa);
        fa.Imprints.AddRange(fb.Loops.SelectMany(l => l).Select(x => x.Curve));
        fb.Imprints.AddRange(fa.Loops.SelectMany(l => l).Select(x => x.Curve));
    }

    /// <summary>
    /// Cuts both faces along the stretches of an intersection carrier that lie in both. The
    /// carrier is broken wherever it crosses either face's boundary or passes through a boundary
    /// vertex, and each stretch between breaks is kept when its middle is in (or on the boundary
    /// of) both faces. A closed carrier with no breaks lying in both is cut into three arcs.
    /// </summary>
    private void Clip(FaceInfo fa, FaceInfo fb, CurveGeom carrier)
    {
        bool periodic = carrier.Period > 0;
        (double, double) span = periodic ? (0, carrier.Period) : (double.NegativeInfinity, double.PositiveInfinity);
        var breaks = new List<(double T, Vec3 P)>();
        foreach (FaceInfo f in (ReadOnlySpan<FaceInfo>)[fa, fb])
        {
            foreach (BCurve b in f.Loops.SelectMany(l => l).Select(x => x.Curve).Distinct())
            {
                foreach (Vec3 p in CurveIntersect.Crossings(carrier, span, b.Curve, (b.T0, b.T1), _tol))
                {
                    if (b.ParameterOn(p, _tol * 10) is not null)
                    {
                        breaks.Add((carrier.ParameterOf(p), p));
                    }
                }

                foreach (BVertex v in (ReadOnlySpan<BVertex>)[b.Start, b.End])
                {
                    if (carrier.DistanceTo(v.P) <= _tol)
                    {
                        breaks.Add((carrier.ParameterOf(v.P), v.P));
                    }
                }
            }
        }

        if (periodic)
        {
            breaks = [.. breaks.Select(x => (BCurve.Mod(x.T, carrier.Period), x.P))];
        }

        breaks.Sort((x, y) => x.T.CompareTo(y.T));
        var distinct = new List<(double T, Vec3 P)>();
        foreach ((double T, Vec3 P) x in breaks)
        {
            if (distinct.Count == 0 || x.P.DistanceTo(distinct[^1].P) > _tol)
            {
                distinct.Add(x);
            }
        }

        if (periodic && distinct.Count > 1 && distinct[0].P.DistanceTo(distinct[^1].P) <= _tol)
        {
            distinct.RemoveAt(distinct.Count - 1);
        }

        foreach ((double _, Vec3 p) in distinct)
        {
            if (InOrOn(fa, p) && InOrOn(fb, p))
            {
                _pool.Add(p);
            }
        }

        var intervals = new List<(double S0, double S1)>();
        if (periodic && distinct.Count == 0)
        {
            if (InOrOn(fa, carrier.Evaluate(0)) && InOrOn(fb, carrier.Evaluate(0)))
            {
                double third = carrier.Period / 3;
                intervals.AddRange([(0, third), (third, 2 * third), (2 * third, carrier.Period)]);
            }
        }
        else
        {
            for (int i = 0; i + 1 < distinct.Count; i++)
            {
                intervals.Add((distinct[i].T, distinct[i + 1].T));
            }

            if (periodic)
            {
                intervals.Add((distinct[^1].T, distinct[0].T + carrier.Period));
            }
        }

        foreach ((double s0, double s1) in intervals)
        {
            Vec3 mid = carrier.Evaluate((s0 + s1) / 2);
            if (!InOrOn(fa, mid) || !InOrOn(fb, mid))
            {
                continue;
            }

            // Long arcs of a closed carrier are cut into pieces under half a turn.
            int pieces = periodic ? (int)Math.Ceiling((s1 - s0) / (carrier.Period / 3) - 1e-9) : 1;
            for (int k = 0; k < pieces; k++)
            {
                double t0 = s0 + ((s1 - s0) * k / pieces), t1 = s0 + ((s1 - s0) * (k + 1) / pieces);
                BVertex v0 = _pool.Add(carrier.Evaluate(t0)), v1 = _pool.Add(carrier.Evaluate(t1));
                if (ReferenceEquals(v0, v1))
                {
                    continue;
                }

                var cut = new BCurve(carrier, v0, v1, t0, t1, null);
                _cutCurves.Add(cut);
                fa.Cuts.Add(cut);
                fb.Cuts.Add(cut);
            }
        }
    }

    /// <summary>True when a point (on the face's surface) is inside the face or on its boundary.</summary>
    private bool InOrOn(FaceInfo f, Vec3 p) =>
        f.Face.Surface.DistanceTo(p) <= _tol * 10 && (OnBoundary(f, p) || InsideFace(f, p));

    /// <summary>
    /// True when one face lies on a surface of revolution and the other is provably clear of it:
    /// for a sphere, the other face's box is wholly outside or inside the ball; otherwise their
    /// ranges of distance from the axis (ρ) or of height along it (z) do not overlap. The
    /// curved face's ranges follow exactly from its range of v (ρ and z depend on v alone); the
    /// other face, if planar or a cylinder or cone with a parallel axis, reaches its extremes of z
    /// and of ρ (its greatest ρ, for a plane) on its boundary, which is sampled.
    /// </summary>
    private bool EnvelopeSeparated(FaceInfo rev, FaceInfo other)
    {
        SurfaceGeom s = rev.Face.Surface;
        if (s is PlaneGeom)
        {
            return false;
        }

        SurfaceGeom g = other.Face.Surface;

        // A sphere face lies on its sphere: a face whose box is wholly outside the ball (or
        // wholly inside it) cannot reach it.
        if (s is SphereGeom sphere)
        {
            Box3 box = other.Box;
            Vec3 c = sphere.Frame.Origin;
            Vec3 near = new(Math.Clamp(c.X, box.Min.X, box.Max.X), Math.Clamp(c.Y, box.Min.Y, box.Max.Y), Math.Clamp(c.Z, box.Min.Z, box.Max.Z));
            Vec3 far = new(
                Math.Abs(box.Min.X - c.X) > Math.Abs(box.Max.X - c.X) ? box.Min.X : box.Max.X,
                Math.Abs(box.Min.Y - c.Y) > Math.Abs(box.Max.Y - c.Y) ? box.Min.Y : box.Max.Y,
                Math.Abs(box.Min.Z - c.Z) > Math.Abs(box.Max.Z - c.Z) ? box.Min.Z : box.Max.Z);
            if (near.DistanceTo(c) > sphere.Radius + (_tol * 10) || far.DistanceTo(c) < sphere.Radius - (_tol * 10))
            {
                return true;
            }
        }

        bool parallel = g is CylinderGeom or ConeGeom && Math.Abs(g.Frame.Z.Dot(s.Frame.Z)) >= 1 - 1e-12;
        if (g is not PlaneGeom && !parallel)
        {
            return false;
        }

        double vmin = double.PositiveInfinity, vmax = double.NegativeInfinity;
        foreach (Vec2 q in FaceUv.LoopPolygons(rev.Face, 64)[0])
        {
            vmin = Math.Min(vmin, q.Y);
            vmax = Math.Max(vmax, q.Y);
        }

        (double rlo, double rhi, double zlo, double zhi) = RevolutionRanges(s, vmin, vmax);

        Vec3 o = s.Frame.Origin, axis = s.Frame.Z;
        double grlo = double.PositiveInfinity, grhi = double.NegativeInfinity, gzlo = double.PositiveInfinity, gzhi = double.NegativeInfinity;
        foreach (Coedge ce in other.Face.Loops.SelectMany(l => l.Coedges))
        {
            Edge e = ce.Edge;
            int n = Math.Max(e.Curve.SamplePieces(e.T0, e.T1, 64), 1);
            for (int k = 0; k <= n; k++)
            {
                Vec3 d = e.PointAt(e.T0 + ((e.T1 - e.T0) * k / n)) - o;
                double z = d.Dot(axis), rho = (d - (axis * z)).Length;
                grlo = Math.Min(grlo, rho);
                grhi = Math.Max(grhi, rho);
                gzlo = Math.Min(gzlo, z);
                gzhi = Math.Max(gzhi, z);
            }
        }

        if (g is PlaneGeom)
        {
            grlo = 0;
        }

        // Chords of arcs sampled every π/64 fall inside the arc by under 1.3e-3 of its radius.
        double margin = (other.Box.Size.Length * 1.3e-3) + (_tol * 10);
        return grhi + margin < rlo || grlo - margin > rhi || gzhi + margin < zlo || gzlo - margin > zhi;
    }

    /// <summary>The ranges of ρ and z (about the surface's own axis) over the band v ∈ [v₀, v₁].</summary>
    private static (double RhoMin, double RhoMax, double ZMin, double ZMax) RevolutionRanges(SurfaceGeom s, double v0, double v1)
    {
        switch (s)
        {
            case CylinderGeom c:
                return (c.Radius, c.Radius, v0, v1);
            case ConeGeom k:
            {
                double r0 = k.Radius + (v0 * Math.Tan(k.SemiAngle)), r1 = k.Radius + (v1 * Math.Tan(k.SemiAngle));
                return (Math.Min(r0, r1), Math.Max(r0, r1), v0, v1);
            }

            case SphereGeom sp:
            {
                // ρ = R·cos v peaks at v = 0; z = R·sin v rises with v.
                double rmax = v0 <= 0 && v1 >= 0 ? sp.Radius : sp.Radius * Math.Max(Math.Cos(v0), Math.Cos(v1));
                return (sp.Radius * Math.Min(Math.Cos(v0), Math.Cos(v1)), rmax, sp.Radius * Math.Sin(v0), sp.Radius * Math.Sin(v1));
            }

            case TorusGeom t:
            {
                // ρ = R + r·cos v and z = r·sin v: extremes at the ends or where v is a multiple of π/2.
                var vs = new List<double> { v0, v1 };
                for (double k = Math.Ceiling(v0 / (Math.PI / 2)); k * Math.PI / 2 <= v1; k++)
                {
                    vs.Add(k * Math.PI / 2);
                }

                return (vs.Min(v => t.MajorRadius + (t.MinorRadius * Math.Cos(v))), vs.Max(v => t.MajorRadius + (t.MinorRadius * Math.Cos(v))),
                        vs.Min(v => t.MinorRadius * Math.Sin(v)), vs.Max(v => t.MinorRadius * Math.Sin(v)));
            }

            default:
                return (double.NegativeInfinity, double.PositiveInfinity, double.NegativeInfinity, double.PositiveInfinity);
        }
    }

    /// <summary>A face's loops as polygons in its chart (curved edges sampled finely).</summary>
    private static List<List<Vec2>> ChartPolygons(Face face, SurfaceChart chart, int piecesPerHalfTurn)
    {
        var result = new List<List<Vec2>>(face.Loops.Count);
        foreach (Loop loop in face.Loops)
        {
            var poly = new List<Vec2>();
            foreach (Coedge ce in loop.Coedges)
            {
                Edge e = ce.Edge;
                int pieces = e.Curve.SamplePieces(e.T0, e.T1, piecesPerHalfTurn);
                for (int k = 0; k < pieces; k++)
                {
                    double f = (double)k / pieces;
                    double t = ce.SameSense ? e.T0 + ((e.T1 - e.T0) * f) : e.T1 - ((e.T1 - e.T0) * f);
                    poly.Add(chart.To2D(e.PointAt(t)));
                }
            }

            result.Add(poly);
        }

        return result;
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
                Cosurface(fa, fb);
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

    private static bool InsideFace(FaceInfo f, Vec3 p) => f.Chart!.Covers(p) && FaceUv.Contains(f.Polygons!, f.Chart.To2D(p));

    /// <summary>
    /// True when a point on a face's surface lies inside the face (an input face of either body;
    /// for ON tests against the other body's coincident faces).
    /// </summary>
    public bool Contains(Face face, Vec3 p) => InsideFace(_infoOf[face], p);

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

                foreach (Vec3 p in CurveIntersect.Crossings(x.Curve, (x.T0, x.T1), y.Curve, (y.T0, y.T1), _tol))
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

        List<BVertex> touching = [.. _pool.In(f.Box.Inflate(_tol)).Where(v =>
            !boundaryVertices(v) && f.Face.Surface.DistanceTo(v.P) <= _tol && InsideFace(f, v.P) && !OnBoundary(f, v.P))];
        bool boundaryVertices(BVertex v) => loops.Any(l => l.Any(c => ReferenceEquals(c.From, v)));
        if (inner.Count == 0)
        {
            return [new BFace(f.Face, f.Body, f.Face.Surface, f.Face.SameSense, loops) { Chart = f.Chart!, TouchingVertices = touching }];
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
            return [new BFace(f.Face, f.Body, f.Face.Surface, f.Face.SameSense, loops) { Chart = f.Chart!, TouchingEdges = dangling, TouchingVertices = touching }];
        }

        SurfaceChart frame = f.Chart!;
        var halfEdges = new List<BCoedge>(loops.SelectMany(l => l));
        foreach (BEdge e in inner)
        {
            halfEdges.Add(new BCoedge(e, true));
            halfEdges.Add(new BCoedge(e, false));
        }

        List<List<BCoedge>> cycles = LoopTracer.Trace(halfEdges, frame);
        return [.. LoopTracer.Regions(cycles, frame, f.Face.ToString()!)
            .Select(r => new BFace(f.Face, f.Body, f.Face.Surface, f.Face.SameSense, r) { Chart = frame, TouchingEdges = dangling, TouchingVertices = touching })];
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

        public SurfaceChart? Chart { get; set; }

        public List<List<Vec2>>? Polygons { get; set; }

        public List<List<(BCurve Curve, bool Sense)>> Loops { get; } = [];

        public List<BCurve> Cuts { get; } = [];

        public List<BCurve> Imprints { get; } = [];

        public List<FaceInfo> Coplanar { get; } = [];
    }
}
