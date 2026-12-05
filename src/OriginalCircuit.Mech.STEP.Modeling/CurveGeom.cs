using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>
/// The exact geometry an edge lies on, parameterised as its STEP counterpart. An edge always runs
/// in the direction of increasing curve parameter (it is written with <c>same_sense = .T.</c>).
/// </summary>
public abstract record CurveGeom
{
    /// <summary>The point at parameter <c>t</c>.</summary>
    public abstract Vec3 Evaluate(double t);

    /// <summary>The derivative <c>dC/dt</c> at <c>t</c>.</summary>
    public abstract Vec3 Derivative(double t);

    /// <summary>
    /// The parameter of a point on (or near) the curve. Periodic curves return a value in
    /// <c>(−π, π]</c>.
    /// </summary>
    public abstract double ParameterOf(Vec3 point);

    /// <summary>The distance from a point to the curve.</summary>
    public abstract double DistanceTo(Vec3 point);

    /// <summary>The period of the parameter (2π for conics), or 0 if not periodic.</summary>
    public virtual double Period => 0;

    /// <summary>
    /// Parameters where the curve's component along <paramref name="direction"/> is stationary
    /// (d·C'(t) = 0): the candidates for its extremes. Periodic curves return values within one
    /// period; callers shift them into the edge's range.
    /// </summary>
    public virtual IEnumerable<double> StationaryParameters(Vec3 direction) => [];

    /// <summary>
    /// How many pieces to split the parameter range [t0, t1] into so that each turns through at
    /// most π / <paramref name="piecesPerHalfTurn"/> (one for a straight line).
    /// </summary>
    public virtual int SamplePieces(double t0, double t1, int piecesPerHalfTurn) =>
        SMath.Max(2, (int)SMath.Ceiling((t1 - t0) / SMath.PI * piecesPerHalfTurn));

    /// <summary>The number of pieces for an open curve, from the angle its tangent turns through.</summary>
    private protected int TurningPieces(double t0, double t1, int piecesPerHalfTurn)
    {
        // The tangent of a parabola or hyperbola branch turns monotonically, so the angle between
        // the end tangents is the total turn. Double the count for the uneven parameter speed.
        Vec3 d0 = Derivative(t0).Normalized(), d1 = Derivative(t1).Normalized();
        double turn = SMath.Acos(SMath.Clamp(d0.Dot(d1), -1.0, 1.0));
        return SMath.Max(4, 2 * (int)SMath.Ceiling(turn / SMath.PI * piecesPerHalfTurn));
    }

    /// <summary>Newton iteration for the closest point, solving (C(t) − p)·C'(t) = 0 from a seed.</summary>
    private protected double ClosestDistance(Vec3 point, double seed, Func<double, Vec3> secondDerivative)
    {
        double t = seed;
        for (int i = 0; i < 30; i++)
        {
            Vec3 c = Evaluate(t) - point;
            Vec3 d1 = Derivative(t);
            double f = c.Dot(d1);
            double fp = d1.Dot(d1) + c.Dot(secondDerivative(t));
            if (SMath.Abs(fp) < 1e-300)
            {
                break;
            }

            double step = f / fp;
            t -= step;
            if (SMath.Abs(step) < 1e-15 * SMath.Max(1, SMath.Abs(t)))
            {
                break;
            }
        }

        return (Evaluate(t) - point).Length;
    }

    /// <summary>Stationary parameters of a·cos t·X + b·sin t·Y along d: t = atan2(b·Y·d, a·X·d) (and +π).</summary>
    private protected static IEnumerable<double> TrigStationary(Frame frame, double a, double b, Vec3 d)
    {
        double xk = frame.X.Dot(d) * a, yk = frame.Y.Dot(d) * b;
        if (SMath.Abs(xk) + SMath.Abs(yk) < 1e-300)
        {
            return [];
        }

        double t = SMath.Atan2(yk, xk);
        return [t, t + SMath.PI];
    }
}

/// <summary><c>LINE</c>: C(t) = Origin + t·Direction with a unit direction, so t is arc length.</summary>
public sealed record LineGeom : CurveGeom
{
    /// <summary>Creates a line; the direction is normalised.</summary>
    /// <exception cref="ArgumentException">The direction is zero.</exception>
    public LineGeom(Vec3 origin, Vec3 direction)
    {
        Vec3 unit = direction.Normalized();
        if (unit.LengthSquared == 0)
        {
            throw new ArgumentException("A line needs a non-zero direction.", nameof(direction));
        }

        Origin = origin;
        Direction = unit;
    }

