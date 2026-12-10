using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Tessellation;

/// <summary>
/// Triangulates a 2D polygon with holes. The fast path is ear clipping with bridged holes
/// (Eberly's hole elimination), whose ear selection is tuned to keep curved surfaces smooth. Its
/// output is validated by area; if bridging produced an invalid mesh (overlapping or duplicated
/// triangles, or gaps — which happens on large multi-hole planes and periodic-surface seams),
/// the result is replaced by a robust constrained Delaunay triangulation. All inputs and outputs
/// are indices into a shared vertex list, so the caller can carry parallel 3D data.
/// </summary>
internal static class Triangulator2D
{
    /// <summary>
    /// Returns triangle indices (triples) into <paramref name="verts"/> for the region bounded by
    /// <paramref name="outer"/> with the given <paramref name="holes"/>. Winding of the inputs is
    /// normalised internally (outer CCW, holes CW).
    /// </summary>
    public static List<int> Triangulate(
        IReadOnlyList<(double U, double V)> verts,
        IReadOnlyList<int> outer,
        IReadOnlyList<IReadOnlyList<int>> holes)
    {
        var outerLoop = new List<int>(outer);
        if (outerLoop.Count < 3)
        {
            return [];
        }

        if (SignedArea(verts, outerLoop) < 0)
        {
            outerLoop.Reverse(); // ensure CCW
        }

        // Bridge holes (process right-to-left for correctness with the +U ray cast).
        if (holes.Count > 0)
        {
            var ordered = holes
                .Where(h => h.Count >= 3)
                .Select(h =>
                {
                    var loop = new List<int>(h);
                    if (SignedArea(verts, loop) > 0)
                    {
                        loop.Reverse(); // holes CW
                    }

                    return loop;
                })
                .OrderByDescending(h => h.Max(i => verts[i].U))
                .ToList();

            foreach (List<int> hole in ordered)
            {
                BridgeHole(verts, outerLoop, hole);
            }
        }

        List<int> tris = EarClip(verts, outerLoop);
        RemoveDegenerate(verts, tris);
        if (IsValidTriangulation(verts, tris, outer, holes))
        {
            return tris;
        }

        // The bridged ear-clip overlapped or gapped (large multi-hole planes). Retry with a robust
        // constrained Delaunay triangulation, but only adopt it if it is itself valid: on a
        // periodic-surface seam neither method is correct (the boundary's UV is incomplete), so we
        // keep the ear-clip result rather than trade overlaps for gaps.
        List<int> cdt = ConstrainedDelaunay.Triangulate(verts, outer, holes);
        RemoveDegenerate(verts, cdt);
        return IsValidTriangulation(verts, cdt, outer, holes) ? cdt : tris;
    }

    /// <summary>
    /// Flips away zero-area triangles whose vertices are collinear. The ear clip makes them where
    /// boundary samples line up across holes (the arc ends of a row of identical pockets); they
    /// cover nothing in 2D, but the mesh emitter drops them as degenerate, which opens a crack
    /// along their long edge. Each such triangle (a, b, c), with b on a–c, is flipped with the
    /// triangle (a, c, d) across that edge into (a, b, d) and (b, c, d), which cover the same area
    /// and use every edge the pair did. Repeats until none is left that can be flipped.
    /// </summary>
    internal static void RemoveDegenerate(IReadOnlyList<(double U, double V)> verts, List<int> tris)
    {
        for (int pass = 0; pass < 16; pass++)
        {
            // Triangles by undirected edge, keyed by position (bridged holes duplicate indices).
            var byEdge = new Dictionary<((long, long), (long, long)), List<int>>();
            for (int t = 0; t < tris.Count; t += 3)
            {
                for (int e = 0; e < 3; e++)
                {
                    (long, long) p = Q(verts[tris[t + e]]), q = Q(verts[tris[t + ((e + 1) % 3)]]);
                    var key = p.CompareTo(q) < 0 ? (p, q) : (q, p);
                    if (!byEdge.TryGetValue(key, out List<int>? list))
                    {
                        byEdge[key] = list = [];
                    }

                    list.Add(t);
                }
            }

            bool flipped = false;
            var touched = new HashSet<int>();
            for (int t = 0; t < tris.Count; t += 3)
            {
                if (touched.Contains(t) || !Degenerate(verts, tris, t, out int ia, out int ib, out int ic))
                {
                    continue;
                }

                (long, long) qa = Q(verts[ia]), qc = Q(verts[ic]);
                List<int> sharing = byEdge[qa.CompareTo(qc) < 0 ? (qa, qc) : (qc, qa)];
                int n = -1;
                foreach (int o in sharing)
                {
                    if (o != t && !touched.Contains(o) && !Degenerate(verts, tris, o, out _, out _, out _))
                    {
                        n = o;
                    }
                }

                if (sharing.Count != 2 || n < 0)
                {
                    continue; // the long edge is on the boundary, or its neighbour is degenerate too (next pass)
                }

                // The neighbour's third vertex: the one not at a or c.
                int id = -1;
                for (int k = 0; k < 3; k++)
                {
                    (long, long) qk = Q(verts[tris[n + k]]);
                    if (qk != qa && qk != qc)
                    {
                        id = tris[n + k];
                    }
                }

                if (id < 0 || System.Math.Abs(Cross(verts[ia], verts[ib], verts[id])) <= 1e-14 || System.Math.Abs(Cross(verts[ib], verts[ic], verts[id])) <= 1e-14)
                {
                    continue;
                }

                SetCcw(verts, tris, t, ia, ib, id);
                SetCcw(verts, tris, n, ib, ic, id);
                touched.Add(t);
                touched.Add(n);
                flipped = true;
            }

            if (!flipped)
            {
                return;
            }
        }
    }

