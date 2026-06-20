using OriginalCircuit.Mech.STEP.Core;
using OriginalCircuit.Mech.STEP.Schema;

namespace OriginalCircuit.Mech.STEP.Schema.Tests;

/// <summary>Typed-graph tests over the real committed fixtures.</summary>
public sealed class FixtureGraphTests
{
    public static TheoryData<string> Fixtures =>
    [
        "bga-micron-96ball.step",
        "connector-molex-734150963.step",
        "dfn-assembly-ad-dfn12.step",
    ];

    private static string Path(string name) => System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", name);

    [Theory]
    [MemberData(nameof(Fixtures))]
    public void Building_the_typed_graph_preserves_the_roundtrip(string fixture)
    {
        byte[] original = File.ReadAllBytes(Path(fixture));
        var model = new StepModel(StepFile.ParseBytes(original));

        // Materialize every typed instance (and resolve their references transitively a bit).
        int resolved = 0;
        foreach (StepInstance inst in model.Instances)
        {
            resolved++;
            _ = inst.Keyword;
        }

        Assert.Equal(model.File.Entities.Count, resolved);
        Assert.True(model.File.ToBytes().AsSpan().SequenceEqual(original));
    }

    [Theory]
    [MemberData(nameof(Fixtures))]
    public void Cartesian_points_are_typed_with_coordinates(string fixture)
    {
        var model = StepModel.Load(Path(fixture));

        List<CartesianPoint> points = model.OfType<CartesianPoint>().ToList();
        Assert.NotEmpty(points);

        // OfType count matches the Core entity count for that keyword.
        int coreCount = model.File.Entities.Count(e => !e.IsComplex && e.Keyword == "CARTESIAN_POINT");
        Assert.Equal(coreCount, points.Count);

        foreach (CartesianPoint p in points)
        {
            Assert.Equal(3, p.Coordinates.Count); // every point in these parts is 3D
        }
    }

    [Theory]
    [MemberData(nameof(Fixtures))]
    public void Known_keywords_resolve_to_generated_types_not_unknown(string fixture)
    {
        var model = StepModel.Load(Path(fixture));

        int unknown = 0;
        foreach (StepInstance inst in model.Instances)
        {
            if (inst is StepUnknownInstance)
            {
                unknown++;
            }
        }

        // The AP214 schema covers every (simple) entity type the fixtures use.
        Assert.Equal(0, unknown);
    }

    [Theory]
    [MemberData(nameof(Fixtures))]
    public void Manifold_solid_breps_navigate_to_their_outer_shell(string fixture)
    {
        var model = StepModel.Load(Path(fixture));

        foreach (ManifoldSolidBrep brep in model.OfType<ManifoldSolidBrep>())
        {
            ClosedShell? outer = brep.Outer;
            Assert.NotNull(outer);
            Assert.NotEmpty(outer!.CfsFaces); // bounded by faces
        }
    }
}
