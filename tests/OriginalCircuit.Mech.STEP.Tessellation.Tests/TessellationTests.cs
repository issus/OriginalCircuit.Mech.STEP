using OriginalCircuit.Mech.STEP.Core;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Schema;
using OriginalCircuit.Mech.STEP.Tessellation;

namespace OriginalCircuit.Mech.STEP.Tessellation.Tests;

public sealed class TessellationTests
{
    public static TheoryData<string> Fixtures =>
    [
        "bga-micron-96ball.step",
        "connector-molex-734150963.step",
        "dfn-assembly-ad-dfn12.step",
    ];

    private static string Path(string name) => System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", name);

    private static IEnumerable<(SceneNode Node, TriangleMesh Mesh)> MeshNodes(SceneNode scene) =>
        scene.Children.Where(c => c.Mesh is not null).Select(c => (c, c.Mesh!));

    [Theory]
    [MemberData(nameof(Fixtures))]
    public void Scene_produces_meshes_with_valid_geometry(string fixture)
    {
        var model = StepModel.Load(Path(fixture));
        var tess = new Tessellator(model);
        SceneNode scene = tess.TessellateScene();

        List<(SceneNode Node, TriangleMesh Mesh)> meshes = MeshNodes(scene).ToList();
        Assert.NotEmpty(meshes);

        int totalTris = 0;
        foreach ((_, TriangleMesh mesh) in meshes)
        {
            Assert.Equal(mesh.Positions.Count, mesh.Normals.Count);
            Assert.True(mesh.Indices.Count % 3 == 0);
            totalTris += mesh.TriangleCount;

            // Indices in range; positions/normals finite; normals unit length.
            foreach (int i in mesh.Indices)
            {
                Assert.InRange(i, 0, mesh.Positions.Count - 1);
            }

            foreach (Vec3 p in mesh.Positions)
            {
                Assert.True(double.IsFinite(p.X) && double.IsFinite(p.Y) && double.IsFinite(p.Z));
            }

            foreach (Vec3 n in mesh.Normals)
            {
                Assert.InRange(n.Length, 0.99, 1.01);
            }
        }

        Assert.True(totalTris > 100, $"expected a substantial mesh, got {totalTris} triangles");
        Assert.True(tess.TriangulatedFaceCount > 0);
    }

    [Theory]
    [MemberData(nameof(Fixtures))]
    public void Tessellation_does_not_disturb_roundtrip(string fixture)
    {
        byte[] original = File.ReadAllBytes(Path(fixture));
        var model = new StepModel(StepFile.ParseBytes(original));

        var tess = new Tessellator(model);
        _ = tess.TessellateScene();

        Assert.True(model.File.ToBytes().AsSpan().SequenceEqual(original));
    }

    [Theory]
    [MemberData(nameof(Fixtures))]
    public void Mesh_parts_cover_all_indices_and_reference_faces(string fixture)
    {
        var tess = new Tessellator(StepModel.Load(Path(fixture)));
        SceneNode scene = tess.TessellateScene();

        foreach ((_, TriangleMesh mesh) in MeshNodes(scene))
        {
            Assert.NotEmpty(mesh.Parts);
            int covered = mesh.Parts.Sum(p => p.IndexCount);
            Assert.Equal(mesh.Indices.Count, covered);
            Assert.All(mesh.Parts, p => Assert.True(p.SourceFaceId > 0));
            Assert.All(mesh.Parts, p => Assert.NotNull(p.Material));
        }
    }

    [Fact]
    public void Per_face_colours_are_resolved_from_styling()
    {
        // The BGA fixture carries COLOUR_RGB styling; at least two distinct colours should appear.
        var tess = new Tessellator(StepModel.Load(Path("bga-micron-96ball.step")));
        SceneNode scene = tess.TessellateScene();

        var colours = new HashSet<Rgba>();
        foreach ((_, TriangleMesh mesh) in MeshNodes(scene))
        {
            foreach (MeshPart part in mesh.Parts)
            {
                if (part.Material is { } m)
                {
                    colours.Add(m.Color);
                }
            }
        }

        Assert.True(colours.Count >= 2, $"expected multiple resolved colours, got {colours.Count}");
    }

    [Fact]
    public void Assembly_scene_has_a_node_per_placed_component()
    {
        var tess = new Tessellator(StepModel.Load(Path("dfn-assembly-ad-dfn12.step")));
        SceneNode scene = tess.TessellateScene();

        // The DFN package is an assembly: several placed components, not a single body.
        Assert.True(MeshNodes(scene).Count() > 1);

        // Components are placed at distinct world locations (the lead grid).
        var translations = MeshNodes(scene)
            .Select(m => m.Node.Transform.Translation_)
            .ToList();
        Assert.True(translations.Distinct().Count() > 1);
    }
}
