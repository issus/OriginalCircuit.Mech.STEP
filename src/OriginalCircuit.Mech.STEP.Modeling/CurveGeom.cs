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
    public override double DistanceTo(Vec3 point)
    {
        // Newton iteration on f(t) = (C(t) − p)·C'(t) = 0, seeded with the eccentric-angle guess.
        double t = ParameterOf(point);
        for (int i = 0; i < 20; i++)
        {
            Vec3 c = Evaluate(t) - point;
            Vec3 d1 = Derivative(t);
            Vec3 d2 = Frame.Origin - Evaluate(t); // C''(t) = −(C(t) − O) for an ellipse
            double f = c.Dot(d1);
            double fp = d1.Dot(d1) + c.Dot(d2);
            if (SMath.Abs(fp) < 1e-300)
            {
                break;
            }

            double step = f / fp;
            t -= step;
            if (SMath.Abs(step) < 1e-15)
            {
                break;
            }
        }

        return (Evaluate(t) - point).Length;
    }

    /// <inheritdoc/>
    public override double Period => 2 * SMath.PI;
}
