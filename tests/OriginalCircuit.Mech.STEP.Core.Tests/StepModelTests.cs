namespace OriginalCircuit.Mech.STEP.Core.Tests;

/// <summary>
/// Structural tests over a small hand-written model. These prove the parser actually
/// understood the file (entity table, value tree, header) rather than merely copying bytes.
/// </summary>
public sealed class StepModelTests
{
    // A compact file exercising: CRLF, inline + standalone comments, '' escaped and empty
    // strings, scientific-notation reals, an enumeration, a reference, $, *, a complex
    // instance, and both "= " (spaced) and "=" (tight) styles.
    private const string Sample =
        "ISO-10303-21;\r\n" +
        "HEADER;\r\n" +
        "FILE_DESCRIPTION(('a''b'),'2;1');\r\n" +
        "FILE_NAME('test.step','2024-01-01T00:00:00',('Auth'),(''),'pp','os','');\r\n" +
        "FILE_SCHEMA(('AUTOMOTIVE_DESIGN { 1 0 10303 214 1 1 1 1 }'));\r\n" +
        "ENDSEC;\r\n" +
        "DATA;\r\n" +
        "#1 = CARTESIAN_POINT('',(0.,0.,-1.5E-2)); /* trailing comment */\r\n" +
        "#2=DIRECTION('pt;name',(1.,0.,0.));\r\n" +
        "#3 = ADVANCED_FACE('',(#1),#2,.T.);\r\n" +
        "#4 = ( NAMED_UNIT(*) LENGTH_UNIT() SI_UNIT(.MILLI.,.METRE.) );\r\n" +
        "#5 = STYLED_ITEM('',$,#3);\r\n" +
        "ENDSEC;\r\n" +
        "END-ISO-10303-21;\r\n";

    [Fact]
    public void Inline_sample_roundtrips_exactly()
    {
        StepFile file = StepFile.Parse(Sample);
        Assert.Equal(Sample, file.ToText());
    }

    [Fact]
    public void Header_is_parsed()
    {
        StepHeader header = StepFile.Parse(Sample).Header;

        Assert.Equal("test.step", header.Name);
        Assert.Equal("2024-01-01T00:00:00", header.TimeStamp);
        Assert.Equal(["Auth"], header.Author);
        Assert.Equal("2;1", header.ImplementationLevel);
        Assert.Single(header.SchemaIdentifiers);
        Assert.Contains("AUTOMOTIVE_DESIGN", header.SchemaIdentifiers[0], StringComparison.Ordinal);

        // '' inside a string is preserved raw and collapsed in Value.
        var descList = Assert.IsType<StepList>(header.Find("FILE_DESCRIPTION")!.Parameters[0]);
        var desc = Assert.IsType<StepString>(descList.Items[0]);
        Assert.Equal("a''b", desc.Raw);
        Assert.Equal("a'b", desc.Value);
    }

    [Fact]
    public void Entities_are_ordered_and_indexed()
    {
        StepFile file = StepFile.Parse(Sample);

        Assert.Equal(5, file.Entities.Count);
        Assert.Equal([1, 2, 3, 4, 5], file.Entities.Select(e => e.Id));
        Assert.Equal("CARTESIAN_POINT", file.GetEntity(1)!.Keyword);
        Assert.Null(file.GetEntity(999));
    }

    [Fact]
    public void Cartesian_point_value_tree_preserves_real_text()
    {
        StepEntity p = StepFile.Parse(Sample).GetEntity(1)!;

        Assert.Equal("CARTESIAN_POINT", p.Keyword);
        var name = Assert.IsType<StepString>(p.Parameters[0]);
        Assert.Equal(string.Empty, name.Raw);

        var coords = Assert.IsType<StepList>(p.Parameters[1]);
        Assert.Equal(3, coords.Items.Count);
        var z = Assert.IsType<StepReal>(coords.Items[2]);
        Assert.Equal("-1.5E-2", z.Raw);          // exact text preserved
        Assert.Equal(-0.015, z.Value, 1e-12);    // and a usable numeric value
    }

    [Fact]
    public void Semicolon_inside_string_does_not_split_the_entity()
    {
        // #2's name contains a ';' — it must not terminate the instance early.
        StepEntity d = StepFile.Parse(Sample).GetEntity(2)!;
        var name = Assert.IsType<StepString>(d.Parameters[0]);
        Assert.Equal("pt;name", name.Raw);
    }

    [Fact]
    public void Enumeration_reference_and_nested_list_parse()
    {
        StepEntity face = StepFile.Parse(Sample).GetEntity(3)!;

        Assert.Equal("ADVANCED_FACE", face.Keyword);
        var bounds = Assert.IsType<StepList>(face.Parameters[1]);
        Assert.Equal(1L, Assert.IsType<StepReference>(bounds.Items[0]).Id);
        Assert.Equal(2L, Assert.IsType<StepReference>(face.Parameters[2]).Id);
        Assert.Equal("T", Assert.IsType<StepEnumeration>(face.Parameters[3]).Name);
    }

    [Fact]
    public void Complex_instance_has_multiple_records()
    {
        StepEntity unit = StepFile.Parse(Sample).GetEntity(4)!;

        Assert.True(unit.IsComplex);
        Assert.Equal(["NAMED_UNIT", "LENGTH_UNIT", "SI_UNIT"], unit.Records.Select(r => r.Keyword));

        // NAMED_UNIT(*) — the redeclared placeholder.
        Assert.IsType<StepRedeclared>(unit.Records[0].Parameters[0]);

        // SI_UNIT(.MILLI.,.METRE.)
        StepSimpleRecord si = unit.Records[2];
        Assert.Equal("MILLI", Assert.IsType<StepEnumeration>(si.Parameters[0]).Name);
        Assert.Equal("METRE", Assert.IsType<StepEnumeration>(si.Parameters[1]).Name);
    }

    [Fact]
    public void Unset_and_reference_parameters_parse()
    {
        StepEntity styled = StepFile.Parse(Sample).GetEntity(5)!;

        Assert.IsType<StepUnset>(styled.Parameters[1]);
        Assert.Equal(3L, Assert.IsType<StepReference>(styled.Parameters[2]).Id);
    }

    [Fact]
    public void Raw_text_of_an_instance_is_exact()
    {
        StepEntity d = StepFile.Parse(Sample).GetEntity(2)!;
        Assert.Equal("#2=DIRECTION('pt;name',(1.,0.,0.));", d.RawText);
    }

    [Fact]
    public void Editing_nothing_keeps_every_instance_byte_stable()
    {
        // Forward guarantee for the modification API (M6): an untouched instance's
        // serialized text equals its captured raw text.
        StepFile file = StepFile.Parse(Sample);
        foreach (StepEntity e in file.Entities)
        {
            Assert.Contains(e.RawText, Sample);
        }
    }
}
