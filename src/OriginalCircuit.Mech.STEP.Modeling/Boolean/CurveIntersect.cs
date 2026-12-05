using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling.Boolean;

/// <summary>
/// Where two curves on a common surface cross, and where a curve crosses a plane.
/// </summary>
/// <remarks>
/// <para>
/// Every curve of the kernel but a line lies in a plane (its frame's XY plane). A point on two
/// curves in different planes lies on each curve and the other's plane, so the crossings are the
/// curve–plane hits of one, kept where they lie on the other. Curve–plane hits are closed-form:
/// <list type="bullet">
/// <item>line: one division;</item>
/// <item>circle or ellipse, C(t) = O + a·cos t·X + b·sin t·Y: A·cos t + B·sin t + D = 0 with
/// A = a·X·n, B = b·Y·n, D = (O − o)·n, so cos(t − φ) = −D/√(A² + B²), φ = atan2(B, A);</item>
/// <item>parabola: f·(X·n)·t² + 2f·(Y·n)·t + D = 0;</item>
/// <item>hyperbola, a·cosh t·X + b·sinh t·Y: with w = eᵗ,
/// ½(a·X·n + b·Y·n)·w² + D·w + ½(a·X·n − b·Y·n) = 0, w &gt; 0.</item>
/// </list>
/// </para>
/// <para>
/// Curves in one plane use <see cref="PlanarIntersect"/> for a line against anything and for two
/// circles; other coplanar conic pairs are solved numerically along the curve with a bounded
/// span: the distance to the other curve is sampled finely and each local minimum refined, which
/// finds transverse crossings and tangencies alike.
/// </para>
/// </remarks>
internal static class CurveIntersect
{
    private const int Samples = 720;

    /// <summary>
    /// The points where the carriers of two curves meet (not limited to the spans), using the
    /// spans only to bound a numerical search. A span may be infinite for a line, parabola or
    /// hyperbola carrier, but not for both curves of a numerically solved pair.
    /// </summary>
    public static List<Vec3> Crossings(CurveGeom a, (double T0, double T1) spanA, CurveGeom b, (double T0, double T1) spanB, double tol)
    {
        var result = new List<Vec3>(2);
        if (PlanarIntersect.SameCarrier(a, b, tol))
        {
            return result;
        }

        if (a is LineGeom && b is LineGeom)
        {
            return PlanarIntersect.Crossings(a, b, tol);
        }

        if (b is LineGeom)
        {
            (a, b) = (b, a);
            (spanA, spanB) = (spanB, spanA);
        }

        // b is now a planar curve (a conic); a is a line or a conic.
        Frame fb = PlaneFrame(b);
        List<double>? hits = PlaneHits(a, fb.Origin, fb.Z, tol);
        if (hits is not null)
        {
            foreach (double t in hits)
            {
                Vec3 p = a.Evaluate(t);
                if (b.DistanceTo(p) <= tol * 10)
                {
                    Add(result, p, tol);
                }
            }

            return result;
        }

        // a lies in b's plane.
        if (a is LineGeom || (a is CircleGeom && b is CircleGeom))
        {
            return PlanarIntersect.Crossings(a, b, tol);
        }

        return Numerical(a, spanA, b, spanB, tol);
    }

    /// <summary>
    /// The parameters where a curve crosses or touches the plane through <paramref name="o"/> with
    /// unit normal <paramref name="n"/>, or null when the curve lies in the plane.
    /// </summary>
    public static List<double>? PlaneHits(CurveGeom c, Vec3 o, Vec3 n, double tol)
    {
        var result = new List<double>(2);
        switch (c)
        {
            case LineGeom l:
            {
                double dn = l.Direction.Dot(n);
                double d0 = (l.Origin - o).Dot(n);
                if (SMath.Abs(dn) <= 1e-12)
                {
                    return SMath.Abs(d0) <= tol ? null : result;
                }

                result.Add(-d0 / dn);
                return result;
            }

            case CircleGeom circle:
                return Trig(circle.Frame, circle.Radius, circle.Radius, o, n, tol);
            case EllipseGeom e:
                return Trig(e.Frame, e.SemiAxis1, e.SemiAxis2, o, n, tol);
            case ParabolaGeom p:
            {
                double f = p.FocalDistance;
                double qa = f * p.Frame.X.Dot(n), qb = 2 * f * p.Frame.Y.Dot(n), qc = (p.Frame.Origin - o).Dot(n);
                if (SMath.Abs(qa) <= 1e-12 * f && SMath.Abs(qb) <= 1e-12 * f)
                {
                    return SMath.Abs(qc) <= tol ? null : result;
                }

                result.AddRange(PlanarIntersect.Quadratic(qa, qb, qc));
                return result;
            }

            case HyperbolaGeom h:
            {
                double kx = h.SemiAxis * h.Frame.X.Dot(n), ky = h.SemiImagAxis * h.Frame.Y.Dot(n), d = (h.Frame.Origin - o).Dot(n);
                double scale = SMath.Max(h.SemiAxis, h.SemiImagAxis);
                if (SMath.Abs(kx) <= 1e-12 * scale && SMath.Abs(ky) <= 1e-12 * scale)
                {
                    return SMath.Abs(d) <= tol ? null : result;
                }

                foreach (double w in PlanarIntersect.Quadratic((kx + ky) / 2, d, (kx - ky) / 2))
                {
                    if (w > 0)
                    {
                        result.Add(SMath.Log(w));
                    }
                }

                return result;
            }

            default:
                throw new UnsupportedGeometryException($"Boolean: intersections with {c.GetType().Name} curves are not supported.");
        }
    }

