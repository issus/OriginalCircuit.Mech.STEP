using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling.Boolean;

/// <summary>The intersection of two surfaces: exact carrier curves, and isolated touching points.</summary>
internal sealed class SurfaceIntersection
{
    public List<CurveGeom> Curves { get; } = [];

    public List<Vec3> Points { get; } = [];
}

/// <summary>
/// Exact intersections of the kernel's surfaces, for the pairs the boolean supports.
/// </summary>
/// <remarks>
/// <list type="table">
/// <listheader><term>Pair</term><description>Result</description></listheader>
/// <item><term>Plane × cylinder</term><description>Lines (plane parallel to the axis), a circle
/// (perpendicular) or an ellipse (oblique)</description></item>
/// <item><term>Plane × cone</term><description>A circle (perpendicular), lines (through the apex),
/// or the conic of the section: ellipse, parabola or hyperbola</description></item>
/// <item><term>Plane × sphere</term><description>A circle</description></item>
/// <item><term>Plane × torus</term><description>Circles, when the plane is perpendicular to the axis
/// or contains it</description></item>
/// <item><term>Coaxial cylinder, cone, sphere, torus</term><description>Circles</description></item>
/// <item><term>Cylinder × cylinder</term><description>Lines (parallel axes); two ellipses (equal radii,
/// axes meeting)</description></item>
/// <item><term>Sphere × sphere</term><description>A circle (coaxial about the centre line)</description></item>
/// </list>
/// <para>
/// Tangency is resolved to the touching curve, not a near miss: where the two solutions of a
/// section would be closer than the tolerance (a plane resting on a cylinder, a sphere on the
/// end of a cylinder of its own radius) one curve is returned.
/// </para>
/// </remarks>
internal static class SurfaceIntersect
{
    /// <summary>The intersection of two surfaces, or null when the pair is not supported. Planes against planes are not handled here.</summary>
    public static SurfaceIntersection? Intersect(SurfaceGeom a, SurfaceGeom b, double tol)
    {
        if (b is PlaneGeom && a is not PlaneGeom)
        {
            (a, b) = (b, a);
        }

        var r = new SurfaceIntersection();
        if (a is PlaneGeom plane)
        {
            Vec3 o = plane.Frame.Origin, n = plane.Frame.Z;
            switch (b)
            {
                case CylinderGeom cyl:
                    PlaneCylinder(o, n, cyl, tol, r);
                    return r;
                case ConeGeom cone:
                    PlaneCone(o, n, cone, tol, r);
                    return r;
                case SphereGeom sphere:
                    PlaneSphere(o, n, sphere, tol, r);
                    return r;
                case TorusGeom torus:
                    return PlaneTorus(o, n, torus, tol, r) ? r : null;
                default:
                    return null;
            }
        }

        if (Coaxial(a, b, tol, out Vec3 axisPoint, out Vec3 axis, out bool concentric))
        {
            if (!concentric)
            {
                CoaxialCircles(a, b, axisPoint, axis, tol, r);
            }

            return r;
        }

        if (a is CylinderGeom c1 && b is CylinderGeom c2)
        {
            return CylinderCylinder(c1, c2, tol, r) ? r : null;
        }

        return null;
    }

    /// <summary>True when two surfaces are one: same kind, and points of each lie on the other.</summary>
    public static bool SameSurface(SurfaceGeom a, SurfaceGeom b, double tol)
    {
        if (a.GetType() != b.GetType())
        {
            return false;
        }

        if (a is not PlaneGeom && a is not SphereGeom && SMath.Abs(a.Frame.Z.Dot(b.Frame.Z)) < 1 - 1e-12)
        {
            return false;
        }

        (double, double)[] samples = [(0, 0), (1.1, 0.3), (2.3, -0.4), (-1.9, 0.7)];
        foreach ((double u, double v) in samples)
        {
            if (b.DistanceTo(a.Evaluate(u, v)) > tol || a.DistanceTo(b.Evaluate(u, v)) > tol)
            {
                return false;
            }
        }

        return true;
    }

    // ---- plane × quadric ------------------------------------------------------------------------

