using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>
/// Traces the intersection curve of two surfaces where it has no closed form, and fits it with a
/// cubic spline (<see cref="SplineGeom"/>).
/// </summary>
/// <remarks>
/// <para>
/// <b>Projection.</b> With dᵢ(x) the signed distance from x to surface i along its unit normal nᵢ
/// at the foot of x, a point x is moved onto both surfaces by the minimum-norm Newton step
/// x ← x − λ₁n₁ − λ₂n₂, where [1 c; c 1]·λ = d and c = n₁·n₂, repeated until both distances
/// vanish to rounding.
/// </para>
/// <para>
/// <b>Marching.</b> From a point on the curve the tangent is n₁ × n₂; each step predicts along it and
/// projects back, halving the step when the projection moves too far or the tangent turns too
/// much. The march ends at a given target point, or where one of a set of functions first changes
/// sign along the curve (found by bisection on the projected chord).
/// </para>
/// <para>
/// <b>Touching surfaces.</b> Where both surfaces are tangent to one plane (two fillets meeting on the
/// face they both rest on), n₁ × n₂ vanishes and the curve has two branches crossing there. Near
/// the point q, at distance ε along a direction u of the common tangent plane, each surface lies at
/// height ½·IIᵢ(u)·ε² + O(ε³); the branches leave along the directions where the heights agree. They
/// are found as the sign changes of d₁ − d₂ round a circle of radius ε, and Richardson
/// extrapolation from ε and ε/2 removes the O(ε) error in their angle.
/// </para>
/// <para>
/// <b>Fitting.</b> The traced points are exact (both distances below 10⁻¹⁴ of the model size), and
/// so are their tangents, so the cubic Hermite interpolant (<see cref="SplineGeom.Hermite"/>) is
/// accurate to fourth order in the step. Every span is checked at its quarter points against both
/// surfaces; if any strays further than the tolerance, the curve is traced again with half the
/// step.
/// </para>
/// </remarks>
internal static class IntersectionTracer
{
    /// <summary>A traced run of the curve: exact points and unit tangents, and which stop function ended it (−1 for the target).</summary>
    public sealed record Trace(List<Vec3> Points, List<Vec3> Tangents, int Stop)
    {
        public Vec3 End => Points[^1];
    }

    /// <summary>The signed distance from x to the surface along its own unit normal at the foot of x, and that normal.</summary>
    public static (double D, Vec3 N) Signed(SurfaceGeom s, Vec3 x)
    {
        (double u, double v) = s.Project(x);
        Vec3 foot = s.Evaluate(u, v);
        Vec3 n = s.Normal(u, v);
        return ((x - foot).Dot(n), n);
    }

    /// <summary>Moves x onto both surfaces; null if Newton's method does not converge.</summary>
    public static Vec3? Project(SurfaceGeom s1, SurfaceGeom s2, Vec3 x, double scale)
    {
        double eps = 1e-14 * SMath.Max(1, scale);
        for (int iter = 0; iter < 40; iter++)
        {
            (double d1, Vec3 n1) = Signed(s1, x);
            (double d2, Vec3 n2) = Signed(s2, x);
            if (SMath.Abs(d1) <= eps && SMath.Abs(d2) <= eps)
            {
                return x;
            }

            double c = n1.Dot(n2), det = 1 - (c * c);
            if (det < 1e-24)
            {
                return null;
            }

            double l1 = (d1 - (c * d2)) / det, l2 = (d2 - (c * d1)) / det;
            x -= (n1 * l1) + (n2 * l2);
            if (!double.IsFinite(x.X + x.Y + x.Z))
            {
                return null;
            }
        }

        return null;
    }

    /// <summary>The unit tangent n₁ × n₂ at x, or null where the surfaces touch.</summary>
    public static Vec3? Tangent(SurfaceGeom s1, SurfaceGeom s2, Vec3 x)
    {
        Vec3 t = Signed(s1, x).N.Cross(Signed(s2, x).N);
        return t.Length < 1e-9 ? null : t.Normalized();
    }

