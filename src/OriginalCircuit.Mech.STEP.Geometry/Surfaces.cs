using OriginalCircuit.Mech.STEP.Schema;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Geometry;

/// <summary>
/// Evaluates a parametric surface: the world point and outward unit normal at parameters
/// <c>(u, v)</c>. Angular parameters are in radians, matching STEP.
/// </summary>
public interface ISurfaceEvaluator
{
    /// <summary>The world-space point at <c>(u, v)</c>.</summary>
    Vec3 Evaluate(double u, double v);

    /// <summary>The outward unit normal at <c>(u, v)</c>.</summary>
    Vec3 Normal(double u, double v);

    /// <summary>
    /// The parameters <c>(u, v)</c> that (closest-)map to a world point. The inverse of
    /// <see cref="Evaluate"/>; used to trim a face boundary into the surface's parameter space.
    /// </summary>
    (double U, double V) ProjectToUv(Vec3 worldPoint);

    /// <summary>True if the surface is periodic in <c>u</c> with the returned period (e.g. 2π).</summary>
    bool IsPeriodicU(out double period);

    /// <summary>
    /// True if the surface is periodic in <c>v</c> with the returned period. Defaults to false; the
    /// analytic surfaces here are periodic (if at all) only in <c>u</c>, but a closed B-spline can
    /// be periodic in <c>v</c>.
    /// </summary>
    bool IsPeriodicV(out double period)
    {
        period = 0;
        return false;
    }
}

/// <summary>Builds <see cref="ISurfaceEvaluator"/>s from typed STEP surfaces.</summary>
public static class SurfaceEvaluators
{
    /// <summary>
    /// Creates an evaluator for any supported surface geometry instance — analytic (plane,
    /// cylinder, cone, sphere, torus) or B-spline (including rational complex instances).
    /// Returns null if unsupported.
    /// </summary>
    public static ISurfaceEvaluator? Create(OriginalCircuit.Mech.STEP.Schema.StepInstance? geometry, StepModel model)
    {
        if (NurbsBuilder.TrySurface(geometry, model) is { } nurbs)
        {
            return nurbs;
        }

        return geometry is Surface surface ? Create(surface) : null;
    }

    /// <summary>
    /// Creates an evaluator for an analytic surface, or null if the surface type is not yet
    /// supported (e.g. a B-spline surface, handled via the instance overload).
    /// </summary>
    public static ISurfaceEvaluator? Create(Surface surface)
    {
        return surface switch
        {
            Plane p => new PlaneSurface(Placements.ToFrame(p.Position)),
            CylindricalSurface c => new CylinderSurface(Placements.ToFrame(c.Position), c.Radius),
            ConicalSurface c => new ConeSurface(Placements.ToFrame(c.Position), c.Radius, c.SemiAngle),
            SphericalSurface s => new SphereSurface(Placements.ToFrame(s.Position), s.Radius),
            ToroidalSurface t => new TorusSurface(Placements.ToFrame(t.Position), t.MajorRadius, t.MinorRadius),
            _ => null,
        };
    }
}

/// <summary><c>PLANE</c>: point = O + u·X + v·Y, normal = Z.</summary>
public sealed class PlaneSurface(Frame frame) : ISurfaceEvaluator
{
    /// <summary>The plane's frame.</summary>
    public Frame Frame { get; } = frame;

    /// <inheritdoc/>
    public Vec3 Evaluate(double u, double v) => Frame.PointAt(u, v, 0);

    /// <inheritdoc/>
    public Vec3 Normal(double u, double v) => Frame.Z;

    /// <inheritdoc/>
    public (double U, double V) ProjectToUv(Vec3 worldPoint)
    {
        Vec3 local = worldPoint - Frame.Origin;
        return (local.Dot(Frame.X), local.Dot(Frame.Y));
    }

    /// <inheritdoc/>
    public bool IsPeriodicU(out double period)
    {
        period = 0;
        return false;
    }
}

/// <summary><c>CYLINDRICAL_SURFACE</c>: radius R about the local Z axis.</summary>
public sealed class CylinderSurface(Frame frame, double radius) : ISurfaceEvaluator
{
    /// <summary>The cylinder's frame (Z is the axis).</summary>
    public Frame Frame { get; } = frame;

    /// <summary>The radius.</summary>
    public double Radius { get; } = radius;

    /// <inheritdoc/>
    public Vec3 Evaluate(double u, double v) =>
        Frame.Origin + (Radial(u) * Radius) + (Frame.Z * v);

    /// <inheritdoc/>
    public Vec3 Normal(double u, double v) => Radial(u);

    /// <inheritdoc/>
    public (double U, double V) ProjectToUv(Vec3 worldPoint)
    {
        Vec3 local = worldPoint - Frame.Origin;
        return (SMath.Atan2(local.Dot(Frame.Y), local.Dot(Frame.X)), local.Dot(Frame.Z));
    }

    /// <inheritdoc/>
    public bool IsPeriodicU(out double period)
    {
        period = 2 * SMath.PI;
        return true;
    }

    private Vec3 Radial(double u) => (Frame.X * SMath.Cos(u)) + (Frame.Y * SMath.Sin(u));
}

/// <summary><c>CONICAL_SURFACE</c>: radius R at v=0, half-angle α; radius grows as v·tan α.</summary>
public sealed class ConeSurface(Frame frame, double radius, double semiAngle) : ISurfaceEvaluator
{
    /// <summary>The cone's frame (Z is the axis; the reference radius is at v=0).</summary>
    public Frame Frame { get; } = frame;

