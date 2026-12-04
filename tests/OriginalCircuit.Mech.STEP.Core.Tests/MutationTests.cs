namespace OriginalCircuit.Mech.STEP.Core.Tests;

/// <summary>
/// M6 modification guarantee: editing or adding instances re-serializes only those instances;
/// every untouched instance keeps its exact original bytes.
/// </summary>
public sealed class MutationTests
{
    private const string Sample =
        "ISO-10303-21;\r\nHEADER;\r\nFILE_SCHEMA(('AUTOMOTIVE_DESIGN { 1 0 10303 214 1 1 1 1 }'));\r\n" +
        "ENDSEC;\r\nDATA;\r\n" +
        "#1=CARTESIAN_POINT('a',(0.,0.,0.));\r\n" +
        "#2=CARTESIAN_POINT('b',(1.,2.,3.));\r\n" +
        "#3=DIRECTION('d',(0.,0.,1.));\r\n" +
        "ENDSEC;\r\nEND-ISO-10303-21;\r\n";

    [Fact]
    public void Modifying_one_entity_keeps_others_byte_identical()
    {
        StepFile original = StepFile.Parse(Sample);
        StepFile edited = StepFile.Parse(Sample);

        // Move point #2.
        edited.GetEntity(2)!.SetParameters([
            StepValue.Text("b"),
            StepValue.List(StepValue.Real(9.5), StepValue.Real(0), StepValue.Real(0)),
        ]);

        // Every other entity is byte-identical; #2 changed.
        Assert.Equal(original.GetEntity(1)!.RawText, edited.GetEntity(1)!.RawText);
        Assert.Equal(original.GetEntity(3)!.RawText, edited.GetEntity(3)!.RawText);
        Assert.NotEqual(original.GetEntity(2)!.RawText, edited.GetEntity(2)!.RawText);
        Assert.Contains("9.5", edited.GetEntity(2)!.RawText);

        // The whole file still parses and the edit survives a round-trip.
        StepFile reparsed = StepFile.Parse(edited.ToText());
        Assert.Equal(3, reparsed.Entities.Count);
        Assert.Contains("9.5", reparsed.GetEntity(2)!.RawText);
    }

    [Fact]
    public void Added_entity_appears_in_data_section_and_roundtrips()
    {
        StepFile file = StepFile.Parse(Sample);
        StepEntity added = file.AddEntity("CARTESIAN_POINT",
            StepValue.Text("new"),
            StepValue.List(StepValue.Real(7), StepValue.Real(8), StepValue.Real(9)));

        Assert.Equal(4, added.Id);                 // allocated after the max existing id
        Assert.Equal(4, file.Entities.Count);

        string text = file.ToText();
        Assert.Contains("#4=CARTESIAN_POINT('new',", text);

        // The new file parses cleanly and is stable on a second write.
        StepFile reparsed = StepFile.Parse(text);
        Assert.Equal(4, reparsed.Entities.Count);
        Assert.Equal(text, reparsed.ToText());

        // Untouched originals are still byte-identical.
        Assert.Equal(StepFile.Parse(Sample).GetEntity(1)!.RawText, reparsed.GetEntity(1)!.RawText);
    }

    [Fact]
    public void Unmodified_file_still_roundtrips_exactly()
    {
        StepFile file = StepFile.Parse(Sample);
        file.AddEntity("CARTESIAN_POINT", StepValue.Text(""), StepValue.List(StepValue.Real(0), StepValue.Real(0), StepValue.Real(0)));
        file.RemoveEntity(file.Entities[^1].Id); // add then remove -> back to original

        Assert.Equal(Sample, file.ToText());
    }

    [Fact]
    public void Removing_an_entity_drops_it_from_output()
    {
        StepFile file = StepFile.Parse(Sample);
        Assert.True(file.RemoveEntity(2));

        string text = file.ToText();
        Assert.DoesNotContain("#2=", text);
        Assert.Contains("#1=", text);
        Assert.Contains("#3=", text);
        Assert.Null(file.GetEntity(2));
    }
    [Theory]
    [InlineData(1.0, "1.")]
    [InlineData(-2.5, "-2.5")]
    [InlineData(1e-6, "1.E-06")]
    [InlineData(-3e-20, "-3.E-20")]
    [InlineData(1.25e-7, "1.25E-07")]
    [InlineData(0.0, "0.")]
    public void Real_literals_always_carry_a_decimal_point(double value, string expected)
    {
        Assert.Equal(expected, StepValue.Real(value).Raw);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void Non_finite_reals_are_rejected(double value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => StepValue.Real(value));
    }

    [Fact]
    public void Complex_entities_are_written_with_sorted_records_and_reparse()
    {
        StepFile file = StepFile.Parse(Sample);
        StepEntity unit = file.AddComplexEntity(
            new StepSimpleRecord("SI_UNIT", [StepValue.Enum("MILLI"), StepValue.Enum("METRE")]),
            new StepSimpleRecord("NAMED_UNIT", [StepRedeclared.Instance]),
            new StepSimpleRecord("LENGTH_UNIT", []));

        Assert.True(unit.IsComplex);
        Assert.EndsWith("=(LENGTH_UNIT()NAMED_UNIT(*)SI_UNIT(.MILLI.,.METRE.));", unit.RawText);

        string text = file.ToText();
        StepFile reparsed = StepFile.Parse(text);
        Assert.True(reparsed.GetEntity(unit.Id)!.IsComplex);
        Assert.Equal(3, reparsed.GetEntity(unit.Id)!.Records.Count);
        Assert.Equal(text, reparsed.ToText());
    }
}
