using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Tessellation;

/// <summary>
/// Constrained Delaunay triangulation of a 2D polygon with holes. Used as a robust fallback for
/// <see cref="Triangulator2D"/> when ear-clipping with bridged holes produces an invalid mesh
/// (overlapping or duplicated triangles) on a hard face — large multi-hole planes, or
/// periodic-surface seams whose unwrapped boundary doubles vertices.
///
/// The algorithm builds an unconstrained Delaunay triangulation of the (deduplicated) boundary
/// vertices by Bowyer–Watson incremental insertion, forces every boundary segment to appear as an
/// edge by retriangulating the cavity each missing segment crosses, then keeps only the triangles
/// inside the polygon (an even/odd flood fill across the constraint edges). No Steiner points are
/// added, so output indices map straight back to the caller's vertex arrays.
///
/// This is a clean-room implementation of standard, textbook computational-geometry methods
/// (Bowyer–Watson 1981; constrained-cavity retriangulation per Anglada 1997).
/// </summary>
internal static class ConstrainedDelaunay
{
    private const double Eps = 1e-12;

    /// <summary>
    /// Triangulates the region bounded by <paramref name="outer"/> minus <paramref name="holes"/>.
    /// Returns CCW triangle index triples into <paramref name="verts"/>, or an empty list if the
    /// input is degenerate. Optional <paramref name="interior"/> vertices (strictly inside the
    /// region and off every boundary segment) are inserted as additional Delaunay points, so a
    /// curved face can be refined with interior samples in one pass.
    /// </summary>
    public static List<int> Triangulate(
        IReadOnlyList<(double U, double V)> verts,
        IReadOnlyList<int> outer,
        IReadOnlyList<IReadOnlyList<int>> holes,
        IReadOnlyList<int>? interior = null)
    {
        // --- 1. Deduplicate referenced points by position into a compact point id (pid) space. ---
        var x = new List<double>();
        var y = new List<double>();
        var pidToVert = new List<int>();
        var byKey = new Dictionary<(long, long), int>();

        int PidOf(int vertIndex)
        {
            (double u, double v) = verts[vertIndex];
            (long, long) key = ((long)SMath.Round(u * 1e7), (long)SMath.Round(v * 1e7));
            if (byKey.TryGetValue(key, out int pid))
            {
                return pid;
            }

            pid = x.Count;
            byKey[key] = pid;
            x.Add(u);
            y.Add(v);
            pidToVert.Add(vertIndex);
            return pid;
        }

        List<int> ToPids(IReadOnlyList<int> loop)
        {
            var result = new List<int>(loop.Count);
            foreach (int vi in loop)
            {
                int pid = PidOf(vi);
                if (result.Count == 0 || result[^1] != pid)
                {
                    result.Add(pid); // drop consecutive duplicates
                }
            }

            while (result.Count > 1 && result[^1] == result[0])
            {
                result.RemoveAt(result.Count - 1); // drop a duplicated closing vertex
            }

            return result;
        }

        var loops = new List<List<int>> { ToPids(outer) };
        foreach (IReadOnlyList<int> h in holes)
        {
            if (h.Count >= 3)
            {
                loops.Add(ToPids(h));
            }
        }

        if (loops[0].Count < 3)
        {
            return [];
        }

        if (interior is not null)
        {
            foreach (int vi in interior)
            {
                PidOf(vi); // registers the point; every pid is inserted in step 4
            }
        }

        int n = x.Count;
        if (n < 3)
        {
            return [];
        }

        // --- 2. Collect undirected constraint segments from every loop. ---
        var constraints = new HashSet<(int, int)>();
        foreach (List<int> loop in loops)
        {
            for (int i = 0; i < loop.Count; i++)
            {
                int a = loop[i];
                int b = loop[(i + 1) % loop.Count];
                if (a != b)
                {
                    constraints.Add(Key(a, b));
                }
            }
        }

        // --- 3. Super-triangle enclosing all points. ---
        double minX = double.MaxValue, minY = double.MaxValue, maxX = double.MinValue, maxY = double.MinValue;
        for (int i = 0; i < n; i++)
        {
            minX = SMath.Min(minX, x[i]);
            minY = SMath.Min(minY, y[i]);
            maxX = SMath.Max(maxX, x[i]);
            maxY = SMath.Max(maxY, y[i]);
        }

        double dmax = SMath.Max(maxX - minX, maxY - minY);
        if (dmax <= Eps)
        {
            return [];
        }

        double cx = (minX + maxX) / 2, cy = (minY + maxY) / 2;
        int s0 = AddPoint(x, y, cx - (20 * dmax), cy - (10 * dmax));
        int s1 = AddPoint(x, y, cx + (20 * dmax), cy - (10 * dmax));
        int s2 = AddPoint(x, y, cx, cy + (20 * dmax));

        var tris = new List<Tri> { new(s0, s1, s2) };

        // --- 4. Bowyer–Watson insertion of every real point. ---
        for (int p = 0; p < n; p++)
        {
            InsertPoint(tris, x, y, p);
        }

        // --- 5. Force every constraint segment to be an edge. ---
        foreach ((int a, int b) in constraints)
        {
            InsertConstraint(tris, x, y, a, b);
        }

        // --- 6. Keep only triangles inside the polygon (even/odd flood fill over constraints). ---
        List<Tri> inside = SelectInside(tris, n, constraints);

        // --- 7. Emit CCW triangles in the caller's vertex index space. ---
        var output = new List<int>(inside.Count * 3);
        foreach (Tri t in inside)
        {
            int a = pidToVert[t.A], b = pidToVert[t.B], c = pidToVert[t.C];
            if (Orient(x[t.A], y[t.A], x[t.B], y[t.B], x[t.C], y[t.C]) < 0)
            {
                (b, c) = (c, b);
            }

            output.Add(a);
            output.Add(b);
            output.Add(c);
        }

        return output;
    }

