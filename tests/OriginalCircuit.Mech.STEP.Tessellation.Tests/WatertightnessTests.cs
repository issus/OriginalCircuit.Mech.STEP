using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Schema;
using OriginalCircuit.Mech.STEP.Tessellation;

namespace OriginalCircuit.Mech.STEP.Tessellation.Tests;

/// <summary>
/// Watertightness regression tests: after welding coincident vertices by position, a closed
/// solid's mesh must be a 2-manifold — every edge shared by exactly two triangles.
/// </summary>
public sealed class WatertightnessTests
{
    private static string Path(string name) => System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", name);

    private static (int Boundary, int NonManifold) EdgeStats(TriangleMesh mesh)
    {
        long Key(Vec3 p) => ((long)System.Math.Round(p.X * 1e6) * 73856093)
            ^ ((long)System.Math.Round(p.Y * 1e6) * 19349663)
            ^ ((long)System.Math.Round(p.Z * 1e6) * 83492791);

        var use = new Dictionary<(long, long), int>();
        for (int t = 0; t < mesh.Indices.Count; t += 3)
        {
            long[] k = [Key(mesh.Positions[mesh.Indices[t]]), Key(mesh.Positions[mesh.Indices[t + 1]]), Key(mesh.Positions[mesh.Indices[t + 2]])];
            for (int e = 0; e < 3; e++)
            {
                long a = k[e], b = k[(e + 1) % 3];
                var key = a < b ? (a, b) : (b, a);
                use[key] = use.GetValueOrDefault(key) + 1;
            }
        }

        return (use.Values.Count(c => c == 1), use.Values.Count(c => c > 2));
    }

    [Theory]
    [InlineData("connector-molex-734150963.step")] // closed solid: planes + cylinders + cones
    [InlineData("bspline-simple-keystone.step")]   // closed solid incl. B-spline surfaces
    public void Closed_solid_meshes_are_watertight_manifolds(string fixture)
    {
        var tess = new Tessellator(StepModel.Load(Path(fixture)));
        SceneNode scene = tess.TessellateScene();

        foreach (SceneNode node in scene.Children)
        {
            if (node.Mesh is not { } mesh)
            {
                continue;
            }

            (int boundary, int nonManifold) = EdgeStats(mesh);
            Assert.Equal(0, boundary);
            Assert.Equal(0, nonManifold);
        }
    }

    [Fact]
    public void Cap_face_with_multiple_holes_triangulates_completely()
    {
        // The BGA has planar cap faces pierced by many circular holes (where ball/pin barrels
        // meet the cap). Regression for the multi-hole triangulation fix: no large boundary gap.
        var tess = new Tessellator(StepModel.Load(Path("bga-micron-96ball.step")));
        SceneNode scene = tess.TessellateScene();

        TriangleMesh mesh = scene.Children.First(c => c.Mesh is not null).Mesh!;
        (int boundary, _) = EdgeStats(mesh);

        // Before the fix this was ~208 open edges (whole hole rings missing). Now near-zero
        // (a handful at sphere poles remains a known parameterization limit).
        Assert.True(boundary < 16, $"expected the cap holes to close, got {boundary} boundary edges");
    }
}
