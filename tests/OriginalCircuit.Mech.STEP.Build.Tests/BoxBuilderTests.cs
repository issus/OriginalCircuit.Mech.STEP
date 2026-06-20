using OriginalCircuit.Mech.STEP.Build;
using OriginalCircuit.Mech.STEP.Core;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Schema;
using OriginalCircuit.Mech.STEP.Tessellation;

namespace OriginalCircuit.Mech.STEP.Build.Tests;

public sealed class BoxBuilderTests
{
    private static (StepFile File, long BrepId) BuildBox(double w, double h, double d)
    {
        StepBuilder builder = StepBuilder.NewModel("box");
        StepEntity brep = builder.AddBox(w, h, d);
        return (builder.File, brep.Id);
    }

    [Fact]
    public void Built_box_is_a_valid_roundtripping_step_file()
    {
        (StepFile file, _) = BuildBox(4, 6, 2);
        string text = file.ToText();

        Assert.StartsWith("ISO-10303-21;", text);
        Assert.Contains("MANIFOLD_SOLID_BREP", text);
        Assert.Contains("CLOSED_SHELL", text);

        // The generated file parses cleanly and is byte-stable on a re-write.
        StepFile reparsed = StepFile.Parse(text);
        Assert.Equal(text, reparsed.ToText());
        Assert.Contains("AUTOMOTIVE_DESIGN", reparsed.Header.SchemaIdentifiers[0]);
    }

    [Fact]
    public void Built_box_tessellates_to_a_closed_manifold_with_outward_normals()
    {
        (StepFile file, long brepId) = BuildBox(4, 6, 2);
        var model = new StepModel(file);

        var brep = model.Resolve<ManifoldSolidBrep>(brepId)!;
        ClosedShell shell = brep.Outer!;
        TriangleMesh mesh = new Tessellator(model).TessellateShell(shell);

        // 6 quad faces -> 12 triangles.
        Assert.Equal(12, mesh.TriangleCount);

        // Closed manifold: every welded edge is shared by exactly two triangles.
        long Key(Vec3 p) => ((long)System.Math.Round(p.X * 1000) * 73856093)
            ^ ((long)System.Math.Round(p.Y * 1000) * 19349663)
            ^ ((long)System.Math.Round(p.Z * 1000) * 83492791);
        var edgeUse = new Dictionary<(long, long), int>();
        for (int t = 0; t < mesh.Indices.Count; t += 3)
        {
            long[] k = [Key(mesh.Positions[mesh.Indices[t]]), Key(mesh.Positions[mesh.Indices[t + 1]]), Key(mesh.Positions[mesh.Indices[t + 2]])];
            for (int e = 0; e < 3; e++)
            {
                long a = k[e], b = k[(e + 1) % 3];
                var key = a < b ? (a, b) : (b, a);
                edgeUse[key] = edgeUse.GetValueOrDefault(key) + 1;
            }
        }

        Assert.All(edgeUse.Values, c => Assert.Equal(2, c));

        // Every triangle faces outward from the box centre.
        var center = new Vec3(2, 3, 1);
        for (int t = 0; t < mesh.Indices.Count; t += 3)
        {
            Vec3 p0 = mesh.Positions[mesh.Indices[t]];
            Vec3 p1 = mesh.Positions[mesh.Indices[t + 1]];
            Vec3 p2 = mesh.Positions[mesh.Indices[t + 2]];
            Vec3 geoNormal = (p1 - p0).Cross(p2 - p0);
            Vec3 centroid = (p0 + p1 + p2) / 3.0;
            Assert.True(geoNormal.Dot(centroid - center) > 0, "triangle winding is not outward-facing");
        }
    }

    [Fact]
    public void Built_box_has_expected_dimensions()
    {
        (StepFile file, long brepId) = BuildBox(4, 6, 2);
        var model = new StepModel(file);
        TriangleMesh mesh = new Tessellator(model).TessellateShell(model.Resolve<ManifoldSolidBrep>(brepId)!.Outer!);

        double minX = mesh.Positions.Min(p => p.X), maxX = mesh.Positions.Max(p => p.X);
        double minY = mesh.Positions.Min(p => p.Y), maxY = mesh.Positions.Max(p => p.Y);
        double minZ = mesh.Positions.Min(p => p.Z), maxZ = mesh.Positions.Max(p => p.Z);

        Assert.Equal(4, maxX - minX, 9);
        Assert.Equal(6, maxY - minY, 9);
        Assert.Equal(2, maxZ - minZ, 9);
    }
}
