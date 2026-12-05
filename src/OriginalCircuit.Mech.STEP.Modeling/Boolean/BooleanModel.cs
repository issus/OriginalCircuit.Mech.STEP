using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling.Boolean;

/// <summary>A vertex of the boolean's working topology (mutable while the result is assembled).</summary>
internal sealed class BVertex(Vec3 point, int id)
{
    public Vec3 P { get; } = point;

    public int Id { get; } = id;

    public override string ToString() => $"v{Id}{P}";
}

/// <summary>
/// A piece of curve between two working vertices: <see cref="T0"/> &lt; <see cref="T1"/> along
/// <see cref="Curve"/>. Edges of the result are built from these.
/// </summary>
internal sealed class BEdge(CurveGeom curve, BVertex start, BVertex end, double t0, double t1, Lineage? lineage, int id)
{
    public CurveGeom Curve { get; } = curve;

    public BVertex Start { get; set; } = start;

    public BVertex End { get; set; } = end;

    public double T0 { get; } = t0;

    public double T1 { get; } = t1;

    public Lineage? Lineage { get; } = lineage;

    public int Id { get; } = id;

    public Vec3 At(double f) => Curve.Evaluate(T0 + ((T1 - T0) * f));

    /// <summary>A copy with its own identity (for splitting a non-manifold edge).</summary>
    public BEdge Clone(int id) => new(Curve, Start, End, T0, T1, Lineage, id);

    public override string ToString() => $"e{Id}({Curve.GetType().Name} {Start} -> {End})";
}

/// <summary>A directed use of a working edge.</summary>
internal readonly record struct BCoedge(BEdge Edge, bool Sense)
{
    public BVertex From => Sense ? Edge.Start : Edge.End;

    public BVertex To => Sense ? Edge.End : Edge.Start;

    public BCoedge Reversed => new(Edge, !Sense);

    /// <summary>The point a fraction <paramref name="f"/> of the way along this use.</summary>
    public Vec3 At(double f) => Edge.At(Sense ? f : 1 - f);
}

/// <summary>
/// A curve to be split into pieces at every working vertex lying on it: an edge of an input
/// solid, or an intersection curve between two faces.
/// </summary>
internal sealed class BCurve(CurveGeom curve, BVertex start, BVertex end, double t0, double t1, Lineage? lineage)
{
    public CurveGeom Curve { get; } = curve;

    public BVertex Start { get; } = start;

    public BVertex End { get; } = end;

    public double T0 { get; } = t0;

    public double T1 { get; } = t1;

    public Lineage? Lineage { get; } = lineage;

    /// <summary>
    /// The pieces, in order from <see cref="Start"/> to <see cref="End"/> (filled by splitting).
    /// A piece shared with another curve may run the other way: <c>Forward</c> says whether it
    /// runs in this curve's direction.
    /// </summary>
    public List<(BEdge Edge, bool Forward)> Pieces { get; } = [];

    public Vec3 At(double t) => Curve.Evaluate(t);

    /// <summary>
    /// The parameter of a point on the curve, unwrapped into [T0, T0 + period) for a periodic
    /// curve, or null when the point is further than <paramref name="tol"/> from the curve or
    /// outside the piece's span (the end points count as inside).
    /// </summary>
    public double? ParameterOn(Vec3 p, double tol)
    {
        if (p.DistanceTo(Start.P) <= tol)
        {
            return T0;
        }

        if (p.DistanceTo(End.P) <= tol)
        {
            return T1;
        }

        double t = Curve.ParameterOf(p);
        if (Curve.Evaluate(t).DistanceTo(p) > tol)
        {
            return null;
        }

        double period = Curve.Period;
        if (period > 0)
        {
            t = T0 + Mod(t - T0, period);
        }

        return t > T0 && t < T1 ? t : null;
    }

    public Box3 Box(double inflate)
    {
        Box3 box = Box3.Empty.Union(Start.P).Union(End.P);
        int n = Curve.SamplePieces(T0, T1, 16);
        for (int i = 1; i < n; i++)
        {
            box = box.Union(At(T0 + ((T1 - T0) * i / n)));
        }

        // Samples every π/16 of turning lie within r·(1 − cos π/32) of the curve.
        double sag = Curve switch
        {
            CircleGeom c => c.Radius * 0.005,
            EllipseGeom e => SMath.Max(e.SemiAxis1, e.SemiAxis2) * 0.005,
            LineGeom => 0,
            _ => box.Size.Length * 0.01,
        };
        return box.Inflate(inflate + sag);
    }

    public static double Mod(double x, double m) => x - (m * SMath.Floor(x / m));
}

/// <summary>A face of the working topology: a fragment of an input face, or a merged group.</summary>
internal sealed class BFace
{
    public BFace(Face source, int body, SurfaceGeom surface, bool sameSense, List<List<BCoedge>> loops)
    {
        Source = source;
        Body = body;
        Surface = surface;
        SameSense = sameSense;
        Loops = loops;
        Appearance = source.Appearance;
        Lineage = source.Lineage;
    }

    /// <summary>The input face this came from.</summary>
    public Face Source { get; }

    /// <summary>0 for the target (A), 1 for the tool (B).</summary>
    public int Body { get; }

    public SurfaceGeom Surface { get; }

    public bool SameSense { get; set; }