    private static void PlaneCylinder(Vec3 o, Vec3 n, CylinderGeom cyl, double tol, SurfaceIntersection r)
    {
        Vec3 a = cyl.Frame.Z, c = cyl.Frame.Origin;
        double radius = cyl.Radius;
        double na = n.Dot(a);
        if (SMath.Abs(na) <= 1e-12)
        {
            // Parallel to the axis: the axis is d from the plane; the section is the two lines
            // ±√(R² − d²) either side of the axis's foot (one when they would be within tol).
            double d = (c - o).Dot(n);
            if (SMath.Abs(d) > radius + tol)
            {
                return;
            }

            Vec3 foot = c - (n * d);
            double w = SMath.Sqrt(SMath.Max((radius * radius) - (d * d), 0));
            if (w <= tol)
            {
                r.Curves.Add(new LineGeom(foot, a));
                return;
            }

            Vec3 e = a.Cross(n).Normalized();
            r.Curves.Add(new LineGeom(foot + (e * w), a));
            r.Curves.Add(new LineGeom(foot - (e * w), a));
            return;
        }

        // The axis meets the plane at the section's centre.
        Vec3 centre = c + (a * ((o - c).Dot(n) / na));
        if (1 - SMath.Abs(na) <= 1e-14)
        {
            r.Curves.Add(new CircleGeom(Placements.BuildFrame(centre, a, cyl.Frame.X), radius));
            return;
        }

        // Oblique: an ellipse with minor semi-axis R across the axis (m = a × n) and major
        // semi-axis R/|n·a| along the axis's projection onto the plane (n × m).
        Vec3 m = a.Cross(n).Normalized();
        Vec3 major = n.Cross(m);
        r.Curves.Add(new EllipseGeom(new Frame(centre, major, m, major.Cross(m)), radius / SMath.Abs(na), radius));
    }

    private static void PlaneSphere(Vec3 o, Vec3 n, SphereGeom sphere, double tol, SurfaceIntersection r)
    {
        Vec3 c = sphere.Frame.Origin;
        double d = (c - o).Dot(n);
        if (SMath.Abs(d) > sphere.Radius + tol)
        {
            return;
        }

        Vec3 foot = c - (n * d);
        double w = SMath.Sqrt(SMath.Max((sphere.Radius * sphere.Radius) - (d * d), 0));
        if (w <= tol)
        {
            r.Points.Add(foot);
            return;
        }

        r.Curves.Add(new CircleGeom(Placements.BuildFrame(foot, n, sphere.Frame.X), w));
    }

    /// <summary>
    /// The cone with apex A, unit axis â (towards the nappe the surface is on) and half-angle β is
    /// ((P − A)·â)² = cos²β·|P − A|². On the plane P = p₀ + x·e₁ + y·e₂ this is a quadratic in
    /// (x, y), whose conic is read off by <see cref="Conic"/>.
    /// </summary>
    private static void PlaneCone(Vec3 o, Vec3 n, ConeGeom cone, double tol, SurfaceIntersection r)
    {
        Vec3 z = cone.Frame.Z;
        double tan = SMath.Tan(cone.SemiAngle);
        double na = n.Dot(z);
        if (1 - SMath.Abs(na) <= 1e-14)
        {
            double v = (o - cone.Frame.Origin).Dot(n) / na;
            Vec3 centre = cone.Frame.Origin + (z * v);
            double rho = cone.Radius + (v * tan);
            if (rho > tol)
            {
                r.Curves.Add(new CircleGeom(Placements.BuildFrame(centre, z, cone.Frame.X), rho));
            }
            else if (rho >= -tol)
            {
                r.Points.Add(centre);
            }

            return;
        }

        Vec3 apex = cone.Frame.Origin + (z * (-cone.Radius / tan));
        Vec3 ahat = tan > 0 ? z : -z;
        double cos2 = SMath.Cos(cone.SemiAngle) * SMath.Cos(cone.SemiAngle);
        Frame pf = Placements.BuildFrame(apex - (n * (apex - o).Dot(n)), n, ahat);
        Vec3 e1 = pf.X, e2 = pf.Y, p0 = pf.Origin;
        double h = (apex - o).Dot(n);

        if (SMath.Abs(h) <= tol)
        {
            // Through the apex: generators d = cos θ·e₁ + sin θ·e₂ with (d·â)² = cos²β, i.e.
            // a₁·cos θ + a₂·sin θ = ±cos β.
            double a1 = e1.Dot(ahat), a2 = e2.Dot(ahat);
            double ra = SMath.Sqrt((a1 * a1) + (a2 * a2));
            double cb = SMath.Sqrt(cos2);
            if (ra < cb - 1e-12)
            {
                r.Points.Add(apex);
                return;
            }

            double phi = SMath.Atan2(a2, a1);
            double delta = SMath.Acos(SMath.Min(cb / ra, 1));
            foreach (double theta in delta <= 1e-9 ? [phi] : (double[])[phi + delta, phi - delta])
            {
                r.Curves.Add(new LineGeom(apex, (e1 * SMath.Cos(theta)) + (e2 * SMath.Sin(theta))));
            }

            return;
        }

        // Q(w + x·e₁ + y·e₂) with w = p₀ − A and M·v = â(â·v) − cos²β·v.
        Vec3 Mv(Vec3 v) => (ahat * ahat.Dot(v)) - (v * cos2);
        Vec3 w = p0 - apex;
        double m11 = e1.Dot(Mv(e1)), m12 = e1.Dot(Mv(e2)), m22 = e2.Dot(Mv(e2));
        double b1 = e1.Dot(Mv(w)), b2 = e2.Dot(Mv(w)), c0 = w.Dot(Mv(w));
        foreach (CurveGeom curve in Conic(m11, m12, m22, b1, b2, c0, pf, tol))
        {
            // A hyperbola has a branch on each nappe; keep the one the surface is on.
            if (cone.DistanceTo(curve.Evaluate(0)) <= tol * 10)
            {
                r.Curves.Add(curve);
            }
        }
    }

