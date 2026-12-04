using OriginalCircuit.Mech.STEP.Schema;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Geometry;

/// <summary>
/// Evaluates a parametric curve: the world point and tangent at parameter <c>t</c>. Angular
/// parameters are in radians, matching STEP.
/// </summary>
public interface ICurveEvaluator
{
    /// <summary>The world-space point at parameter <c>t</c>.</summary>
    Vec3 Evaluate(double t);

    /// <summary>The (unnormalised) tangent at parameter <c>t</c>.</summary>
    Vec3 Tangent(double t);
}

/// <summary>Builds <see cref="ICurveEvaluator"/>s from typed STEP curves.</summary>
public static class CurveEvaluators
{
    /// <summary>
    /// Creates an evaluator for any supported curve geometry instance — analytic (line, circle,
    /// ellipse, parabola, hyperbola) or B-spline (including rational complex instances). Returns null if unsupported.
    /// </summary>
    public static ICurveEvaluator? Create(OriginalCircuit.Mech.STEP.Schema.StepInstance? geometry, StepModel model)
    {
        if (NurbsBuilder.TryCurve(geometry, model) is { } nurbs)
        {
            return nurbs;
        }

        return geometry is Curve curve ? Create(curve, model) : null;
    }

    /// <summary>
    /// Creates an evaluator for an analytic curve, or null if the curve type is not yet
    /// supported (e.g. a B-spline curve, handled via the instance overload).
    /// </summary>
    public static ICurveEvaluator? Create(Curve curve, StepModel model)
    {
        switch (curve)
        {
            case Line line:
            {
                Vec3 origin = Placements.ToVec3(line.Pnt);
                Vector? vec = line.Dir;
                Vec3 dir = vec is null
                    ? Vec3.Zero
                    : Placements.ToVec3(vec.Orientation).Normalized() * vec.Magnitude;
                return new LineCurve(origin, dir);
            }

            case Circle circle:
            {
                Frame frame = Placements.ToFrame(Placements.ResolvePlacement(circle.Position, model));
                return new CircleCurve(frame, circle.Radius);
            }

            case Ellipse ellipse:
            {
                Frame frame = Placements.ToFrame(Placements.ResolvePlacement(ellipse.Position, model));
                return new EllipseCurve(frame, ellipse.SemiAxis1, ellipse.SemiAxis2);
            }

            case Parabola parabola:
            {
                Frame frame = Placements.ToFrame(Placements.ResolvePlacement(parabola.Position, model));
                return new ParabolaCurve(frame, parabola.FocalDist);
            }

            case Hyperbola hyperbola:
            {
                Frame frame = Placements.ToFrame(Placements.ResolvePlacement(hyperbola.Position, model));
                return new HyperbolaCurve(frame, hyperbola.SemiAxis, hyperbola.SemiImagAxis);
            }

            default:
                return null;
        }
    }
}

/// <summary><c>LINE</c>: P(t) = origin + t·direction.</summary>
public sealed class LineCurve(Vec3 origin, Vec3 direction) : ICurveEvaluator
{
    /// <summary>The line's base point.</summary>
    public Vec3 Origin { get; } = origin;

    /// <summary>The line's direction (length encodes the parameterisation scale).</summary>
    public Vec3 Direction { get; } = direction;

    /// <inheritdoc/>
    public Vec3 Evaluate(double t) => Origin + (Direction * t);

    /// <inheritdoc/>
    public Vec3 Tangent(double t) => Direction;
}

/// <summary><c>CIRCLE</c>: P(t) = O + R·(cos t·X + sin t·Y).</summary>
public sealed class CircleCurve(Frame frame, double radius) : ICurveEvaluator
{
    /// <summary>The circle's frame (the curve lies in the X–Y plane).</summary>
    public Frame Frame { get; } = frame;

    /// <summary>The radius.</summary>
    public double Radius { get; } = radius;

    /// <inheritdoc/>
    public Vec3 Evaluate(double t) =>
        Frame.Origin + (Frame.X * (Radius * SMath.Cos(t))) + (Frame.Y * (Radius * SMath.Sin(t)));

