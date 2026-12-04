using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>
/// Exact intersections of planes with cones (and cylinders) as conic curves, oriented to run
/// between two given points. These are the edges where drafted walls meet each other.
/// </summary>
internal static class Conics
{
    /// <summary>
    /// A right circular cone (or cylinder when <see cref="Slope"/> is 0) about the axis through
    /// <see cref="Origin"/> along unit <see cref="Axis"/>: radius ρ(z) = <see cref="Radius"/> +
    /// <see cref="Slope"/>·z, with z the axial distance from the origin.
    /// </summary>
    public readonly record struct Cone(Vec3 Origin, Vec3 Axis, double Radius, double Slope);

    /// <summary>
    /// The plane through <paramref name="p0"/> containing both cones' intersection, for two cones
    /// with parallel axes and equal |slope|. Subtracting their equations
    /// |p − cᵢ|² = (Rᵢ + kᵢ·z)² leaves an equation linear in p when k₁² = k₂² (the radical plane).
    /// </summary>
    public static Vec3? RadicalPlaneNormal(Cone a, Cone b)
    {
        // Express b's origin in a's axial coordinate so both use the same z.
        Vec3 z = a.Axis;
        double shift = (b.Origin - a.Origin).Dot(z);
        double rb = b.Radius - (b.Slope * shift); // b's radius at a's z = 0
        Vec3 ca = a.Origin, cb = b.Origin - (z * shift);

        // 2·p·(cb − ca) − 2·z·(Ra·ka − Rb·kb) + const = 0 (horizontal part from the centres).
        Vec3 n = (cb - ca) - (z * ((a.Radius * a.Slope) - (rb * b.Slope)));
        return n.Length <= 1e-12 ? null : n.Normalized();
    }

    /// <summary>
    /// The curve where the plane through <paramref name="q"/> with unit normal <paramref name="n"/>
    /// cuts the cone, as an edge curve from <paramref name="p0"/> to <paramref name="p1"/> (both on
    /// the curve). Returns null if the section is degenerate (a pair of lines or a point).
    /// </summary>
    /// <remarks>
    /// In the plane, write p = q + s·e₁ + u·e₂ with e₁ the axis projected into the plane and e₂ =
    /// n × e₁ perpendicular to the axis. Substituting into |p_h|² = (R + k·z)² gives
    /// A·s² + u² + 2D·s + 2E·u + F = 0 with no s·u term (e₂ ⟂ the axis and ⟂ e₁'s radial part).
    /// A &gt; 0 is an ellipse, A &lt; 0 a hyperbola and A = 0 a parabola.
    /// </remarks>
    public static CurveGeom? PlaneSection(Vec3 q, Vec3 n, Cone cone, Vec3 p0, Vec3 p1)
    {
        Vec3 z = cone.Axis;
        double k = cone.Slope;
        Vec3 qr = q - cone.Origin;
        double qz = qr.Dot(z);
        Vec3 qh = qr - (z * qz);

        Vec3 e1 = (z - (n * z.Dot(n))).Normalized();
        if (e1.LengthSquared == 0)
        {
            return null; // the plane is perpendicular to the axis: a circle (not a corner edge)
        }

        Vec3 e2 = n.Cross(e1).Normalized();
        double a1z = e1.Dot(z);
        Vec3 a1h = e1 - (z * a1z);
        double rq = cone.Radius + (k * qz);

        double a = a1h.Dot(a1h) - (k * k * a1z * a1z);
        double d = qh.Dot(a1h) - (k * a1z * rq);
        double e = qh.Dot(e2);
        double f = qh.Dot(qh) - (rq * rq);

        double scale = SMath.Max(1e-300, a1h.Dot(a1h) + (k * k * a1z * a1z));
        if (SMath.Abs(a) <= 1e-10 * scale)
        {
            // Parabola: (u + E)² = −2D·(s − s_v), s_v = (E² − F) / 2D; focal distance |D| / 2.
            if (SMath.Abs(d) <= 1e-15)
            {
                return null;
            }

            double sv = ((e * e) - f) / (2 * d);
            Vec3 vertex = q + (e1 * sv) - (e2 * e);
            Vec3 axisX = e1 * -SMath.Sign(d);
            return OrientParabola(vertex, axisX, e2, SMath.Abs(d) / 2, p0, p1);
        }

        double s0 = -d / a, u0 = -e;
        double kk = (d * d / a) + (e * e) - f; // A·(s − s0)² + (u − u0)² = K
        Vec3 centre = q + (e1 * s0) + (e2 * u0);
        if (a > 0)
        {
            if (kk <= 0)
            {
                return null;
            }

            return OrientEllipse(centre, e1, e2, SMath.Sqrt(kk / a), SMath.Sqrt(kk), p0, p1);
        }

        double absA = -a;
        if (SMath.Abs(kk) <= 1e-14 * SMath.Max(1, f * f))
        {
            return null; // the plane passes through the apex: two lines
        }

        return kk > 0
            ? OrientHyperbola(centre, e2, e1, SMath.Sqrt(kk), SMath.Sqrt(kk / absA), p0, p1)
            : OrientHyperbola(centre, e1, e2, SMath.Sqrt(-kk / absA), SMath.Sqrt(-kk), p0, p1);
    }

    /// <summary>An ellipse with semi-axes along <paramref name="x"/> and <paramref name="y"/>, oriented so p0 → p1 sweeps less than π.</summary>
    public static EllipseGeom OrientEllipse(Vec3 centre, Vec3 x, Vec3 y, double ax, double ay, Vec3 p0, Vec3 p1)
    {
        if (ax < ay)
        {
            // STEP prefers semi_axis_1 ≥ semi_axis_2 by convention only; keep X as the major axis.
            (x, y, ax, ay) = (y, -x, ay, ax);
        }

        var curve = new EllipseGeom(new Frame(centre, x, y, x.Cross(y)), ax, ay);
        double t0 = curve.ParameterOf(p0), t1 = curve.ParameterOf(p1);
        double sweep = Geometry2D.NormalizePositive(t1 - t0);
        return sweep <= SMath.PI ? curve : new EllipseGeom(new Frame(centre, x, -y, x.Cross(-y)), ax, ay);
    }

    private static ParabolaGeom OrientParabola(Vec3 vertex, Vec3 x, Vec3 y, double focal, Vec3 p0, Vec3 p1)
    {
        var curve = new ParabolaGeom(new Frame(vertex, x, y, x.Cross(y)), focal);
        return curve.ParameterOf(p1) > curve.ParameterOf(p0) ? curve : new ParabolaGeom(new Frame(vertex, x, -y, x.Cross(-y)), focal);
    }

    private static HyperbolaGeom OrientHyperbola(Vec3 centre, Vec3 x, Vec3 y, double a, double b, Vec3 p0, Vec3 p1)
    {
        if ((p0 - centre).Dot(x) < 0)
        {
            x = -x; // the branch through p0
        }

        var curve = new HyperbolaGeom(new Frame(centre, x, y, x.Cross(y)), a, b);
        return curve.ParameterOf(p1) > curve.ParameterOf(p0) ? curve : new HyperbolaGeom(new Frame(centre, x, -y, x.Cross(-y)), a, b);
    }
}