    /// <summary>
    /// The curve(s) of m₁₁x² + 2m₁₂xy + m₂₂y² + 2b₁x + 2b₂y + c₀ = 0 in the plane frame
    /// <paramref name="pf"/> (x along X, y along Y). With eigenvalues λ₁, λ₂ of the quadratic
    /// part: both non-zero gives the centre x₀ = −M⁻¹b and λ₁X² + λ₂Y² + f₀ = 0 (an ellipse for
    /// like signs, a hyperbola for unlike); one zero gives λY² + 2b_X·X + 2b_Y·Y + c₀ = 0, a
    /// parabola X = κ(Y − Y₀)² + X₀ with κ = −λ/(2b_X).
    /// </summary>
    private static List<CurveGeom> Conic(double m11, double m12, double m22, double b1, double b2, double c0, Frame pf, double tol)
    {
        var result = new List<CurveGeom>(2);
        double mean = (m11 + m22) / 2, dev = SMath.Sqrt((((m11 - m22) / 2) * ((m11 - m22) / 2)) + (m12 * m12));
        double l1 = mean + dev, l2 = mean - dev;
        Vec2 v1 = Eigenvector(m11, m12, m22, l1);
        Vec2 v2 = v1.Perp;
        double scale = SMath.Max(SMath.Abs(l1), SMath.Abs(l2));
        Vec3 To3D(Vec2 p) => pf.PointAt(p.X, p.Y, 0);
        Vec3 Dir(Vec2 d) => pf.DirectionAt(d.X, d.Y, 0);
        Vec3 n = pf.Z;

        bool zero1 = SMath.Abs(l1) <= 1e-10 * scale, zero2 = SMath.Abs(l2) <= 1e-10 * scale;
        if (!zero1 && !zero2)
        {
            double det = (m11 * m22) - (m12 * m12);
            var x0 = new Vec2(((-b1 * m22) + (b2 * m12)) / det, ((-b2 * m11) + (b1 * m12)) / det);
            double f0 = c0 + (b1 * x0.X) + (b2 * x0.Y);
            Vec3 centre = To3D(x0);
            if (l1 * l2 > 0)
            {
                double s1 = -f0 / l1, s2 = -f0 / l2;
                if (s1 <= 0 || s2 <= 0)
                {
                    return result;
                }

                double a1 = SMath.Sqrt(s1), a2 = SMath.Sqrt(s2);
                (Vec2 major, double ma, Vec2 minor, double mi) = a1 >= a2 ? (v1, a1, v2, a2) : (v2, a2, v1, a1);
                Vec3 x = Dir(major), y = n.Cross(x);
                if (ma - mi <= 1e-12 * ma)
                {
                    result.Add(new CircleGeom(new Frame(centre, x, y, n), ma));
                }
                else
                {
                    result.Add(new EllipseGeom(new Frame(centre, x, y, n), ma, mi));
                }

                return result;
            }

            // Hyperbola: the transverse axis is the eigenvector whose −f₀/λ is positive.
            (Vec2 transverse, double ta, double tb) = -f0 / l1 > 0
                ? (v1, SMath.Sqrt(-f0 / l1), SMath.Sqrt(f0 / l2))
                : (v2, SMath.Sqrt(-f0 / l2), SMath.Sqrt(f0 / l1));
            foreach (Vec3 x in (ReadOnlySpan<Vec3>)[Dir(transverse), -Dir(transverse)])
            {
                result.Add(new HyperbolaGeom(new Frame(centre, x, n.Cross(x), n), ta, tb));
            }

            return result;
        }

        // Parabola along the zero eigenvector vz.
        (Vec2 vz, Vec2 vn, double lambda) = zero1 ? (v1, v2, l2) : (v2, v1, l1);
        double bx = (b1 * vz.X) + (b2 * vz.Y), by = (b1 * vn.X) + (b2 * vn.Y);
        if (SMath.Abs(bx) <= 1e-14 * SMath.Max(SMath.Abs(by), scale))
        {
            // λY² + 2b_Y·Y + c₀ = 0: parallel lines along vz.
            foreach (double yy in PlanarIntersect.Quadratic(lambda, 2 * by, c0))
            {
                result.Add(new LineGeom(To3D(vn * yy), Dir(vz)));
            }

            return result;
        }

        double kappa = -lambda / (2 * bx);
        double y0 = -by / lambda;
        double x0p = -(c0 - (by * by / lambda)) / (2 * bx);
        Vec3 vertex = To3D((vz * x0p) + (vn * y0));
        Vec3 axisDir = Dir(vz) * SMath.Sign(kappa);
        result.Add(new ParabolaGeom(new Frame(vertex, axisDir, n.Cross(axisDir), n), 1 / (4 * SMath.Abs(kappa))));
        return result;
    }

