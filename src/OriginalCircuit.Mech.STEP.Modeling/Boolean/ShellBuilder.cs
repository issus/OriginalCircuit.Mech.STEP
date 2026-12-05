using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling.Boolean;

/// <summary>
/// Turns the selected fragments of a boolean into solids: merges neighbouring faces that are
/// one surface with one appearance and lineage, joins edges left split for no reason, resolves
/// non-manifold edges and vertices, and separates the result into connected pieces.
/// </summary>
internal static class ShellBuilder
{
    public static List<Solid> Build(List<BFace> faces, Appearance? appearance, ModelingTolerance tolerance, EdgeRegistry registry, ref int nextVertexId)
    {
        double tol = tolerance.Linear;
        faces = MergeFaces(faces, tol);
        JoinEdges(faces, registry, tol);
        PairNonManifoldEdges(faces, registry);
        nextVertexId = SplitVertexFans(faces, nextVertexId);
        return Lumps(faces, appearance, tolerance);
    }

    // ---- 1. merge co-surface neighbours --------------------------------------------------------

    private static List<BFace> MergeFaces(List<BFace> faces, double tol)
    {
        var uses = Uses(faces);
        var parent = Enumerable.Range(0, faces.Count).ToArray();
        int Find(int i)
        {
            while (parent[i] != i)
            {
                parent[i] = parent[parent[i]];
                i = parent[i];
            }

            return i;
        }

        var index = new Dictionary<BFace, int>(ReferenceEqualityComparer.Instance);
        for (int i = 0; i < faces.Count; i++)
        {
            index[faces[i]] = i;
        }

        bool any = false;
        foreach ((BEdge _, List<(BFace Face, int Loop, int Index)> list) in uses)
        {
            if (list.Count == 2 && !ReferenceEquals(list[0].Face, list[1].Face) && Mergeable(list[0].Face, list[1].Face, tol))
            {
                int a = Find(index[list[0].Face]), b = Find(index[list[1].Face]);
                if (a != b)
                {
                    parent[a] = b;
                    any = true;
                }
            }
        }

        if (!any)
        {
            return faces;
        }

        var groups = new Dictionary<int, List<BFace>>();
        var order = new List<int>();
        for (int i = 0; i < faces.Count; i++)
        {
            int root = Find(i);
            if (!groups.TryGetValue(root, out List<BFace>? g))
            {
                g = [];
                groups[root] = g;
                order.Add(root);
            }

            g.Add(faces[i]);
        }

        var result = new List<BFace>();
        foreach (int root in order)
        {
            List<BFace> group = groups[root];
            if (group.Count == 1)
            {
                result.Add(group[0]);
                continue;
            }

            // Edges used twice inside the group are interior: drop them and retrace the rest.
            var count = new Dictionary<BEdge, int>(ReferenceEqualityComparer.Instance);
            foreach (BCoedge c in group.SelectMany(f => f.Coedges))
            {
                count[c.Edge] = count.GetValueOrDefault(c.Edge) + 1;
            }

            BFace first = group[0];
            List<BCoedge> half = [.. group.SelectMany(f => f.Coedges).Where(c => count[c.Edge] == 1)];
            SurfaceChart frame = SurfaceChart.Plane((PlaneGeom)first.Surface, first.SameSense);
            List<List<BCoedge>> cycles = LoopTracer.Trace(half, frame);
            foreach (List<List<BCoedge>> region in LoopTracer.Regions(cycles, frame, first.Source.ToString()!))
            {
                result.Add(new BFace(first.Source, first.Body, first.Surface, first.SameSense, region)
                {
                    Chart = frame,
                    Appearance = first.Appearance,
                    Lineage = first.Lineage,
                });
            }
        }

        return result;
    }