    /// <inheritdoc/>
    public Vec3 Tangent(double t) =>
        (Frame.X * (-Radius * SMath.Sin(t))) + (Frame.Y * (Radius * SMath.Cos(t)));
}

/// <summary><c>ELLIPSE</c>: P(t) = O + a·cos t·X + b·sin t·Y.</summary>
public sealed class EllipseCurve(Frame frame, double semiAxis1, double semiAxis2) : ICurveEvaluator
{
    /// <summary>The ellipse's frame (the curve lies in the X–Y plane).</summary>
    public Frame Frame { get; } = frame;

    /// <summary>The first semi-axis (along local X).</summary>
    public double SemiAxis1 { get; } = semiAxis1;

    /// <summary>The second semi-axis (along local Y).</summary>
    public double SemiAxis2 { get; } = semiAxis2;

    /// <inheritdoc/>
    public Vec3 Evaluate(double t) =>
        Frame.Origin + (Frame.X * (SemiAxis1 * SMath.Cos(t))) + (Frame.Y * (SemiAxis2 * SMath.Sin(t)));

    /// <inheritdoc/>
    public Vec3 Tangent(double t) =>
        (Frame.X * (-SemiAxis1 * SMath.Sin(t))) + (Frame.Y * (SemiAxis2 * SMath.Cos(t)));
}

/// <summary>
/// <c>PARABOLA</c> (ISO 10303-42): P(t) = O + f·t²·X + 2f·t·Y, with f the focal distance; the
/// vertex is at the frame origin and the focus at O + f·X.
/// </summary>
public sealed class ParabolaCurve(Frame frame, double focalDistance) : ICurveEvaluator
{
    /// <summary>The parabola's frame (vertex at the origin, axis along X).</summary>
    public Frame Frame { get; } = frame;

    /// <summary>The focal distance f.</summary>
    public double FocalDistance { get; } = focalDistance;

    /// <inheritdoc/>
    public Vec3 Evaluate(double t) =>
        Frame.Origin + (Frame.X * (FocalDistance * t * t)) + (Frame.Y * (2 * FocalDistance * t));

    /// <inheritdoc/>
    public Vec3 Tangent(double t) => (Frame.X * (2 * FocalDistance * t)) + (Frame.Y * (2 * FocalDistance));

    /// <summary>The parameter of a point on (or near) the curve: t = (p − O)·Y / 2f.</summary>
    public double ParameterOf(Vec3 p) => FocalDistance == 0 ? 0 : (p - Frame.Origin).Dot(Frame.Y) / (2 * FocalDistance);
}

/// <summary>
/// <c>HYPERBOLA</c> (ISO 10303-42): P(t) = O + a·cosh t·X + b·sinh t·Y, the branch on the +X side.
/// </summary>
public sealed class HyperbolaCurve(Frame frame, double semiAxis, double semiImagAxis) : ICurveEvaluator
{
    /// <summary>The hyperbola's frame (centre at the origin, real axis along X).</summary>
    public Frame Frame { get; } = frame;

    /// <summary>The real semi-axis a.</summary>
    public double SemiAxis { get; } = semiAxis;

    /// <summary>The imaginary semi-axis b.</summary>
    public double SemiImagAxis { get; } = semiImagAxis;

    /// <inheritdoc/>
    public Vec3 Evaluate(double t) =>
        Frame.Origin + (Frame.X * (SemiAxis * SMath.Cosh(t))) + (Frame.Y * (SemiImagAxis * SMath.Sinh(t)));

    /// <inheritdoc/>
    public Vec3 Tangent(double t) =>
        (Frame.X * (SemiAxis * SMath.Sinh(t))) + (Frame.Y * (SemiImagAxis * SMath.Cosh(t)));

    /// <summary>The parameter of a point on (or near) the curve: t = asinh((p − O)·Y / b).</summary>
    public double ParameterOf(Vec3 p) => SemiImagAxis == 0 ? 0 : SMath.Asinh((p - Frame.Origin).Dot(Frame.Y) / SemiImagAxis);
}
