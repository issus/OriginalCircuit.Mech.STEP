using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Modeling.Tests;

/// <summary>
/// Convex polyhedra as lists of face polygons, counter-clockwise seen from outside: an
/// independent reference for planar cuts (chamfers) of convex solids.
/// </summary>
internal static class ConvexPolyhedron
{
    /// <summary>A solid with a plane face for each polygon (vertices closer than 1e-9 are merged).</summary>
    public static Solid ToSolid(List<List<Vec3>> faces, string name)
    {
        var b = new BrepBuilder();
        var vertices = new List<Vertex>();
        var edges = new Dictionary<(Vertex, Vertex), Edge>();
        Vertex V(Vec3 p)
        {
            Vertex? v = vertices.FirstOrDefault(x => (x.Point - p).Length < 1e-9);
            if (v is null)
            {
                vertices.Add(v = b.AddVertex(p));
            }

            return v;
        }

        int index = 0;
        foreach (List<Vec3> f in faces)
        {
            List<Vertex> loop = [.. f.Select(V)];
            var coedges = new List<(Edge, bool)>();
            for (int i = 0; i < loop.Count; i++)
            {
                Vertex a = loop[i], c = loop[(i + 1) % loop.Count];
                if (edges.TryGetValue((c, a), out Edge? back))
                {
                    coedges.Add((back, false));
                }
                else
                {
                    Edge e = b.AddLine(a, c);
                    edges[(a, c)] = e;
                    coedges.Add((e, true));
                }
            }

            Vec3 n = (f[1] - f[0]).Cross(f[2] - f[1]).Normalized();
            b.AddFace(new PlaneGeom(Placements.BuildFrame(f[0], n, f[1] - f[0])), true, coedges, lineage: new Lineage(name, FaceRole.Side, Index: index++));
        }

        return b.Build();
    }

    /// <summary>The face polygons of a solid whose faces are all planar polygons with one loop.</summary>
    public static List<List<Vec3>> Of(Solid s) => [.. s.Faces.Select(f => f.Loops[0].Coedges.Select(c => c.StartVertex.Point).ToList())];

    /// <summary>
    /// Clips a convex polyhedron (faces counter-clockwise seen from outside) to the half-space
    /// (x − p)·n ≤ 0, closing it with the polygon of the cut points.
    /// </summary>
    public static List<List<Vec3>> Clip(List<List<Vec3>> faces, Vec3 p, Vec3 n)
    {
        var result = new List<List<Vec3>>();
        var cap = new List<Vec3>();
        foreach (List<Vec3> f in faces)
        {
            var kept = new List<Vec3>();
            for (int i = 0; i < f.Count; i++)
            {
                Vec3 a = f[i], b = f[(i + 1) % f.Count];
                // Vertices within 1e-12 of the plane count as on it: kept, and part of the cap.
                double da = (a - p).Dot(n), db = (b - p).Dot(n);
                da = Math.Abs(da) < 1e-12 ? 0 : da;
                db = Math.Abs(db) < 1e-12 ? 0 : db;
                if (da <= 0)
                {
                    kept.Add(a);
                }

                if (da == 0)
                {
                    cap.Add(a);
                }

                if ((da < 0 && db > 0) || (da > 0 && db < 0))
                {
                    Vec3 x = a + ((b - a) * (da / (da - db)));
                    kept.Add(x);
                    cap.Add(x);
                }
            }

            if (kept.Count >= 3 && kept.Any(x => (x - p).Dot(n) < -1e-12))
            {
                result.Add(kept);
            }
        }

        cap = [.. cap.Where((x, i) => cap.Take(i).All(y => (x - y).Length > 1e-12))];
        if (cap.Count >= 3)
        {
            // Order the cut points counter-clockwise about n (the cap's outward normal).
            Vec3 c = cap.Aggregate(Vec3.Zero, (s, x) => s + x) * (1.0 / cap.Count);
            Vec3 u = (cap[0] - c).Normalized(), w = n.Cross(u);
            result.Add([.. cap.OrderBy(x => Math.Atan2((x - c).Dot(w), (x - c).Dot(u)))]);
        }

        return result;
    }

    private static Vec3 Normal(List<Vec3> f)
    {
        Vec3 n = Vec3.Zero;
        for (int i = 0; i < f.Count; i++)
        {
            n += f[i].Cross(f[(i + 1) % f.Count]);
        }

        return n;
    }

    /// <summary>The surface area: half the length of each polygon's vector area.</summary>
    public static double Area(List<List<Vec3>> faces) => faces.Sum(f => Normal(f).Length / 2);

    /// <summary>
    /// The integral of mean curvature of a convex polyhedron, Σ L·θ / 2 over its edges, θ being the
    /// angle between the outward normals of the two faces at the edge (the r² coefficient of
    /// Steiner's formula V(K + rB) = V + S·r + M·r² + 4πr³/3).
    /// </summary>
    public static double MeanCurvature(List<List<Vec3>> faces)
    {
        double m = 0;
        for (int i = 0; i < faces.Count; i++)
        {
            Vec3 ni = Normal(faces[i]).Normalized();
            for (int k = 0; k < faces[i].Count; k++)
            {
                Vec3 a = faces[i][k], b = faces[i][(k + 1) % faces[i].Count];
                double length = (b - a).Length;
                if (length < 1e-9)
                {
                    continue;
                }

                // The neighbour runs the same edge the other way.
                int j = Enumerable.Range(0, faces.Count).Single(j => j != i && Enumerable.Range(0, faces[j].Count)
                    .Any(q => (faces[j][q] - b).Length < 1e-9 && (faces[j][(q + 1) % faces[j].Count] - a).Length < 1e-9));
                double cos = Math.Clamp(ni.Dot(Normal(faces[j]).Normalized()), -1, 1);
                m += length * Math.Acos(cos) / 4;
            }
        }

        return m;
    }

    /// <summary>The volume of a closed polyhedron by the divergence theorem over fanned triangles.</summary>
    public static double Volume(List<List<Vec3>> faces) =>
        faces.Sum(f => Enumerable.Range(1, f.Count - 2).Sum(i => f[0].Dot(f[i].Cross(f[i + 1])))) / 6;
}