    /// <summary>A point on the line (t = 0).</summary>
    public Vec3 Origin { get; }

    /// <summary>The unit direction.</summary>
    public Vec3 Direction { get; }

    /// <inheritdoc/>
    public override Vec3 Evaluate(double t) => Origin + (Direction * t);

    /// <inheritdoc/>
    public override Vec3 Derivative(double t) => Direction;

    /// <inheritdoc/>
    public override double ParameterOf(Vec3 point) => (point - Origin).Dot(Direction);

    /// <inheritdoc/>
    public override double DistanceTo(Vec3 point) => (point - Evaluate(ParameterOf(point))).Length;

    /// <inheritdoc/>
    public override int SamplePieces(double t0, double t1, int piecesPerHalfTurn) => 1;
}

/// <summary><c>CIRCLE</c>: C(t) = O + R·(cos t·X + sin t·Y), counter-clockwise about the frame's Z.</summary>
public sealed record CircleGeom(Frame Frame, double Radius) : CurveGeom
{
    /// <inheritdoc/>
    public override Vec3 Evaluate(double t) =>
        Frame.Origin + (((Frame.X * SMath.Cos(t)) + (Frame.Y * SMath.Sin(t))) * Radius);

    /// <inheritdoc/>
    public override Vec3 Derivative(double t) =>
        ((Frame.Y * SMath.Cos(t)) - (Frame.X * SMath.Sin(t))) * Radius;

    /// <inheritdoc/>
    public override double ParameterOf(Vec3 point)
    {
        Vec3 d = point - Frame.Origin;
        return SMath.Atan2(d.Dot(Frame.Y), d.Dot(Frame.X));
    }

    /// <inheritdoc/>
    public override double DistanceTo(Vec3 point)
    {
        // Split into the out-of-plane offset h and the in-plane radial offset (ρ − R).
        Vec3 d = point - Frame.Origin;
        double h = d.Dot(Frame.Z);
        double rho = (d - (Frame.Z * h)).Length;
        return SMath.Sqrt((h * h) + ((rho - Radius) * (rho - Radius)));
    }

    /// <inheritdoc/>
    public override double Period => 2 * SMath.PI;

    /// <inheritdoc/>
    public override IEnumerable<double> StationaryParameters(Vec3 direction) => TrigStationary(Frame, Radius, Radius, direction);
}

/// <summary>
/// <c>ELLIPSE</c>: C(t) = O + a·cos t·X + b·sin t·Y, counter-clockwise about the frame's Z, with
/// semi-axes a (along X) and b (along Y).
/// </summary>
public sealed record EllipseGeom(Frame Frame, double SemiAxis1, double SemiAxis2) : CurveGeom
{
    /// <inheritdoc/>
    public override Vec3 Evaluate(double t) =>
        Frame.Origin + (Frame.X * (SemiAxis1 * SMath.Cos(t))) + (Frame.Y * (SemiAxis2 * SMath.Sin(t)));

    /// <inheritdoc/>
    public override Vec3 Derivative(double t) =>
        (Frame.Y * (SemiAxis2 * SMath.Cos(t))) - (Frame.X * (SemiAxis1 * SMath.Sin(t)));

    /// <inheritdoc/>
    public override double ParameterOf(Vec3 point)
    {
        // Exact for points on the ellipse: (x/a, y/b) = (cos t, sin t).
        Vec3 d = point - Frame.Origin;
        return SMath.Atan2(d.Dot(Frame.Y) / SemiAxis2, d.Dot(Frame.X) / SemiAxis1);
    }

    /// <inheritdoc/>
    /// <inheritdoc/>
    /// <remarks>Newton from the eccentric-angle guess; C''(t) = −(C(t) − O) for an ellipse.</remarks>
    public override double DistanceTo(Vec3 point) => ClosestDistance(point, ParameterOf(point), t => Frame.Origin - Evaluate(t));

    /// <inheritdoc/>
    public override double Period => 2 * SMath.PI;

    /// <inheritdoc/>
    public override IEnumerable<double> StationaryParameters(Vec3 direction) => TrigStationary(Frame, SemiAxis1, SemiAxis2, direction);
}

