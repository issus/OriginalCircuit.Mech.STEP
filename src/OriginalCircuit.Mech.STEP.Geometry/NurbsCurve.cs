using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Geometry;

/// <summary>
/// A (possibly rational) B-spline curve evaluator. Rational curves are handled with homogeneous
/// control points (w·P, w); the result is divided through by the homogeneous weight.
/// </summary>
public sealed class NurbsCurve : ICurveEvaluator
{
    private readonly int _degree;
    private readonly double[] _knots;
    private readonly Vec3[] _points;
    private readonly double[] _weights;
    private readonly int _n; // last control-point index

    /// <summary>
    /// Creates a B-spline curve. <paramref name="weights"/> may be null for a non-rational curve.
    /// </summary>
    public NurbsCurve(int degree, IReadOnlyList<Vec3> controlPoints, double[] knots, IReadOnlyList<double>? weights = null)
    {
        _degree = degree;
        _knots = knots;
        _points = [.. controlPoints];
        _n = _points.Length - 1;
        _weights = new double[_points.Length];
        for (int i = 0; i < _points.Length; i++)
        {
            _weights[i] = weights is not null && i < weights.Count ? weights[i] : 1.0;
        }
    }

    /// <summary>The valid parameter domain.</summary>
    public (double Min, double Max) Domain => BSplineMath.Domain(_n, _degree, _knots);

    /// <inheritdoc/>
    public Vec3 Evaluate(double t)
    {
        (double min, double max) = Domain;
        t = SMath.Clamp(t, min, max);

        int span = BSplineMath.FindSpan(_n, _degree, t, _knots);
        double[] basis = BSplineMath.BasisFunctions(span, t, _degree, _knots);

        double x = 0, y = 0, z = 0, w = 0;
        for (int i = 0; i <= _degree; i++)
        {
            int idx = span - _degree + i;
            double wi = _weights[idx];
            double b = basis[i] * wi;
            x += b * _points[idx].X;
            y += b * _points[idx].Y;
            z += b * _points[idx].Z;
            w += b;
        }

        return w == 0 ? new Vec3(x, y, z) : new Vec3(x / w, y / w, z / w);
    }

    /// <inheritdoc/>
    public Vec3 Tangent(double t)
    {
        (double min, double max) = Domain;
        double span = max - min;
        double h = SMath.Max(span * 1e-6, 1e-9);
        double a = SMath.Clamp(t - h, min, max);
        double b = SMath.Clamp(t + h, min, max);
        return (Evaluate(b) - Evaluate(a)) / (b - a);
    }
}