    private static bool Mergeable(BFace a, BFace b, double tol)
    {
        if (a.Surface is not PlaneGeom pa || b.Surface is not PlaneGeom pb || a.Appearance != b.Appearance || a.Lineage != b.Lineage)
        {
            return false;
        }

        Vec3 na = a.SameSense ? pa.Frame.Z : -pa.Frame.Z;
        Vec3 nb = b.SameSense ? pb.Frame.Z : -pb.Frame.Z;
        return na.Dot(nb) > 1 - 1e-12 && SMath.Abs((pb.Frame.Origin - pa.Frame.Origin).Dot(na)) <= tol;
    }

    // ---- 2. join edges split at a vertex that no longer needs to be there ----------------------

    /// <summary>
    /// Where exactly two edges meet at a vertex, on one carrier, between the same two faces, they
    /// are replaced by one edge (a straight edge split by a cut that was later removed).
    /// </summary>
    private static void JoinEdges(List<BFace> faces, EdgeRegistry registry, double tol)
    {
        bool changed = true;
        while (changed)
        {
            changed = false;
            var uses = Uses(faces);
            var atVertex = new Dictionary<BVertex, List<BEdge>>();
            foreach (BEdge e in uses.Keys)
            {
                foreach (BVertex v in (ReadOnlySpan<BVertex>)[e.Start, e.End])
                {
                    if (!atVertex.TryGetValue(v, out List<BEdge>? list))
                    {
                        list = [];
                        atVertex[v] = list;
                    }

                    list.Add(e);
                }
            }

            foreach ((BVertex v, List<BEdge> edges) in atVertex)
            {
                if (edges.Count != 2)
                {
                    continue;
                }

                BEdge e1 = edges[0], e2 = edges[1];
                List<(BFace Face, int Loop, int Index)> u1 = uses[e1], u2 = uses[e2];
                if (u1.Count != 2 || u2.Count != 2 || !SameFaces(u1, u2))
                {
                    continue;
                }

                // Orient the pair as a → v → b.
                BVertex a = ReferenceEquals(e1.End, v) ? e1.Start : e1.End;
                BVertex b = ReferenceEquals(e2.Start, v) ? e2.End : e2.Start;
                if (ReferenceEquals(a, b))
                {
                    continue; // the two would close into a ring
                }

                BEdge? joined = Join(e1, e2, a, v, b, registry, tol);
                if (joined is null)
                {
                    continue;
                }

                foreach (BFace face in u1.Select(x => x.Face).Distinct())
                {
                    for (int li = 0; li < face.Loops.Count; li++)
                    {
                        face.Loops[li] = Replace(face.Loops[li], e1, e2, joined);
                    }
                }

                changed = true;
                break;
            }
        }
    }

    private static bool SameFaces(List<(BFace Face, int Loop, int Index)> u1, List<(BFace Face, int Loop, int Index)> u2) =>
        (ReferenceEquals(u1[0].Face, u2[0].Face) && ReferenceEquals(u1[1].Face, u2[1].Face)) ||
        (ReferenceEquals(u1[0].Face, u2[1].Face) && ReferenceEquals(u1[1].Face, u2[0].Face));

    private static BEdge? Join(BEdge e1, BEdge e2, BVertex a, BVertex v, BVertex b, EdgeRegistry registry, double tol)
    {
        switch (e1.Curve, e2.Curve)
        {
            case (LineGeom l1, LineGeom l2) when PlanarIntersect.SameCarrier(l1, l2, tol):
            {
                double len = a.P.DistanceTo(b.P);
                return new BEdge(new LineGeom(a.P, b.P - a.P), a, b, 0, len, e1.Lineage, registry.NextId());
            }

            case (CircleGeom c1, CircleGeom c2) when PlanarIntersect.SameCarrier(c1, c2, tol) && c1.Frame.Z.Dot(c2.Frame.Z) > 0:
            {
                // Both must run forward along the circle through v.
                bool forward1 = ReferenceEquals(e1.End, v), forward2 = ReferenceEquals(e2.Start, v);
                if (forward1 != forward2)
                {
                    return null;
                }

                double sweep = (e1.T1 - e1.T0) + (e2.T1 - e2.T0);
                if (sweep >= 2 * SMath.PI - 1e-6)
                {
                    return null;
                }

                (BVertex s, BVertex e) = forward1 ? (a, b) : (b, a);
                double t0 = c1.ParameterOf(s.P);
                return new BEdge(c1, s, e, t0, t0 + sweep, e1.Lineage, registry.NextId());
            }

            default:
                return null;
        }
    }