    private static int AddPoint(List<double> x, List<double> y, double px, double py)
    {
        x.Add(px);
        y.Add(py);
        return x.Count - 1;
    }

    /// <summary>Inserts point <paramref name="p"/> by removing triangles whose circumcircle
    /// contains it and re-fanning the resulting cavity to <paramref name="p"/>.</summary>
    private static void InsertPoint(List<Tri> tris, List<double> x, List<double> y, int p)
    {
        // Boundary edges of the cavity: directed edges of "bad" triangles whose reverse is not
        // also a bad edge.
        var edges = new Dictionary<(int, int), int>();
        var kept = new List<Tri>(tris.Count);
        foreach (Tri t in tris)
        {
            if (InCircleCcw(x, y, t, p))
            {
                Bump(edges, t.A, t.B);
                Bump(edges, t.B, t.C);
                Bump(edges, t.C, t.A);
            }
            else
            {
                kept.Add(t);
            }
        }

        foreach (((int u, int v), int count) in edges)
        {
            if (count == 1 && !edges.ContainsKey((v, u)))
            {
                kept.Add(new Tri(u, v, p)); // (u,v) is CCW, p inside -> CCW triangle
            }
        }

        tris.Clear();
        tris.AddRange(kept);
    }

    private static void Bump(Dictionary<(int, int), int> edges, int u, int v) =>
        edges[(u, v)] = edges.GetValueOrDefault((u, v)) + 1;

