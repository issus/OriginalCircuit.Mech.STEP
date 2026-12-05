using OriginalCircuit.Mech.STEP.Geometry;

namespace OriginalCircuit.Mech.STEP.Modeling.Analysis;

/// <summary>
/// Integrates volume, surface area and first moments of a solid exactly from its B-rep, with no
/// tessellation.
/// </summary>
/// <remarks>
/// <para>
/// By the divergence theorem, V = ∯ F·n dA with F = r/3, and the first moment
/// ∫x dV = ∯ (x²/2, 0, 0)·n dA (likewise y, z). On a face with parameterisation S(u, v) and
/// natural normal N = ∂S/∂u × ∂S/∂v, each surface integral is ∬_D g(u, v) du dv with
/// g = F(S)·N (area uses g = |N|).
/// </para>
/// <para>
/// Green's theorem turns the region integral into a boundary integral:
/// ∬_D g du dv = ∮_∂D P dv, where P(u, v) = ∫_{u₀}^{u} g(s, v) ds. P is evaluated with a 24-point
/// Gauss–Legendre rule, and the boundary integral runs over the face's edges with 8-point rules on
/// pieces of at most π/4. Each piece is checked against the sum of the rule over its two halves
/// and bisected until they agree: a trimming curve passing close to a pole or apex makes the
/// parameters move quickly along it, which a fixed rule would under-resolve. The result is
/// accurate to near machine precision.
/// </para>
/// <para>
/// Orientation: loops are counter-clockwise about the face's outward normal. With a same-sense
/// face that is counter-clockwise in (u, v), so ∮ gives +∬; with a reversed face both the loop
/// direction and the outward normal flip, so the boundary integral is already the outward flux.
/// Area (an unsigned integrand) is therefore multiplied by the face's sense sign.
/// </para>
/// <para>
/// A boundary may pass through a pole or apex (where ∂S/∂u vanishes), as revolved faces do: the
/// Gauss nodes never land on the singular end point itself, and the integrand dv/dt·P is bounded
/// there, so the rule stays exact. The jump in u across the singularity is taken to the nearest
/// branch, which needs the face to span less than half a period there (see <see cref="FaceUv"/>).
/// </para>
/// </remarks>
internal static class BrepIntegrator
{
    private const int InnerOrder = 24;
    private const int EdgeOrder = 8;
    private const int PiecesPerHalfTurn = 4;
    private const int MaxDepth = 10;

    public static MassProperties Compute(Solid solid)
    {
        (double[] edgeNodes, double[] edgeWeights) = GaussLegendre.Rule(EdgeOrder);
        double volume = 0, area = 0, mx = 0, my = 0, mz = 0;
        Box3 box = solid.Bounds;
        double scale = System.Math.Max(box.Size.Length, 1e-9);

        foreach (Face face in solid.Faces)
        {
            SurfaceGeom s = face.Surface;
            (double U, double V) reference = FaceUv.Reference(face);
            var acc = new Integrand();

            foreach (Loop loop in face.Loops)
            {
                (double U, double V) prev = reference;
                foreach (Coedge ce in loop.Coedges)
                {
                    Edge e = ce.Edge;
                    double from = ce.SameSense ? e.T0 : e.T1;
                    double to = ce.SameSense ? e.T1 : e.T0;
                    int pieces = FaceUv.Pieces(e, PiecesPerHalfTurn);
                    var edge = new EdgeIntegral(s, e, reference.U, edgeNodes, edgeWeights, scale);
                    for (int k = 0; k < pieces; k++)
                    {
                        double a = from + ((to - from) * k / pieces);
                        double b = from + ((to - from) * (k + 1) / pieces);
                        (Integrand whole, _) = edge.Rule(a, b, prev);
                        (Integrand sum, prev) = edge.Adaptive(a, b, prev, whole, MaxDepth);
                        acc = acc.Add(sum, 1);
                    }
                }
            }

            double sense = face.SameSense ? 1 : -1;
            volume += acc.Volume;
            area += sense * acc.Area;
            mx += acc.Mx;
            my += acc.My;
            mz += acc.Mz;
        }

        Vec3 centroid = volume != 0 ? new Vec3(mx / volume, my / volume, mz / volume) : Vec3.Zero;
        return new MassProperties(volume, area, centroid);
    }