    /// <summary>Outer loop first, then holes; each counter-clockwise about the outward normal for an outer loop.</summary>
    public List<List<BCoedge>> Loops { get; set; }

    public Appearance? Appearance { get; set; }

    public Lineage? Lineage { get; set; }

    public IEnumerable<BCoedge> Coedges => Loops.SelectMany(l => l);

    /// <summary>
    /// Places where the other body touches this face without splitting it (a dangling
    /// intersection piece, a vertex resting on it): a point chosen to classify the face must keep
    /// clear of them.
    /// </summary>
    public List<BEdge> TouchingEdges { get; init; } = [];

    /// <summary>Vertices of the other body resting on this face's interior.</summary>
    public List<BVertex> TouchingVertices { get; init; } = [];

    /// <summary>Flips the face: reverses every loop and the sense (a tool face kept by a subtraction).</summary>
    public void Reverse()
    {
        SameSense = !SameSense;
        Loops = [.. Loops.Select(l => Enumerable.Reverse(l).Select(c => c.Reversed).ToList())];
    }

    public override string ToString() => $"{(Body == 0 ? "A" : "B")}:{Source}";
}

/// <summary>
/// The 2D frame of a plane oriented by a face's outward normal: X along the plane's X and Y
/// chosen so that X × Y is the outward normal. Loops that are counter-clockwise about the outward
/// normal are counter-clockwise here.
/// </summary>
internal readonly struct Frame2D
{
    public Frame2D(PlaneGeom plane, bool sameSense)
    {
        Origin = plane.Frame.Origin;
        X = plane.Frame.X;
        Y = sameSense ? plane.Frame.Y : -plane.Frame.Y;
        Normal = sameSense ? plane.Frame.Z : -plane.Frame.Z;
    }

    public Vec3 Origin { get; }

    public Vec3 X { get; }

    public Vec3 Y { get; }

    public Vec3 Normal { get; }

    public Vec2 To2D(Vec3 p)
    {
        Vec3 d = p - Origin;
        return new Vec2(d.Dot(X), d.Dot(Y));
    }

    public Vec3 To3D(Vec2 p) => Origin + (X * p.X) + (Y * p.Y);
}

/// <summary>
/// Working vertices, merged by position: any two points within the linear tolerance are one
/// vertex. Every computed point goes through here, so that the same geometric point found from
/// different faces becomes the same vertex.
/// </summary>
internal sealed class VertexPool(double tolerance)
{
    private readonly Dictionary<(long, long, long), List<BVertex>> _grid = [];
    private readonly double _cell = tolerance * 4;

    public List<BVertex> All { get; } = [];

    public double Tolerance { get; } = tolerance;

    public BVertex Add(Vec3 p)
    {
        BVertex? near = Find(p);
        if (near is not null)
        {
            return near;
        }

        var v = new BVertex(p, All.Count);
        All.Add(v);
        (long, long, long) key = Key(p);
        if (!_grid.TryGetValue(key, out List<BVertex>? list))
        {
            list = [];
            _grid[key] = list;
        }

        list.Add(v);
        return v;
    }

    public BVertex? Find(Vec3 p)
    {
        (long x, long y, long z) = Key(p);
        BVertex? best = null;
        double bestD = Tolerance;
        for (long i = x - 1; i <= x + 1; i++)
        {
            for (long j = y - 1; j <= y + 1; j++)
            {
                for (long k = z - 1; k <= z + 1; k++)
                {
                    if (!_grid.TryGetValue((i, j, k), out List<BVertex>? list))
                    {
                        continue;
                    }

                    foreach (BVertex v in list)
                    {
                        double d = v.P.DistanceTo(p);
                        if (d <= bestD)
                        {
                            bestD = d;
                            best = v;
                        }
                    }
                }
            }
        }

        return best;
    }

    /// <summary>The vertices inside a box.</summary>
    public IEnumerable<BVertex> In(Box3 box) => All.Where(v => box.Contains(v.P));

    private (long, long, long) Key(Vec3 p) =>
        ((long)SMath.Floor(p.X / _cell), (long)SMath.Floor(p.Y / _cell), (long)SMath.Floor(p.Z / _cell));
}

/// <summary>
/// The working edges, unique by end vertices and route: a piece found from two sources (an edge
/// of A lying along an edge of B, or an intersection curve along an existing edge) is one edge.
/// </summary>
internal sealed class EdgeRegistry(double tolerance)
{
    private readonly Dictionary<(int, int), List<BEdge>> _byEnds = [];
    private int _next;

    public BEdge Get(CurveGeom curve, BVertex start, BVertex end, double t0, double t1, Lineage? lineage)
    {
        (int, int) key = start.Id < end.Id ? (start.Id, end.Id) : (end.Id, start.Id);
        Vec3 mid = curve.Evaluate((t0 + t1) / 2);
        if (_byEnds.TryGetValue(key, out List<BEdge>? list))
        {
            foreach (BEdge e in list)
            {
                if (e.At(0.5).DistanceTo(mid) <= tolerance * 10)
                {
                    return e;
                }
            }
        }
        else
        {
            list = [];
            _byEnds[key] = list;
        }

        var edge = new BEdge(curve, start, end, t0, t1, lineage, _next++);
        list.Add(edge);
        return edge;
    }

    public int NextId() => _next++;
}
