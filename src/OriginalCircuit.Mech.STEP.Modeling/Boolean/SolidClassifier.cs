using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling.Analysis;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling.Boolean;

/// <summary>
/// Point-in-solid tests by ray casting with exact ray–surface intersections.
/// </summary>
/// <remarks>
/// <para>
/// A ray from the point crosses the boundary an odd number of times exactly when the point is
/// inside. Each face is hit analytically: a plane in one division; a cylinder, cone or sphere as
/// the roots of a quadratic; a torus as the roots of the quartic
/// (|q|² + R² − r²)² − 4R²(q_x² + q_y²) = 0 for q on the ray in the torus frame. Hits are kept
/// when they fall inside the face's trimmed region (tested in its parameter space).
/// </para>
/// <para>
/// A ray is rejected and the next direction tried when any hit is close to a face boundary (it
/// may pass through an edge and be counted twice or not at all) or grazes a surface, so that
/// every accepted count is unambiguous.
/// </para>
/// </remarks>
internal sealed class SolidClassifier
{
    // Directions in general position (no axis alignment or symmetric pairs).
    private static readonly Vec3[] Directions =
    [
        new Vec3(0.5377, 0.8213, 0.1906).Normalized(),
        new Vec3(-0.3127, 0.4459, 0.8389).Normalized(),
        new Vec3(0.7071, -0.6014, 0.3721).Normalized(),
        new Vec3(-0.6624, -0.2551, -0.7044).Normalized(),
        new Vec3(0.1033, -0.9417, -0.3203).Normalized(),
        new Vec3(0.8862, 0.2236, -0.4057).Normalized(),
        new Vec3(-0.9172, 0.3874, 0.0931).Normalized(),
        new Vec3(0.2719, 0.0663, -0.9601).Normalized(),
        new Vec3(-0.0481, -0.5737, 0.8177).Normalized(),
        new Vec3(0.4911, 0.7032, -0.5141).Normalized(),
        new Vec3(-0.7781, -0.6164, 0.1209).Normalized(),
        new Vec3(0.6373, -0.1559, 0.7547).Normalized(),
    ];

    private readonly List<FaceData> _faces;
    private readonly double _margin;

    public SolidClassifier(IReadOnlyList<Face> faces, double tolerance)
    {
        _faces = [.. faces.Select(f => new FaceData(f, tolerance))];
        Box3 all = _faces.Aggregate(Box3.Empty, (b, f) => b.Union(f.Box));
        _margin = SMath.Max(100 * tolerance, 1e-7 * all.Size.Length);
    }

    /// <summary>True when the point is strictly inside the solid.</summary>
    /// <exception cref="ModelingException">No ray gave an unambiguous count.</exception>
    public bool Contains(Vec3 p)
    {
        foreach (Vec3 d in Directions)
        {
            int? count = Count(p, d);
            if (count is int c)
            {
                return (c & 1) == 1;
            }
        }

        throw new ModelingException($"Boolean: could not classify the point {p} (every ray passed too close to an edge).");
    }

    private int? Count(Vec3 p, Vec3 d)
    {
        int count = 0;
        foreach (FaceData f in _faces)
        {
            if (!RayBox(p, d, f.Box, out double tmin, out double tmax) || tmax < _margin)
            {
                continue;
            }

            foreach (double t in Roots(f.Face.Surface, p, d, SMath.Max(tmin, 0), tmax))
            {
                if (t < _margin)
                {
                    continue; // the point's own plane, or behind it
                }

                Vec3 q = p + (d * t);
                if (f.NearBoundary(q, _margin))
                {
                    return null;
                }

                (double u, double v) = f.Face.Surface.Project(q);
                if (!FaceUv.ContainsPeriodic(f.Polygons, f.Face.Surface, new Vec2(u, v)))
                {
                    continue;
                }

                Vec3 n = f.Face.Surface.Normal(u, v);
                if (SMath.Abs(n.Dot(d)) < 1e-6)
                {
                    return null; // grazing
                }

                count++;
            }
        }

        return count;
    }

    /// <summary>The ray parameters in [lo, hi] where p + t·d meets the surface.</summary>
    private static List<double> Roots(SurfaceGeom s, Vec3 p, Vec3 d, double lo, double hi)
    {
        Frame f = s.Frame;
        Vec3 rel = p - f.Origin;
        double x = rel.Dot(f.X), y = rel.Dot(f.Y), z = rel.Dot(f.Z);
        double dx = d.Dot(f.X), dy = d.Dot(f.Y), dz = d.Dot(f.Z);
        double[] poly;
        switch (s)
        {
            case PlaneGeom:
                if (SMath.Abs(dz) < 1e-12)
                {
                    return [];
                }

                return [-z / dz];
            case CylinderGeom c:
                poly = [(x * x) + (y * y) - (c.Radius * c.Radius), 2 * ((x * dx) + (y * dy)), (dx * dx) + (dy * dy)];
                break;
            case ConeGeom c:
            {
                double k = SMath.Tan(c.SemiAngle);
                double r0 = c.Radius + (z * k);
                poly = [(x * x) + (y * y) - (r0 * r0), 2 * ((x * dx) + (y * dy) - (r0 * k * dz)), (dx * dx) + (dy * dy) - (k * k * dz * dz)];
                break;
            }

            case SphereGeom sp:
                poly = [(x * x) + (y * y) + (z * z) - (sp.Radius * sp.Radius), 2 * ((x * dx) + (y * dy) + (z * dz)), 1];
                break;
            case TorusGeom t:
            {
                double bigR = t.MajorRadius, r = t.MinorRadius;
                double b = 2 * ((x * dx) + (y * dy) + (z * dz));
                double cc = (x * x) + (y * y) + (z * z);
                double pp = (dx * dx) + (dy * dy), qq = 2 * ((x * dx) + (y * dy)), rr = (x * x) + (y * y);
                double dd = cc + (bigR * bigR) - (r * r);
                double r4 = 4 * bigR * bigR;
                poly = [(dd * dd) - (r4 * rr), (2 * b * dd) - (r4 * qq), (b * b) + (2 * dd) - (r4 * pp), 2 * b, 1];
                break;
            }

            default:
                throw new UnsupportedGeometryException($"Boolean: cannot classify against {s.GetType().Name} faces.");
        }

        List<double> roots = PolyRoots(poly, lo, hi);
        if (s is ConeGeom cone)
        {
            // Keep the nappe the cone uses (radius R + z·tan α ≥ 0).
            double k = SMath.Tan(cone.SemiAngle);
            roots.RemoveAll(t => cone.Radius + ((z + (t * dz)) * k) < 0);
        }

        return roots;
    }