    /// <summary>Forces segment <paramref name="a"/>–<paramref name="b"/> to be an edge by
    /// retriangulating the strip of triangles it crosses.</summary>
    private static void InsertConstraint(List<Tri> tris, List<double> x, List<double> y, int a, int b)
    {
        if (a == b || EdgeExists(tris, a, b))
        {
            return;
        }

        // Split the segment at any vertex lying exactly on it, then enforce each sub-segment.
        int onSeg = -1;
        int count = x.Count;
        for (int q = 0; q < count; q++)
        {
            if (q != a && q != b && OnSegment(x, y, a, b, q))
            {
                onSeg = q;
                break;
            }
        }

        if (onSeg >= 0)
        {
            InsertConstraint(tris, x, y, a, onSeg);
            InsertConstraint(tris, x, y, onSeg, b);
            return;
        }

        // Triangles whose interior the segment crosses (an edge transversally intersected).
        var crossed = new List<Tri>();
        var crossedEdges = new HashSet<(int, int)>();
        foreach (Tri t in tris)
        {
            if (CrossesTriangle(x, y, a, b, t))
            {
                crossed.Add(t);
                AddDirected(crossedEdges, t.A, t.B);
                AddDirected(crossedEdges, t.B, t.C);
                AddDirected(crossedEdges, t.C, t.A);
            }
        }

        if (crossed.Count == 0)
        {
            return; // nothing to do (shouldn't happen for a genuinely missing edge)
        }

        // Boundary of the cavity: directed edges with no opposing twin among crossed triangles.
        var boundary = new List<(int U, int V)>();
        foreach ((int u, int v) in crossedEdges)
        {
            if (!crossedEdges.Contains((v, u)))
            {
                boundary.Add((u, v));
            }
        }

        // Order the boundary into a single CCW cycle, then split it at a and b into two chains.
        List<int> cycle = OrderCycle(boundary);
        if (cycle.Count == 0 || !cycle.Contains(a) || !cycle.Contains(b))
        {
            return; // degenerate; leave as-is (caller validates)
        }

        var newTris = new List<Tri>();
        List<int> side1 = ChainBetween(cycle, a, b);
        List<int> side2 = ChainBetween(cycle, b, a);
        TriangulatePseudo(x, y, a, b, side1, newTris);
        TriangulatePseudo(x, y, b, a, side2, newTris);

        // Replace the crossed triangles with the cavity retriangulation.
        var crossedSet = new HashSet<Tri>(crossed);
        tris.RemoveAll(crossedSet.Contains);
        tris.AddRange(newTris);
    }

    /// <summary>Recursively triangulates the pseudopolygon bounded by edge
    /// <paramref name="a"/>→<paramref name="b"/> and the vertex <paramref name="chain"/> on its
    /// left, choosing the Delaunay-optimal apex at each step.</summary>
    private static void TriangulatePseudo(List<double> x, List<double> y, int a, int b, List<int> chain, List<Tri> output)
    {
        if (chain.Count == 0)
        {
            return;
        }

        int ci = 0;
        for (int i = 1; i < chain.Count; i++)
        {
            if (InCirclePinned(x, y, a, b, chain[ci], chain[i]))
            {
                ci = i;
            }
        }

        // Emit the triangle counter-clockwise, as Bowyer–Watson does: a later constraint finds
        // its cavity's boundary by cancelling each directed edge against its reverse, which only
        // works if every triangle winds the same way. The chain lies on either side of a→b
        // depending on which half of the cavity this is, so the winding must be checked.
        int c = chain[ci];
        output.Add(Orient(x[a], y[a], x[b], y[b], x[c], y[c]) > 0 ? new Tri(a, b, c) : new Tri(a, c, b));
        TriangulatePseudo(x, y, a, c, chain.GetRange(0, ci), output);
        TriangulatePseudo(x, y, c, b, chain.GetRange(ci + 1, chain.Count - ci - 1), output);
    }