    /// <summary>Replaces the consecutive uses of e1 and e2 in a loop by one use of the joined edge.</summary>
    private static List<BCoedge> Replace(List<BCoedge> loop, BEdge e1, BEdge e2, BEdge joined)
    {
        int n = loop.Count;
        for (int i = 0; i < n; i++)
        {
            BCoedge x = loop[i], y = loop[(i + 1) % n];
            bool pair = (ReferenceEquals(x.Edge, e1) && ReferenceEquals(y.Edge, e2)) || (ReferenceEquals(x.Edge, e2) && ReferenceEquals(y.Edge, e1));
            if (!pair)
            {
                continue;
            }

            bool sense = ReferenceEquals(x.From, joined.Start);
            var result = new List<BCoedge>(n - 1);
            for (int k = 0; k < n; k++)
            {
                if (k == i)
                {
                    result.Add(new BCoedge(joined, sense));
                }
                else if (k != (i + 1) % n)
                {
                    result.Add(loop[k]);
                }
            }

            // Keep the joined use where the pair started (it may have wrapped round the end).
            return result;
        }

        return loop;
    }

    // ---- 3. non-manifold edges -----------------------------------------------------------------

    /// <summary>
    /// An edge used by four or more faces (two pieces meeting along it) is split into one copy
    /// per pair of faces that bound the same wedge of material, found by sorting the faces by
    /// angle around the edge.
    /// </summary>
    private static void PairNonManifoldEdges(List<BFace> faces, EdgeRegistry registry)
    {
        foreach ((BEdge edge, List<(BFace Face, int Loop, int Index)> list) in Uses(faces))
        {
            if (list.Count == 2)
            {
                continue;
            }

            if (list.Count % 2 != 0)
            {
                throw new ModelingException($"Boolean: {edge} is used by {list.Count} faces; the result is not closed.");
            }

            // At the edge's midpoint: t along the edge, and for each use the direction w into
            // its face and whether material lies at increasing angle about t. w points to a point
            // a short way into the face (stepping left of the coedge in the face's chart), not
            // along the tangent alone: faces that leave the edge tangentially (a cylinder resting
            // on a plane along it) are then still ordered, by how they curve away.
            Vec3 mid = edge.At(0.5);
            Vec3 t = edge.Curve.Derivative((edge.T0 + edge.T1) / 2).Normalized();
            Vec3 b1 = Perpendicular(t), b2 = t.Cross(b1);
            double step = 1e-4 * Math.Max(edge.At(0).DistanceTo(edge.At(1)), mid.DistanceTo(edge.At(0)));
            var entries = new List<(double Angle, bool OpensForward, (BFace Face, int Loop, int Index) Use)>();
            foreach ((BFace face, int loop, int index) use in list)
            {
                BCoedge ce = use.face.Loops[use.loop][use.index];
                (double u, double v) = use.face.Surface.Project(mid);
                Vec3 n = use.face.Surface.Normal(u, v) * (use.face.SameSense ? 1 : -1);
                Vec3 tc = ce.Sense ? t : -t;
                SurfaceChart chart = use.face.Chart;
                Vec2 m2 = chart.To2D(mid);
                Vec2 along = (chart.To2D(mid + (tc * step)) - m2).Normalized();
                Vec3 into = chart.To3D(m2 + (along.Perp * step)) - mid;
                Vec3 w = into - (t * into.Dot(t));
                double angle = SMath.Atan2(w.Dot(b2), w.Dot(b1));
                bool forward = t.Cross(w).Dot(-n) > 0;
                entries.Add((angle, forward, use));
            }

            entries.Sort((x, y) => x.Angle.CompareTo(y.Angle));
            int m = entries.Count;
            int start = entries.FindIndex(e => e.OpensForward);
            if (start < 0)
            {
                throw new ModelingException($"Boolean: cannot pair the faces around non-manifold {edge}.");
            }

            bool firstPair = true;
            for (int k = 0; k < m; k += 2)
            {
                var p = entries[(start + k) % m];
                var q = entries[(start + k + 1) % m];
                if (!p.OpensForward || q.OpensForward)
                {
                    throw new ModelingException($"Boolean: the faces around non-manifold {edge} do not alternate.");
                }

                if (firstPair)
                {
                    firstPair = false;
                    continue;
                }

                BEdge copy = edge.Clone(registry.NextId());
                foreach (var use in (ReadOnlySpan<(BFace Face, int Loop, int Index)>)[p.Use, q.Use])
                {
                    List<BCoedge> loop = use.Face.Loops[use.Loop];
                    loop[use.Index] = new BCoedge(copy, loop[use.Index].Sense);
                }
            }
        }
    }