    /// <summary>
    /// Real roots in [lo, hi] of Σ cᵢ tⁱ, isolated between the roots of the derivative (where
    /// the polynomial is monotonic) and refined by bisection.
    /// </summary>
    internal static List<double> PolyRoots(double[] c, double lo, double hi)
    {
        int deg = c.Length - 1;
        while (deg > 0 && c[deg] == 0)
        {
            deg--;
        }

        if (deg <= 0)
        {
            return [];
        }

        double[] coeffs = c[..(deg + 1)];
        if (deg == 1)
        {
            double t = -coeffs[0] / coeffs[1];
            return t >= lo && t <= hi ? [t] : [];
        }

        var derivative = new double[deg];
        for (int i = 1; i <= deg; i++)
        {
            derivative[i - 1] = i * coeffs[i];
        }

        var breaks = new List<double> { lo };
        breaks.AddRange(PolyRoots(derivative, lo, hi).Where(t => t > lo && t < hi));
        breaks.Add(hi);
        var roots = new List<double>();
        for (int i = 0; i + 1 < breaks.Count; i++)
        {
            double a = breaks[i], b = breaks[i + 1];
            double fa = Eval(coeffs, a), fb = Eval(coeffs, b);
            if (fa == 0)
            {
                if (roots.Count == 0 || roots[^1] != a)
                {
                    roots.Add(a);
                }

                continue;
            }

            if ((fa > 0) == (fb > 0))
            {
                continue;
            }

            for (int it = 0; it < 200 && b - a > 1e-15 * SMath.Max(1, SMath.Abs(a)); it++)
            {
                double m = (a + b) / 2;
                double fm = Eval(coeffs, m);
                if ((fm > 0) == (fa > 0))
                {
                    a = m;
                    fa = fm;
                }
                else
                {
                    b = m;
                }
            }

            roots.Add((a + b) / 2);
        }

        return roots;
    }

    private static double Eval(double[] c, double t)
    {
        double v = 0;
        for (int i = c.Length - 1; i >= 0; i--)
        {
            v = (v * t) + c[i];
        }

        return v;
    }

    private static bool RayBox(Vec3 p, Vec3 d, Box3 box, out double tmin, out double tmax)
    {
        tmin = double.NegativeInfinity;
        tmax = double.PositiveInfinity;
        for (int k = 0; k < 3; k++)
        {
            double o = k == 0 ? p.X : k == 1 ? p.Y : p.Z;
            double dir = k == 0 ? d.X : k == 1 ? d.Y : d.Z;
            double mn = k == 0 ? box.Min.X : k == 1 ? box.Min.Y : box.Min.Z;
            double mx = k == 0 ? box.Max.X : k == 1 ? box.Max.Y : box.Max.Z;
            if (SMath.Abs(dir) < 1e-300)
            {
                if (o < mn || o > mx)
                {
                    return false;
                }

                continue;
            }

            double t1 = (mn - o) / dir, t2 = (mx - o) / dir;
            if (t1 > t2)
            {
                (t1, t2) = (t2, t1);
            }

            tmin = SMath.Max(tmin, t1);
            tmax = SMath.Min(tmax, t2);
        }

        return tmin <= tmax;
    }

    private sealed class FaceData
    {
        private readonly List<Edge> _edges;

        public FaceData(Face face, double tolerance)
        {
            Face = face;
            Box = FaceBounds.Of(face).Inflate(tolerance * 10);
            Polygons = FaceUv.LoopPolygons(face, 1024);
            _edges = [.. face.Loops.SelectMany(l => l.Coedges).Select(c => c.Edge)];
        }

        public Face Face { get; }

        public Box3 Box { get; }

        public List<List<Vec2>> Polygons { get; }

        public bool NearBoundary(Vec3 q, double margin)
        {
            foreach (Edge e in _edges)
            {
                if (DistanceToEdge(e, q) <= margin)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>The distance from a point to an edge (its curve clamped to the edge's span).</summary>
    public static double DistanceToEdge(Edge e, Vec3 q)
    {
        double t = e.Curve.ParameterOf(q);
        double period = e.Curve.Period;
        if (period > 0)
        {
            t = e.T0 + BCurve.Mod(t - e.T0, period);
        }

        if (t >= e.T0 && t <= e.T1)
        {
            return e.PointAt(t).DistanceTo(q);
        }

        return SMath.Min(e.Start.Point.DistanceTo(q), e.End.Point.DistanceTo(q));
    }
}

/// <summary>Bounds of single faces, from the same analytic extremes as a solid's bounds.</summary>
internal static class FaceBounds
{
    public static Box3 Of(Face face) => new Solid([face], null, ModelingTolerance.Default).Bounds;
}