/// <summary>
/// <c>PARABOLA</c>: C(t) = O + f·t²·X + 2f·t·Y, with focal distance f, vertex at O and the axis
/// of symmetry along X (opening towards +X).
/// </summary>
public sealed record ParabolaGeom(Frame Frame, double FocalDistance) : CurveGeom
{
    /// <inheritdoc/>
    public override Vec3 Evaluate(double t) =>
        Frame.Origin + (Frame.X * (FocalDistance * t * t)) + (Frame.Y * (2 * FocalDistance * t));

    /// <inheritdoc/>
    public override Vec3 Derivative(double t) => (Frame.X * (2 * FocalDistance * t)) + (Frame.Y * (2 * FocalDistance));

    /// <inheritdoc/>
    public override double ParameterOf(Vec3 point) => (point - Frame.Origin).Dot(Frame.Y) / (2 * FocalDistance);

    /// <inheritdoc/>
    public override double DistanceTo(Vec3 point) => ClosestDistance(point, ParameterOf(point), _ => Frame.X * (2 * FocalDistance));

    /// <inheritdoc/>
    public override IEnumerable<double> StationaryParameters(Vec3 direction)
    {
        // d·C'(t) = 2f·(t·X·d + Y·d) = 0.
        double xk = Frame.X.Dot(direction);
        return SMath.Abs(xk) < 1e-300 ? [] : [-Frame.Y.Dot(direction) / xk];
    }

    /// <inheritdoc/>
    public override int SamplePieces(double t0, double t1, int piecesPerHalfTurn) => TurningPieces(t0, t1, piecesPerHalfTurn);
}

/// <summary>
/// <c>HYPERBOLA</c>: C(t) = O + a·cosh t·X + b·sinh t·Y, the branch on the +X side of the centre
/// O, with transverse semi-axis a along X and imaginary semi-axis b along Y.
/// </summary>
public sealed record HyperbolaGeom(Frame Frame, double SemiAxis, double SemiImagAxis) : CurveGeom
{
    /// <inheritdoc/>
    public override Vec3 Evaluate(double t) =>
        Frame.Origin + (Frame.X * (SemiAxis * SMath.Cosh(t))) + (Frame.Y * (SemiImagAxis * SMath.Sinh(t)));

    /// <inheritdoc/>
    public override Vec3 Derivative(double t) =>
        (Frame.X * (SemiAxis * SMath.Sinh(t))) + (Frame.Y * (SemiImagAxis * SMath.Cosh(t)));

    /// <inheritdoc/>
    public override double ParameterOf(Vec3 point) => SMath.Asinh((point - Frame.Origin).Dot(Frame.Y) / SemiImagAxis);

    /// <inheritdoc/>
    /// <remarks>C''(t) = C(t) − O for a hyperbola.</remarks>
    public override double DistanceTo(Vec3 point) => ClosestDistance(point, ParameterOf(point), t => Evaluate(t) - Frame.Origin);

    /// <inheritdoc/>
    public override IEnumerable<double> StationaryParameters(Vec3 direction)
    {
        // d·C'(t) = a·sinh t·X·d + b·cosh t·Y·d = 0  ⇒  tanh t = −b·Y·d / (a·X·d).
        double xk = SemiAxis * Frame.X.Dot(direction), yk = SemiImagAxis * Frame.Y.Dot(direction);
        if (SMath.Abs(xk) < 1e-300 || SMath.Abs(yk / xk) >= 1)
        {
            return [];
        }

        return [SMath.Atanh(-yk / xk)];
    }

    /// <inheritdoc/>
    public override int SamplePieces(double t0, double t1, int piecesPerHalfTurn) => TurningPieces(t0, t1, piecesPerHalfTurn);
}

/// <summary>
/// <c>B_SPLINE_CURVE_WITH_KNOTS</c> of degree 3, held in Bézier form: span i runs over
/// [Breaks[i], Breaks[i + 1]] with control points Points[3i] … Points[3i + 3], so each break is a
/// knot of multiplicity 3 (4 at the ends). The kernel builds these only for curves with no
/// closed form, chiefly where two blends meet: the intersection of a torus and a cylinder, say.
/// <see cref="Hermite"/> interpolates points that lie on the curve with their unit tangents, and
/// the parameter is (very nearly) arc length.
/// </summary>
public sealed record SplineGeom : CurveGeom
{
    private readonly Vec3[] _points;
    private readonly double[] _breaks;