    /// <summary>The plane a conic lies in, as its frame (origin and normal Z).</summary>
    public static Frame PlaneFrame(CurveGeom c) => c switch
    {
        CircleGeom x => x.Frame,
        EllipseGeom x => x.Frame,
        ParabolaGeom x => x.Frame,
        HyperbolaGeom x => x.Frame,
        _ => throw new ArgumentException("A line has no single plane.", nameof(c)),
    };

    /// <summary>A·cos t + B·sin t + D = 0 for a·cos t·X + b·sin t·Y about O; a near-tangent pair is one root.</summary>
    private static List<double>? Trig(Frame f, double a, double b, Vec3 o, Vec3 n, double tol)
    {
        var result = new List<double>(2);
        double ca = a * f.X.Dot(n), cb = b * f.Y.Dot(n), d = (f.Origin - o).Dot(n);
        double r = SMath.Sqrt((ca * ca) + (cb * cb));
        // The curve strays at most r from a plane parallel to the given one: within the
        // tolerance, it lies in that plane.
        if (r <= tol)
        {
            return SMath.Abs(d) <= tol ? null : result;
        }

        double k = -d / r;
        if (SMath.Abs(k) > 1)
        {
            if (SMath.Abs(d) - r > tol)
            {
                return result;
            }

            k = SMath.Sign(k);
        }

        double phi = SMath.Atan2(cb, ca);
        double delta = SMath.Acos(k);
        result.Add(phi + delta);

        // The two roots are 2δ apart; on a curve of size ≤ max(a, b) they are closer than the
        // tolerance when max(a, b)·2δ is (a tangency, counted once).
        if (SMath.Max(a, b) * 2 * delta > tol)
        {
            result.Add(phi - delta);
        }

        return result;
    }

    /// <summary>
    /// Crossings of two coplanar curves found along whichever has a bounded span: the distance to
    /// the other curve is sampled, and each sample that is a local minimum is refined by golden
    /// section and kept if it reaches the other curve.
    /// </summary>
    private static List<Vec3> Numerical(CurveGeom a, (double T0, double T1) spanA, CurveGeom b, (double T0, double T1) spanB, double tol)
    {
        if (!Bounded(spanA))
        {
            if (!Bounded(spanB))
            {
                throw new UnsupportedGeometryException($"Boolean: crossings of unbounded {a.GetType().Name} and {b.GetType().Name} carriers.");
            }

            (a, b) = (b, a);
            (spanA, spanB) = (spanB, spanA);
        }

        var result = new List<Vec3>(4);
        double t0 = spanA.T0, t1 = spanA.T1;
        double step = (t1 - t0) / Samples;
        var d = new double[Samples + 1];
        for (int i = 0; i <= Samples; i++)
        {
            d[i] = b.DistanceTo(a.Evaluate(t0 + (step * i)));
        }

        for (int i = 0; i <= Samples; i++)
        {
            bool left = i == 0 || d[i] <= d[i - 1];
            bool right = i == Samples || d[i] < d[i + 1];
            if (!left || !right)
            {
                continue;
            }

            double lo = t0 + (step * SMath.Max(i - 1, 0)), hi = t0 + (step * SMath.Min(i + 1, Samples));
            double t = GoldenMin(x => b.DistanceTo(a.Evaluate(x)), lo, hi);
            Vec3 p = a.Evaluate(t);
            if (b.DistanceTo(p) <= tol)
            {
                Add(result, p, tol);
            }
        }

        return result;
    }

    private static bool Bounded((double T0, double T1) span) => !double.IsInfinity(span.T0) && !double.IsInfinity(span.T1);

    /// <summary>The minimiser of a unimodal function on [lo, hi] by golden-section search.</summary>
    private static double GoldenMin(Func<double, double> f, double lo, double hi)
    {
        double g = (SMath.Sqrt(5) - 1) / 2;
        double x1 = hi - (g * (hi - lo)), x2 = lo + (g * (hi - lo));
        double f1 = f(x1), f2 = f(x2);
        for (int i = 0; i < 100 && hi - lo > 1e-15 * SMath.Max(1, SMath.Abs(lo)); i++)
        {
            if (f1 <= f2)
            {
                hi = x2;
                x2 = x1;
                f2 = f1;
                x1 = hi - (g * (hi - lo));
                f1 = f(x1);
            }
            else
            {
                lo = x1;
                x1 = x2;
                f1 = f2;
                x2 = lo + (g * (hi - lo));
                f2 = f(x2);
            }
        }

        return (lo + hi) / 2;
    }

    private static void Add(List<Vec3> points, Vec3 p, double tol)
    {
        if (!points.Any(q => q.DistanceTo(p) <= tol))
        {
            points.Add(p);
        }
    }
}
