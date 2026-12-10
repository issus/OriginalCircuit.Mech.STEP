using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public sealed class WireWoundChipInductorTests
{
    // Murata JELF243A (1005, 1.5–23 nH): the winding stands out to W* = 0.6 over a 0.5 former.
    private static WireWoundChipInductor Jelf() => new()
    {
        L = Dim.Range(0.9, 1.1, 1.0), W = Dim.Range(0.4, 0.6, 0.5), H = Dim.Range(0.4, 0.6, 0.5),
        TerminalLength = Dim.Range(0.1, 0.3, 0.2), TerminalThickness = Dim.Range(0.05, 0.15, 0.10),
        WindingWidth = Dim.Range(0.5, 0.7, 0.6), WireDiameter = 0.05,
    };

    [Fact]
    public void A_chip_coil_stands_its_flanges_on_the_terminals_with_the_winding_between()
    {
        ComponentModel m = Checks.AssertClean(Jelf().Build());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("INDC1005X50", m.Part.Name);
        Assert.Equal(0.6, m.Envelope.Bounds.Size.Y, 9);

        // Terminals e × W under each end; pin 1 on the left.
        Assert.Equal(0.2 * 0.5, m.Pin("1").ContactArea, 9);
        Checks.AssertPinAt(m, "1", -0.4, 0);
        Checks.AssertPinAt(m, "2", 0.4, 0);
        Assert.Equal(0.1, m.Body("pin2").Bounds.Max.Z, 9);

        // The core sits on the terminals under the coat, which covers the top.
        Assert.Equal(0.1, m.Body("core").Bounds.Min.Z, 9);
        Assert.Equal(0.5 - 0.125, m.Body("core").Bounds.Max.Z, 9);
        Box3 coat = m.Body("coat").Bounds;
        Assert.Equal(0.5, coat.Max.Z, 9);
        Assert.Equal(1.0, coat.Size.X, 9);

        // Six turns (as many as fit), each a closed ring clear of the seating plane and between
        // the flanges, standing out to W*/2 and tucked under the coat.
        PartBody[] turns = [.. m.Part.Bodies.Where(b => b.Name.StartsWith("turn ", StringComparison.Ordinal))];
        Assert.Equal(6, turns.Length);
        Assert.All(turns, b =>
        {
            Assert.DoesNotContain(b.Solid.Faces, f => f.Lineage!.Role is FaceRole.StartCap or FaceRole.EndCap);
            Box3 t = b.Solid.Bounds;
            Assert.Equal(0.1, t.Min.Z, 9);
            Assert.Equal(0.5 - 0.125, t.Max.Z, 9);
            Assert.Equal(0.3, t.Max.Y, 9);
            Assert.True(t.Min.X > -0.3 && t.Max.X < 0.3, $"{b.Name} reaches the flanges: {t}");
            Assert.Equal(Palette.Default.MagnetWire, m.Body(b.Name).Appearance);
        });
    }

    [Fact]
    public void The_largest_coil_the_drawing_allows_builds_clean()
    {
        ComponentModel m = Checks.AssertClean(Jelf().Build(new ComponentBuildOptions(BuildVariant.MaxMaterial)), export: false);
        Assert.Equal(0.7, m.Envelope.Bounds.Size.Y, 9);
    }

    [Fact]
    public void Without_a_coat_the_flanges_stand_proud_of_the_winding()
    {
        ComponentModel m = Checks.AssertClean(new WireWoundChipInductor { L = 1.6, W = 0.8, H = 0.8, TerminalLength = 0.3, CoatThickness = 0, Turns = 4 }.Build());
        Checks.AssertFillsEnvelope(m);
        Assert.DoesNotContain(m.Part.Bodies, b => b.Name == "coat");
        Assert.Equal(0.8, m.Body("core").Bounds.Max.Z, 9);
        Assert.Equal(4, m.Part.Bodies.Count(b => b.Name.StartsWith("turn ", StringComparison.Ordinal)));
        Assert.True(m.Body("turn 1").Bounds.Max.Z < 0.8 - 0.03);
        Assert.Contains(m.Report.Assumptions, a => a.Name == "wire diameter");
        Assert.Equal(DimensionUnit.Count, Assert.Single(m.Report.Dimensions, d => d.Name == "turns").Unit);
    }

    [Fact]
    public void Coils_that_do_not_fit_are_refused()
    {
        WireWoundChipInductor p = Jelf();
        Assert.Throws<ArgumentException>(() => (p with { Turns = 12 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { WindingWidth = 0.65 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { CoatThickness = 0.3 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { BarrelBottom = 0.04 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { TerminalLength = 0.5 }).Build());
    }
}