    /// <summary>Creates a spline from its Bézier control points (3 per span, plus one) and the span breaks.</summary>
    /// <exception cref="ArgumentException">The counts do not match, or the breaks do not increase.</exception>
    public SplineGeom(IReadOnlyList<Vec3> points, IReadOnlyList<double> breaks)
    {
        ArgumentNullException.ThrowIfNull(points);
        ArgumentNullException.ThrowIfNull(breaks);
        if (breaks.Count < 2 || points.Count != (3 * (breaks.Count - 1)) + 1)
        {
            throw new ArgumentException("A cubic spline in Bézier form needs 3·spans + 1 points and spans + 1 breaks.", nameof(points));
        }

        for (int i = 1; i < breaks.Count; i++)
        {
            if (!(breaks[i] > breaks[i - 1]))
            {
                throw new ArgumentException("The breaks must increase.", nameof(breaks));
            }
        }

        _points = [.. points];
        _breaks = [.. breaks];
    }

    /// <summary>The Bézier control points: span i uses Points[3i] … Points[3i + 3].</summary>
    public IReadOnlyList<Vec3> Points => _points;

    /// <summary>The parameters where the spans meet, from the start to the end of the curve.</summary>
    public IReadOnlyList<double> Breaks => _breaks;

    /// <summary>The number of cubic spans.</summary>
    public int Spans => _breaks.Length - 1;

    /// <summary>
    /// The piecewise cubic Hermite interpolant through <paramref name="points"/> with unit tangents
    /// <paramref name="tangents"/>, parameterised by accumulated chord length with unit speed at
    /// every point: span i has length Lᵢ = |Pᵢ₊₁ − Pᵢ| and control points Pᵢ, Pᵢ + Tᵢ·Lᵢ/3,
    /// Pᵢ₊₁ − Tᵢ₊₁·Lᵢ/3, Pᵢ₊₁. The tangents match across the breaks (C¹), and the error from a smooth
    /// curve with those points and tangents is of order L⁴.
    /// </summary>
    public static SplineGeom Hermite(IReadOnlyList<Vec3> points, IReadOnlyList<Vec3> tangents)
    {
        ArgumentNullException.ThrowIfNull(points);
        ArgumentNullException.ThrowIfNull(tangents);
        if (points.Count < 2 || tangents.Count != points.Count)
        {
            throw new ArgumentException("Hermite interpolation needs at least two points, each with a tangent.", nameof(points));
        }

        var control = new List<Vec3>((3 * points.Count) - 2) { points[0] };
        var breaks = new List<double>(points.Count) { 0 };
        for (int i = 0; i + 1 < points.Count; i++)
        {
            double l = (points[i + 1] - points[i]).Length;
            control.Add(points[i] + (tangents[i].Normalized() * (l / 3)));
            control.Add(points[i + 1] - (tangents[i + 1].Normalized() * (l / 3)));
            control.Add(points[i + 1]);
            breaks.Add(breaks[^1] + l);
        }

        return new SplineGeom(control, breaks);
    }

    /// <summary>The span containing t (the end spans extend beyond the curve), and the local s in [0, 1] within it.</summary>
    private (int Span, double S, double Length) Locate(double t)
    {
        int i = Array.BinarySearch(_breaks, t);
        i = i >= 0 ? i : ~i - 1;
        i = SMath.Clamp(i, 0, Spans - 1);
        double l = _breaks[i + 1] - _breaks[i];
        return (i, (t - _breaks[i]) / l, l);
    }

    /// <inheritdoc/>
    public override Vec3 Evaluate(double t)
    {
        (int i, double s, _) = Locate(t);
        double u = 1 - s;
        return (_points[3 * i] * (u * u * u)) + (_points[(3 * i) + 1] * (3 * u * u * s)) + (_points[(3 * i) + 2] * (3 * u * s * s)) + (_points[(3 * i) + 3] * (s * s * s));
    }