    /// <summary>A unit eigenvector of [[m11, m12], [m12, m22]] for eigenvalue λ.</summary>
    private static Vec2 Eigenvector(double m11, double m12, double m22, double lambda)
    {
        var a = new Vec2(m12, lambda - m11);
        var b = new Vec2(lambda - m22, m12);
        Vec2 v = a.LengthSquared >= b.LengthSquared ? a : b;
        return v.LengthSquared < 1e-300 ? Vec2.UnitX : v.Normalized();
    }

    /// <summary>
    /// A torus is cut in circles by a plane perpendicular to its axis ((ρ − R)² + h² = r² gives
    /// ρ = R ± √(r² − h²)) or containing it (the two meridian circles). Other planes give quartic
    /// curves, which are not supported: returns false.
    /// </summary>
    private static bool PlaneTorus(Vec3 o, Vec3 n, TorusGeom torus, double tol, SurfaceIntersection r)
    {
        Vec3 z = torus.Frame.Z, c = torus.Frame.Origin;
        double big = torus.MajorRadius, small = torus.MinorRadius;
        double na = n.Dot(z);
        if (1 - SMath.Abs(na) <= 1e-14)
        {
            double h = (o - c).Dot(z);
            if (SMath.Abs(h) > small + tol)
            {
                return true;
            }

            Vec3 centre = c + (z * h);
            double s = SMath.Sqrt(SMath.Max((small * small) - (h * h), 0));
            foreach (double rho in s <= tol ? [big] : (double[])[big + s, big - s])
            {
                if (rho > tol)
                {
                    r.Curves.Add(new CircleGeom(Placements.BuildFrame(centre, z, torus.Frame.X), rho));
                }
            }

            return true;
        }

        if (SMath.Abs(na) <= 1e-12 && SMath.Abs((c - o).Dot(n)) <= tol)
        {
            Vec3 e = n.Cross(z).Normalized();
            foreach (Vec3 centre in (ReadOnlySpan<Vec3>)[c + (e * big), c - (e * big)])
            {
                r.Curves.Add(new CircleGeom(new Frame(centre, e, z, e.Cross(z)), small));
            }

            return true;
        }

        return false;
    }

    // ---- coaxial surfaces of revolution -----------------------------------------------------------