    private static Vec3 Perpendicular(Vec3 t)
    {
        Vec3 a = SMath.Abs(t.X) < 0.9 ? Vec3.UnitX : Vec3.UnitY;
        return t.Cross(a).Normalized();
    }

    // ---- 4. non-manifold vertices --------------------------------------------------------------

    /// <summary>
    /// Pieces touching at a single vertex share it; each fan of faces around it (faces linked
    /// through edges at the vertex) gets its own copy, so every vertex is a manifold point.
    /// </summary>
    private static int SplitVertexFans(List<BFace> faces, int nextId)
    {
        var edgesAt = new Dictionary<BVertex, List<BEdge>>();
        var links = new List<(BVertex V, BEdge A, BEdge B)>();
        var seenEdges = new HashSet<BEdge>(ReferenceEqualityComparer.Instance);
        foreach (BFace f in faces)
        {
            foreach (List<BCoedge> loop in f.Loops)
            {
                for (int i = 0; i < loop.Count; i++)
                {
                    BCoedge c = loop[i], next = loop[(i + 1) % loop.Count];
                    links.Add((c.To, c.Edge, next.Edge));
                    if (seenEdges.Add(c.Edge))
                    {
                        foreach (BVertex v in (ReadOnlySpan<BVertex>)[c.Edge.Start, c.Edge.End])
                        {
                            if (!edgesAt.TryGetValue(v, out List<BEdge>? list))
                            {
                                list = [];
                                edgesAt[v] = list;
                            }

                            list.Add(c.Edge);
                        }
                    }
                }
            }
        }

        var linksAt = links.GroupBy(l => l.V).ToDictionary(g => g.Key, g => g.ToList());
        foreach ((BVertex v, List<BEdge> edges) in edgesAt)
        {
            var parent = new Dictionary<BEdge, BEdge>(ReferenceEqualityComparer.Instance);
            foreach (BEdge e in edges)
            {
                parent[e] = e;
            }

            BEdge Find(BEdge e)
            {
                while (!ReferenceEquals(parent[e], e))
                {
                    e = parent[e];
                }

                return e;
            }

            foreach ((BVertex _, BEdge a, BEdge b) in linksAt.GetValueOrDefault(v) ?? [])
            {
                BEdge ra = Find(a), rb = Find(b);
                if (!ReferenceEquals(ra, rb))
                {
                    parent[ra] = rb;
                }
            }

            var fans = edges.GroupBy(Find, ReferenceEqualityComparer.Instance).ToList();
            foreach (var fan in fans.Skip(1))
            {
                var copy = new BVertex(v.P, nextId++);
                foreach (BEdge e in fan)
                {
                    if (ReferenceEquals(e.Start, v))
                    {
                        e.Start = copy;
                    }

                    if (ReferenceEquals(e.End, v))
                    {
                        e.End = copy;
                    }
                }
            }
        }

        return nextId;
    }

