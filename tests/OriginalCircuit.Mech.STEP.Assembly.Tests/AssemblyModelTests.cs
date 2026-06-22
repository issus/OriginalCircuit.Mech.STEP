using OriginalCircuit.Mech.STEP.Assembly;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Schema;

namespace OriginalCircuit.Mech.STEP.Assembly.Tests;

public sealed class AssemblyModelTests
{
    private static string Path(string name) => System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", name);

    private static AssemblyModel Load(string fixture) => AssemblyModel.Build(StepModel.Load(Path(fixture)));

    [Fact]
    public void Dfn_assembly_resolves_a_tree_with_many_occurrences()
    {
        AssemblyModel asm = Load("dfn-assembly-ad-dfn12.step");

        Assert.NotEmpty(asm.Roots);
        // 18 NEXT_ASSEMBLY_USAGE_OCCURRENCE edges -> at least that many non-root occurrences.
        Assert.True(asm.AllOccurrences.Count() > 18, $"expected >18 occurrences, got {asm.AllOccurrences.Count()}");
        Assert.All(asm.AllOccurrences, o => Assert.NotNull(o.Component));
    }

    [Fact]
    public void Dfn_assembly_places_a_component_at_the_known_grid_location()
    {
        // The first usage places a lead at (-1.55, -1.55, 0) via ITEM_DEFINED_TRANSFORMATION
        // (#11 identity, #47 = that translation). The world transform must reproduce it.
        AssemblyModel asm = Load("dfn-assembly-ad-dfn12.step");

        bool found = asm.AllOccurrences.Any(o =>
            o.WorldTransform.Translation_.ApproximatelyEquals(new Vec3(-1.55, -1.55, 0.0), 1e-6));

        Assert.True(found, "no occurrence placed at the expected (-1.55,-1.55,0) grid location");
    }

    [Fact]
    public void Dfn_assembly_world_transforms_have_no_nan()
    {
        AssemblyModel asm = Load("dfn-assembly-ad-dfn12.step");
        foreach (AssemblyOccurrence o in asm.AllOccurrences)
        {
            Vec3 t = o.WorldTransform.Translation_;
            Assert.False(double.IsNaN(t.X) || double.IsNaN(t.Y) || double.IsNaN(t.Z));
        }
    }

    [Fact]
    public void Parent_first_assembly_places_the_component_at_its_assembled_position()
    {
        // SolidWorks-style ordering: the REPRESENTATION_RELATIONSHIP lists the ASSEMBLY rep first
        // (rep1) and the component second (rep2), and the ITEM_DEFINED_TRANSFORMATION's item1 (in the
        // assembly rep) carries the placement (10,5,2) while item2 (in the component) is the identity.
        // The relative transform must be M(parentItem)·M(childItem)⁻¹ = (10,5,2), NOT its inverse.
        // Resolving rep1/rep2 backwards (treating rep1 as the child) would mirror it to (-10,-5,-2),
        // double-displacing any sub-part authored at its assembled position — the FCI terminal-block
        // "explosion". This is the opposite rep ordering from the OpenCASCADE DFN fixture above.
        AssemblyModel asm = Load("synthetic-parent-first-assembly.step");

        AssemblyOccurrence part = Assert.Single(asm.AllOccurrences, o => o.Depth == 1);
        Assert.True(
            part.WorldTransform.Translation_.ApproximatelyEquals(new Vec3(10.0, 5.0, 2.0), 1e-9),
            $"expected the part at (10,5,2), got {part.WorldTransform.Translation_}");
    }

    [Theory]
    [InlineData("bga-micron-96ball.step")]
    [InlineData("connector-molex-734150963.step")]
    public void Single_part_has_a_root_with_a_shape(string fixture)
    {
        AssemblyModel asm = Load(fixture);

        Assert.NotEmpty(asm.Roots);
        AssemblyOccurrence root = asm.Roots[0];
        Assert.Equal(0, root.Depth);
        Assert.Equal(Matrix4.Identity, root.WorldTransform);

        // The part's product definition maps to a shape representation (its geometry).
        Representation? shape = asm.ShapeOf(root.Component);
        Assert.NotNull(shape);
    }
}