    /// <summary>
    /// True when the two surfaces share an axis (a sphere shares any axis through its centre; two
    /// spheres share the line of their centres). <paramref name="concentric"/> marks two spheres
    /// on one centre, which (being different surfaces) do not meet.
    /// </summary>
    private static bool Coaxial(SurfaceGeom a, SurfaceGeom b, double tol, out Vec3 point, out Vec3 axis, out bool concentric)
    {
        point = default;
        axis = default;
        concentric = false;
        bool ra = a is CylinderGeom or ConeGeom or TorusGeom, rb = b is CylinderGeom or ConeGeom or TorusGeom;
        if (ra && rb)
        {
            if (SMath.Abs(a.Frame.Z.Dot(b.Frame.Z)) < 1 - 1e-12 || LineDistance(b.Frame.Origin, a.Frame.Origin, a.Frame.Z) > tol)
            {
                return false;
            }

            (point, axis) = (a.Frame.Origin, a.Frame.Z);
            return true;
        }

        if (ra && b is SphereGeom || rb && a is SphereGeom)
        {
            SurfaceGeom axial = ra ? a : b, sphere = ra ? b : a;
            if (LineDistance(sphere.Frame.Origin, axial.Frame.Origin, axial.Frame.Z) > tol)
            {
                return false;
            }

            (point, axis) = (axial.Frame.Origin, axial.Frame.Z);
            return true;
        }

        if (a is SphereGeom && b is SphereGeom)
        {
            Vec3 d = b.Frame.Origin - a.Frame.Origin;
            point = a.Frame.Origin;
            if (d.Length <= tol)
            {
                concentric = true;
                axis = a.Frame.Z;
                return true;
            }

            axis = d.Normalized();
            return true;
        }

        return false;
    }

    /// <summary>
    /// Coaxial surfaces meet in circles: each surface's meridian in the half-plane (ρ, z) about the
    /// shared axis is a line (cylinder ρ = R, cone ρ = R + (z − z₀)·tan α) or a circle (sphere
    /// centred (0, z_c), torus centred (R, z_c)); their crossings with ρ &gt; 0 are the circles.
    /// </summary>
    private static void CoaxialCircles(SurfaceGeom a, SurfaceGeom b, Vec3 o, Vec3 axis, double tol, SurfaceIntersection r)
    {
        Meridian ma = MeridianOf(a, o, axis), mb = MeridianOf(b, o, axis);
        var points = new List<Vec2>(2);
        switch (ma, mb)
        {
            case (MLine la, MLine lb):
            {
                double cross = la.D.Cross(lb.D);
                if (SMath.Abs(cross) > 1e-12)
                {
                    double s = (lb.P - la.P).Cross(lb.D) / cross;
                    points.Add(la.P + (la.D * s));
                }

                break;
            }

            case (MLine l, MCircle c):
                points.AddRange(LineCircle(l, c, tol));
                break;
            case (MCircle c, MLine l):
                points.AddRange(LineCircle(l, c, tol));
                break;
            case (MCircle c1, MCircle c2):
                points.AddRange(CircleCircle(c1.C, c1.R, c2.C, c2.R, tol));
                break;
        }

        Vec3 seed = SMath.Abs(axis.X) < 0.9 ? Vec3.UnitX : Vec3.UnitY;
        foreach (Vec2 p in points)
        {
            if (p.X > tol)
            {
                r.Curves.Add(new CircleGeom(Placements.BuildFrame(o + (axis * p.Y), axis, seed), p.X));
            }
        }
    }

    private abstract record Meridian;

    private sealed record MLine(Vec2 P, Vec2 D) : Meridian;

    private sealed record MCircle(Vec2 C, double R) : Meridian;

    private static Meridian MeridianOf(SurfaceGeom s, Vec3 o, Vec3 axis)
    {
        double z0 = (s.Frame.Origin - o).Dot(axis);
        switch (s)
        {
            case CylinderGeom cyl:
                return new MLine(new Vec2(cyl.Radius, z0), Vec2.UnitY);
            case ConeGeom cone:
            {
                double sense = cone.Frame.Z.Dot(axis) >= 0 ? 1 : -1;
                return new MLine(new Vec2(cone.Radius, z0), new Vec2(SMath.Tan(cone.SemiAngle) * sense, 1).Normalized());
            }

            case SphereGeom sphere:
                return new MCircle(new Vec2(0, z0), sphere.Radius);
            case TorusGeom torus:
                return new MCircle(new Vec2(torus.MajorRadius, z0), torus.MinorRadius);
            default:
                throw new ArgumentException($"{s.GetType().Name} is not a surface of revolution.", nameof(s));
        }
    }

