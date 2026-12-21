using OriginalCircuit.Mech.STEP.Geometry;
using Xunit;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public class ToCanTests
{
    [Fact]
    public void A_to46_has_its_leads_on_a_circle_and_its_tab_by_pin_1()
    {
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.TiNdv0003H());
        Checks.AssertFillsEnvelope(m);

        // Seen from above: 1 on −X, 2 on −Y, 3 on +X, counter-clockwise.
        Checks.AssertPinAt(m, "1", -1.27, 0);
        Checks.AssertPinAt(m, "2", 0, -1.27);
        Checks.AssertPinAt(m, "3", 1.27, 0);

        // The tab at 135°: its far corners (0.97 past the Ø5.44 header, 1.04 wide) at radius 3.69.
        Box3 header = m.Body("header").Bounds;
        double reach = (5.44 / 2) + 0.97, half = 1.04 / 2;
        Assert.Equal(-(reach * Math.Cos(Math.PI / 4)) - (half * Math.Sin(Math.PI / 4)), header.Min.X, 6);
        Assert.Equal((reach * Math.Sin(Math.PI / 4)) + (half * Math.Cos(Math.PI / 4)), header.Max.Y, 6);
        Assert.Equal(5.44 / 2, header.Max.X, 6);

        // The can's top at A, the leads 12.7 below the header.
        Assert.Equal(2.54, m.Body("can").Bounds.Max.Z, 6);
        Assert.Equal(-12.7, m.Body("pin1").Bounds.Min.Z, 6);
    }

    [Fact]
    public void A_can_takes_any_number_of_leads()
    {
        // A TO-99-style eight-lead TO-5, 45° apart.
        ComponentModel m = Checks.AssertClean((ToCan.To5() with { Kind = "TO-99", Leads = 8 }).Build(), export: false);
        Assert.Equal(8, m.Terminals.Count);
        Checks.AssertPinAt(m, "1", -2.54, 0);
        Checks.AssertPinAt(m, "3", 0, -2.54);
    }

    [Fact]
    public void Impossible_cans_are_rejected()
    {
        ToCan p = ToCan.To46();
        Assert.Throws<ArgumentException>(() => (p with { CanDiameter = 6.0 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { A = 0.5 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { LeadDiameter = 2.0 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { PinCircle = 5.0 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { TabWidth = null }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Leads = 0 }).Build());
    }
}