    /// <summary>
    /// dv/dt along the boundary: solve the least-squares system J·(du, dv) = dC/dt for the
    /// surface Jacobian J = [∂S/∂u ∂S/∂v] via its 2×2 normal equations.
    /// </summary>
    private static double ParameterRate(SurfaceGeom s, (double U, double V) uv, Vec3 dp)
    {
        (Vec3 su, Vec3 sv) = s.Derivatives(uv.U, uv.V);
        double a11 = su.Dot(su), a12 = su.Dot(sv), a22 = sv.Dot(sv);
        double b1 = su.Dot(dp), b2 = sv.Dot(dp);
        double det = (a11 * a22) - (a12 * a12);
        return det == 0 ? 0 : ((a11 * b2) - (a12 * b1)) / det;
    }

    /// <summary>P(u, v) = ∫_{u₀}^{u} g(s, v) ds for every integrand at once.</summary>
    private static Integrand InnerIntegral(SurfaceGeom s, double u0, double u, double v)
    {
        (double[] nodes, double[] weights) = GaussLegendre.Rule(InnerOrder);
        double half = (u - u0) / 2, mid = (u + u0) / 2;
        var sum = new Integrand();
        if (half == 0)
        {
            return sum;
        }

        for (int i = 0; i < InnerOrder; i++)
        {
            double su = mid + (half * nodes[i]);
            Vec3 r = s.Evaluate(su, v);
            (Vec3 du, Vec3 dv) = s.Derivatives(su, v);
            Vec3 n = du.Cross(dv);
            var g = new Integrand(
                r.Dot(n) / 3,
                n.Length,
                r.X * r.X / 2 * n.X,
                r.Y * r.Y / 2 * n.Y,
                r.Z * r.Z / 2 * n.Z);
            sum = sum.Add(g, half * weights[i]);
        }

        return sum;
    }

    /// <summary>
    /// The boundary integral ∫ P·dv/dt dt of one edge's pieces, by an 8-point rule bisected
    /// adaptively. The projection to (u, v) is carried along the edge so that periodic parameters
    /// stay on one branch.
    /// </summary>
    private sealed class EdgeIntegral(SurfaceGeom s, Edge e, double u0, double[] nodes, double[] weights, double scale)
    {
        private readonly double _volumeTol = 1e-15 * scale * scale * scale;
        private readonly double _areaTol = 1e-15 * scale * scale;

        /// <summary>The rule over [a, b] (in the direction of travel), and the last projection.</summary>
        public (Integrand Sum, (double U, double V) Last) Rule(double a, double b, (double U, double V) prev)
        {
            double half = (b - a) / 2, mid = (a + b) / 2;
            var sum = new Integrand();
            for (int i = 0; i < nodes.Length; i++)
            {
                // With b < a, half < 0 and the nodes still run in the direction of travel.
                double t = mid + (half * nodes[i]);
                Vec3 p = e.PointAt(t);
                Vec3 dp = e.Curve.Derivative(t);
                prev = FaceUv.ProjectNear(s, p, prev);
                double dvdt = ParameterRate(s, prev, dp);
                sum = sum.Add(InnerIntegral(s, u0, prev.U, prev.V), dvdt * half * weights[i]);
            }

            return (sum, prev);
        }

        /// <summary>Bisects [a, b] until the halves agree with the whole.</summary>
        public (Integrand Sum, (double U, double V) Last) Adaptive(double a, double b, (double U, double V) prev, Integrand whole, int depth)
        {
            double m = (a + b) / 2;
            (Integrand left, (double U, double V) mid) = Rule(a, m, prev);
            (Integrand right, (double U, double V) last) = Rule(m, b, mid);
            Integrand both = left.Add(right, 1);
            if (depth == 0 || (System.Math.Abs(both.Volume - whole.Volume) <= _volumeTol && System.Math.Abs(both.Area - whole.Area) <= _areaTol))
            {
                return (both, last);
            }

            (left, mid) = Adaptive(a, m, prev, left, depth - 1);
            (right, last) = Adaptive(m, b, mid, right, depth - 1);
            return (left.Add(right, 1), last);
        }
    }

    private readonly record struct Integrand(double Volume, double Area, double Mx, double My, double Mz)
    {
        public Integrand Add(Integrand o, double scale) => new(
            Volume + (o.Volume * scale),
            Area + (o.Area * scale),
            Mx + (o.Mx * scale),
            My + (o.My * scale),
            Mz + (o.Mz * scale));
    }
}
