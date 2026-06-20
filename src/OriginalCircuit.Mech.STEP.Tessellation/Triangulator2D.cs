using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Tessellation;

/// <summary>
/// Triangulates a 2D polygon with holes by ear clipping. Holes are first merged into the outer
/// boundary with bridge edges (Eberly's "Triangulation by Ear Clipping" hole elimination), then
/// the resulting simple polygon is ear-clipped. All inputs and outputs are indices into a shared
/// vertex list, so the caller can carry parallel 3D data.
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

        return EarClip(verts, outerLoop);
    }

    private static double SignedArea(IReadOnlyList<(double U, double V)> v, List<int> loop)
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
        int guard = idx.Count * idx.Count + 10;

        while (idx.Count >= 3 && guard-- > 0)
        {
            bool earClipped = false;
            int n = idx.Count;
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
                    continue; // reflex or collinear (not a convex ear)
                }

                bool contains = false;
                for (int j = 0; j < n; j++)
                {
                    int ij = idx[j];
                    if (ij == i0 || ij == i1 || ij == i2)
                    {
                        continue;
                    }

                    if (PointInTriangle(v[ij], a, b, c))
                    {
                        contains = true;
                        break;
                    }
                }

                if (contains)
                {
                    continue;
                }

                triangles.Add(i0);
                triangles.Add(i1);
                triangles.Add(i2);
                idx.RemoveAt(i);
                earClipped = true;
                break;
            }

            if (!earClipped)
            {
                break; // degenerate remainder; stop rather than loop forever
            }
        }

        return triangles;
    }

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
