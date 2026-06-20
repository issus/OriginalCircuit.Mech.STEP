using OriginalCircuit.Mech.STEP.Core;
using OriginalCircuit.Mech.STEP.Schema;

namespace OriginalCircuit.Mech.STEP.Schema.Tests;

/// <summary>
/// Tests for the typed graph: typed attribute access, reference resolution, supertype
/// polymorphism, and the guarantee that the typed view never disturbs the lossless round-trip.
/// </summary>
public sealed class TypedGraphTests
{
    private const string Sample =
        "ISO-10303-21;\r\n" +
        "HEADER;\r\n" +
        "FILE_DESCRIPTION((''),'2;1');\r\n" +
        "FILE_NAME('t.step','2024-01-01T00:00:00',(''),(''),'pp','os','');\r\n" +
        "FILE_SCHEMA(('AUTOMOTIVE_DESIGN { 1 0 10303 214 1 1 1 1 }'));\r\n" +
        "ENDSEC;\r\n" +
        "DATA;\r\n" +
        "#1=CARTESIAN_POINT('p',(1.,2.,3.));\r\n" +
        "#2=DIRECTION('d',(0.,0.,1.));\r\n" +
        "#3=DIRECTION('r',(1.,0.,0.));\r\n" +
        "#4=AXIS2_PLACEMENT_3D('a',#1,#2,#3);\r\n" +
        "#5=VECTOR('v',#2,10.);\r\n" +
        "#6=LINE('l',#1,#5);\r\n" +
        "ENDSEC;\r\n" +
        "END-ISO-10303-21;\r\n";

    [Fact]
    public void Typed_scalars_and_lists_read_correctly()
    {
        StepModel model = StepModel.Parse(Sample);

        var p = model.Resolve<CartesianPoint>(1);
        Assert.NotNull(p);
        Assert.Equal("p", p!.Name);
        Assert.Equal([1.0, 2.0, 3.0], p.Coordinates);

        var v = model.Resolve<Vector>(5);
        Assert.NotNull(v);
        Assert.Equal(10.0, v!.Magnitude);
    }

    [Fact]
    public void References_resolve_to_typed_instances()
    {
        StepModel model = StepModel.Parse(Sample);

        var a = model.Resolve<Axis2Placement3d>(4);
        Assert.NotNull(a);
        Assert.Equal("a", a!.Name); // inherited from representation_item
        Assert.NotNull(a.Location);
        Assert.Equal(1L, a.Location!.Id);
        Assert.Equal([1.0, 2.0, 3.0], a.Location.Coordinates);
        Assert.Equal(2L, a.Axis!.Id);
        Assert.Equal(3L, a.RefDirection!.Id);

        var line = model.Resolve<Line>(6);
        Assert.Equal(1L, line!.Pnt!.Id);
        Assert.Equal(5L, line.Dir!.Id);
        Assert.Equal(2L, line.Dir.Orientation!.Id); // navigate through the graph
    }

    [Fact]
    public void Resolved_instances_are_cached_and_identical()
    {
        StepModel model = StepModel.Parse(Sample);
        Assert.Same(model.Resolve(1), model.Resolve(1));
        Assert.Same(model.Resolve<Axis2Placement3d>(4)!.Location, model.Resolve(1));
    }

    [Fact]
    public void Supertype_polymorphism_works()
    {
        StepModel model = StepModel.Parse(Sample);

        // A LINE is a CURVE is a GEOMETRIC_REPRESENTATION_ITEM is a REPRESENTATION_ITEM.
        Assert.NotNull(model.Resolve<Curve>(6));
        Assert.NotNull(model.Resolve<GeometricRepresentationItem>(6));
        Assert.NotNull(model.Resolve<RepresentationItem>(6));

        // OfType enumerates by C# type, so it respects the hierarchy.
        Assert.Equal(2, model.OfType<Direction>().Count());
        Assert.Equal(6, model.OfType<RepresentationItem>().Count()); // every instance here is one
    }

    [Fact]
    public void Wrong_type_resolution_returns_null()
    {
        StepModel model = StepModel.Parse(Sample);
        Assert.Null(model.Resolve<Direction>(1)); // #1 is a CARTESIAN_POINT
        Assert.Null(model.Resolve(999));
    }

    [Fact]
    public void Typed_view_does_not_disturb_roundtrip()
    {
        StepModel model = StepModel.Parse(Sample);

        // Touch the typed graph...
        _ = model.OfType<RepresentationItem>().Select(r => r.Name).ToList();
        _ = model.Resolve<Line>(6)!.Dir!.Orientation;

        // ...the underlying file still serializes byte-for-byte.
        Assert.Equal(Sample, model.File.ToText());
    }

    [Fact]
    public void Optional_unset_attribute_is_null()
    {
        // AXIS2_PLACEMENT_3D with axis and ref_direction unset ($).
        const string src =
            "ISO-10303-21;\r\nHEADER;\r\nFILE_SCHEMA(('AUTOMOTIVE_DESIGN { 1 0 10303 214 1 1 1 1 }'));\r\n" +
            "ENDSEC;\r\nDATA;\r\n" +
            "#1=CARTESIAN_POINT('',(0.,0.,0.));\r\n" +
            "#2=AXIS2_PLACEMENT_3D('',#1,$,$);\r\n" +
            "ENDSEC;\r\nEND-ISO-10303-21;\r\n";

        StepModel model = StepModel.Parse(src);
        var a = model.Resolve<Axis2Placement3d>(2)!;
        Assert.NotNull(a.Location);
        Assert.Null(a.Axis);
        Assert.Null(a.RefDirection);
    }
}
