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

            case ParabolaCurve pa:
                // Tangent direction (t, 1) in the frame: the turning angle is Δatan(t).
                return SampleConic(pa.Evaluate, pa.ParameterOf(p0), pa.ParameterOf(p1), t => SMath.Atan(t), p0, p1);

            case HyperbolaCurve h:
                // Tangent direction (a·sinh t, b·cosh t): the turning angle is Δatan2(b·cosh t, a·sinh t).
                return SampleConic(h.Evaluate, h.ParameterOf(p0), h.ParameterOf(p1),
                    t => SMath.Atan2(h.SemiImagAxis * SMath.Cosh(t), h.SemiAxis * SMath.Sinh(t)), p0, p1);

            case NurbsCurve nurbs:
            {
                List<Vec3> pts = ArcLengthSample(nurbs.Evaluate, nurbs.Domain);
                if (pts.Count >= 2)
                {
                    // The curve is sampled in its own parameter direction, which may run opposite to
                    // the edge's start→end. Orient it before snapping the endpoints, or a reversed
                    // curve yields a chord straight from the start vertex to the far end of the curve.
                    if ((pts[0] - p1).LengthSquared < (pts[0] - p0).LengthSquared)
                    {
                        pts.Reverse();
                    }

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

    /// <summary>
    /// Samples an open parabola or hyperbola arc between the parameters of the edge's two vertices,
    /// in the edge's start→end direction whichever way the curve's parameter runs. Conics are
    /// convex with monotone turning, so a few seeds per π/8 of turning plus midpoint-deviation
    /// refinement meet the chord tolerance without the dense arc-length pass used for B-splines
    /// (whose hundreds of near-collinear points would only burden the face triangulator).
    /// </summary>
    private List<Vec3> SampleConic(Func<double, Vec3> f, double t0, double t1, Func<double, double> tangentAngle, Vec3 p0, Vec3 p1)
    {
        double turning = SMath.Abs(tangentAngle(t1) - tangentAngle(t0));
        int seeds = SMath.Clamp((int)SMath.Ceiling(turning / (SMath.PI / 8)), 1, _options.MaxCurveSegments);
        var pts = new List<Vec3> { p0 };
        Vec3 prev = p0;
        for (int i = 1; i <= seeds; i++)
        {
            double lo = t0 + ((t1 - t0) * (i - 1) / seeds), hi = t0 + ((t1 - t0) * i / seeds);
            Vec3 next = i == seeds ? p1 : f(hi);
            Refine(lo, hi, prev, next, 0);
            prev = next;
        }

        return pts;

        void Refine(double lo, double hi, Vec3 plo, Vec3 phi, int depth)
        {
            double mid = (lo + hi) / 2;
            Vec3 pm = f(mid);
            if (depth < 16 && pts.Count < _options.MaxCurveSegments && DistanceToSegment(pm, plo, phi) > _options.ChordTolerance)
            {
                Refine(lo, mid, plo, pm, depth + 1);
                Refine(mid, hi, pm, phi, depth + 1);
            }
            else
            {
                pts.Add(phi);
            }
        }
    }

    /// <summary>
    /// Samples a curve by arc length: a dense parameter pass builds an arc-length table, the curve
    /// is reseeded at uniform 3D spacing, then each seed interval is adaptively refined for accuracy.
    /// Seeding by arc length (not parameter) is what makes this robust to a non-uniform
    /// parameterisation — a tightly wound helix whose midpoint-deviation test would otherwise pass
    /// over a region carrying most of the arc, leaving a chord straight across the part.
    /// </summary>
    private List<Vec3> ArcLengthSample(Func<double, Vec3> f, (double Min, double Max) domain)
    {
        (double t0, double t1) = domain;
        if (t1 - t0 <= 1e-12)
        {
            return [f(t0), f(t1)];
        }

        // Dense parameter sample -> cumulative arc-length table.
        const int dense = 512;
        var tp = new double[dense + 1];
        var pp = new Vec3[dense + 1];
        var arc = new double[dense + 1];
        for (int i = 0; i <= dense; i++)
        {
            tp[i] = t0 + ((t1 - t0) * i / dense);
            pp[i] = f(tp[i]);
            arc[i] = i == 0 ? 0 : arc[i - 1] + (pp[i] - pp[i - 1]).Length;
        }

        double total = arc[dense];
        if (total <= 1e-9)
        {
            return [f(t0), f(t1)];
        }

        // Coarse uniform-arc seed (anti-gap); the adaptive pass then refines for accuracy. Spacing
        // is a modest multiple of the chord tolerance so seed intervals carry bounded curvature.
        double spacing = System.Math.Max(_options.ChordTolerance * 20, 1e-3);
        int n = System.Math.Clamp((int)System.Math.Ceiling(total / spacing), 2, 4000);

        var seedT = new List<double>(n + 1) { t0 };
        int j = 0;
        for (int k = 1; k < n; k++)
        {
            double target = total * k / n;
            while (j < dense && arc[j + 1] < target)
            {
                j++;
            }

            double frac = (target - arc[j]) / System.Math.Max(arc[j + 1] - arc[j], 1e-12);
            seedT.Add(tp[j] + ((tp[j + 1] - tp[j]) * frac));
        }

        seedT.Add(t1);

        var pts = new List<Vec3> { f(seedT[0]) };
        for (int s = 0; s + 1 < seedT.Count; s++)
        {
            Recurse(seedT[s], seedT[s + 1], pts[^1], f(seedT[s + 1]), 0);
        }

        return pts;

        void Recurse(double lo, double hi, Vec3 plo, Vec3 phi, int depth)
        {
            double mid = (lo + hi) / 2;
            Vec3 pm = f(mid);
            if (depth < 18 && DistanceToSegment(pm, plo, phi) > _options.ChordTolerance)
            {
                Recurse(lo, mid, plo, pm, depth + 1);
                Recurse(mid, hi, pm, phi, depth + 1);
            }
            else
            {
                pts.Add(phi);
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