    /// <summary>
    /// Marches from <paramref name="start"/> (on both surfaces) along <paramref name="direction"/>
    /// with steps of at most <paramref name="step"/>, to <paramref name="target"/> if given, else
    /// to the first sign change of any of <paramref name="stops"/>. Null if the march fails or
    /// runs longer than <paramref name="maxLength"/>.
    /// </summary>
    public static Trace? Run(SurfaceGeom s1, SurfaceGeom s2, Vec3 start, Vec3 direction, double step, Vec3? target,
        IReadOnlyList<Func<Vec3, double>> stops, double maxLength, double scale)
    {
        var points = new List<Vec3> { start };
        var tangents = new List<Vec3> { direction.Normalized() };
        Vec3 x = start, tau = tangents[0];
        double h = step, length = 0;
        double[] gx = [.. stops.Select(g => g(start))];
        for (int iter = 0; iter < 100000; iter++)
        {
            if (target is Vec3 goal)
            {
                Vec3 toGoal = goal - x;
                if (toGoal.Length <= 1.5 * h && tau.Dot(toGoal) > 0.5 * toGoal.Length)
                {
                    Vec3? tg = Tangent(s1, s2, goal);
                    if (tg is not Vec3 tt)
                    {
                        return null;
                    }

                    points.Add(goal);
                    tangents.Add(tt.Dot(tau) >= 0 ? tt : -tt);
                    return new Trace(points, tangents, -1);
                }
            }

            Vec3 y = x + (tau * h);
            Vec3? zp = Project(s1, s2, y, scale);
            Vec3? tz = zp is Vec3 zz ? Tangent(s1, s2, zz) : null;
            if (zp is not Vec3 z || tz is not Vec3 t || (z - y).Length > 0.25 * h || SMath.Abs(t.Dot(tau)) < SMath.Cos(0.15))
            {
                h /= 2;
                if (h < step * 1e-4)
                {
                    return null;
                }

                continue;
            }

            t = t.Dot(tau) >= 0 ? t : -t;

            // The earliest sign change of a stop function along this step.
            int hit = -1;
            double hitAt = 2;
            for (int k = 0; k < stops.Count; k++)
            {
                double gz = stops[k](z);
                if (gx[k] == 0)
                {
                    gx[k] = gz; // started on the zero set: take the sign once off it
                    continue;
                }

                if ((gx[k] < 0 && gz >= 0) || (gx[k] > 0 && gz <= 0))
                {
                    double lo = 0, hi = 1;
                    for (int b = 0; b < 80 && hi - lo > 1e-15; b++)
                    {
                        double mid = (lo + hi) / 2;
                        Vec3 w = Project(s1, s2, x + ((z - x) * mid), scale) ?? (x + ((z - x) * mid));
                        double gw = stops[k](w);
                        if ((gw < 0) == (gx[k] < 0) && gw != 0)
                        {
                            lo = mid;
                        }
                        else
                        {
                            hi = mid;
                        }
                    }

                    if (hi < hitAt)
                    {
                        hitAt = hi;
                        hit = k;
                    }
                }
            }

            if (hit >= 0)
            {
                Vec3? wp = Project(s1, s2, x + ((z - x) * hitAt), scale);
                Vec3? tw = wp is Vec3 ww ? Tangent(s1, s2, ww) : null;
                if (wp is not Vec3 w || tw is not Vec3 twv)
                {
                    return null;
                }

                if ((w - x).Length > 1e-12 * SMath.Max(1, scale))
                {
                    points.Add(w);
                    tangents.Add(twv.Dot(tau) >= 0 ? twv : -twv);
                }

                return new Trace(points, tangents, hit);
            }

            for (int k = 0; k < stops.Count; k++)
            {
                gx[k] = stops[k](z);
            }

            points.Add(z);
            tangents.Add(t);
            length += (z - x).Length;
            x = z;
            tau = t;
            h = SMath.Min(step, h * 1.5);
            if (length > maxLength)
            {
                return null;
            }
        }

        return null;
    }

