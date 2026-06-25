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

    // Quantise a position to an exact integer grid (1e-6 model units). Used as the vertex key for
    // edge counting. A *tuple* key (not a hashed scalar) is essential: an XOR-of-scalars hash
    // collides for the symmetrically repeated geometry in these parts (e.g. the 96 mirrored BGA
    // balls), which silently fuses distinct edges and reports phantom non-manifold counts.
    private static (long, long, long) Quantize(Vec3 p) => (
        (long)System.Math.Round(p.X * 1e6),
        (long)System.Math.Round(p.Y * 1e6),
        (long)System.Math.Round(p.Z * 1e6));

    private static (int Boundary, int NonManifold) EdgeStats(TriangleMesh mesh)
    {
        var use = new Dictionary<((long, long, long), (long, long, long)), int>();
        for (int t = 0; t < mesh.Indices.Count; t += 3)
        {
            (long, long, long)[] k =
            [
                Quantize(mesh.Positions[mesh.Indices[t]]),
                Quantize(mesh.Positions[mesh.Indices[t + 1]]),
                Quantize(mesh.Positions[mesh.Indices[t + 2]]),
            ];
            for (int e = 0; e < 3; e++)
            {
                (long, long, long) a = k[e], b = k[(e + 1) % 3];
                var key = Compare(a, b) < 0 ? (a, b) : (b, a);
                use[key] = use.GetValueOrDefault(key) + 1;
            }
        }

        return (use.Values.Count(c => c == 1), use.Values.Count(c => c > 2));
    }

    private static int Compare((long, long, long) a, (long, long, long) b) =>
        Comparer<(long, long, long)>.Default.Compare(a, b);

    [Theory]
    [InlineData("connector-molex-734150963.step")]  // closed solid: planes + cylinders + cones
    [InlineData("bspline-simple-keystone.step")]    // closed solid incl. B-spline surfaces
    [InlineData("bga-micron-96ball.step")]          // 96 ball caps + multi-hole cap planes
    [InlineData("bspline-rational-mallory.step")]   // closed solid incl. v-periodic B-spline bands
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
        // The BGA has planar cap faces pierced by ~48 circular holes each (where ball barrels meet
        // the cap). The bridged ear-clip overlapped triangles there; the constrained-Delaunay
        // fallback closes them cleanly, so the whole multi-hole cap is now watertight.
        var tess = new Tessellator(StepModel.Load(Path("bga-micron-96ball.step")));
        SceneNode scene = tess.TessellateScene();

        TriangleMesh mesh = scene.Children.First(c => c.Mesh is not null).Mesh!;
        (int boundary, int nonManifold) = EdgeStats(mesh);

        Assert.Equal(0, boundary);
        Assert.Equal(0, nonManifold);
    }

    [Fact]
    public void Spherical_ball_faces_tessellate_as_watertight_caps()
    {
        // The 96 BGA solder balls are SPHERICAL_SURFACE faces whose boundary dips to the pole
        // along a degenerate meridian "slit"; ear-clipping that in UV folds over the pole
        // singularity and produced 48 non-manifold edges. The structured polar-cap tessellation
        // must leave every sphere-incident edge manifold (shared by exactly two triangles).
        var tess = new Tessellator(StepModel.Load(Path("bga-micron-96ball.step")));
        SceneNode scene = tess.TessellateScene();

        var sphericalFaces = tess.FaceLog
            .Where(f => f.Surface.Contains("SPHERICAL", StringComparison.Ordinal))
            .Select(f => f.FaceId)
            .ToHashSet();
        Assert.Equal(96, sphericalFaces.Count);

        foreach (SceneNode node in scene.Children)
        {
            if (node.Mesh is not { } mesh)
            {
                continue;
            }

            Assert.Equal(0, NonManifoldEdgesIncidentToFaces(mesh, sphericalFaces));
        }
    }

    [Fact]
    public void Wound_thread_bspline_faces_tessellate_without_cross_barrel_chords()
    {
        // An SMA connector whose external screw thread is a stack of anisotropic B-spline faces
        // wrapping the barrel ~3 turns. Two compounding bugs used to leave 5–6 mm chords straight
        // across the bore (occluding the internal dielectric/contact): the boundary B-spline edge
        // curves were under-sampled, and a reversed-parameterisation curve had its endpoints
        // snapped the wrong way, drawing a chord from the start vertex to the far end of the curve.
        // Arc-length edge sampling + orientation-before-snap fixed it. The thread B-spline faces
        // must now tessellate with only short (sub-millimetre) chords.
        var tess = new Tessellator(StepModel.Load(Path("connector-sma-amphenol-901-10510-2.step")));
        SceneNode scene = tess.TessellateScene();

        var bsplineFaces = tess.FaceLog
            .Where(f => f.Surface.Contains("B_SPLINE", StringComparison.Ordinal))
            .Select(f => f.FaceId)
            .ToHashSet();
        Assert.True(bsplineFaces.Count >= 8, $"expected the wound thread's B-spline faces, found {bsplineFaces.Count}");

        TriangleMesh mesh = scene.Children.First(c => c.Mesh is not null).Mesh!;

        // No triangle edge sourced from a thread B-spline face may span more than 1.5 mm: a clean
        // thread chords at < 0.6 mm, whereas the cross-barrel regression produced ~5–6 mm edges.
        double maxThreadEdge = MaxEdgeOnFaces(mesh, bsplineFaces);
        Assert.True(maxThreadEdge < 1.5, $"thread B-spline faces have a {maxThreadEdge:F2} mm chord (cross-barrel regression)");

        // The mesh boundary must be closed. (The source model has exactly one coincident-face
        // overlap at the thread runout, where the chamfer cone and the terminal thread flank share
        // a region — a vendor-geometry artifact, not a tessellation defect — so allow one
        // non-manifold edge but no more; the broken state had dozens.)
        (int boundary, int nonManifold) = EdgeStats(mesh);
        Assert.Equal(0, boundary);
        Assert.True(nonManifold <= 1, $"expected ≤1 (model coincidence), got {nonManifold}");
    }

    /// <summary>The longest triangle edge among triangles sourced from one of <paramref name="faceIds"/>.</summary>
    private static double MaxEdgeOnFaces(TriangleMesh mesh, HashSet<long> faceIds)
    {
        var triFace = new long[mesh.TriangleCount];
        foreach (MeshPart part in mesh.Parts)
        {
            for (int t = part.IndexOffset / 3; t < (part.IndexOffset + part.IndexCount) / 3; t++)
            {
                triFace[t] = part.SourceFaceId;
            }
        }

        double max = 0;
        for (int t = 0; t < mesh.TriangleCount; t++)
        {
            if (!faceIds.Contains(triFace[t]))
            {
                continue;
            }

            Vec3 p0 = mesh.Positions[mesh.Indices[(t * 3) + 0]];
            Vec3 p1 = mesh.Positions[mesh.Indices[(t * 3) + 1]];
            Vec3 p2 = mesh.Positions[mesh.Indices[(t * 3) + 2]];
            max = System.Math.Max(max, System.Math.Max((p0 - p1).Length, System.Math.Max((p1 - p2).Length, (p2 - p0).Length)));
        }

        return max;
    }

    /// <summary>
    /// Counts non-manifold edges (shared by more than two triangles) that touch at least one
    /// triangle originating from one of <paramref name="faceIds"/>.
    /// </summary>
    private static int NonManifoldEdgesIncidentToFaces(TriangleMesh mesh, HashSet<long> faceIds)
    {
        var triFace = new long[mesh.TriangleCount];
        foreach (MeshPart part in mesh.Parts)
        {
            for (int t = part.IndexOffset / 3; t < (part.IndexOffset + part.IndexCount) / 3; t++)
            {
                triFace[t] = part.SourceFaceId;
            }
        }

        var use = new Dictionary<((long, long, long), (long, long, long)), (int Count, bool Touches)>();
        for (int t = 0; t < mesh.TriangleCount; t++)
        {
            bool touches = faceIds.Contains(triFace[t]);
            (long, long, long)[] k =
            [
                Quantize(mesh.Positions[mesh.Indices[(t * 3) + 0]]),
                Quantize(mesh.Positions[mesh.Indices[(t * 3) + 1]]),
                Quantize(mesh.Positions[mesh.Indices[(t * 3) + 2]]),
            ];
            for (int e = 0; e < 3; e++)
            {
                (long, long, long) a = k[e], b = k[(e + 1) % 3];
                var key = Compare(a, b) < 0 ? (a, b) : (b, a);
                (int Count, bool Touches) cur = use.GetValueOrDefault(key);
                use[key] = (cur.Count + 1, cur.Touches || touches);
            }
        }

        return use.Values.Count(v => v.Count > 2 && v.Touches);
    }
}