    /// <summary>
    /// True if triangle <paramref name="t"/> has (near) zero area with three distinct vertices;
    /// <paramref name="a"/> and <paramref name="c"/> are then the ends of its longest edge and
    /// <paramref name="b"/> the vertex lying on it.
    /// </summary>
    private static bool Degenerate(IReadOnlyList<(double U, double V)> v, List<int> tris, int t, out int a, out int b, out int c)
    {
        a = b = c = -1;
        (double U, double V) p0 = v[tris[t]], p1 = v[tris[t + 1]], p2 = v[tris[t + 2]];
        if (Coincident(p0, p1) || Coincident(p1, p2) || Coincident(p2, p0))
        {
            return false; // a bridge's doubled vertex, not a crack
        }

        double d01 = Dist2(p0, p1), d12 = Dist2(p1, p2), d20 = Dist2(p2, p0);
        double longest = System.Math.Max(d01, System.Math.Max(d12, d20));
        if (System.Math.Abs(Cross(p0, p1, p2)) > 1e-9 * longest)
        {
            return false;
        }

        (a, b, c) = longest == d01 ? (tris[t], tris[t + 2], tris[t + 1])
            : longest == d12 ? (tris[t + 1], tris[t], tris[t + 2])
            : (tris[t + 2], tris[t + 1], tris[t]);
        return true;
    }

    private static void SetCcw(IReadOnlyList<(double U, double V)> v, List<int> tris, int t, int a, int b, int c)
    {
        bool ccw = Cross(v[a], v[b], v[c]) > 0;
        tris[t] = a;
        tris[t + 1] = ccw ? b : c;
        tris[t + 2] = ccw ? c : b;
    }

    /// <summary>
    /// True if <paramref name="tris"/> is a valid triangulation of the polygon: no directed edge
    /// repeats (a repeat means two triangles overlap or one is duplicated, the signature of bridge
    /// failure on hard inputs), every edge is either matched by its reverse or is a boundary
    /// segment (so a zero-width crack is caught: a long edge on one side of a row of collinear
    /// vertices facing the short edges between them on the other, which covers the right area but
    /// welds into an open mesh), no triangle is inverted, and the net signed area matches the
    /// polygon-with-holes area (so a gap is caught too). The inversion check matters because the
    /// area is signed: an ear clip that runs out of ears clips reflex corners into inverted
    /// triangles, whose negative area can cancel triangles laid over a hole exactly. Edges are
    /// keyed by quantized position to survive bridge-doubled indices.
    /// </summary>
    internal static bool IsValidTriangulation(
        IReadOnlyList<(double U, double V)> verts,
        List<int> tris,
        IReadOnlyList<int> outer,
        IReadOnlyList<IReadOnlyList<int>> holes)
    {
        if (tris.Count == 0)
        {
            return false;
        }

        var directed = new HashSet<((long, long), (long, long))>();
        double sum = 0;
        for (int t = 0; t < tris.Count; t += 3)
        {
            (double U, double V) a = verts[tris[t]];
            (double U, double V) b = verts[tris[t + 1]];
            (double U, double V) c = verts[tris[t + 2]];
            (long, long) qa = Q(a), qb = Q(b), qc = Q(c);
            if (!directed.Add((qa, qb)) || !directed.Add((qb, qc)) || !directed.Add((qc, qa)))
            {
                return false; // a directed edge repeated -> overlapping/duplicate triangle
            }

            double cross = ((b.U - a.U) * (c.V - a.V)) - ((b.V - a.V) * (c.U - a.U));
            if (cross < -1e-9 * SMath.Max(Dist2(a, b), SMath.Max(Dist2(b, c), Dist2(c, a))))
            {
                return false; // an inverted triangle: its negative area may be hiding an overlap
            }

            sum += cross / 2;
        }

        var boundary = new HashSet<((long, long), (long, long))>();
        foreach (IReadOnlyList<int> loop in holes.Prepend(outer))
        {
            for (int i = 0; i < loop.Count; i++)
            {
                (long, long) p = Q(verts[loop[i]]), q = Q(verts[loop[(i + 1) % loop.Count]]);
                boundary.Add((p, q));
                boundary.Add((q, p));
            }
        }

        foreach (((long, long) p, (long, long) q) in directed)
        {
            if (p != q && !directed.Contains((q, p)) && !boundary.Contains((p, q)))
            {
                return false; // an unmatched interior edge -> a crack (T-junction) in the cover
            }
        }

        double target = SMath.Abs(SignedArea(verts, outer));
        foreach (IReadOnlyList<int> hole in holes)
        {
            target -= SMath.Abs(SignedArea(verts, hole));
        }

        return SMath.Abs(sum - target) <= (1e-6 * SMath.Max(target, 1e-9));
    }

