using OriginalCircuit.Mech.STEP.Core;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Schema;

namespace OriginalCircuit.Mech.STEP.Tessellation.Tests;

public sealed class StepTranslucencyTests
{
    public static TheoryData<string> Fixtures =>
    [
        "bga-micron-96ball.step",
        "connector-molex-734150963.step",
        "dfn-assembly-ad-dfn12.step",
    ];

    private static StepFile Load(string name) => StepFile.Load(System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", name));

    [Theory]
    [MemberData(nameof(Fixtures))]
    public void A_file_with_nothing_translucent_comes_back_as_it_is(string fixture)
    {
        StepFile file = Load(fixture);
        TranslucencySplit split = StepTranslucency.Split(file);
        Assert.Same(file, split.Opaque);
        Assert.Empty(split.Translucent);
        Assert.Null(split.Note);
    }

    [Fact]
    public void An_assemblys_translucent_solid_is_split_off_in_place()
    {
        // The DFN assembly's die (#388, placed under several products) made 40 % transparent.
        StepFile file = Load("dfn-assembly-ad-dfn12.step");
        long side = MakeTranslucent(file, 388, 0.4);
        string before = file.ToText();
        var styled = new ColorResolver(new StepModel(file));
        HashSet<long> translucentSolids = [.. new StepModel(file).OfType<SolidModel>().Select(s => s.Id).Where(id => styled.ColorFor(id)?.A < 1)];
        Assert.Contains(388, translucentSolids);

        TranslucencySplit split = StepTranslucency.Split(file);
        Assert.Null(split.Note);
        Assert.Equal(before, file.ToText());   // the input is left alone
        TranslucentStep part = Assert.Single(split.Translucent);
        Assert.Equal(0.4, part.Transparency);

        // Each file holds its own solids, under the original ids, and keeps the products and placements.
        StepFile opaque = split.Opaque!;
        Assert.All(translucentSolids, id => Assert.True(part.File.ContainsEntity(id) && !opaque.ContainsEntity(id)));
        Assert.Equal(file.GetEntity(388)!.RawText, part.File.GetEntity(388)!.RawText);
        Assert.Contains(opaque.Entities, e => e.Keyword == "MANIFOLD_SOLID_BREP");
        Assert.True(opaque.ContainsEntity(113));   // the surface model stays with the opaque solids
        Assert.Equal(file.Entities.Count(e => e.Keyword == "NEXT_ASSEMBLY_USAGE_OCCURRENCE"), part.File.Entities.Count(e => e.Keyword == "NEXT_ASSEMBLY_USAGE_OCCURRENCE"));
        Assert.True(part.File.ContainsEntity(side));
        Assert.False(opaque.ContainsEntity(side));

        // Every reference resolves, and the two halves cover the whole, each landing where it was.
        foreach (StepFile f in new[] { opaque, part.File })
        {
            StepFile reread = StepFile.Parse(f.ToText());
            Assert.All(reread.Entities.SelectMany(e => e.Records.SelectMany(r => r.Parameters)).SelectMany(Refs), id => Assert.True(reread.ContainsEntity(id), $"#{id} dangles"));
        }

        Box3 whole = SceneBounds(file), opaqueBox = SceneBounds(opaque);
        Assert.True(whole.Inflate(1e-9).Contains(part.Bounds));
        Box3 union = opaqueBox.Union(part.Bounds);
        Assert.Equal(0, whole.Min.DistanceTo(union.Min) + whole.Max.DistanceTo(union.Max), 9);
        Assert.Equal(new ColorResolver(new StepModel(part.File)).ColorFor(388), styled.ColorFor(388));
    }

    [Fact]
    public void A_layer_listing_a_split_off_solid_loses_it_and_a_file_it_cannot_follow_is_returned_whole()
    {
        StepFile file = Load("dfn-assembly-ad-dfn12.step");
        MakeTranslucent(file, 388, 0.4);
        StepEntity layer = file.AddEntity("PRESENTATION_LAYER_ASSIGNMENT", new StepString("die"), new StepString(""), StepValue.List(new StepReference(388)));
        TranslucencySplit split = StepTranslucency.Split(file);
        Assert.False(split.Opaque!.ContainsEntity(layer.Id));
        Assert.True(Assert.Single(split.Translucent).File.ContainsEntity(layer.Id));

        // Something that is not a root refers straight to the solid: not split, returned whole.
        StepEntity usage = file.AddEntity("GEOMETRIC_ITEM_SPECIFIC_USAGE", new StepString(""), new StepString(""), new StepReference(388));
        file.AddEntity("DOCUMENT_REFERENCE_THING", StepValue.List(new StepReference(usage.Id)));
        TranslucencySplit whole = StepTranslucency.Split(file);
        Assert.Same(file, whole.Opaque);
        Assert.Empty(whole.Translucent);
        Assert.Contains("#388", whole.Note);
    }

    /// <summary>Adds a transparency to the side style of the styled item on <paramref name="solid"/>; returns the new rendering's id.</summary>
    private static long MakeTranslucent(StepFile file, long solid, double transparency)
    {
        var model = new StepModel(file);
        StyledItem item = model.OfType<StyledItem>().First(s => s.Item?.Id == solid);
        SurfaceStyleUsage usage = item.Styles.SelectMany(p => p.Styles).OfType<StepReference>().Select(r => model.Resolve<SurfaceStyleUsage>(r.Id)).OfType<SurfaceStyleUsage>().First();
        StepEntity side = file.GetEntity(((StepReference)usage.Entity.Parameters[1]).Id)!;
        long colour = Refs(side.Parameters[1]).Select(id => file.GetEntity(id)!).Where(e => e.Keyword == "SURFACE_STYLE_FILL_AREA")
            .Select(e => ColourOf(file, e.Id)).First();
        StepEntity t = file.AddEntity("SURFACE_STYLE_TRANSPARENT", StepValue.Real(transparency));
        StepEntity rendering = file.AddEntity("SURFACE_STYLE_RENDERING_WITH_PROPERTIES", new StepEnumeration("NORMAL_SHADING"), new StepReference(colour), StepValue.List(new StepReference(t.Id)));
        side.SetParameter(1, new StepList([.. ((StepList)side.Parameters[1]).Items, new StepReference(rendering.Id)]));
        return rendering.Id;
    }

    private static long ColourOf(StepFile file, long id)
    {
        StepEntity e = file.GetEntity(id)!;
        return e.Keyword == "COLOUR_RGB" || e.Keyword.StartsWith("DRAUGHTING_PRE_DEFINED_COLOUR", StringComparison.Ordinal)
            ? id
            : Refs(e.Parameters.Count > 0 ? new StepList(e.Parameters) : new StepList([])).Select(r => ColourOf(file, r)).First(c => c > 0);
    }

    private static IEnumerable<long> Refs(StepValue v) => v switch
    {
        StepReference r => [r.Id],
        StepList l => l.Items.SelectMany(Refs),
        StepTypedValue t => t.Parameters.SelectMany(Refs),
        _ => [],
    };

    private static Box3 SceneBounds(StepFile file)
    {
        Box3 box = Box3.Empty;
        foreach (SceneNode node in new Tessellator(new StepModel(file)).TessellateScene().Children.Where(c => c.Mesh is not null))
        {
            foreach (Vec3 p in node.Mesh!.Positions)
            {
                box = box.Union(node.Transform.TransformPoint(p));
            }
        }

        return box;
    }
}