    /// <summary>The radius at v=0.</summary>
    public double Radius { get; } = radius;

    /// <summary>The half-angle, in radians.</summary>
    public double SemiAngle { get; } = semiAngle;

    /// <inheritdoc/>
    public Vec3 Evaluate(double u, double v)
    {
        double r = Radius + (v * SMath.Tan(SemiAngle));
        return Frame.Origin + (Radial(u) * r) + (Frame.Z * v);
    }

    /// <inheritdoc/>
    public Vec3 Normal(double u, double v) =>
        ((Radial(u) * SMath.Cos(SemiAngle)) - (Frame.Z * SMath.Sin(SemiAngle))).Normalized();

    /// <inheritdoc/>
    public (double U, double V) ProjectToUv(Vec3 worldPoint)
    {
        Vec3 local = worldPoint - Frame.Origin;
        return (SMath.Atan2(local.Dot(Frame.Y), local.Dot(Frame.X)), local.Dot(Frame.Z));
    }

    /// <inheritdoc/>
    public bool IsPeriodicU(out double period)
    {
        period = 2 * SMath.PI;
        return true;
    }

    private Vec3 Radial(double u) => (Frame.X * SMath.Cos(u)) + (Frame.Y * SMath.Sin(u));
}

/// <summary>
/// <c>SPHERICAL_SURFACE</c>: P = O + R·(cos v·(cos u·X + sin u·Y) + sin v·Z),
/// with u in [0, 2π] and v in [-π/2, π/2].
/// </summary>
public sealed class SphereSurface(Frame frame, double radius) : ISurfaceEvaluator
{
    /// <summary>The sphere's frame (centred at the origin).</summary>
    public Frame Frame { get; } = frame;

    /// <summary>The radius.</summary>
    public double Radius { get; } = radius;

    /// <inheritdoc/>
    public Vec3 Evaluate(double u, double v) => Frame.Origin + (Outward(u, v) * Radius);

    /// <inheritdoc/>
    public Vec3 Normal(double u, double v) => Outward(u, v);

    /// <inheritdoc/>
    public (double U, double V) ProjectToUv(Vec3 worldPoint)
    {
        Vec3 local = worldPoint - Frame.Origin;
        double lx = local.Dot(Frame.X);
        double ly = local.Dot(Frame.Y);
        double lz = local.Dot(Frame.Z);
        double r = local.Length;
        double v = r < 1e-12 ? 0 : SMath.Asin(SMath.Clamp(lz / r, -1.0, 1.0));
        return (SMath.Atan2(ly, lx), v);
    }

    /// <inheritdoc/>
    public bool IsPeriodicU(out double period)
    {
        period = 2 * SMath.PI;
        return true;
    }

    private Vec3 Outward(double u, double v)
    {
        double cv = SMath.Cos(v);
        return (Frame.X * (cv * SMath.Cos(u))) + (Frame.Y * (cv * SMath.Sin(u))) + (Frame.Z * SMath.Sin(v));
    }
}

/// <summary>
/// <c>TOROIDAL_SURFACE</c>: P = O + (R + r·cos v)·(cos u·X + sin u·Y) + r·sin v·Z,
/// where R is the major radius and r the minor (tube) radius.
/// </summary>
public sealed class TorusSurface(Frame frame, double majorRadius, double minorRadius) : ISurfaceEvaluator
{
    /// <summary>The torus frame (Z is the axis of revolution).</summary>
    public Frame Frame { get; } = frame;

    /// <summary>The major radius (centre of tube to axis).</summary>
    public double MajorRadius { get; } = majorRadius;

    /// <summary>The minor (tube) radius.</summary>
    public double MinorRadius { get; } = minorRadius;

    /// <inheritdoc/>
    public Vec3 Evaluate(double u, double v)
    {
        double ring = MajorRadius + (MinorRadius * SMath.Cos(v));
        return Frame.Origin + (Radial(u) * ring) + (Frame.Z * (MinorRadius * SMath.Sin(v)));
    }

    /// <inheritdoc/>
    public Vec3 Normal(double u, double v) =>
        ((Radial(u) * SMath.Cos(v)) + (Frame.Z * SMath.Sin(v))).Normalized();

    /// <inheritdoc/>
    public (double U, double V) ProjectToUv(Vec3 worldPoint)
    {
        Vec3 local = worldPoint - Frame.Origin;
        double lx = local.Dot(Frame.X);
        double ly = local.Dot(Frame.Y);
        double lz = local.Dot(Frame.Z);
        double u = SMath.Atan2(ly, lx);
        double rho = SMath.Sqrt((lx * lx) + (ly * ly)) - MajorRadius;
        return (u, SMath.Atan2(lz, rho));
    }

    /// <inheritdoc/>
    public bool IsPeriodicU(out double period)
    {
        period = 2 * SMath.PI;
        return true;
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The tube angle v is also 2π-periodic; <see cref="ProjectToUv"/> returns it in (−π, π], so a
    /// face on the inner half of the tube straddles the ±π cut and must be unwrapped.
    /// </remarks>
    public bool IsPeriodicV(out double period)
    {
        period = 2 * SMath.PI;
        return true;
    }

    private Vec3 Radial(double u) => (Frame.X * SMath.Cos(u)) + (Frame.Y * SMath.Sin(u));
}
