using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public sealed class To220Tests
{
    [Fact]
    public void A_plain_to220_stands_on_its_straight_leads()
    {
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.To220Standard());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("TO-220-3", m.Part.Name);
        Checks.AssertPinAt(m, "1", -2.54, 0);
        Checks.AssertPinAt(m, "3", 2.54, 0);
        Assert.Equal(0.81 * 0.46, m.Pin("1").ContactArea, 9);

        // The tab's back 2.54 behind the leads, its top 15.24 up; the moulding 4.57 − 1.27 thick
        // in front of it, 15.24 − 6.35 tall.
        Box3 tab = m.Body("tab").Bounds, body = m.Body("body").Bounds;
        Assert.Equal(2.54, tab.Max.Y, 9);
        Assert.Equal(15.24, tab.Max.Z, 9);
        Assert.Equal(2.54 - 4.57, body.Min.Y, 9);
        Assert.Equal(8.89, body.Max.Z, 9);
        Assert.Equal(0, body.Min.Z, 9);
        Assert.Equal(-13.5, m.Body("pin2").Bounds.Min.Z, 9);

        // The mounting hole: the tab less a ø3.84 cylinder.
        Assert.Equal((10.16 * 1.27 * 15.24) - (Math.PI * 1.92 * 1.92 * 1.27), m.Body("tab").MassProperties.Volume, 3);
    }

    [Fact]
    public void Staggered_rows_jog_their_leads_to_their_hole_lines()
    {
        // NDH0005D: leads leave 2.67 in front of the tab's back; pins 1, 3, 5 jog to 8.47, pins 2
        // and 4 to 4.47; the body stands at the jogs' ends, 3.60 + 2.08 up.
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.TiNdhTo220());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("TO-220-5-F", m.Part.Name);
        Checks.AssertPinAt(m, "1", -3.40, 2.67 - 8.47);
        Checks.AssertPinAt(m, "2", -1.70, 2.67 - 4.47);
        Checks.AssertPinAt(m, "5", 3.40, 2.67 - 8.47);
        Assert.Equal(5.68, m.Body("body").Bounds.Min.Z, 9);
        Assert.Equal(5.68 - 9.08, m.Body("pin1").Bounds.Min.Z, 9);
        Assert.Contains(m.Body("pin1").Faces, f => f.Surface is not PlaneGeom);

        // One row jogged, the other straight.
        m = Checks.AssertClean(DocumentationSnippets.StaggeredTo220());
        Checks.AssertFillsEnvelope(m);
        Checks.AssertPinAt(m, "1", -3.40, -5.0);
        Checks.AssertPinAt(m, "2", -1.70, 0);
        Assert.All(m.Body("pin2").Faces, f => Assert.IsType<PlaneGeom>(f.Surface));

        // KV: rows of their own lengths.
        m = Checks.AssertClean(To220.TiKv().Build());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(5.2 - 8.77, m.Body("pin1").Bounds.Min.Z, 9);
        Assert.Equal(5.2 - 9.53, m.Body("pin2").Bounds.Min.Z, 9);
    }

    [Fact]
    public void A_horizontal_to220_lies_on_its_tab_with_its_leads_bent_down()
    {
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.TiNebTo220());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("TO-220-5-H", m.Part.Name);

        // The tab's back on the board, reaching 14.99 back from the body's lead end; the leads
        // 2.67 up, bent down 2.36 (pins 1, 3, 5) and 6.48 (pins 2, 4) out.
        Box3 tab = m.Body("tab").Bounds;
        Assert.Equal(0, tab.Min.Z, 9);
        Assert.Equal(14.99, tab.Max.Y, 9);
        Assert.Equal(4.575, m.Body("body").Bounds.Max.Z, 9);
        Checks.AssertPinAt(m, "1", -3.40, -2.36);
        Checks.AssertPinAt(m, "2", -1.70, -6.48);
        Assert.Equal(2.67 + 0.19, m.Body("pin1").Bounds.Max.Z, 9);
        Assert.Equal(-5.08, m.Body("pin1").Bounds.Min.Z, 9);

        // NEB0005B: the rows the other way round.
        m = Checks.AssertClean(To220.TiNebB().Build(), export: false);
        Checks.AssertPinAt(m, "1", -3.40, -6.48);
        Checks.AssertPinAt(m, "2", -1.70, -2.36);
    }

    [Fact]
    public void Omitted_places_and_shoulders()
    {
        // Place 2 left empty: pins 1, 3, 4, 5 keep their places' numbers.
        ComponentModel m = Checks.AssertClean((To220.Standard(5) with { Pitch = 1.70, Omitted = [2] }).Build(), export: false);
        Assert.Equal(["1", "3", "4", "5"], m.Terminals.Select(t => t.Name));
        Checks.AssertPinAt(m, "3", 0, 0);

        // Shoulders 1.4 wide for 2.0 below the body: it stands on them.
        m = Checks.AssertClean(new To220 { ShoulderWidth = 1.4, ShoulderLength = 2.0 }.Build(), export: false);
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(2.0, m.Body("body").Bounds.Min.Z, 9);
        Assert.Equal(0.81 * 0.46, m.Pin("1").ContactArea, 9);
        Assert.Equal(1.4, m.Body("pin1").Bounds.Size.X, 9);
    }

    [Fact]
    public void A_to220_rejects_what_it_cannot_make()
    {
        var p = new To220 { Places = 5, Pitch = 1.70, LeadOffset = 2.5, JogStart = 3.0, JogLength = 2.0, BendRadius = 0.5, Rows = [new TabLeadRow { Offset = 7.5 }, new TabLeadRow()] };
        Assert.Throws<ArgumentException>(() => (p with { JogLength = 0.3 }).Build());                   // too steep for its bends
        Assert.Throws<ArgumentException>(() => (p with { L = 4.0 }).Build());                           // not through the board
        Assert.Throws<ArgumentException>(() => (p with { BodyStandoff = 2.0 }).Build());                // the board through the jogs
        Assert.Throws<ArgumentException>(() => (p with { PlaceRows = [0, 1] }).Build());
        Assert.Throws<ArgumentException>(() => (p with { TailLength = 4.0 }).Build());                  // vertical: no tail length
        Assert.Throws<ArgumentException>(() => (p with { Mount = TabMount.Horizontal }).Build());       // horizontal: no L, jogs
        Assert.Throws<ArgumentException>(() => (p with { Omitted = [1, 2, 3, 4, 5] }).Build());
        Assert.Throws<ArgumentException>(() => new To220 { LeadWidth = 2.6 }.Build());
        Assert.Throws<ArgumentException>(() => new To220 { HoleOffset = 5.0 }.Build());                 // the hole into the moulding
        Assert.Throws<ArgumentException>(() => new To220 { LeadOffset = 1.0 }.Build());                // the leads out of the tab
        Assert.Throws<ArgumentException>(() => new To220 { ShoulderWidth = 1.4 }.Build());
        Assert.Throws<ArgumentException>(() => new To220 { Mount = TabMount.Horizontal, Rows = [new TabLeadRow { BendDistance = 0.5 }] }.Build());
    }
}
