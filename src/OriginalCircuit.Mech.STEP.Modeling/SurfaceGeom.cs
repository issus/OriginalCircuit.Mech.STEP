using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>
/// The exact geometry a face lies on. Every surface is placed by an orthonormal right-handed
/// <see cref="Frame"/> and parameterised exactly as its STEP counterpart, so the kernel and the
/// written file agree on <c>(u, v)</c>. For every surface the natural normal
/// <c>∂S/∂u × ∂S/∂v</c> points "outward" (away from the axis / centre); a face uses its sense flag
/// to point the other way.
/// </summary>
/// <param name="Frame">The surface placement.</param>
public abstract record SurfaceGeom(Frame Frame)
{
    /// <summary>The point at parameters <c>(u, v)</c>.</summary>
    public abstract Vec3 Evaluate(double u, double v);

    /// <summary>The first partial derivatives <c>(∂S/∂u, ∂S/∂v)</c> at <c>(u, v)</c>.</summary>
    public abstract (Vec3 Du, Vec3 Dv) Derivatives(double u, double v);

    /// <summary>
    /// The parameters of a point on (or near) the surface. Periodic parameters are returned in
    /// <c>(−π, π]</c>; callers unwrap them as needed.
    /// </summary>
    public abstract (double U, double V) Project(Vec3 point);

    /// <summary>The distance from a point to the surface.</summary>
    public abstract double DistanceTo(Vec3 point);

    /// <summary>The period of <c>u</c> (2π for surfaces of revolution), or 0 if not periodic.</summary>
    public virtual double PeriodU => 0;

    /// <summary>The period of <c>v</c> (2π for a torus), or 0 if not periodic.</summary>
    public virtual double PeriodV => 0;

    /// <summary>The unit natural normal <c>∂S/∂u × ∂S/∂v</c> at <c>(u, v)</c>.</summary>
    public Vec3 Normal(double u, double v)
    {
        (Vec3 du, Vec3 dv) = Derivatives(u, v);
        return du.Cross(dv).Normalized();
    }

    /// <summary>A unit radial direction <c>cos u·X + sin u·Y</c> in the frame's XY plane.</summary>
    private protected Vec3 Radial(double u) => (Frame.X * SMath.Cos(u)) + (Frame.Y * SMath.Sin(u));

    /// <summary>The derivative of <see cref="Radial"/>: <c>−sin u·X + cos u·Y</c>.</summary>
    private protected Vec3 Tangential(double u) => (Frame.Y * SMath.Cos(u)) - (Frame.X * SMath.Sin(u));

    /// <summary>The point in frame-local coordinates.</summary>
    private protected (double X, double Y, double Z) Local(Vec3 p)
    {
        Vec3 d = p - Frame.Origin;
        return (d.Dot(Frame.X), d.Dot(Frame.Y), d.Dot(Frame.Z));
    }
}

/// <summary><c>PLANE</c>: S(u, v) = O + u·X + v·Y; normal +Z.</summary>
public sealed record PlaneGeom(Frame Frame) : SurfaceGeom(Frame)
{
    /// <inheritdoc/>
    public override Vec3 Evaluate(double u, double v) => Frame.PointAt(u, v, 0);

    /// <inheritdoc/>
    public override (Vec3 Du, Vec3 Dv) Derivatives(double u, double v) => (Frame.X, Frame.Y);

    /// <inheritdoc/>
    public override (double U, double V) Project(Vec3 point)
    {
        (double x, double y, _) = Local(point);
        return (x, y);
    }

    /// <inheritdoc/>
    public override double DistanceTo(Vec3 point) => SMath.Abs(Local(point).Z);
}

/// <summary><c>CYLINDRICAL_SURFACE</c>: S(u, v) = O + R·(cos u·X + sin u·Y) + v·Z.</summary>
public sealed record CylinderGeom(Frame Frame, double Radius) : SurfaceGeom(Frame)
{
    /// <inheritdoc/>
    public override Vec3 Evaluate(double u, double v) => Frame.Origin + (Radial(u) * Radius) + (Frame.Z * v);

    /// <inheritdoc/>
    public override (Vec3 Du, Vec3 Dv) Derivatives(double u, double v) => (Tangential(u) * Radius, Frame.Z);

    /// <inheritdoc/>
    public override (double U, double V) Project(Vec3 point)
    {
        (double x, double y, double z) = Local(point);
        return (SMath.Atan2(y, x), z);
    }

    /// <inheritdoc/>
    public override double DistanceTo(Vec3 point)
    {
        (double x, double y, _) = Local(point);
        return SMath.Abs(SMath.Sqrt((x * x) + (y * y)) - Radius);
    }

    /// <inheritdoc/>
    public override double PeriodU => 2 * SMath.PI;
}

