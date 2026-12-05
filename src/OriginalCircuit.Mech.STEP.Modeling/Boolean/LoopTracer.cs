using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling.Boolean;

/// <summary>
/// Planar loop tracing and the 2D helpers that go with it: splitting a planar face along a set of
/// curves, and point and polygon tests on the resulting loops.
/// </summary>
/// <remarks>
/// <para>
/// Tracing works on directed half-edges in a face's outward-oriented 2D frame. Arriving at a
/// vertex, the walk leaves along the half-edge that makes the sharpest left turn: the first one
/// met turning clockwise from the direction just travelled back along. Each cycle so traced keeps
/// a face of the arrangement on its left; counter-clockwise cycles (positive area) are outer
/// boundaries, clockwise ones are holes or the outside of a floating component.
/// </para>
/// <para>
/// Departure directions are measured to a point a short distance along each curve, not from the
/// tangent alone, so that curves leaving a vertex tangentially are still ordered correctly (the
/// more sharply curved one bends away further). The distance is the same for every curve at a
/// vertex — a fixed small fraction of the shortest edge there — so that tangent curves are
/// compared at equal arc length: two arcs touching internally deviate from their common tangent
/// by s·κ/2 at distance s, which orders them by curvature only when s is common.
/// </para>
/// </remarks>
internal static class LoopTracer
{
    private const double Step = 1e-3;
    private const double MaxStep = 0.25;
    private const int PiecesPerHalfTurn = 256;

    /// <summary>Traces every half-edge into closed cycles.</summary>
    /// <exception cref="ModelingException">The half-edges do not form a consistent arrangement.</exception>
    public static List<List<BCoedge>> Trace(IReadOnlyList<BCoedge> halfEdges, SurfaceChart frame)
    {
        int n = halfEdges.Count;
        var depart = new double[n];
        var back = new double[n];
        var outgoing = new Dictionary<BVertex, List<int>>();
        var lengths = new Dictionary<BEdge, double>(ReferenceEqualityComparer.Instance);
        var shortest = new Dictionary<BVertex, double>();
        foreach (BCoedge h in halfEdges)
        {
            if (!lengths.TryGetValue(h.Edge, out double len))
            {
                len = Length(h.Edge);
                lengths[h.Edge] = len;
            }

            foreach (BVertex v in (ReadOnlySpan<BVertex>)[h.From, h.To])
            {
                shortest[v] = Math.Min(shortest.GetValueOrDefault(v, double.PositiveInfinity), len);
            }
        }

        for (int i = 0; i < n; i++)
        {
            BCoedge h = halfEdges[i];
            double len = lengths[h.Edge];
            double f0 = Math.Min(Step * shortest[h.From] / len, MaxStep), f1 = Math.Min(Step * shortest[h.To] / len, MaxStep);
            depart[i] = Direction(frame, h.From.P, h.At(f0));
            back[i] = Direction(frame, h.To.P, h.At(1 - f1));
            if (!outgoing.TryGetValue(h.From, out List<int>? list))
            {
                list = [];
                outgoing[h.From] = list;
            }

            list.Add(i);
        }

        var used = new bool[n];
        var cycles = new List<List<BCoedge>>();
        for (int start = 0; start < n; start++)
        {
            if (used[start])
            {
                continue;
            }

            var cycle = new List<BCoedge>();
            int cur = start;
            while (true)
            {
                used[cur] = true;
                cycle.Add(halfEdges[cur]);
                if (cycle.Count > n)
                {
                    throw new ModelingException("Boolean: loop tracing did not close (inconsistent arrangement).");
                }

                if (!outgoing.TryGetValue(halfEdges[cur].To, out List<int>? options))
                {
                    throw new ModelingException($"Boolean: an open boundary ends at {halfEdges[cur].To.P}.");
                }

                int best = -1;
                double bestTurn = double.PositiveInfinity;
                foreach (int j in options)
                {
                    double turn = Normalize(back[cur] - depart[j]);
                    if (ReferenceEquals(halfEdges[j].Edge, halfEdges[cur].Edge))
                    {
                        turn = 2 * SMath.PI + 1; // going straight back: only if nothing else
                    }

                    if (turn < bestTurn)
                    {
                        bestTurn = turn;
                        best = j;
                    }
                }

                if (best == start)
                {
                    break;
                }

                if (used[best])
                {
                    throw new ModelingException($"Boolean: loop tracing re-entered a used edge at {halfEdges[best].From.P} (inconsistent arrangement).");
                }

                cur = best;
            }

            cycles.Add(cycle);
        }

        return cycles;
    }

