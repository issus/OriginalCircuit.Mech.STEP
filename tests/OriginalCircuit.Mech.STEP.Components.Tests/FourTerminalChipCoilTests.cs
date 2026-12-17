using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public sealed class FourTerminalChipCoilTests
{
    [Fact]
    public void A_wound_balun_has_two_terminals_at_the_corners_of_each_flange()
    {
        // TDK ATB2012: terminals 0.35 wide with 0.5 between, 0.4 long and 0.4 up the end.
        ComponentModel m = Checks.AssertClean(DocumentationExamples.WoundBalun());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(["1", "2", "3", "4"], m.Terminals.Select(t => t.Name));
        Checks.AssertPinAt(m, "1", -0.8, 0.425, 1e-9);
        Checks.AssertPinAt(m, "2", -0.8, -0.425, 1e-9);
        Checks.AssertPinAt(m, "3", 0.8, -0.425, 1e-9);
        Checks.AssertPinAt(m, "4", 0.8, 0.425, 1e-9);
        Assert.All(m.Terminals, t => Assert.Equal(0.4 * 0.35, t.ContactArea, 9));

        Box3 pin = m.Body("pin4").Bounds;
        Assert.Equal(1.0, pin.Max.X, 9);
        Assert.Equal(0.6, pin.Max.Y, 9);
        Assert.Equal(0.4, pin.Max.Z, 9);

        // The core stands off the board between the terminals, under the ferrite plate.
        Assert.Equal(0.03, m.Body("core").Bounds.Min.Z, 9);
        Assert.Equal(0.83, m.Body("core").Bounds.Max.Z, 9);
        Assert.Equal(0.83, m.Body("plate").Bounds.Min.Z, 9);
        Assert.Equal(11, m.Part.Bodies.Count(b => b.Name.StartsWith("turn ", StringComparison.Ordinal)));
        Assert.Equal(0.86, m.Body("turn 6").Bounds.Size.Y, 6);
    }

    [Fact]
    public void Terminals_default_to_the_flange_corners_and_the_top_plate_is_optional()
    {
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.CommonModeChoke());
        Assert.Equal("INDC4-2012X120", m.Part.Name);
        Assert.Equal(-0.6, m.Body("pin2").Bounds.Min.Y, 9);
        Assert.Equal(0.45 * 0.3, m.Pin("2").ContactArea, 9);

        var p = new FourTerminalChipCoil { L = 2.0, W = 1.2, H = 1.2, F = 0.45, TerminalWidth = 0.3 };
        m = Checks.AssertClean(p.Build(), export: false);
        Assert.DoesNotContain(m.Part.Bodies, b => b.Name == "plate");
        Assert.Equal(1.2, m.Body("core").Bounds.Max.Z, 9);
        Checks.AssertPinAt(m, "1", null, 0.45, 1e-9);
        Checks.AssertPinAt(Checks.AssertClean((p with { TerminalPitch = 0.7 }).Build(), export: false), "4", null, 0.35, 1e-9);

        Assert.Throws<ArgumentException>(() => (p with { TerminalGap = 0.5, TerminalPitch = 0.8 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { TerminalGap = 0.7 }).Build());         // past the sides
        Assert.Throws<ArgumentException>(() => (p with { TerminalPitch = 0.3 }).Build());       // terminals meet
        Assert.Throws<ArgumentException>(() => (p with { TerminalLength = 0.5 }).Build());      // longer than the flange
        Assert.Throws<ArgumentException>(() => (p with { F = 1.0 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { PlateThickness = 0.3, TerminalHeight = 1.0 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { WindingWidth = 1.4 }).Build());
    }
}
