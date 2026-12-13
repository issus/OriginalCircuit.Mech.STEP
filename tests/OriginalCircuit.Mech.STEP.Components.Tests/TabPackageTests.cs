using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public sealed class TabPackageTests
{
    [Fact]
    public void Sot89_runs_its_centre_lead_under_the_body_and_out_as_the_tab()
    {
        Sot89 p = Sot89.Standard();
        ComponentModel m = Checks.AssertClean(p.Build());
        Assert.Equal("SOT-89", m.Part.Name);
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(3, m.Terminals.Count);

        // Leads stand out 1.00 on the left; the tab 4.10 − 2.50 − 1.00 = 0.60 on the right.
        Assert.Equal(-2.25, m.Envelope.Bounds.Min.X, 9);
        Assert.Equal(1.85, m.Envelope.Bounds.Max.X, 9);
        Assert.Equal(0, m.Body("body").Bounds.Min.Z, 12);

        // Outer leads: L plus the quarter of the body they run under, b wide; pin 1 at the top.
        Assert.Equal((1.00 + 0.625) * 0.42, m.Pin("1").ContactArea, 9);
        Checks.AssertPinAt(m, "1", -2.25 + (1.625 / 2), 1.50);
        Checks.AssertPinAt(m, "3", null, -1.50);

        // The centre lead and the paddle-tab are one T-shaped terminal.
        Assert.Equal((1.625 * 0.50) + (2.475 * 1.73), m.Pin("2").ContactArea, 9);
        Assert.Equal(1.85, m.Pin("2").ContactBounds.Max.X, 9);
        Assert.Equal(1.73, m.Pin("2").ContactBounds.Max.Y - m.Pin("2").ContactBounds.Min.Y, 9);
    }

    [Fact]
    public void Sot89_5_stands_two_leads_out_of_the_tab_side()
    {
        ComponentModel m = Checks.AssertClean(DocumentationExamples.Sot89Five());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("SOT-89-5", m.Part.Name);
        Assert.Equal(5, m.Terminals.Count);

        // 1-3 down the left; 4 at the bottom right, 5 at the top right, opposite 3 and 1.
        Checks.AssertPinAt(m, "1", null, 1.50);
        Checks.AssertPinAt(m, "3", null, -1.50);
        Checks.AssertPinAt(m, "4", 1.25 - 0.65 + ((0.65 + 0.80) / 2), -1.50);
        Checks.AssertPinAt(m, "5", 1.25 - 0.65 + ((0.65 + 0.80) / 2), 1.50);
        Assert.Equal((0.65 + 0.80) * 0.48, m.Pin("4").ContactArea, 9);
        Assert.Equal(m.Pin("1").ContactArea, m.Pin("5").ContactArea, 9);

        // The tab is a 0.59 stub, its outer corners rounded R0.2.
        Box3 tab = m.Body("pin2").Bounds;
        Assert.Equal(1.25 + 0.59, tab.Max.X, 9);
        Assert.Equal(1.25 + 0.80, m.Body("pin4").Bounds.Max.X, 9);
        double tee = ((1.25 + 0.59 - (-1.25 + 0.65)) * 1.733) + ((0.80 + 0.65) * 0.56) - (2 * (1 - (Math.PI / 4)) * 0.2 * 0.2);
        Assert.Equal(tee, m.Pin("2").ContactArea, 0.002 * tee);

        // Without a protrusion the tab stands out as far as the leads.
        Sot89 p = Sot89.Standard() with { TabSideLeads = 2, TabWidth = 1.5, E = 4.5 };
        ComponentModel full = Checks.AssertClean(p.Build());
        Assert.Equal(full.Body("pin4").Bounds.Max.X, full.Body("pin2").Bounds.Max.X, 9);

        Assert.Throws<ArgumentException>(() => (p with { TabSideLeads = 1 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { TabProtrusion = 1.2 }).Build());     // past E
        Assert.Throws<ArgumentException>(() => (p with { E = 4.2 }).Build());                // tab-side leads past E
        Assert.Throws<ArgumentException>(() => (p with { TabWidth = 2.6 }).Build());          // tab touches leads 4 and 5
        Assert.Throws<ArgumentException>(() => (p with { TabCornerRadius = 0.8 }).Build());
    }

    [Fact]
    public void Sot89_5_tab_side_leads_can_be_shorter_and_the_tab_can_step_down_to_a_stub()
    {
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.NarrowStubSot89Five());
        Checks.AssertFillsEnvelope(m);

        // Leads 1-3 stand out 1.0, 4 and 5 only 0.85: E = 2.5 + 1.0 + 0.85.
        Assert.Equal(-1.25 - 1.0, m.Body("pin1").Bounds.Min.X, 9);
        Assert.Equal(1.25 + 0.85, m.Body("pin4").Bounds.Max.X, 9);
        Assert.Equal(1.25 + 0.85, m.Envelope.Bounds.Max.X, 9);
        Assert.Equal((0.65 + 0.85) * 0.42, m.Pin("4").ContactArea, 9);
        Assert.Equal((0.65 + 1.0) * 0.42, m.Pin("1").ContactArea, 9);

        // The tab is 1.6 wide up to the body's edge, then a 0.42 stub out 0.5, its corners R0.1.
        Box3 tab = m.Body("pin2").Bounds;
        Assert.Equal(1.25 + 0.5, tab.Max.X, 9);
        Assert.Equal(1.6, tab.Max.Y - tab.Min.Y, 9);
        double tee = ((1.25 - (-1.25 + 0.65)) * 1.6) + ((1.0 + 0.65) * 0.5) + (0.5 * 0.42) - (2 * (1 - (Math.PI / 4)) * 0.1 * 0.1);
        Assert.Equal(tee, m.Pin("2").ContactArea, 0.002 * tee);
        Assert.InRange(m.Pin("2").ContactBounds.Max.Y, 0.8 - 1e-9, 0.8 + 1e-9);

        // Without a radius the stub is square (the preset runs the paddle in E1/4); a radius of
        // half the stub or more is refused.
        Sot89 p = Sot89.Standard() with { TabSideLeads = 2, E = 4.35, TabWidth = 1.6, TabStubWidth = 0.42, TabProtrusion = 0.5, TabSideLeadLength = 0.85 };
        Assert.Equal((0.5 * 0.42) + ((1.25 + 0.625) * 1.6) + (1.625 * 0.5), Checks.AssertClean(p.Build()).Pin("2").ContactArea, 9);
        Assert.Throws<ArgumentException>(() => (p with { TabCornerRadius = 0.21 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { TabStubWidth = 1.7 }).Build());        // wider than the tab
        Assert.Throws<ArgumentException>(() => (p with { TabProtrusion = 0 }).Build());         // a stub that does not stand out
        Assert.Throws<ArgumentException>(() => (p with { TabSideLeadLength = 0.9 }).Build());   // past E − E1 − L
        Assert.Throws<ArgumentException>(() => (Sot89.Standard() with { TabSideLeadLength = 0.85 }).Build()); // no tab-side leads
    }

    [Fact]
    public void Sot89_writes_its_points_as_round_as_its_dimensions()
    {
        // The T-shaped centre lead is traced from its exact corners, so the paddle's inner edge
        // (E1/2 less the lead depth, -1.25 + 0.65) is written as -0.6, not -0.6000000000000001.
        foreach (Sot89 p in new[] { Sot89.Standard(), Sot89.Standard() with { TabSideLeads = 2, TabWidth = 1.5, E = 4.5, TabCornerRadius = 0.2 } })
        {
            string text = (p with { LeadDepth = 0.65 }).Build().ToStep().ToText();
            Assert.Contains("(-0.6,", text);
            Assert.DoesNotContain("0.6000000000000001", text);
        }
    }

    [Fact]
    public void Sot89_rejects_a_tab_that_would_touch_the_outer_leads()
    {
        Assert.Throws<ArgumentException>(() => (Sot89.Standard() with { TabWidth = 2.8 }).Build());
        Assert.Throws<ArgumentException>(() => (Sot89.Standard() with { Leads = 4 }).Build());
    }

    [Fact]
    public void Dpak_cuts_its_centre_lead_and_numbers_the_tab_after_it()
    {
        PowerTabPackage p = PowerTabPackage.Dpak();
        ComponentModel m = Checks.AssertClean(p.Build());
        Assert.Equal("TO-252-3", m.Part.Name);
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(["1", "3", "2"], m.Terminals.Select(t => t.Name));

        // H 9.91 from the lead tips to the tab's end, which stands 1.02 out of the 6.10 body.
        Assert.Equal(3.05 + 1.02, m.Envelope.Bounds.Max.X, 9);
        Assert.Equal(3.05 + 1.02 - 9.91, m.Envelope.Bounds.Min.X, 9);

        // The stub stands off the seating plane; the tab's whole underside is the pin-2 contact.
        Assert.True(m.Body("stub2").Bounds.Min.Z > 0.5);
        Assert.Equal((1.02 + (0.7 * 6.10)) * 5.21, m.Pin("2").ContactArea, 9);
        Assert.Equal(0, m.Body("body").Bounds.Min.Z, 12);

        // Gull-wing feet b wide, L to the gauge plane, bending clear of the body; pin 1 at the top.
        Assert.Equal(0.76, m.Pin("1").ContactBounds.Max.Y - m.Pin("1").ContactBounds.Min.Y, 9);
        Checks.AssertGullWing(m, "1", p.D.Nominal / 2, p.LeadThickness.Nominal, -m.Envelope.Bounds.Min.X, p.L.Nominal);
        Checks.AssertPinAt(m, "1", null, 2.29, 1e-6);
        Assert.Equal(3.05 + 1.02 - 9.91, m.Pin("3").ContactBounds.Min.X, 9);
    }

    public static TheoryData<string, int> Multi => new() { { "TO-252", 5 }, { "TO-263", 3 }, { "TO-263", 5 }, { "TO-263", 7 } };

    [Theory]
    [MemberData(nameof(Multi))]
    public void Power_tab_packages_place_every_lead_and_the_tab(string kind, int leads)
    {
        PowerTabPackage p = kind == "TO-252" ? PowerTabPackage.Dpak(leads) : PowerTabPackage.D2pak(leads);
        ComponentModel m = Checks.AssertClean(p.Build(), export: leads != 7);
        Checks.AssertFillsEnvelope(m);
        int seated = leads == 3 ? 2 : leads;
        Assert.Equal(seated + 1, m.Terminals.Count);
        Assert.Equal(leads == 3 ? "2" : $"{leads + 1}", m.Terminals[^1].Name);
        Assert.Equal(m.Pin("1").Position.Y, -m.Terminals[seated - 1].Position.Y, 6);
        Assert.Contains(m.Report.Assumptions, d => d.Name == "D1");
    }

    [Fact]
    public void A_power_tab_can_narrow_to_a_chamfered_end()
    {
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.ChamferedTabD2pak());
        Checks.AssertFillsEnvelope(m);

        // Each chamfer runs back (8.0 − 6.5) / 2 · tan 15° from the end, which is 6.5 wide.
        PowerTabPackage p = PowerTabPackage.D2pak(5);
        ComponentModel square = p.Build();
        double run = 0.75 * Math.Tan(15 * Math.PI / 180), xEnd = (9.15 / 2) + 1.40;
        Assert.Equal(square.Pin("6").ContactArea - (2 * 0.5 * 0.75 * run), m.Pin("6").ContactArea, 9);
        Assert.Equal(square.Body("tab").Bounds, m.Body("tab").Bounds);
        IReadOnlyList<Vec2> outline = Assert.Single(m.Pin("6").SeatingContact);
        Assert.Contains(outline, v => Math.Abs(v.X - xEnd) < 1e-9 && Math.Abs(v.Y - 3.25) < 1e-9);
        Assert.Contains(outline, v => Math.Abs(v.X - (xEnd - run)) < 1e-9 && Math.Abs(v.Y + 4.0) < 1e-9);
        Assert.Contains(m.Report.Dimensions, d => d.Name == "tab chamfer angle" && d.Unit == DimensionUnit.Degree);

        // The angle defaults to 15°; an end as wide as the tab is square.
        Assert.Equal(m.Pin("6").ContactArea, (p with { TabEndWidth = 6.50 }).Build().Pin("6").ContactArea, 9);
        Assert.Equal(square.Pin("6").ContactArea, (p with { TabEndWidth = p.TabWidth }).Build().Pin("6").ContactArea, 9);

        Assert.Throws<ArgumentException>(() => (p with { TabEndWidth = 8.5 }).Build());                          // wider than the tab
        Assert.ThrowsAny<ArgumentException>(() => (p with { TabEndWidth = 0 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { TabChamferAngle = 15 }).Build());                       // no end width
        Assert.Throws<ArgumentException>(() => (p with { TabEndWidth = 6.5, TabChamferAngle = 70 }).Build());   // runs back past L3
        Assert.Throws<ArgumentException>(() => (p with { TabEndWidth = 6.5, TabChamferAngle = 0 }).Build());
    }

    [Fact]
    public void A_power_tab_plate_can_be_wider_than_its_exposed_underside()
    {
        // TI's KTT: the tab nearly as wide as the body out of it, only 6.22 of its underside
        // showing under the body.
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.WidePlateD2pak());
        Checks.AssertFillsEnvelope(m);
        double xEnd = (9.15 / 2) + 1.40, l3 = 1.40, d1 = 7.0;
        Box3 tab = m.Body("tab").Bounds;
        Assert.Equal(9.80, tab.Max.Y - tab.Min.Y, 9);
        Assert.Equal(xEnd, tab.Max.X, 9);

        // The seating contact: b3 under the body, the plate's full width out of it.
        IReadOnlyList<Vec2> outline = Assert.Single(m.Pin("6").SeatingContact);
        Assert.Equal((6.22 * (d1 - l3)) + (9.80 * l3), m.Pin("6").ContactArea, 9);
        Assert.Equal(-3.11, outline.Where(v => v.X < (9.15 / 2) - 1e-9).Min(v => v.Y), 9);

        // Under the body the plate's sides are stepped up half its thickness, the moulding below them.
        Assert.Contains(m.Body("tab").Faces, f => f.Surface is PlaneGeom pl && Math.Abs(pl.Frame.Origin.Z - (1.27 / 2)) < 1e-9);
        Assert.Contains(m.Body("body").Faces, f => f.Surface is PlaneGeom pl && Math.Abs(pl.Frame.Origin.Z - (1.27 / 2)) < 1e-9);

        // A chamfered end narrows from the plate; the plate must lie between b3 and E.
        PowerTabPackage p = PowerTabPackage.D2pak(5) with { TabWidth = 6.22, TabPlateWidth = 9.80, TabLength = 7.0 };
        double run = (9.80 - 6.50) / 2 * Math.Tan(15 * Math.PI / 180);
        ComponentModel ch = Checks.AssertClean((p with { TabEndWidth = 6.50 }).Build(), export: false);
        Assert.Equal(m.Pin("6").ContactArea - (2 * 0.5 * 1.65 * run), ch.Pin("6").ContactArea, 9);
        Assert.Throws<ArgumentException>(() => (p with { TabPlateWidth = 6.0 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { TabPlateWidth = 10.5 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { TabEndWidth = 9.9 }).Build());
    }

    [Fact]
    public void Power_tab_packages_reject_leads_with_no_room_for_their_feet()
    {
        Assert.Throws<ArgumentException>(() => (PowerTabPackage.Dpak() with { H = 8.0 }).Build());
        Assert.Throws<ArgumentOutOfRangeException>(() => (PowerTabPackage.Dpak() with { CutLead = 4 }).Build());
    }

    [Fact]
    public void An_lfpak_mounting_base_is_slotted_and_its_pin_1_dimpled()
    {
        ComponentModel m = Checks.AssertClean(DocumentationExamples.Lfpak56());
        Assert.Equal(["1", "2", "3", "4", "5"], m.Terminals.Select(t => t.Name));

        // The base on the seating plane, flush with the moulding's underside.
        Box3 tab = m.Body("tab").Bounds;
        Assert.Equal(0, tab.Min.Z, 12);
        Assert.Equal(0, m.Body("body").Bounds.Min.Z, 12);
        Assert.Equal(2.70, tab.Max.X, 9);

        // Three slots through the base: its 3.70 x 4.015 plate, less the steps under the body
        // beyond the 3.60 it shows there, less the slots. (A contact is reported by its outline.)
        double slotArea = (0.56 * 0.85) - ((4 - Math.PI) * 0.15 * 0.15);
        double steps = 2 * ((4.015 - 3.60) / 2) * 3.30 * 0.135;
        Assert.Equal((3.70 * 4.015 * 0.27) - steps - (3 * slotArea * 0.27), m.Body("tab").MassProperties.Volume, 6);

        // The dimple near pin 1's corner.
        Assert.Contains(m.Body("body").Faces, f => f.Lineage?.Feature == "pin1");

        PowerTabPackage p = PowerTabPackage.Dpak(5);
        Checks.AssertClean((p with { Pin1 = Pin1Mark.Dot }).Build(), export: false);
        Assert.Throws<ArgumentException>(() => (p with { TabSlots = [new TabSlot(10, 0, 0.5, 0.5)] }).Build());                    // off the tab
        Assert.Throws<ArgumentException>(() => (p with { TabSlots = [new TabSlot(3, 0, 0.5, 0.5) { CornerRadius = 0.3 }] }).Build()); // round too big
        Assert.Throws<ArgumentException>(() => (p with { Pin1 = Pin1Mark.Dot, Pin1Diameter = 5 }).Build());
    }
}
