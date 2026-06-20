using OriginalCircuit.Mech.STEP.Schema;
using OriginalCircuit.Mech.STEP.Tessellation;

namespace OriginalCircuit.Mech.STEP.Tessellation.Tests;

/// <summary>
/// M4 coverage: parts whose faces lie on B-spline surfaces (rational and non-rational) must now
/// be tessellated, not skipped.
/// </summary>
public sealed class NurbsSurfaceFixtureTests
{
    private static string Path(string name) => System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", name);

    [Theory]
    [InlineData("bspline-rational-mallory.step")]  // rational B-spline surfaces (complex instances)
    [InlineData("bspline-simple-keystone.step")]   // non-rational B-spline surfaces
    public void Bspline_surface_faces_are_tessellated(string fixture)
    {
        var tess = new Tessellator(StepModel.Load(Path(fixture)));
        SceneNode scene = tess.TessellateScene();

        // Every face triangulated, none skipped as unsupported.
        Assert.Equal(0, tess.UnsupportedFaceCount);
        Assert.True(tess.TriangulatedFaceCount > 0);

        int tris = scene.Children.Where(c => c.Mesh is not null).Sum(c => c.Mesh!.TriangleCount);
        Assert.True(tris > 50, $"expected a meaningful mesh, got {tris} triangles");
    }

    [Fact]
    public void Rational_bspline_surfaces_are_present_in_the_model()
    {
        // Sanity: the fixture really exercises the rational (complex-instance) path.
        var model = StepModel.Load(Path("bspline-rational-mallory.step"));
        int rationalComplex = model.File.Entities.Count(e =>
            e.IsComplex && e.Records.Any(r => r.Keyword == "RATIONAL_B_SPLINE_SURFACE"));
        Assert.True(rationalComplex > 0);
    }
}
