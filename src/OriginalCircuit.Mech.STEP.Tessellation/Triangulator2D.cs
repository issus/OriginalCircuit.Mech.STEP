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
        if (IsValidTriangulation(verts, tris, outer, holes))
        {
            return tris;
        }

        // The bridged ear-clip overlapped or gapped (large multi-hole planes). Retry with a robust
        // constrained Delaunay triangulation, but only adopt it if it is itself valid: on a
        // periodic-surface seam neither method is correct (the boundary's UV is incomplete), so we
        // keep the ear-clip result rather than trade overlaps for gaps.
        List<int> cdt = ConstrainedDelaunay.Triangulate(verts, outer, holes);
        return IsValidTriangulation(verts, cdt, outer, holes) ? cdt : tris;
    }

    /// <summary>
    /// True if <paramref name="tris"/> is a valid triangulation of the polygon: no directed edge
    /// repeats (a repeat means two triangles overlap or one is duplicated, the signature of bridge
    /// failure on hard inputs), and the net signed area matches the polygon-with-holes area (so a
    /// gap is caught too). Edges are keyed by quantized position to survive bridge-doubled indices.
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

            sum += (((b.U - a.U) * (c.V - a.V)) - ((b.V - a.V) * (c.U - a.U))) / 2;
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