    // ---- 5. pieces -----------------------------------------------------------------------------

    private static List<Solid> Lumps(List<BFace> faces, Appearance? appearance, ModelingTolerance tolerance)
    {
        var parent = Enumerable.Range(0, faces.Count).ToArray();
        int Find(int i)
        {
            while (parent[i] != i)
            {
                parent[i] = parent[parent[i]];
                i = parent[i];
            }

            return i;
        }

        var firstUse = new Dictionary<BEdge, int>(ReferenceEqualityComparer.Instance);
        for (int i = 0; i < faces.Count; i++)
        {
            foreach (BCoedge c in faces[i].Coedges)
            {
                if (firstUse.TryGetValue(c.Edge, out int j))
                {
                    int a = Find(i), b = Find(j);
                    if (a != b)
                    {
                        parent[a] = b;
                    }
                }
                else
                {
                    firstUse[c.Edge] = i;
                }
            }
        }

        var groups = new Dictionary<int, List<BFace>>();
        var order = new List<int>();
        for (int i = 0; i < faces.Count; i++)
        {
            int r = Find(i);
            if (!groups.TryGetValue(r, out List<BFace>? g))
            {
                g = [];
                groups[r] = g;
                order.Add(r);
            }

            g.Add(faces[i]);
        }

        var solids = new List<Solid>();
        foreach (int r in order)
        {
            Solid s = ToSolid(groups[r], appearance, tolerance);
            double volume = s.MassProperties.Volume;
            if (volume < 0)
            {
                throw new UnsupportedGeometryException("Boolean: the result encloses an internal void; a solid has one outer shell only.");
            }

            ValidationReport report = s.Validate();
            if (!report.IsValid)
            {
                throw new ValidationException(report, "boolean result");
            }

            solids.Add(s);
        }

        return solids;
    }

    private static Solid ToSolid(List<BFace> faces, Appearance? appearance, ModelingTolerance tolerance)
    {
        var vertices = new Dictionary<BVertex, Vertex>(ReferenceEqualityComparer.Instance);
        var edges = new Dictionary<BEdge, Edge>(ReferenceEqualityComparer.Instance);
        Vertex V(BVertex v)
        {
            if (!vertices.TryGetValue(v, out Vertex? x))
            {
                x = new Vertex(v.P);
                vertices[v] = x;
            }

            return x;
        }

        Edge E(BEdge e)
        {
            if (!edges.TryGetValue(e, out Edge? x))
            {
                x = new Edge(e.Curve, V(e.Start), V(e.End), e.Lineage);
                edges[e] = x;
            }

            return x;
        }

        var result = new List<Face>(faces.Count);
        foreach (BFace f in faces)
        {
            var loops = f.Loops.Select((l, i) => new Loop([.. l.Select(c => new Coedge(E(c.Edge), c.Sense))], i == 0)).ToList();
            result.Add(new Face(f.Surface, f.SameSense, loops, f.Appearance, f.Lineage));
        }

        return new Solid(result, appearance, tolerance);
    }

    private static Dictionary<BEdge, List<(BFace Face, int Loop, int Index)>> Uses(List<BFace> faces)
    {
        var uses = new Dictionary<BEdge, List<(BFace, int, int)>>(ReferenceEqualityComparer.Instance);
        foreach (BFace f in faces)
        {
            for (int li = 0; li < f.Loops.Count; li++)
            {
                for (int i = 0; i < f.Loops[li].Count; i++)
                {
                    BEdge e = f.Loops[li][i].Edge;
                    if (!uses.TryGetValue(e, out List<(BFace, int, int)>? list))
                    {
                        list = [];
                        uses[e] = list;
                    }

                    list.Add((f, li, i));
                }
            }
        }

        return uses;
    }
}
