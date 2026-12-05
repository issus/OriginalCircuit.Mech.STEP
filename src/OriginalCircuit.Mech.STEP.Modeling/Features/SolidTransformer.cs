using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>
/// Applies a similarity transform (rotation, reflection, translation and uniform scale) to a
/// solid exactly: every vertex, curve and surface is mapped, so the result has the same topology,
/// lineage and appearance.
/// </summary>
/// <remarks>
/// <para>
/// With M = s·Q (Q orthogonal, s &gt; 0), a frame maps to M·O and Q·X, Q·Y, Q·Z. A curve keeps
/// X′ = Q·X and Y′ = Q·Y, which preserves its parameterisation (C′(t) = M·C(t)); its Z is recomputed
/// as X′ × Y′ so the frame stays right-handed, so edge parameters and directions carry over.
/// </para>
/// <para>
/// A surface keeps X′ = Q·X and Z′ = Q·Z and takes Y′ = Z′ × X′, which is Q·Y for a rotation and
/// −Q·Y for a reflection. Every kernel surface's natural normal is then the image of the old one
/// (a plane's is Z′; a cylinder's, cone's, sphere's and torus's point away from their axis or
/// centre), and outward normals map to outward normals, so each face keeps its sense. What a
/// reflection does change is handedness: a loop that ran counter-clockwise about the outward normal
/// runs clockwise about its image, so every loop is reversed.
/// </para>
/// </remarks>
internal static class SolidTransformer
{
    public static Solid Apply(Solid solid, Matrix4 m)
    {
        double scale = UniformScale(m);
        bool mirror = m.Determinant3 < 0;
        var vertices = new Dictionary<Vertex, Vertex>(ReferenceEqualityComparer.Instance);
        var edges = new Dictionary<Edge, Edge>(ReferenceEqualityComparer.Instance);

        Vertex MapVertex(Vertex v)
        {
            if (!vertices.TryGetValue(v, out Vertex? mapped))
            {
                mapped = new Vertex(m.TransformPoint(v.Point));
                vertices[v] = mapped;
            }

            return mapped;
        }

        Edge MapEdge(Edge e)
        {
            if (!edges.TryGetValue(e, out Edge? mapped))
            {
                mapped = new Edge(Curve(e.Curve, m, scale), MapVertex(e.Start), MapVertex(e.End), e.Lineage);
                edges[e] = mapped;
            }

            return mapped;
        }

        var faces = new List<Face>(solid.Faces.Count);
        foreach (Face face in solid.Faces)
        {
            var loops = new List<Loop>(face.Loops.Count);
            foreach (Loop loop in face.Loops)
            {
                IEnumerable<Coedge> coedges = mirror
                    ? Enumerable.Reverse(loop.Coedges).Select(c => new Coedge(MapEdge(c.Edge), !c.SameSense))
                    : loop.Coedges.Select(c => new Coedge(MapEdge(c.Edge), c.SameSense));
                loops.Add(new Loop([.. coedges], loop.IsOuter));
            }

            faces.Add(new Face(Surface(face.Surface, m, scale), face.SameSense, loops, face.Appearance, face.Lineage));
        }

        return new Solid(faces, solid.Appearance, solid.Tolerance);
    }

    /// <summary>The scale s of a similarity M = s·Q.</summary>
    /// <exception cref="ArgumentException">M is projective, shears, or scales unevenly.</exception>
    public static double UniformScale(Matrix4 m)
    {
        Vec3 x = m.TransformDirection(Vec3.UnitX), y = m.TransformDirection(Vec3.UnitY), z = m.TransformDirection(Vec3.UnitZ);
        double s = x.Length;
        const double tol = 1e-9;
        bool similar = s > 1e-12 &&
            SMath.Abs(y.Length - s) <= tol * s && SMath.Abs(z.Length - s) <= tol * s &&
            SMath.Abs(x.Dot(y)) <= tol * s * s && SMath.Abs(y.Dot(z)) <= tol * s * s && SMath.Abs(z.Dot(x)) <= tol * s * s;
        (double X, double Y, double Z, double W) origin = m.Transform4(Vec3.Zero);
        (double X, double Y, double Z, double W) unit = m.Transform4(Vec3.UnitX);
        if (!similar || origin.W != 1 || unit.W != 1)
        {
            throw new ArgumentException(
                "A solid can only be moved, rotated, mirrored or scaled uniformly: the transform must be a similarity.", nameof(m));
        }

        return s;
    }

    private static CurveGeom Curve(CurveGeom curve, Matrix4 m, double s) => curve switch
    {
        LineGeom l => new LineGeom(m.TransformPoint(l.Origin), m.TransformDirection(l.Direction)),
        CircleGeom c => new CircleGeom(CurveFrame(c.Frame, m, s), c.Radius * s),
        EllipseGeom e => new EllipseGeom(CurveFrame(e.Frame, m, s), e.SemiAxis1 * s, e.SemiAxis2 * s),
        ParabolaGeom p => new ParabolaGeom(CurveFrame(p.Frame, m, s), p.FocalDistance * s),
        HyperbolaGeom h => new HyperbolaGeom(CurveFrame(h.Frame, m, s), h.SemiAxis * s, h.SemiImagAxis * s),
        SplineGeom sp => new SplineGeom([.. sp.Points.Select(m.TransformPoint)], [.. sp.Breaks.Select(t => t * s)]),
        _ => throw new NotSupportedException($"Cannot transform curve type {curve.GetType().Name}."),
    };

    private static SurfaceGeom Surface(SurfaceGeom surface, Matrix4 m, double s) => surface switch
    {
        PlaneGeom p => new PlaneGeom(SurfaceFrame(p.Frame, m, s)),
        CylinderGeom c => new CylinderGeom(SurfaceFrame(c.Frame, m, s), c.Radius * s),
        ConeGeom c => new ConeGeom(SurfaceFrame(c.Frame, m, s), c.Radius * s, c.SemiAngle),
        SphereGeom sp => new SphereGeom(SurfaceFrame(sp.Frame, m, s), sp.Radius * s),
        TorusGeom t => new TorusGeom(SurfaceFrame(t.Frame, m, s), t.MajorRadius * s, t.MinorRadius * s),
        _ => throw new NotSupportedException($"Cannot transform surface type {surface.GetType().Name}."),
    };

    private static Frame CurveFrame(Frame f, Matrix4 m, double s)
    {
        Vec3 x = m.TransformDirection(f.X) / s, y = m.TransformDirection(f.Y) / s;
        return new Frame(m.TransformPoint(f.Origin), x, y, x.Cross(y));
    }

    private static Frame SurfaceFrame(Frame f, Matrix4 m, double s)
    {
        Vec3 x = m.TransformDirection(f.X) / s, z = m.TransformDirection(f.Z) / s;
        return new Frame(m.TransformPoint(f.Origin), x, z.Cross(x), z);
    }
}
