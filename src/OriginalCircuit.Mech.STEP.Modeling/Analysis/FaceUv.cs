using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling.Analysis;

/// <summary>
/// Maps a face's boundary into its surface's parameter space. Periodic parameters are unwrapped
/// continuously along each loop, starting from a per-face reference point, so a face that spans
/// the (−π, π] branch cut still has a simple, correctly oriented boundary. Faces never span a full
/// period (the kernel splits closed surfaces), which makes the unwrapping unambiguous.
/// </summary>
internal static class FaceUv
{
    /// <summary>The raw parameters of the face's first boundary vertex: the unwrapping anchor.</summary>
    public static (double U, double V) Reference(Face face) =>
        face.Surface.Project(face.OuterLoop.Coedges[0].StartVertex.Point);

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
    public static int Pieces(Edge edge, int piecesPerHalfTurn) =>
        edge.Curve is LineGeom ? 1 : SMath.Max(2, (int)SMath.Ceiling((edge.T1 - edge.T0) / SMath.PI * piecesPerHalfTurn));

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
            var poly = new List<Vec2>();
            (double U, double V) prev = reference;
            foreach (Coedge ce in loop.Coedges)
            {
                Edge e = ce.Edge;
                int pieces = Pieces(e, piecesPerHalfTurn);
                for (int k = 0; k < pieces; k++)
                {
                    double f = (double)k / pieces;
                    double t = ce.SameSense ? e.T0 + ((e.T1 - e.T0) * f) : e.T1 - ((e.T1 - e.T0) * f);
                    prev = ProjectNear(s, e.PointAt(t), prev);
                    poly.Add(new Vec2(prev.U, prev.V));
                }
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
