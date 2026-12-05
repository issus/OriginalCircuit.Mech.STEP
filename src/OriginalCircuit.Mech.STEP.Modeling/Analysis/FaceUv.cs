using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling.Analysis;

/// <summary>
/// Maps a face's boundary into its surface's parameter space. Periodic parameters are unwrapped
/// continuously along each loop, starting from a per-face reference point, so a face that spans
/// the (−π, π] branch cut still has a simple, correctly oriented boundary. Faces never span a full
/// period (the kernel splits closed surfaces), which makes the unwrapping unambiguous.
/// </summary>
/// <remarks>
/// A boundary may pass through a singular point of the parameterisation, where ∂S/∂u vanishes: a
/// sphere's pole or a cone's apex. There u is undefined (the boundary jumps from one meridian to
/// another), so such points are skipped when unwrapping and the jump is taken to the nearest
/// branch. That is unambiguous only if the face spans less than half a period across the
/// singularity, which the features that create such faces guarantee.
/// </remarks>
internal static class FaceUv
{
    /// <summary>
    /// The raw parameters of the face's first regular boundary vertex (not at a pole or apex): the
    /// unwrapping anchor.
    /// </summary>
    public static (double U, double V) Reference(Face face)
    {
        SurfaceGeom s = face.Surface;
        foreach (Coedge ce in face.OuterLoop.Coedges)
        {
            (double U, double V) uv = s.Project(ce.StartVertex.Point);
            if (!IsSingular(s, uv))
            {
                return uv;
            }
        }

        return s.Project(face.OuterLoop.Coedges[0].StartVertex.Point);
    }

    /// <summary>True where the parameterisation is singular in u (∂S/∂u vanishes): a pole or apex.</summary>
    public static bool IsSingular(SurfaceGeom surface, (double U, double V) uv)
    {
        if (surface.PeriodU == 0)
        {
            return false;
        }

        (Vec3 du, Vec3 dv) = surface.Derivatives(uv.U, uv.V);
        return du.Length <= 1e-9 * SMath.Max(dv.Length, 1e-300);
    }

    /// <summary>The value equal to <paramref name="value"/> modulo the period that is nearest <paramref name="near"/>.</summary>
    public static double UnwrapNear(double value, double near, double period) =>
        period > 0 ? value + (period * SMath.Round((near - value) / period)) : value;

    /// <summary>Projects a point and unwraps it next to a previous parameter pair.</summary>
    public static (double U, double V) ProjectNear(SurfaceGeom surface, Vec3 point, (double U, double V) near)
    {
        (double u, double v) = surface.Project(point);
        return (UnwrapNear(u, near.U, surface.PeriodU), UnwrapNear(v, near.V, surface.PeriodV));
    }

    /// <summary>
    /// The number of straight pieces used to sample an edge: one for a line, otherwise enough
    /// that each piece sweeps at most π / <paramref name="piecesPerHalfTurn"/>.
    /// </summary>
    public static int Pieces(Edge edge, int piecesPerHalfTurn) => edge.Curve.SamplePieces(edge.T0, edge.T1, piecesPerHalfTurn);

    /// <summary>
    /// Each loop of the face as a closed polygon in unwrapped parameter space (the closing point
    /// is not repeated). Curved edges are sampled finely enough for orientation and containment
    /// tests.
    /// </summary>
    public static List<List<Vec2>> LoopPolygons(Face face, int piecesPerHalfTurn = 48)
    {
        SurfaceGeom s = face.Surface;
        (double U, double V) reference = Reference(face);
        var result = new List<List<Vec2>>(face.Loops.Count);
        foreach (Loop loop in face.Loops)
        {
            // Unwrap the regular samples; singular ones (poles) keep only their v for now.
            var samples = new List<(double U, double V, bool Singular)>();
            (double U, double V) prev = reference;
            foreach (Coedge ce in loop.Coedges)
            {
                Edge e = ce.Edge;
                int pieces = Pieces(e, piecesPerHalfTurn);
                for (int k = 0; k < pieces; k++)
                {
                    double f = (double)k / pieces;
                    double t = ce.SameSense ? e.T0 + ((e.T1 - e.T0) * f) : e.T1 - ((e.T1 - e.T0) * f);
                    (double u, double v) = s.Project(e.PointAt(t));
                    if (IsSingular(s, (u, v)))
                    {
                        samples.Add((0, UnwrapNear(v, prev.V, s.PeriodV), true));
                        continue;
                    }

                    prev = (UnwrapNear(u, prev.U, s.PeriodU), UnwrapNear(v, prev.V, s.PeriodV));
                    samples.Add((prev.U, prev.V, false));
                }
            }

            // A pole is a segment in parameter space: from the u of the regular sample before it
            // to the u of the one after it, at the pole's v.
            var poly = new List<Vec2>(samples.Count + 4);
            int n = samples.Count;
            for (int i = 0; i < n; i++)
            {
                if (!samples[i].Singular)
                {
                    poly.Add(new Vec2(samples[i].U, samples[i].V));
                    continue;
                }

                double before = double.NaN, after = double.NaN;
                for (int j = 1; j < n && (double.IsNaN(before) || double.IsNaN(after)); j++)
                {
                    if (double.IsNaN(before) && !samples[(i - j + n) % n].Singular)
                    {
                        before = samples[(i - j + n) % n].U;
                    }

                    if (double.IsNaN(after) && !samples[(i + j) % n].Singular)
                    {
                        after = samples[(i + j) % n].U;
                    }
                }

                if (double.IsNaN(before))
                {
                    continue; // no regular sample at all: nothing to anchor the pole to
                }

                poly.Add(new Vec2(before, samples[i].V));
                poly.Add(new Vec2(after, samples[i].V));
            }

            result.Add(poly);
        }

        return result;
    }

    /// <summary>The signed area of a closed polygon (positive when counter-clockwise).</summary>
    public static double SignedArea(IReadOnlyList<Vec2> poly)
    {
        double a = 0;
        for (int i = 0; i < poly.Count; i++)
        {
            a += poly[i].Cross(poly[(i + 1) % poly.Count]);
        }

        return a / 2;
    }

    /// <summary>Even–odd containment of a parameter point in a face's loop polygons.</summary>
    public static bool Contains(List<List<Vec2>> loops, Vec2 p)
    {
        bool inside = false;
        foreach (List<Vec2> poly in loops)
        {
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            {
                Vec2 a = poly[i], b = poly[j];
                if ((a.Y > p.Y) != (b.Y > p.Y) &&
                    p.X < ((b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y)) + a.X)
                {
                    inside = !inside;
                }
            }
        }

        return inside;
    }

    /// <summary>
    /// Containment allowing for periodicity: the point is tested at every period shift that could
    /// land inside the (unwrapped) loops.
    /// </summary>
    public static bool ContainsPeriodic(List<List<Vec2>> loops, SurfaceGeom surface, Vec2 p)
    {
        int ju = surface.PeriodU > 0 ? 2 : 0;
        int jv = surface.PeriodV > 0 ? 2 : 0;
        for (int i = -ju; i <= ju; i++)
        {
            for (int j = -jv; j <= jv; j++)
            {
                var shifted = new Vec2(p.X + (i * surface.PeriodU), p.Y + (j * surface.PeriodV));
                if (Contains(loops, shifted))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
