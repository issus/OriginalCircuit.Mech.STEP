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