    private static IEnumerable<Vec2> LineCircle(MLine l, MCircle c, double tol)
    {
        // |P + s·D − C|² = R² with |D| = 1: s² + 2s·D·(P − C) + |P − C|² − R² = 0.
        Vec2 w = l.P - c.C;
        double b = l.D.Dot(w), q = w.LengthSquared - (c.R * c.R);
        double disc = (b * b) - q;
        if (disc < 0)
        {
            // Within the tolerance of touching: the foot of the perpendicular.
            double miss = SMath.Abs((w - (l.D * l.D.Dot(w))).Length - c.R);
            if (miss <= tol)
            {
                yield return l.P - (l.D * b);
            }

            yield break;
        }

        double h = SMath.Sqrt(disc);
        if (h <= tol)
        {
            yield return l.P - (l.D * b);
            yield break;
        }

        yield return l.P + (l.D * (-b + h));
        yield return l.P + (l.D * (-b - h));
    }

    /// <summary>The crossings of two circles in a plane; a near-tangent pair is one point.</summary>
    private static IEnumerable<Vec2> CircleCircle(Vec2 c1, double r1, Vec2 c2, double r2, double tol)
    {
        Vec2 d = c2 - c1;
        double dist = d.Length;
        if (dist <= tol || dist > r1 + r2 + tol || dist < SMath.Abs(r1 - r2) - tol)
        {
            yield break;
        }

        Vec2 e = d / dist;
        double along = ((r1 * r1) - (r2 * r2) + (dist * dist)) / (2 * dist);
        double h = SMath.Sqrt(SMath.Max((r1 * r1) - (along * along), 0));
        Vec2 foot = c1 + (e * along);
        if (h <= tol)
        {
            yield return foot;
            yield break;
        }

        yield return foot + (e.Perp * h);
        yield return foot - (e.Perp * h);
    }

    // ---- cylinder × cylinder ---------------------------------------------------------------------

    private static bool CylinderCylinder(CylinderGeom c1, CylinderGeom c2, double tol, SurfaceIntersection r)
    {
        Vec3 a1 = c1.Frame.Z, a2 = c2.Frame.Z;
        if (SMath.Abs(a1.Dot(a2)) >= 1 - 1e-12)
        {
            // Parallel axes: the cross-sections are two circles in one plane.
            Frame f = Placements.BuildFrame(c1.Frame.Origin, a1, c1.Frame.X);
            Vec3 rel = c2.Frame.Origin - f.Origin;
            var centre2 = new Vec2(rel.Dot(f.X), rel.Dot(f.Y));
            foreach (Vec2 p in CircleCircle(Vec2.Zero, c1.Radius, centre2, c2.Radius, tol))
            {
                r.Curves.Add(new LineGeom(f.PointAt(p.X, p.Y, 0), a1));
            }

            return true;
        }

        // Equal radii with meeting axes: for P relative to the meeting point, |P|² − (P·a₁)² =
        // |P|² − (P·a₂)², so P·(a₁ − a₂) = 0 or P·(a₁ + a₂) = 0: two planes, each cutting the
        // cylinders in one ellipse.
        if (SMath.Abs(c1.Radius - c2.Radius) > tol || !AxesMeet(c1.Frame.Origin, a1, c2.Frame.Origin, a2, tol, out Vec3 meet))
        {
            return false;
        }

        foreach (Vec3 normal in (ReadOnlySpan<Vec3>)[(a1 - a2).Normalized(), (a1 + a2).Normalized()])
        {
            PlaneCylinder(meet, normal, c1, tol, r);
        }

        return true;
    }

    private static bool AxesMeet(Vec3 p1, Vec3 d1, Vec3 p2, Vec3 d2, double tol, out Vec3 meet)
    {
        // Closest points of two lines: solve for s, t minimising |p₁ + s·d₁ − p₂ − t·d₂|.
        Vec3 w = p1 - p2;
        double b = d1.Dot(d2), d = d1.Dot(w), e = d2.Dot(w);
        double den = 1 - (b * b);
        double s = ((b * e) - d) / den, t = (e - (b * d)) / den;
        Vec3 q1 = p1 + (d1 * s), q2 = p2 + (d2 * t);
        meet = (q1 + q2) / 2;
        return q1.DistanceTo(q2) <= tol;
    }

    private static double LineDistance(Vec3 p, Vec3 origin, Vec3 dir)
    {
        Vec3 d = p - origin;
        return (d - (dir * d.Dot(dir))).Length;
    }
}