    /// <summary>
    /// The directions in which the branches of the intersection leave <paramref name="q"/>, where
    /// the two surfaces touch (see the class remarks). Empty if they do not cross there.
    /// </summary>
    public static List<Vec3> Branches(SurfaceGeom s1, SurfaceGeom s2, Vec3 q, double size)
    {
        Vec3 n = Signed(s1, q).N;
        double sign = Signed(s2, q).N.Dot(n) >= 0 ? 1 : -1;
        Frame frame = Placements.BuildFrame(q, n, SMath.Abs(n.X) < 0.9 ? Vec3.UnitX : Vec3.UnitY);
        Vec3 e1 = frame.X, e2 = frame.Y;

        List<double> Roots(double eps)
        {
            double F(double th)
            {
                Vec3 y = q + (((e1 * SMath.Cos(th)) + (e2 * SMath.Sin(th))) * eps);
                return Signed(s1, y).D - (sign * Signed(s2, y).D);
            }

            const int n = 720;
            var roots = new List<double>();
            double a = 0, fa = F(0);
            for (int i = 1; i <= n; i++)
            {
                double b = 2 * SMath.PI * i / n, fb = F(b);
                if ((fa < 0 && fb >= 0) || (fa > 0 && fb <= 0))
                {
                    double lo = a, hi = b, flo = fa;
                    for (int k = 0; k < 60; k++)
                    {
                        double mid = (lo + hi) / 2, fm = F(mid);
                        if ((fm < 0) == (flo < 0) && fm != 0)
                        {
                            lo = mid;
                            flo = fm;
                        }
                        else
                        {
                            hi = mid;
                        }
                    }

                    roots.Add((lo + hi) / 2);
                }

                a = b;
                fa = fb;
            }

            return roots;
        }

        double e0 = size * 1e-4;
        List<double> coarse = Roots(e0), fine = Roots(e0 / 2);
        var result = new List<Vec3>(coarse.Count);
        foreach (double ta in coarse)
        {
            if (fine.Count == 0)
            {
                break;
            }

            double Wrap(double d) => d - (2 * SMath.PI * SMath.Round(d / (2 * SMath.PI)));
            double tb = fine.MinBy(x => SMath.Abs(Wrap(x - ta)));
            double th = tb + Wrap(tb - ta); // θ(ε/2) + (θ(ε/2) − θ(ε)): the O(ε) term cancels
            result.Add((e1 * SMath.Cos(th)) + (e2 * SMath.Sin(th)));
        }

        return result;
    }

    /// <summary>
    /// The Hermite spline through a traced run, if every span stays within <paramref name="tol"/>
    /// of both surfaces at its quarter points.
    /// </summary>
    public static SplineGeom? Fit(SurfaceGeom s1, SurfaceGeom s2, Trace trace, double tol)
    {
        if (trace.Points.Count < 2)
        {
            return null;
        }

        SplineGeom spline = SplineGeom.Hermite(trace.Points, trace.Tangents);
        for (int i = 0; i < spline.Spans; i++)
        {
            for (int k = 1; k < 4; k++)
            {
                Vec3 c = spline.Evaluate(spline.Breaks[i] + ((spline.Breaks[i + 1] - spline.Breaks[i]) * k / 4));
                if (SMath.Abs(Signed(s1, c).D) > tol || SMath.Abs(Signed(s2, c).D) > tol)
                {
                    return null;
                }
            }
        }

        return spline;
    }

    /// <summary>
    /// Traces and fits the curve from <paramref name="start"/>, halving the step until the fit is
    /// within <paramref name="tol"/>: to <paramref name="target"/>, or to the first sign change of
    /// <paramref name="stops"/>. <paramref name="direction"/> is the start tangent (needed where the
    /// surfaces touch at the start; elsewhere only its sense is used).
    /// </summary>
    public static (SplineGeom Curve, Trace Trace)? TraceAndFit(SurfaceGeom s1, SurfaceGeom s2, Vec3 start, Vec3 direction, Vec3? target,
        IReadOnlyList<Func<Vec3, double>> stops, double size, double tol)
    {
        Vec3 dir = direction.Normalized();
        if (Tangent(s1, s2, start) is Vec3 t0)
        {
            dir = t0.Dot(dir) >= 0 ? t0 : -t0;
        }

        double maxLength = 20 * SMath.Max(size, target is Vec3 g ? (g - start).Length : 0);
        for (double step = size / 8; step >= size / 512; step /= 2)
        {
            Trace? trace = Run(s1, s2, start, dir, step, target, stops, maxLength, size);
            if (trace is null)
            {
                continue;
            }

            if (Fit(s1, s2, trace, tol) is SplineGeom spline)
            {
                return (spline, trace);
            }
        }

        return null;
    }
}