    /// <summary>
    /// Sorts traced cycles into regions: each counter-clockwise cycle is an outer loop and takes
    /// as holes the clockwise cycles of other components that it most tightly encloses.
    /// </summary>
    public static List<List<List<BCoedge>>> Regions(List<List<BCoedge>> cycles, SurfaceChart frame, string context)
    {
        var polys = cycles.Select(c => Polygon(c, frame)).ToList();
        double[] areas = [.. polys.Select(FaceUvArea)];

        // Components: cycles connected through shared vertices.
        var parent = new Dictionary<BVertex, BVertex>();
        BVertex Find(BVertex v)
        {
            while (parent.TryGetValue(v, out BVertex? p) && !ReferenceEquals(p, v))
            {
                v = p;
            }

            return v;
        }

        foreach (List<BCoedge> c in cycles)
        {
            foreach (BCoedge h in c)
            {
                parent.TryAdd(h.From, h.From);
                parent.TryAdd(h.To, h.To);
                BVertex a = Find(h.From), b = Find(h.To);
                if (!ReferenceEquals(a, b))
                {
                    parent[a] = b;
                }
            }
        }

        var regions = new List<List<List<BCoedge>>>();
        var outerIndex = new Dictionary<int, int>();
        for (int i = 0; i < cycles.Count; i++)
        {
            if (areas[i] > 0)
            {
                outerIndex[i] = regions.Count;
                regions.Add([cycles[i]]);
            }
        }

        for (int i = 0; i < cycles.Count; i++)
        {
            if (areas[i] > 0)
            {
                continue;
            }

            BVertex comp = Find(cycles[i][0].From);
            Vec2 probe = frame.To2D(cycles[i][0].From.P);
            int best = -1;
            foreach ((int j, int _) in outerIndex)
            {
                if (ReferenceEquals(Find(cycles[j][0].From), comp) || !Inside(polys[j], probe))
                {
                    continue;
                }

                if (best < 0 || areas[j] < areas[best])
                {
                    best = j;
                }
            }

            if (best < 0)
            {
                throw new ModelingException($"Boolean: a hole of {context} lies outside every region (inconsistent arrangement).");
            }

            regions[outerIndex[best]].Add(cycles[i]);
        }

        return regions;
    }

    /// <summary>A loop sampled as a polygon in the frame (lines exactly, curves finely).</summary>
    public static List<Vec2> Polygon(IReadOnlyList<BCoedge> loop, SurfaceChart frame)
    {
        var poly = new List<Vec2>();
        foreach (BCoedge c in loop)
        {
            int pieces = c.Edge.Curve.SamplePieces(c.Edge.T0, c.Edge.T1, PiecesPerHalfTurn);
            for (int k = 0; k < pieces; k++)
            {
                poly.Add(frame.To2D(k == 0 ? c.From.P : c.At((double)k / pieces)));
            }
        }

        return poly;
    }

    public static double FaceUvArea(List<Vec2> poly)
    {
        double a = 0;
        for (int i = 0; i < poly.Count; i++)
        {
            a += poly[i].Cross(poly[(i + 1) % poly.Count]);
        }

        return a / 2;
    }

    /// <summary>Even–odd containment in one polygon.</summary>
    public static bool Inside(List<Vec2> poly, Vec2 p)
    {
        bool inside = false;
        for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
        {
            Vec2 a = poly[i], b = poly[j];
            if ((a.Y > p.Y) != (b.Y > p.Y) && p.X < ((b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y)) + a.X)
            {
                inside = !inside;
            }
        }

        return inside;
    }

