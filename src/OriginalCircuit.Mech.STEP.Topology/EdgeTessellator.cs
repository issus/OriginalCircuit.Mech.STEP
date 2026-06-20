using OriginalCircuit.Mech.STEP.Core;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Schema;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Topology;

/// <summary>
/// Samples edge curves into 3D polylines, cached per edge so the two faces that share an edge
/// get the identical point sequence — the key to a watertight mesh. Each polyline runs in the
/// edge's own start→end sense; callers reverse it for the opposite orientation.
/// </summary>
public sealed class EdgeTessellator
{
    private readonly StepModel _model;
    private readonly TessellationOptions _options;
    private readonly Dictionary<long, IReadOnlyList<Vec3>> _cache = new();

    /// <summary>Creates an edge tessellator for a model with the given options.</summary>
    public EdgeTessellator(StepModel model, TessellationOptions? options = null)
    {
        _model = model;
        _options = options ?? TessellationOptions.Default;
    }

    /// <summary>The polyline for an edge, from its start vertex to its end vertex (cached).</summary>
    public IReadOnlyList<Vec3> CanonicalPolyline(EdgeCurve edge)
    {
        if (_cache.TryGetValue(edge.Id, out IReadOnlyList<Vec3>? cached))
        {
            return cached;
        }

        IReadOnlyList<Vec3> polyline = Build(edge);
        _cache[edge.Id] = polyline;
        return polyline;
    }

    private IReadOnlyList<Vec3> Build(EdgeCurve edge)
    {
        Vec3 p0 = VertexPosition(edge.EdgeStart);
        Vec3 p1 = VertexPosition(edge.EdgeEnd);
        bool closed = p0.ApproximatelyEquals(p1, 1e-9);

        // Resolve the raw edge geometry so complex (rational B-spline) curves are seen too.
        StepInstance? geometry = edge.Entity.Parameters.Count > 3 && edge.Entity.Parameters[3] is StepReference gr
            ? _model.Resolve(gr.Id)
            : edge.EdgeGeometry;
        ICurveEvaluator? eval = CurveEvaluators.Create(geometry, _model);

        switch (eval)
        {
            case CircleCurve c:
                return SampleArc(t => c.Evaluate(t), Param(c.Frame, p0), Param(c.Frame, p1), c.Radius, edge.SameSense, closed, p0, p1);

            case EllipseCurve e:
            {
                double t0 = ParamEllipse(e, p0);
                double t1 = ParamEllipse(e, p1);
                double r = SMath.Max(e.SemiAxis1, e.SemiAxis2);
                return SampleArc(e.Evaluate, t0, t1, r, edge.SameSense, closed, p0, p1);
            }

            case NurbsCurve nurbs:
            {
                (double tMin, double tMax) = nurbs.Domain;
                List<Vec3> pts = AdaptiveSample(nurbs.Evaluate, tMin, tMax);
                if (pts.Count >= 2)
                {
                    pts[0] = p0;
                    pts[^1] = p1;
                }

                return pts;
            }

            default:
                // LINE (and any still-unsupported curve) is represented by its chord.
                return [p0, p1];
        }
    }

    /// <summary>Recursively subdivides a parameter interval until the chord meets the tolerance.</summary>
    private List<Vec3> AdaptiveSample(Func<double, Vec3> f, double t0, double t1)
    {
        var pts = new List<Vec3> { f(t0) };
        Recurse(t0, t1, f(t0), f(t1), 0);
        return pts;

        void Recurse(double a, double b, Vec3 pa, Vec3 pb, int depth)
        {
            double mid = (a + b) / 2;
            Vec3 pm = f(mid);
            if (depth < 18 && DistanceToSegment(pm, pa, pb) > _options.ChordTolerance)
            {
                Recurse(a, mid, pa, pm, depth + 1);
                Recurse(mid, b, pm, pb, depth + 1);
            }
            else
            {
                pts.Add(pb);
            }
        }
    }

    private static double DistanceToSegment(Vec3 p, Vec3 a, Vec3 b)
    {
        Vec3 ab = b - a;
        double len2 = ab.LengthSquared;
        if (len2 < 1e-18)
        {
            return (p - a).Length;
        }

        double t = SMath.Clamp((p - a).Dot(ab) / len2, 0, 1);
        return (p - (a + (ab * t))).Length;
    }

    private IReadOnlyList<Vec3> SampleArc(
        Func<double, Vec3> evaluate, double t0, double t1, double radius, bool sameSense, bool closed, Vec3 p0, Vec3 p1)
    {
        double delta = ResolveSweep(t0, t1, sameSense, closed);
        int n = _options.SegmentsForArc(radius, SMath.Abs(delta));

        var pts = new List<Vec3>(n + 1);
        for (int i = 0; i <= n; i++)
        {
            pts.Add(evaluate(t0 + (delta * i / n)));
        }

        // Snap endpoints to the exact vertices for watertight junctions with adjacent edges.
        pts[0] = p0;
        pts[^1] = p1;
        return pts;
    }

    private static double ResolveSweep(double t0, double t1, bool sameSense, bool closed)
    {
        double twoPi = 2 * SMath.PI;
        if (closed)
        {
            return sameSense ? twoPi : -twoPi;
        }

        double delta = (t1 - t0) % twoPi; // (-2π, 2π)
        if (sameSense && delta <= 1e-9)
        {
            delta += twoPi; // make the sweep positive
        }
        else if (!sameSense && delta >= -1e-9)
        {
            delta -= twoPi; // make the sweep negative
        }

        return delta;
    }

    private static double Param(Frame frame, Vec3 p)
    {
        Vec3 local = p - frame.Origin;
        return SMath.Atan2(local.Dot(frame.Y), local.Dot(frame.X));
    }

    private static double ParamEllipse(EllipseCurve e, Vec3 p)
    {
        Vec3 local = p - e.Frame.Origin;
        double x = e.SemiAxis1 > 1e-12 ? local.Dot(e.Frame.X) / e.SemiAxis1 : 0;
        double y = e.SemiAxis2 > 1e-12 ? local.Dot(e.Frame.Y) / e.SemiAxis2 : 0;
        return SMath.Atan2(y, x);
    }

    private static Vec3 VertexPosition(Vertex? vertex) =>
        vertex is VertexPoint vp && vp.VertexGeometry is CartesianPoint cp
            ? Placements.ToVec3(cp)
            : Vec3.Zero;
}
