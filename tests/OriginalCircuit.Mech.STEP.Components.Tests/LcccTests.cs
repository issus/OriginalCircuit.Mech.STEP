using OriginalCircuit.Mech.STEP.Geometry;
using Xunit;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public class LcccTests
{
    [Fact]
    public void An_lccc_numbers_its_terminals_from_the_middle_of_the_top()
    {
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.TiFk20());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(20, m.Terminals.Count);

        // Pads 1.27 long in from the 8.89 edge: their contacts centre 3.81 out.
        Checks.AssertPinAt(m, "1", 0, 3.81);
        Checks.AssertPinAt(m, "2", -1.27, 3.81);
        Checks.AssertPinAt(m, "4", -3.81, 2.54);
        Checks.AssertPinAt(m, "11", 0, -3.81);
        Checks.AssertPinAt(m, "16", 3.81, 0);
        Checks.AssertPinAt(m, "20", 1.27, 3.81);

        // The castellation's lining runs the ceramic's height; the lid tops out at A.
        Box3 pin1 = m.Body("pin1").Bounds;
        Assert.Equal(1.83 - 0.22, pin1.Max.Z, 6);
        Assert.Equal(4.445, pin1.Max.Y, 6);
        Assert.Equal(1.83, m.Body("lid").Bounds.Max.Z, 6);
    }

    [Fact]
    public void Larger_carriers_and_bad_layouts()
    {
        _ = Checks.AssertClean(Lccc.Standard(28).Build(), export: false);
        Lccc p = Lccc.Standard(20);
        Assert.Throws<ArgumentException>(() => (p with { NE = 7 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { LeadWidth = 1.3 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { IndexChamfer = 2.0 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { LidSize = 9.0 }).Build());
        Assert.Throws<ArgumentOutOfRangeException>(() => Lccc.Standard(24));
    }
}
