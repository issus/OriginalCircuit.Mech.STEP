using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling.Analysis;

/// <summary>
/// Computes a solid's tight axis-aligned bounds from its exact geometry.
/// </summary>
/// <remarks>
/// The extreme of a linear function d·p over a face is attained either on the face boundary or
/// at an interior critical point of the surface. Planes, cylinders and cones are ruled, so along
/// a ruling the function is linear and its extreme lies on the boundary (or is constant along a
/// ruling that reaches the boundary): their extremes are all on edges. Spheres and tori have
/// isolated interior critical points (or, for a torus whose axis is parallel to d, a constant
/// circle), which are tested for containment in the face. Edge extremes are analytic: for a conic
/// C(t) = O + a·cos t·X + b·sin t·Y, component k is stationary at t = atan2(b·Yₖ, a·Xₖ) (+π).
/// </remarks>
internal static class BoundsCalculator
{
    public static Box3 Compute(Solid solid)
    {
        var min = new double[] { double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity };
        var max = new double[] { double.NegativeInfinity, double.NegativeInfinity, double.NegativeInfinity };

        void Include(int k, double value)
        {
            min[k] = SMath.Min(min[k], value);
            max[k] = SMath.Max(max[k], value);
        }

        void IncludePoint(Vec3 p)
        {
            Include(0, p.X);
            Include(1, p.Y);
            Include(2, p.Z);
        }

        foreach (Vertex v in solid.Vertices)
        {
            IncludePoint(v.Point);
        }

        foreach (Edge e in solid.Edges)
        {
            (Frame frame, double a, double b)? conic = e.Curve switch
            {
                CircleGeom c => (c.Frame, c.Radius, c.Radius),
                EllipseGeom el => (el.Frame, el.SemiAxis1, el.SemiAxis2),
                _ => null,
            };

            if (conic is not { } cn)
            {
                continue;
            }

            for (int k = 0; k < 3; k++)
            {
                double xk = Component(cn.frame.X, k) * cn.a;
                double yk = Component(cn.frame.Y, k) * cn.b;
                if (SMath.Abs(xk) + SMath.Abs(yk) < 1e-300)
                {
                    continue;
                }

                double t = SMath.Atan2(yk, xk);
                foreach (double candidate in (ReadOnlySpan<double>)[t, t + SMath.PI])
                {
                    double tc = candidate + (2 * SMath.PI * SMath.Ceiling((e.T0 - candidate) / (2 * SMath.PI)));
                    if (tc <= e.T1)
                    {
                        Include(k, Component(e.PointAt(tc), k));
                    }
                }
            }
        }

        foreach (Face face in solid.Faces)
        {
            if (face.Surface is not (SphereGeom or TorusGeom))
            {
                continue;
            }

            List<List<Vec2>> loops = FaceUv.LoopPolygons(face);
            for (int k = 0; k < 3; k++)
            {
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vec3 d = Axis(k) * sign;
                    switch (face.Surface)
                    {
                        case SphereGeom sp:
                        {
                            Vec3 p = sp.Frame.Origin + (d * sp.Radius);
                            (double u, double v) = sp.Project(p);
                            if (FaceUv.ContainsPeriodic(loops, sp, new Vec2(u, v)))
                            {
                                Include(k, Component(p, k));
                            }

                            break;
                        }

                        case TorusGeom tr:
                        {
                            double dz = d.Dot(tr.Frame.Z);
                            Vec3 perp = d - (tr.Frame.Z * dz);
                            if (perp.Length > 1e-12)
                            {
                                double u = SMath.Atan2(perp.Dot(tr.Frame.Y), perp.Dot(tr.Frame.X));
                                double v = SMath.Atan2(dz, perp.Length);
                                if (FaceUv.ContainsPeriodic(loops, tr, new Vec2(u, v)))
                                {
                                    Include(k, Component(tr.Evaluate(u, v), k));
                                }
                            }
                            else
                            {
                                // Axis parallel to d: the extreme is the whole circle v = ±π/2,
                                // reached if the face's v-range covers it.
                                double v = dz > 0 ? SMath.PI / 2 : -SMath.PI / 2;
                                if (CoversV(loops, v, tr.PeriodV))
                                {
                                    Include(k, Component(tr.Evaluate(0, v), k));
                                }
                            }

                            break;
                        }
                    }
                }
            }
        }

        return double.IsInfinity(min[0])
            ? Box3.Empty
            : new Box3(new Vec3(min[0], min[1], min[2]), new Vec3(max[0], max[1], max[2]));
    }

    private static bool CoversV(List<List<Vec2>> loops, double v, double period)
    {
        double lo = loops.SelectMany(l => l).Min(p => p.Y);
        double hi = loops.SelectMany(l => l).Max(p => p.Y);
        for (int j = -2; j <= 2; j++)
        {
            double shifted = v + (j * period);
            if (shifted > lo && shifted < hi)
            {
                return true;
            }
        }

        return false;
    }

    private static Vec3 Axis(int k) => k switch { 0 => Vec3.UnitX, 1 => Vec3.UnitY, _ => Vec3.UnitZ };

    private static double Component(Vec3 v, int k) => k switch { 0 => v.X, 1 => v.Y, _ => v.Z };
}
