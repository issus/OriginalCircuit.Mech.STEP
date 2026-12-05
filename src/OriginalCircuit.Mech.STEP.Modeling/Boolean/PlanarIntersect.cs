using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling.Boolean;

/// <summary>
/// Intersections between curves lying in one plane: a line against any kernel curve, and two
/// curves against each other.
/// </summary>
/// <remarks>
/// Every conic of the kernel has a simple implicit form in its own frame (x, y measured along the
/// frame's X and Y): circle x² + y² = r², ellipse x²/a² + y²/b² = 1, parabola y² = 4fx (from
/// x = f·t², y = 2f·t) and hyperbola x²/a² − y²/b² = 1 with x &gt; 0. A line in the conic's plane,
/// p(s) = p₀ + s·u, makes each of these a quadratic in s.
/// </remarks>
internal static class PlanarIntersect
{
    /// <summary>
    /// The parameters s where the line p₀ + s·u (u a unit vector in the curve's plane) meets the
    /// curve's carrier. Points are not limited to an edge's span; the caller checks that.
    /// Collinear lines give nothing.
    /// </summary>
    public static List<double> LineCarrier(Vec3 p0, Vec3 u, CurveGeom curve, double tol)
    {
        var result = new List<double>(2);
        switch (curve)
        {
            case LineGeom l:
            {
                Vec3 n = u.Cross(l.Direction);
                double nn = n.Length;
                if (nn <= 1e-12)
                {
                    return result;
                }

                n /= nn;
                result.Add((l.Origin - p0).Cross(l.Direction).Dot(n) / u.Cross(l.Direction).Dot(n));
                return result;
            }

            case CircleGeom c:
                return Conic(p0, u, c.Frame, 1, 1, 0, -(c.Radius * c.Radius), curve, tol);
            case EllipseGeom e:
                return Conic(p0, u, e.Frame, 1 / (e.SemiAxis1 * e.SemiAxis1), 1 / (e.SemiAxis2 * e.SemiAxis2), 0, -1, curve, tol);
            case ParabolaGeom p:
                return Conic(p0, u, p.Frame, 0, 1, -4 * p.FocalDistance, 0, curve, tol);
            case HyperbolaGeom h:
                return Conic(p0, u, h.Frame, 1 / (h.SemiAxis * h.SemiAxis), -1 / (h.SemiImagAxis * h.SemiImagAxis), 0, -1, curve, tol);
            default:
                throw new UnsupportedGeometryException($"Boolean: intersections with {curve.GetType().Name} curves are not supported.");
        }
    }

    /// <summary>
    /// Roots of A·x² + C·y² + D·x + F = 0 along the line, in the conic frame's local x, y; points
    /// not on the curve itself (the other branch of a hyperbola) are dropped.
    /// </summary>
    private static List<double> Conic(Vec3 p0, Vec3 u, Frame f, double a2, double c2, double d1, double f0, CurveGeom curve, double tol)
    {
        Vec3 rel = p0 - f.Origin;
        double x0 = rel.Dot(f.X), y0 = rel.Dot(f.Y), ux = u.Dot(f.X), uy = u.Dot(f.Y);
        double a = (a2 * ux * ux) + (c2 * uy * uy);
        double b = (2 * a2 * x0 * ux) + (2 * c2 * y0 * uy) + (d1 * ux);
        double c = (a2 * x0 * x0) + (c2 * y0 * y0) + (d1 * x0) + f0;
        var roots = new List<double>(2);
        foreach (double s in Quadratic(a, b, c))
        {
            if (curve.DistanceTo(p0 + (u * s)) <= tol * 10)
            {
                roots.Add(s);
            }
        }

        return roots;
    }

    /// <summary>Real roots of a·s² + b·s + c, a near-tangent pair counting as one double root.</summary>
    public static IEnumerable<double> Quadratic(double a, double b, double c)
    {
        double scale = SMath.Max(SMath.Max(SMath.Abs(a), SMath.Abs(b)), SMath.Abs(c));
        if (scale == 0)
        {
            yield break;
        }

        if (SMath.Abs(a) <= 1e-14 * scale)
        {
            if (SMath.Abs(b) > 1e-14 * scale)
            {
                yield return -c / b;
            }

            yield break;
        }

        double disc = (b * b) - (4 * a * c);
        if (disc < 0)
        {
            if (disc < -1e-10 * SMath.Max(b * b, SMath.Abs(4 * a * c)))
            {
                yield break;
            }

            disc = 0;
        }

        if (disc == 0)
        {
            yield return -b / (2 * a);
            yield break;
        }

        // The stable pair: q = −(b + sign(b)·√disc)/2, roots q/a and c/q.
        double sq = SMath.Sqrt(disc);
        double q = -0.5 * (b + (b >= 0 ? sq : -sq));
        yield return q / a;
        if (q != 0)
        {
            yield return c / q;
        }
    }

    /// <summary>True when two curves have the same carrier (collinear lines, one circle, …).</summary>
    public static bool SameCarrier(CurveGeom a, CurveGeom b, double tol) => (a, b) switch
    {
        (LineGeom la, LineGeom lb) => la.Direction.Cross(lb.Direction).Length <= 1e-9 && lb.DistanceTo(la.Origin) <= tol,
        (CircleGeom ca, CircleGeom cb) => ca.Frame.Origin.DistanceTo(cb.Frame.Origin) <= tol && SMath.Abs(ca.Radius - cb.Radius) <= tol &&
                                          ca.Frame.Z.Cross(cb.Frame.Z).Length <= 1e-9,
        _ => a == b,
    };

    /// <summary>
    /// The points where two coplanar curves' carriers cross (not limited to the edges' spans).
    /// </summary>
    /// <exception cref="UnsupportedGeometryException">A pair of conics other than two circles.</exception>
    public static List<Vec3> Crossings(CurveGeom a, CurveGeom b, double tol)
    {
        var result = new List<Vec3>(2);
        if (SameCarrier(a, b, tol))
        {
            return result;
        }

        if (a is LineGeom la)
        {
            result.AddRange(LineCarrier(la.Origin, la.Direction, b, tol).Select(s => la.Evaluate(s)));
            return result;
        }

        if (b is LineGeom lb)
        {
            result.AddRange(LineCarrier(lb.Origin, lb.Direction, a, tol).Select(s => lb.Evaluate(s)));
            return result;
        }

        if (a is CircleGeom c1 && b is CircleGeom c2)
        {
            Vec3 axis = c1.Frame.Z;
            Vec3 d = c2.Frame.Origin - c1.Frame.Origin;
            double dist = d.Length;
            if (dist <= tol || dist > c1.Radius + c2.Radius + tol || dist < SMath.Abs(c1.Radius - c2.Radius) - tol)
            {
                return result;
            }

            Vec3 e = d / dist;
            double along = ((c1.Radius * c1.Radius) - (c2.Radius * c2.Radius) + (dist * dist)) / (2 * dist);
            double h2 = (c1.Radius * c1.Radius) - (along * along);
            double h = h2 > 0 ? SMath.Sqrt(h2) : 0;
            Vec3 foot = c1.Frame.Origin + (e * along);
            Vec3 side = axis.Cross(e).Normalized();
            result.Add(foot + (side * h));
            if (h > tol)
            {
                result.Add(foot - (side * h));
            }

            return result;
        }

        throw new UnsupportedGeometryException(
            $"Boolean: crossings of coplanar {a.GetType().Name} and {b.GetType().Name} edges are not supported.");
    }
}