    /// <inheritdoc/>
    public override Vec3 Derivative(double t)
    {
        // dB/ds = 3[(1−s)²(B₁ − B₀) + 2s(1−s)(B₂ − B₁) + s²(B₃ − B₂)], and dt = L·ds.
        (int i, double s, double l) = Locate(t);
        Vec3 d0 = _points[(3 * i) + 1] - _points[3 * i], d1 = _points[(3 * i) + 2] - _points[(3 * i) + 1], d2 = _points[(3 * i) + 3] - _points[(3 * i) + 2];
        double u = 1 - s;
        return ((d0 * (u * u)) + (d1 * (2 * s * u)) + (d2 * (s * s))) * (3 / l);
    }

    private Vec3 SecondDerivative(double t)
    {
        (int i, double s, double l) = Locate(t);
        Vec3 d0 = _points[(3 * i) + 1] - _points[3 * i], d1 = _points[(3 * i) + 2] - _points[(3 * i) + 1], d2 = _points[(3 * i) + 3] - _points[(3 * i) + 2];
        return (((d1 - d0) * (1 - s)) + ((d2 - d1) * s)) * (6 / (l * l));
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The closest point: each span is sampled for a seed, then refined by Newton's method on
    /// (C(t) − p)·C'(t) = 0, kept within the curve's own parameter range.
    /// </remarks>
    public override double ParameterOf(Vec3 point)
    {
        double best = _breaks[0], bestD = double.MaxValue;
        for (int i = 0; i < Spans; i++)
        {
            for (int k = 0; k <= 8; k++)
            {
                double t = _breaks[i] + ((_breaks[i + 1] - _breaks[i]) * k / 8);
                double d = (Evaluate(t) - point).LengthSquared;
                if (d < bestD)
                {
                    bestD = d;
                    best = t;
                }
            }
        }

        double lo = _breaks[0], hi = _breaks[^1];
        for (int iter = 0; iter < 30; iter++)
        {
            Vec3 c = Evaluate(best) - point, d1 = Derivative(best);
            double f = c.Dot(d1), fp = d1.Dot(d1) + c.Dot(SecondDerivative(best));
            if (SMath.Abs(fp) < 1e-300)
            {
                break;
            }

            double next = SMath.Clamp(best - (f / fp), lo, hi);
            if (SMath.Abs(next - best) < 1e-15 * SMath.Max(1, SMath.Abs(best)))
            {
                best = next;
                break;
            }

            best = next;
        }

        return best;
    }

    /// <inheritdoc/>
    public override double DistanceTo(Vec3 point) => (Evaluate(ParameterOf(point)) - point).Length;

    /// <inheritdoc/>
    public override IEnumerable<double> StationaryParameters(Vec3 direction)
    {
        // Per span d·C'(s) is a quadratic in Bernstein form: a(1−s)² + 2b·s(1−s) + c·s².
        var result = new List<double>();
        for (int i = 0; i < Spans; i++)
        {
            double a = (_points[(3 * i) + 1] - _points[3 * i]).Dot(direction);
            double b = (_points[(3 * i) + 2] - _points[(3 * i) + 1]).Dot(direction);
            double c = (_points[(3 * i) + 3] - _points[(3 * i) + 2]).Dot(direction);
            double qa = a - (2 * b) + c, qb = 2 * (b - a), qc = a;
            var roots = new List<double>(2);
            if (SMath.Abs(qa) < 1e-14 * (SMath.Abs(a) + SMath.Abs(b) + SMath.Abs(c) + 1e-300))
            {
                if (SMath.Abs(qb) > 1e-300)
                {
                    roots.Add(-qc / qb);
                }
            }
            else
            {
                double disc = (qb * qb) - (4 * qa * qc);
                if (disc >= 0)
                {
                    double sq = SMath.Sqrt(disc);
                    roots.Add((-qb - sq) / (2 * qa));
                    roots.Add((-qb + sq) / (2 * qa));
                }
            }

            foreach (double s in roots)
            {
                if (s >= 0 && s <= 1)
                {
                    result.Add(_breaks[i] + ((_breaks[i + 1] - _breaks[i]) * s));
                }
            }
        }

        return result;
    }

    /// <inheritdoc/>
    public override int SamplePieces(double t0, double t1, int piecesPerHalfTurn)
    {
        int spans = 0;
        for (int i = 0; i < Spans; i++)
        {
            if (_breaks[i + 1] > SMath.Min(t0, t1) && _breaks[i] < SMath.Max(t0, t1))
            {
                spans++;
            }
        }

        return SMath.Max(2, SMath.Max(spans, TurningPieces(t0, t1, piecesPerHalfTurn)));
    }
}
