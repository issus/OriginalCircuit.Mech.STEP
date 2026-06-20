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

        ICurveEvaluator? eval = edge.EdgeGeometry is { } curve ? CurveEvaluators.Create(curve, _model) : null;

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

            default:
                // LINE and (for now) unsupported curves are represented by their chord.
                return [p0, p1];
        }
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