    private static (long, long) Q((double U, double V) p) =>
        ((long)SMath.Round(p.U * 1e7), (long)SMath.Round(p.V * 1e7));

    private static double SignedArea(IReadOnlyList<(double U, double V)> v, IReadOnlyList<int> loop)
    {
        double area = 0;
        for (int i = 0; i < loop.Count; i++)
        {
            (double U, double V) a = v[loop[i]];
            (double U, double V) b = v[loop[(i + 1) % loop.Count]];
            area += (a.U * b.V) - (b.U * a.V);
        }

        return area * 0.5;
    }

    private static void BridgeHole(IReadOnlyList<(double U, double V)> v, List<int> outer, List<int> hole)
    {
        // M: the hole's rightmost vertex.
        int mLocal = 0;
        for (int i = 1; i < hole.Count; i++)
        {
            if (v[hole[i]].U > v[hole[mLocal]].U)
            {
                mLocal = i;
            }
        }

        (double U, double V) m = v[hole[mLocal]];

        // Cast a ray from M in +U; find the closest outer edge crossing M's V to the right.
        int bestEdge = -1;
        double bestX = double.PositiveInfinity;
        for (int i = 0; i < outer.Count; i++)
        {
            (double U, double V) a = v[outer[i]];
            (double U, double V) b = v[outer[(i + 1) % outer.Count]];
            if ((a.V > m.V) == (b.V > m.V))
            {
                continue; // edge doesn't straddle M.V
            }

            double t = (m.V - a.V) / (b.V - a.V);
            double x = a.U + (t * (b.U - a.U));
            if (x >= m.U - 1e-12 && x < bestX)
            {
                bestX = x;
                bestEdge = i;
            }
        }

        if (bestEdge < 0)
        {
            // No visible edge (shouldn't happen for a proper hole). Append disjoint to be safe.
            return;
        }

        // Visible outer vertex P: the endpoint of the intersected edge with the larger U,
        // refined by any reflex vertex inside the triangle (M, I, P).
        int ia = outer[bestEdge];
        int ib = outer[(bestEdge + 1) % outer.Count];
        int pLocal = v[ia].U >= v[ib].U ? bestEdge : (bestEdge + 1) % outer.Count;

        (double U, double V) intersection = (bestX, m.V);
        (double U, double V) p = v[outer[pLocal]];
        double bestAngle = double.PositiveInfinity;
        for (int i = 0; i < outer.Count; i++)
        {
            int idx = outer[i];
            (double U, double V) r = v[idx];
            if (r.U <= m.U)
            {
                continue;
            }

            if (PointInTriangle(r, m, intersection, p))
            {
                double angle = SMath.Abs(SMath.Atan2(r.V - m.V, r.U - m.U));
                if (angle < bestAngle)
                {
                    bestAngle = angle;
                    pLocal = i;
                }
            }
        }

        // Splice: outer[0..pLocal], then the hole from M around (CW) and back to M, then P again.
        var merged = new List<int>(outer.Count + hole.Count + 2);
        for (int i = 0; i <= pLocal; i++)
        {
            merged.Add(outer[i]);
        }

        for (int k = 0; k < hole.Count; k++)
        {
            merged.Add(hole[(mLocal + k) % hole.Count]);
        }

        merged.Add(hole[mLocal]); // close the hole at M
        merged.Add(outer[pLocal]); // bridge back to P
        for (int i = pLocal + 1; i < outer.Count; i++)
        {
            merged.Add(outer[i]);
        }

        outer.Clear();
        outer.AddRange(merged);
    }