/// <summary>
/// <c>CONICAL_SURFACE</c>: S(u, v) = O + (R + v·tan α)·(cos u·X + sin u·Y) + v·Z, where R is the
/// radius at v = 0 and α the semi-angle (radians). v is the axial distance, as in STEP.
/// </summary>
public sealed record ConeGeom(Frame Frame, double Radius, double SemiAngle) : SurfaceGeom(Frame)
{
    /// <inheritdoc/>
    public override Vec3 Evaluate(double u, double v) =>
        Frame.Origin + (Radial(u) * (Radius + (v * SMath.Tan(SemiAngle)))) + (Frame.Z * v);

    /// <inheritdoc/>
    public override (Vec3 Du, Vec3 Dv) Derivatives(double u, double v)
    {
        double tan = SMath.Tan(SemiAngle);
        return (Tangential(u) * (Radius + (v * tan)), (Radial(u) * tan) + Frame.Z);
    }

    /// <inheritdoc/>
    public override (double U, double V) Project(Vec3 point)
    {
        (double x, double y, double z) = Local(point);
        return (SMath.Atan2(y, x), z);
    }

    /// <inheritdoc/>
    public override double DistanceTo(Vec3 point)
    {
        // In the half-plane through the axis the cone is the line ρ = R + h·tan α; the distance
        // from (ρ, h) to it is |ρ − R − h·tan α|·cos α.
        (double x, double y, double z) = Local(point);
        double rho = SMath.Sqrt((x * x) + (y * y));
        return SMath.Abs(rho - Radius - (z * SMath.Tan(SemiAngle))) * SMath.Cos(SemiAngle);
    }

    /// <inheritdoc/>
    public override double PeriodU => 2 * SMath.PI;
}

/// <summary>
/// <c>SPHERICAL_SURFACE</c>: S(u, v) = O + R·(cos v·(cos u·X + sin u·Y) + sin v·Z),
/// u ∈ (−π, π], v ∈ [−π/2, π/2].
/// </summary>
public sealed record SphereGeom(Frame Frame, double Radius) : SurfaceGeom(Frame)
{
    /// <inheritdoc/>
    public override Vec3 Evaluate(double u, double v) =>
        Frame.Origin + (((Radial(u) * SMath.Cos(v)) + (Frame.Z * SMath.Sin(v))) * Radius);

    /// <inheritdoc/>
    public override (Vec3 Du, Vec3 Dv) Derivatives(double u, double v) =>
        (Tangential(u) * (Radius * SMath.Cos(v)), ((Frame.Z * SMath.Cos(v)) - (Radial(u) * SMath.Sin(v))) * Radius);

    /// <inheritdoc/>
    public override (double U, double V) Project(Vec3 point)
    {
        (double x, double y, double z) = Local(point);
        double r = SMath.Sqrt((x * x) + (y * y) + (z * z));
        double v = r < 1e-300 ? 0 : SMath.Asin(SMath.Clamp(z / r, -1.0, 1.0));
        return (SMath.Atan2(y, x), v);
    }

    /// <inheritdoc/>
    public override double DistanceTo(Vec3 point) => SMath.Abs((point - Frame.Origin).Length - Radius);

    /// <inheritdoc/>
    public override double PeriodU => 2 * SMath.PI;
}

/// <summary>
/// <c>TOROIDAL_SURFACE</c>: S(u, v) = O + (R + r·cos v)·(cos u·X + sin u·Y) + r·sin v·Z, with
/// major radius R and minor (tube) radius r.
/// </summary>
public sealed record TorusGeom(Frame Frame, double MajorRadius, double MinorRadius) : SurfaceGeom(Frame)
{
    /// <inheritdoc/>
    public override Vec3 Evaluate(double u, double v) =>
        Frame.Origin + (Radial(u) * (MajorRadius + (MinorRadius * SMath.Cos(v)))) + (Frame.Z * (MinorRadius * SMath.Sin(v)));

    /// <inheritdoc/>
    public override (Vec3 Du, Vec3 Dv) Derivatives(double u, double v) =>
        (Tangential(u) * (MajorRadius + (MinorRadius * SMath.Cos(v))),
         ((Frame.Z * SMath.Cos(v)) - (Radial(u) * SMath.Sin(v))) * MinorRadius);

    /// <inheritdoc/>
    public override (double U, double V) Project(Vec3 point)
    {
        (double x, double y, double z) = Local(point);
        double rho = SMath.Sqrt((x * x) + (y * y)) - MajorRadius;
        return (SMath.Atan2(y, x), SMath.Atan2(z, rho));
    }

    /// <inheritdoc/>
    public override double DistanceTo(Vec3 point)
    {
        (double x, double y, double z) = Local(point);
        double rho = SMath.Sqrt((x * x) + (y * y)) - MajorRadius;
        return SMath.Abs(SMath.Sqrt((rho * rho) + (z * z)) - MinorRadius);
    }

    /// <inheritdoc/>
    public override double PeriodU => 2 * SMath.PI;

    /// <inheritdoc/>
    public override double PeriodV => 2 * SMath.PI;
}