    /// <summary>Flags triangles inside the polygon via an even/odd flood fill: a hull edge sits
    /// against the exterior, and crossing a constraint edge toggles inside/outside.</summary>
    private static List<Tri> SelectInside(List<Tri> tris, int realCount, HashSet<(int, int)> constraints)
    {
        // Drop super-triangle triangles, then index the survivors and their shared edges.
        var real = new List<Tri>();
        foreach (Tri t in tris)
        {
            if (t.A < realCount && t.B < realCount && t.C < realCount)
            {
                real.Add(t);
            }
        }

        var edgeToTris = new Dictionary<(int, int), List<int>>();
        for (int i = 0; i < real.Count; i++)
        {
            foreach ((int u, int v) in real[i].Edges())
            {
                (int, int) key = Key(u, v);
                if (!edgeToTris.TryGetValue(key, out List<int>? list))
                {
                    list = [];
                    edgeToTris[key] = list;
                }

                list.Add(i);
            }
        }

        var isInside = new bool?[real.Count];
        var queue = new Queue<int>();

        // Seed from hull edges (shared by a single triangle): the exterior is "outside", so the
        // triangle is inside iff that hull edge is itself a constraint.
        for (int i = 0; i < real.Count; i++)
        {
            foreach ((int u, int v) in real[i].Edges())
            {
                if (edgeToTris[Key(u, v)].Count == 1 && isInside[i] is null)
                {
                    isInside[i] = constraints.Contains(Key(u, v));
                    queue.Enqueue(i);
                }
            }
        }

        while (queue.Count > 0)
        {
            int t = queue.Dequeue();
            bool tIn = isInside[t]!.Value;
            foreach ((int u, int v) in real[t].Edges())
            {
                List<int> share = edgeToTris[Key(u, v)];
                if (share.Count != 2)
                {
                    continue;
                }

                int other = share[0] == t ? share[1] : share[0];
                if (isInside[other] is not null)
                {
                    continue;
                }

                isInside[other] = constraints.Contains(Key(u, v)) ? !tIn : tIn;
                queue.Enqueue(other);
            }
        }

        var result = new List<Tri>();
        for (int i = 0; i < real.Count; i++)
        {
            if (isInside[i] == true)
            {
                result.Add(real[i]);
            }
        }

        return result;
    }

    private static bool EdgeExists(List<Tri> tris, int a, int b)
    {
        foreach (Tri t in tris)
        {
            if ((t.A == a || t.B == a || t.C == a) && (t.A == b || t.B == b || t.C == b))
            {
                return true;
            }
        }

        return false;
    }

    private static void AddDirected(HashSet<(int, int)> set, int u, int v) => set.Add((u, v));

    /// <summary>Orders a set of directed boundary edges (each vertex appearing once as a tail)
    /// into a single vertex cycle.</summary>
    private static List<int> OrderCycle(List<(int U, int V)> boundary)
    {
        var next = new Dictionary<int, int>();
        foreach ((int u, int v) in boundary)
        {
            next[u] = v;
        }

        var cycle = new List<int>();
        int start = boundary[0].U;
        int cur = start;
        int guard = boundary.Count + 1;
        while (guard-- > 0)
        {
            cycle.Add(cur);
            if (!next.TryGetValue(cur, out int nxt) || nxt == start)
            {
                break;
            }

            cur = nxt;
        }

        return cycle.Count == boundary.Count ? cycle : [];
    }

    /// <summary>The chain of vertices strictly between <paramref name="from"/> and
    /// <paramref name="to"/> walking forward along <paramref name="cycle"/>.</summary>
    private static List<int> ChainBetween(List<int> cycle, int from, int to)
    {
        int i = cycle.IndexOf(from);
        var chain = new List<int>();
        int guard = cycle.Count + 1;
        int k = (i + 1) % cycle.Count;
        while (cycle[k] != to && guard-- > 0)
        {
            chain.Add(cycle[k]);
            k = (k + 1) % cycle.Count;
        }

        return chain;
    }

    private static bool CrossesTriangle(List<double> x, List<double> y, int a, int b, Tri t)
    {
        // The segment crosses the triangle if it transversally intersects one of its edges. Edges
        // incident to a or b are skipped (the segment merely touches them at an endpoint).
        return SegmentsCross(x, y, a, b, t.A, t.B)
            || SegmentsCross(x, y, a, b, t.B, t.C)
            || SegmentsCross(x, y, a, b, t.C, t.A);
    }