    private static List<int> EarClip(IReadOnlyList<(double U, double V)> v, List<int> polygon)
    {
        var triangles = new List<int>();
        var idx = new List<int>(polygon);
        int guard = (idx.Count * idx.Count) + 10;

        while (idx.Count >= 3 && guard-- > 0)
        {
            int n = idx.Count;

            // Choose the BEST valid ear (smallest longest-edge) rather than the first. This
            // avoids fanning a thin high-aspect strip (e.g. a short cylinder wall) off a single
            // corner — which would otherwise chord flat "lids" across the surface.
            int bestI = -1;
            double bestScore = double.MaxValue;
            for (int i = 0; i < n; i++)
            {
                int i0 = idx[(i - 1 + n) % n];
                int i1 = idx[i];
                int i2 = idx[(i + 1) % n];
                (double U, double V) a = v[i0];
                (double U, double V) b = v[i1];
                (double U, double V) c = v[i2];

                if (Cross(a, b, c) <= 1e-14)
                {
                    continue; // reflex or collinear: not a convex ear
                }

                if (ContainsAnyVertex(v, idx, n, i0, i1, i2, a, b, c))
                {
                    continue;
                }

                double score = LongestEdgeSquared(a, b, c);
                if (score < bestScore)
                {
                    bestScore = score;
                    bestI = i;
                }
            }

            if (bestI < 0)
            {
                // No convex ear found (degenerate/near-collinear remainder). Clip the corner with
                // the largest absolute cross product to keep making progress instead of leaving a
                // hole; tiny degenerate triangles are harmless.
                bestI = FallbackCorner(v, idx, n);
                if (bestI < 0)
                {
                    break;
                }
            }

            int p0 = idx[(bestI - 1 + n) % n];
            int p1 = idx[bestI];
            int p2 = idx[(bestI + 1) % n];
            triangles.Add(p0);
            triangles.Add(p1);
            triangles.Add(p2);
            idx.RemoveAt(bestI);
        }

        return triangles;
    }

    private static bool ContainsAnyVertex(
        IReadOnlyList<(double U, double V)> v, List<int> idx, int n,
        int i0, int i1, int i2, (double U, double V) a, (double U, double V) b, (double U, double V) c)
    {
        for (int j = 0; j < n; j++)
        {
            int ij = idx[j];
            if (ij == i0 || ij == i1 || ij == i2)
            {
                continue;
            }

            (double U, double V) p = v[ij];

            // Skip vertices that coincide in position with an ear corner. Hole bridges introduce
            // duplicate vertices at the same coordinates; comparing only by list index leaves
            // those duplicates blocking every ear, which breaks any polygon with >1 hole.
            if (Coincident(p, a) || Coincident(p, b) || Coincident(p, c))
            {
                continue;
            }

            if (PointInTriangle(p, a, b, c))
            {
                return true;
            }
        }

        return false;
    }

    private static int FallbackCorner(IReadOnlyList<(double U, double V)> v, List<int> idx, int n)
    {
        int best = -1;
        double bestAbs = -1;
        for (int i = 0; i < n; i++)
        {
            double area = System.Math.Abs(Cross(v[idx[(i - 1 + n) % n]], v[idx[i]], v[idx[(i + 1) % n]]));
            if (area > bestAbs)
            {
                bestAbs = area;
                best = i;
            }
        }

        return best;
    }

    private static double LongestEdgeSquared((double U, double V) a, (double U, double V) b, (double U, double V) c)
    {
        double ab = Dist2(a, b);
        double bc = Dist2(b, c);
        double ca = Dist2(c, a);
        return System.Math.Max(ab, System.Math.Max(bc, ca));
    }

    private static double Dist2((double U, double V) a, (double U, double V) b)
    {
        double du = a.U - b.U;
        double dv = a.V - b.V;
        return (du * du) + (dv * dv);
    }

    private static bool Coincident((double U, double V) a, (double U, double V) b) =>
        System.Math.Abs(a.U - b.U) < 1e-9 && System.Math.Abs(a.V - b.V) < 1e-9;

    private static double Cross((double U, double V) a, (double U, double V) b, (double U, double V) c) =>
        ((b.U - a.U) * (c.V - a.V)) - ((b.V - a.V) * (c.U - a.U));

    private static bool PointInTriangle((double U, double V) p, (double U, double V) a, (double U, double V) b, (double U, double V) c)
    {
        double d1 = Cross(a, b, p);
        double d2 = Cross(b, c, p);
        double d3 = Cross(c, a, p);
        bool hasNeg = d1 < -1e-12 || d2 < -1e-12 || d3 < -1e-12;
        bool hasPos = d1 > 1e-12 || d2 > 1e-12 || d3 > 1e-12;
        return !(hasNeg && hasPos); // inside if all same sign (or on edge)
    }
}