    /// <summary>Even–odd containment in a set of loops (a region with holes).</summary>
    public static bool Inside(IEnumerable<List<Vec2>> loops, Vec2 p)
    {
        bool inside = false;
        foreach (List<Vec2> poly in loops)
        {
            if (Inside(poly, p))
            {
                inside = !inside;
            }
        }

        return inside;
    }

    /// <summary>
    /// A point well inside a region (outer polygon first, then holes): the middle of the widest
    /// inside span of several horizontal scan lines, chosen for the largest clearance from the
    /// boundary.
    /// </summary>
    public static Vec2? InteriorPoint(IReadOnlyList<List<Vec2>> loops, IReadOnlyList<List<Vec2>>? obstacles = null)
    {
        double ymin = double.PositiveInfinity, ymax = double.NegativeInfinity;
        foreach (Vec2 p in loops[0])
        {
            ymin = SMath.Min(ymin, p.Y);
            ymax = SMath.Max(ymax, p.Y);
        }

        Vec2? best = null;
        double bestClear = -1;
        double[] fractions = [0.5, 0.37, 0.63, 0.25, 0.75, 0.13, 0.87, 0.06, 0.94, 0.44, 0.56, 0.31, 0.69, 0.19, 0.81];
        foreach (double f in fractions)
        {
            double y = ymin + ((ymax - ymin) * f);
            var xs = new List<double>();
            foreach (List<Vec2> poly in loops)
            {
                for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
                {
                    Vec2 a = poly[i], b = poly[j];
                    if ((a.Y > y) != (b.Y > y))
                    {
                        xs.Add(((b.X - a.X) * (y - a.Y) / (b.Y - a.Y)) + a.X);
                    }
                }
            }

            xs.Sort();
            for (int k = 0; k + 1 < xs.Count; k += 2)
            {
                var candidate = new Vec2((xs[k] + xs[k + 1]) / 2, y);
                double clear = Clearance(loops, candidate);
                if (obstacles is not null)
                {
                    clear = SMath.Min(clear, Clearance(obstacles, candidate, closed: false));
                }

                if (clear > bestClear)
                {
                    bestClear = clear;
                    best = candidate;
                }
            }
        }

        return best;
    }

    /// <summary>The distance from a point to the nearest polygon edge.</summary>
    public static double Clearance(IEnumerable<List<Vec2>> loops, Vec2 p, bool closed = true)
    {
        double best = double.PositiveInfinity;
        foreach (List<Vec2> poly in loops)
        {
            if (poly.Count == 1)
            {
                best = SMath.Min(best, poly[0].DistanceTo(p));
                continue;
            }

            for (int i = closed ? 0 : 1, j = closed ? poly.Count - 1 : 0; i < poly.Count; j = i++)
            {
                Vec2 a = poly[j], b = poly[i];
                Vec2 ab = b - a;
                double len2 = ab.Dot(ab);
                double t = len2 > 0 ? SMath.Clamp((p - a).Dot(ab) / len2, 0, 1) : 0;
                best = SMath.Min(best, (a + (ab * t)).DistanceTo(p));
            }
        }

        return best;
    }

    /// <summary>An edge's length, from a fine polyline (exact for a line).</summary>
    private static double Length(BEdge e)
    {
        int pieces = e.Curve.SamplePieces(e.T0, e.T1, 32);
        double len = 0;
        Vec3 prev = e.At(0);
        for (int k = 1; k <= pieces; k++)
        {
            Vec3 p = e.At((double)k / pieces);
            len += prev.DistanceTo(p);
            prev = p;
        }

        return Math.Max(len, 1e-300);
    }

    private static double Direction(SurfaceChart frame, Vec3 from, Vec3 to)
    {
        Vec2 d = frame.To2D(to) - frame.To2D(from);
        return SMath.Atan2(d.Y, d.X);
    }

    /// <summary>An angle wrapped into (0, 2π].</summary>
    private static double Normalize(double a)
    {
        a %= 2 * SMath.PI;
        if (a <= 0)
        {
            a += 2 * SMath.PI;
        }

        return a;
    }
}