    private static bool SegmentsCross(List<double> x, List<double> y, int a, int b, int c, int d)
    {
        if (a == c || a == d || b == c || b == d)
        {
            return false; // shares an endpoint: not a transversal crossing
        }

        double d1 = Orient(x[a], y[a], x[b], y[b], x[c], y[c]);
        double d2 = Orient(x[a], y[a], x[b], y[b], x[d], y[d]);
        double d3 = Orient(x[c], y[c], x[d], y[d], x[a], y[a]);
        double d4 = Orient(x[c], y[c], x[d], y[d], x[b], y[b]);
        return ((d1 > Eps && d2 < -Eps) || (d1 < -Eps && d2 > Eps))
            && ((d3 > Eps && d4 < -Eps) || (d3 < -Eps && d4 > Eps));
    }

    private static bool OnSegment(List<double> x, List<double> y, int a, int b, int q)
    {
        if (SMath.Abs(Orient(x[a], y[a], x[b], y[b], x[q], y[q])) > Eps)
        {
            return false;
        }

        double dot = ((x[q] - x[a]) * (x[b] - x[a])) + ((y[q] - y[a]) * (y[b] - y[a]));
        double len = ((x[b] - x[a]) * (x[b] - x[a])) + ((y[b] - y[a]) * (y[b] - y[a]));
        return dot > Eps && dot < len - Eps;
    }

    private static double Orient(double ax, double ay, double bx, double by, double px, double py) =>
        ((bx - ax) * (py - ay)) - ((by - ay) * (px - ax));

    private static bool InCircleCcw(List<double> x, List<double> y, Tri t, int p)
    {
        double ax = x[t.A] - x[p], ay = y[t.A] - y[p];
        double bx = x[t.B] - x[p], by = y[t.B] - y[p];
        double cx = x[t.C] - x[p], cy = y[t.C] - y[p];
        double a2 = (ax * ax) + (ay * ay);
        double b2 = (bx * bx) + (by * by);
        double c2 = (cx * cx) + (cy * cy);
        double det = (ax * ((by * c2) - (b2 * cy)))
            - (ay * ((bx * c2) - (b2 * cx)))
            + (a2 * ((bx * cy) - (by * cx)));
        return det > Eps; // t is CCW, so >0 means p strictly inside its circumcircle
    }

    /// <summary>True if <paramref name="d"/> is strictly inside the circumcircle of a, b, c,
    /// independent of their orientation.</summary>
    private static bool InCirclePinned(List<double> x, List<double> y, int a, int b, int c, int d)
    {
        double det = Det4(x, y, a, b, c, d);
        double orient = Orient(x[a], y[a], x[b], y[b], x[c], y[c]);
        return orient >= 0 ? det > Eps : det < -Eps;
    }

    private static double Det4(List<double> x, List<double> y, int a, int b, int c, int p)
    {
        double ax = x[a] - x[p], ay = y[a] - y[p];
        double bx = x[b] - x[p], by = y[b] - y[p];
        double cx = x[c] - x[p], cy = y[c] - y[p];
        double a2 = (ax * ax) + (ay * ay);
        double b2 = (bx * bx) + (by * by);
        double c2 = (cx * cx) + (cy * cy);
        return (ax * ((by * c2) - (b2 * cy)))
            - (ay * ((bx * c2) - (b2 * cx)))
            + (a2 * ((bx * cy) - (by * cx)));
    }

    private static (int, int) Key(int a, int b) => a < b ? (a, b) : (b, a);

    /// <summary>A triangle as three point ids.</summary>
    private readonly record struct Tri(int A, int B, int C)
    {
        public IEnumerable<(int, int)> Edges()
        {
            yield return (A, B);
            yield return (B, C);
            yield return (C, A);
        }
    }
}
