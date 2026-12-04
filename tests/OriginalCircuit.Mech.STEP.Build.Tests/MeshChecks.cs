using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Tessellation;

namespace OriginalCircuit.Mech.STEP.Build.Tests;

/// <summary>Watertightness, volume and bounds of tessellated meshes.</summary>
internal static class MeshChecks
{
    /// <summary>Welds positions (to 1e-6) and returns how many triangles use each undirected edge.</summary>
    public static Dictionary<(long, long), int> EdgeUse(TriangleMesh mesh, Matrix4? transform = null)
    {
        var ids = new Dictionary<(long, long, long), long>();
        long Id(Vec3 p)
        {
            var key = ((long)Math.Round(p.X * 1e6), (long)Math.Round(p.Y * 1e6), (long)Math.Round(p.Z * 1e6));
            if (!ids.TryGetValue(key, out long id))
            {
                id = ids.Count;
                ids[key] = id;
            }

            return id;
        }

        Matrix4 m = transform ?? Matrix4.Identity;
        var use = new Dictionary<(long, long), int>();
        for (int t = 0; t < mesh.Indices.Count; t += 3)
        {
            long[] k = [.. Enumerable.Range(0, 3).Select(i => Id(m.TransformPoint(mesh.Positions[mesh.Indices[t + i]])))];
            for (int e = 0; e < 3; e++)
            {
                long a = k[e], b = k[(e + 1) % 3];
                if (a == b)
                {
                    continue;
                }

                var key = a < b ? (a, b) : (b, a);
                use[key] = use.GetValueOrDefault(key) + 1;
            }
        }

        return use;
    }

    /// <summary>True if every welded edge is shared by exactly two triangles.</summary>
    public static bool IsWatertight(TriangleMesh mesh) => EdgeUse(mesh).Values.All(c => c == 2);

    /// <summary>The signed enclosed volume Σ p₀·(p₁ × p₂)/6 (positive for outward winding).</summary>
    public static double Volume(TriangleMesh mesh)
    {
        double v = 0;
        for (int t = 0; t < mesh.Indices.Count; t += 3)
        {
            Vec3 p0 = mesh.Positions[mesh.Indices[t]];
            Vec3 p1 = mesh.Positions[mesh.Indices[t + 1]];
            Vec3 p2 = mesh.Positions[mesh.Indices[t + 2]];
            v += p0.Dot(p1.Cross(p2)) / 6;
        }

        return v;
    }

    /// <summary>The bounding box of the mesh positions.</summary>
    public static Box3 Bounds(TriangleMesh mesh) => mesh.Positions.Aggregate(Box3.Empty, (b, p) => b.Union(p));
}
