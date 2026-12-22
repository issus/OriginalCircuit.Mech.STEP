using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public sealed class DualRowPackageTests
{
    [Fact]
    public void Soic8_hits_its_drawing_and_reports_what_it_assumed()
    {
        ComponentModel m = Checks.AssertClean(Soic.Narrow(8).Build());
        Assert.Equal("SOIC-8", m.Part.Name);
        Assert.Equal(9, m.Part.Bodies.Count);
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(new Box3(new Vec3(-3.0, -2.45, 0), new Vec3(3.0, 2.45, 1.65)), m.Envelope.Bounds);

        // Pin 1 tops the left side; pins run down the left and up the right at 1.27.
        Checks.AssertPinAt(m, "1", null, 1.905);
        Checks.AssertPinAt(m, "4", null, -1.905);
        Checks.AssertPinAt(m, "5", null, -1.905);
        Checks.AssertPinAt(m, "8", null, 1.905);
        Assert.True(m.Pin("1").Position.X < -2.5 && m.Pin("8").Position.X > 2.5);

        // The foot is b wide and ends at the tip; L is measured to the gauge plane, so the flat is
        // shorter. The lead leaves the body level and bends once clear of it.
        Terminal t = m.Pin("8");
        Assert.Equal(0.41, t.ContactBounds.Max.Y - t.ContactBounds.Min.Y, 1e-9);
        Assert.Equal(3.0, t.ContactBounds.Max.X, 1e-9);
        Assert.InRange(t.ContactBounds.Max.X - t.ContactBounds.Min.X, 0.2, 0.635);
        Checks.AssertGullWing(m, "8", 1.95, 0.20, 3.0, 0.635);
        Checks.AssertGullWing(m, "1", 1.95, 0.20, 3.0, 0.635);

        // Draft, parting line, rounds and the dimple are assumptions; D, E, A come from the drawing.
        Assert.Contains(m.Report.Assumptions, d => d.Name == "draft" && d.Used == 7);
        Assert.DoesNotContain(m.Report.Assumptions, d => d.Name is "D" or "E" or "A");
        Assert.Contains(m.Body("body").Faces, f => f.Lineage?.Feature == "pin1" && f.Appearance == Palette.Default.Marking);
    }

    [Fact]
    public void A_bevel_along_the_top_edge_can_mark_pin_1()
    {
        // NXP's SO8 (SOT96-1): the top edge over pins 1–4 bevelled at 45°, with or without a dot.
        Soic so8 = Soic.Narrow(8) with { Pin1Bevel = 0.25 };
        foreach (Pin1Mark mark in new[] { Pin1Mark.None, Pin1Mark.Dot })
        {
            ComponentModel m = Checks.AssertClean((so8 with { Pin1 = mark }).Build());
            Checks.AssertFillsEnvelope(m);
            Assert.Empty(m.Report.Degradations);

            // One flat face, sloping down at 45° to the −X side, the body's full length.
            Face bevel = Assert.Single(m.Body("body").Faces, f => f.Lineage?.Feature == "pin1 bevel");
            Vec3 n = Assert.IsType<PlaneGeom>(bevel.Surface).Frame.Z;
            Assert.Equal(Math.Sqrt(0.5), Math.Abs(n.X), 9);
            Assert.Equal(Math.Sqrt(0.5), Math.Abs(n.Z), 9);
            Assert.Equal(0, n.Y, 12);
            Vec3[] corners = [.. bevel.Loops.SelectMany(l => l.Coedges).Select(c => c.StartVertex.Point)];
            Assert.True(corners.All(p => p.X < 0));

            // Its top edge is 0.25 in from where the top and the drafted side would meet.
            double a = 1.65, exit = m.Report.Dimensions.Single(d => d.Name == "exit height").Used;
            double draft = m.Report.Dimensions.Single(d => d.Name == "draft").Used;
            double edge = -1.95 + ((a - exit) * Math.Tan(draft * Math.PI / 180));
            Assert.Contains(corners, p => Math.Abs(p.Z - a) < 1e-9 && Math.Abs(p.X - (edge + 0.25)) < 1e-9);
            // End to end: it meets the drafted ends no lower than the top round's foot.
            double reach = 2.45 - ((a - exit) * Math.Tan(draft * Math.PI / 180));
            Assert.InRange(corners.Min(p => p.Y), -2.45, -reach + 1e-9);
            Assert.InRange(corners.Max(p => p.Y), reach - 1e-9, 2.45);
            Assert.Equal(mark == Pin1Mark.Dot, m.Body("body").Faces.Any(f => f.Lineage?.Feature == "pin1dot"));
        }

        // Too deep a bevel would cut into the leads.
        Assert.Throws<ArgumentException>(() => (so8 with { Pin1Bevel = 0.9 }).Build());
    }

    [Fact]
    public void Max_material_builds_use_the_drawing_maxima()
    {
        // L's 1.27 maximum would not fit between the widest body and the leads' tips: the foot is
        // shortened, and the report says so.
        ComponentModel m = Soic.Narrow(8).Build(new ComponentBuildOptions(BuildVariant.MaxMaterial));
        Assert.Contains(m.Report.Warnings, w => w.Contains("foot is shortened", StringComparison.Ordinal));
        Assert.Equal(new Box3(new Vec3(-3.1, -2.5, 0), new Vec3(3.1, 2.5, 1.75)), m.Envelope.Bounds);
        Checks.AssertFillsEnvelope(m);
    }

    [Fact]
    public void Simplified_builds_skip_cosmetic_features()
    {
        ComponentModel full = Soic.Narrow(8).Build(), simple = Soic.Narrow(8).Build(new ComponentBuildOptions(Detail: DetailLevel.Simplified));
        Assert.True(simple.Body("body").Faces.Count < full.Body("body").Faces.Count);
        Assert.DoesNotContain(simple.Body("body").Faces, f => f.Surface is CylinderGeom or TorusGeom or SphereGeom);
    }

    public static TheoryData<string> Presets => [.. PresetTable.Keys];

    private static readonly Dictionary<string, Func<DualRowPackage>> PresetTable = new()
    {
        ["SOIC-14"] = () => Soic.Narrow(14),
        ["SOIC-16"] = () => Soic.Narrow(16),
        ["SOIC-16W"] = () => Soic.Wide(16),
        ["SOIC-28W"] = () => Soic.Wide(28),
        ["TSSOP-8"] = () => Sop.Tssop(8),
        ["TSSOP-20"] = () => Sop.Tssop(20),
        ["TSSOP-28"] = () => Sop.Tssop(28),
        ["MSOP-8"] = () => Sop.Msop(8),
        ["MSOP-10"] = () => Sop.Msop(10),
        ["SSOP-20"] = () => Sop.Ssop(20),
        ["TSOP-II-44"] = () => Sop.TsopII(44, 0.80, 18.41),
        ["SOT-23-3"] = () => Sot23.Standard(3),
        ["SOT-23-5"] = () => Sot23.Standard(5),
        ["SOT-23-6"] = () => Sot23.Standard(6),
        ["SOT-23-8"] = () => Sot23.Standard(8),
        ["SC-70-3"] = () => Sot23.Sc70(3),
        ["SC-70-5"] = () => Sot23.Sc70(5),
        ["SC-70-6"] = () => Sot23.Sc70(6),
        ["SOT-563"] = SotFlatLead.Sot563,
        ["SOT-723"] = SotFlatLead.Sot723,
        ["SOT-23F"] = SotFlatLead.Sot23F,
        ["SOT-143B"] = Sot143.Sot143B,
        ["SOT-343"] = Sot143.Sot343,
        ["SOT-223"] = () => Sot223.Standard(),
        ["SOT-223-5"] = () => Sot223.Standard(5),
    };

    [Theory]
    [MemberData(nameof(Presets))]
    public void Presets_build_clean_and_fill_their_envelopes(string preset)
    {
        DualRowPackage p = PresetTable[preset]();
        ComponentModel m = Checks.AssertClean(p.Build(), export: preset is "SOT-23-5" or "SOT-563" or "SOT-143B" or "SOT-223" or "TSSOP-20");
        Checks.AssertFillsEnvelope(m);

        // Left pins run downwards, right pins upwards.
        Terminal[] left = [.. m.Terminals.Where(t => t.Position.X < 0)], right = [.. m.Terminals.Where(t => t.Position.X > 0)];
        Assert.True(left.Zip(left.Skip(1)).All(p => p.First.Position.Y > p.Second.Position.Y), $"{preset}: left pins out of order");
        Assert.True(right.Zip(right.Skip(1)).All(p => p.First.Position.Y < p.Second.Position.Y), $"{preset}: right pins out of order");

        // Gull-wing leads come out of the body before they bend.
        if (p.Form == LeadForm.GullWing)
        {
            Checks.AssertGullWing(m, right[0].Name, p.E1.Nominal / 2, p.LeadThickness.Nominal, p.E.Nominal / 2, p.L.Nominal);
            Checks.AssertGullWing(m, left[0].Name, p.E1.Nominal / 2, p.LeadThickness.Nominal, p.E.Nominal / 2, p.L.Nominal);
        }
    }

    [Fact]
    public void Sot23_variants_place_their_leads_as_jedec_numbers_them()
    {
        ComponentModel three = Sot23.Standard(3).Build();
        Assert.Equal(3, three.Terminals.Count);
        Checks.AssertPinAt(three, "1", null, 0.95);
        Checks.AssertPinAt(three, "2", null, -0.95);
        Checks.AssertPinAt(three, "3", null, 0);
        Assert.True(three.Pin("3").Position.X > 0);

        ComponentModel five = Sot23.Standard(5).Build();
        Checks.AssertPinAt(five, "4", null, -0.95);
        Checks.AssertPinAt(five, "5", null, 0.95);
        Assert.True(five.Pin("4").Position.X > 0);

        // Any arrangement: a SOT-23 with four leads, the middle place on each side empty.
        ComponentModel four = (Sot23.Standard(6) with { Omit = [2, 5], Name = "SOT-23-4" }).Build();
        Assert.Equal(4, four.Terminals.Count);
        Checks.AssertPinAt(four, "2", null, -0.95);
        Checks.AssertPinAt(four, "3", null, -0.95);
        Assert.True(four.Pin("3").Position.X > 0);
    }

    [Fact]
    public void Sot23s_whose_leads_are_symmetric_mark_pin1_on_the_body()
    {
        static bool Marked(ComponentModel m) => m.Body("body").Faces.Any(f => f.Lineage?.Feature is "pin1" or "pin1dot");

        // Six or eight leads, or four equal ones, look the same turned half a turn: only a mark finds pin 1.
        Assert.True(Marked(Checks.AssertClean(Sot23.Standard(6).Build())));
        Assert.True(Marked(Checks.AssertClean(Sot23.Standard(8).Build())));
        Assert.True(Marked(Checks.AssertClean(Sot23.Sc70(6).Build())));
        Assert.True(Marked((Sot23.Standard(6) with { Omit = [2, 5] }).Build()));

        // Three or five leads show which end pin 1 is at.
        Assert.False(Marked(Sot23.Standard(3).Build()));
        Assert.False(Marked(Sot23.Standard(5).Build()));
        Assert.False(Marked(Sot23.Sc70(5).Build()));

        // A wider lead tells them apart too, and Pin1 still overrides the default.
        Assert.False(Marked((Sot23.Standard(6) with { PinWidths = new Dictionary<int, Dim> { [1] = 0.5 } }).Build()));
        Assert.False(Marked((Sot23.Standard(6) with { Pin1 = Pin1Mark.None }).Build()));
    }

    [Fact]
    public void Sot143_has_a_wide_pin1_and_sot223_a_wide_tab()
    {
        ComponentModel sot143 = Sot143.Sot143B().Build();
        Assert.Equal(0.835, sot143.Pin("1").ContactBounds.Max.Y - sot143.Pin("1").ContactBounds.Min.Y, 1e-9);
        Assert.Equal(0.43, sot143.Pin("2").ContactBounds.Max.Y - sot143.Pin("2").ContactBounds.Min.Y, 1e-9);
        Checks.AssertPinAt(sot143, "1", null, -0.95 + 1.70);
        Checks.AssertPinAt(sot143, "4", null, 0.95);

        ComponentModel sot223 = Sot223.Standard().Build();
        Assert.Equal(4, sot223.Terminals.Count);
        Checks.AssertPinAt(sot223, "1", null, 2.30);
        Checks.AssertPinAt(sot223, "4", null, 0);
        Assert.Equal(3.00, sot223.Pin("4").ContactBounds.Max.Y - sot223.Pin("4").ContactBounds.Min.Y, 1e-9);
    }

    [Fact]
    public void Flat_leads_are_cut_flush_into_the_body()
    {
        ComponentModel m = SotFlatLead.Sot563().Build();
        Solid body = m.Body("body");
        Assert.Equal(0, body.Bounds.Min.Z, 12);

        // The leads run under the body from E1/2 − L/... to the tip; body and leads do not overlap.
        foreach (Terminal t in m.Terminals)
        {
            Assert.Throws<ModelingException>(() => body.Intersect(m.Body(t.Body)));
            Assert.Equal(body.MassProperties.Volume + m.Body(t.Body).MassProperties.Volume, body.Union(m.Body(t.Body)).MassProperties.Volume, 12);
        }
    }

    [Fact]
    public void Contradictory_dimensions_are_rejected()
    {
        Assert.Throws<ArgumentException>(() => (Soic.Narrow(8) with { E = 3.5 }).Build());
        Assert.Throws<ArgumentException>(() => (Soic.Narrow(8) with { L = 3.0 }).Build());
        Assert.Throws<ArgumentOutOfRangeException>(() => (Soic.Narrow(8) with { A = 0 }).Build());
    }

    [Fact]
    public void An_exposed_pad_can_sit_off_centre_and_be_one_piece_with_a_flat_lead()
    {
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.PowerDi5());
        Assert.Equal("PowerDI5-EP", m.Part.Name);

        // The pad: 3.55 × 3.05 about (0.63, 0), its right side on the tab's inner end (2.685 − 0.28).
        Box3 pad = m.Body("pad").Bounds;
        Assert.Equal(0.63 - 1.775, pad.Min.X, 9);
        Assert.Equal(2.405, pad.Max.X, 9);
        Assert.Equal(-1.525, pad.Min.Y, 9);
        Assert.Equal(0, pad.Min.Z, 12);
        Assert.Equal(2.405, m.Body("pin3").Bounds.Min.X, 9);
        Assert.Equal(3.55 * 3.05, m.Pin("4").ContactArea, 6);
        Assert.Equal((0.57 + 0.28) * 1.78, m.Pin("3").ContactArea, 6);

        // Drawn over the tab, the pad is cut back to it; drawn over a lead it does not join, it is refused.
        SotFlatLead p = PowerDi5Template();
        ComponentModel over = Checks.AssertClean((p with { E2 = 3.75, PadX = 0.73 }).Build(), export: false);
        Assert.Equal(2.605, over.Body("pad").Bounds.Max.X, 9);   // beside the tab; notched round it
        Assert.Equal((3.75 * 3.05) - (0.2 * 1.78), over.Pin("4").ContactArea, 6);
        Assert.Throws<ArgumentException>(() => (p with { PadJoins = null }).Build());                  // touches the tab unjoined
        Assert.Throws<ArgumentException>(() => (p with { PadX = 0.5 }).Build());                       // short of the tab it joins
        Assert.Throws<ArgumentException>(() => (p with { PadX = -0.2, E2 = 4.5, PadJoins = [3] }).Build()); // over the left leads
        Assert.Throws<ArgumentException>(() => (p with { PadJoins = [4] }).Build());                   // no lead 4
        Assert.Throws<ArgumentException>(() => (p with { PadY = 0.5 }).Build());                       // out of the body
        Assert.Throws<ArgumentException>(() => (Soic.Narrow(8) with { D2 = 3.0, E2 = 2.0, PadJoins = [1] }).Build());

        // A centred pad is unchanged by giving its centre as 0.
        Soic ep = Soic.Narrow(8) with { D2 = 3.0, E2 = 2.0 };
        Assert.Equal(ep.Build().ToStep().ToText(), (ep with { PadX = 0, PadY = 0 }).Build().ToStep().ToText());
    }

    [Fact]
    public void Exposed_metal_can_sit_on_a_dual_row_top_within_its_flat()
    {
        Soic so = Soic.Narrow(8) with { TopPads = [new TopPad(0.4, 0, 2.0, 3.0)] };
        ComponentModel m = Checks.AssertClean(so.Build());
        Box3 top = m.Body("top pad").Bounds;
        Assert.Equal(m.Body("body").Bounds.Max.Z, top.Max.Z, 12);
        Assert.Throws<ArgumentException>(() => (so with { TopPads = [new TopPad(0, 0, 3.9, 3.0)] }).Build());   // over the drafted sides
        Checks.AssertClean((PowerDi5Template() with { TopPads = [new TopPad(0.63, 0, 3.0, 2.8)] }).Build(), export: false);
    }

    [Fact]
    public void Flat_leads_can_stand_out_unequally_and_run_in_their_own_length()
    {
        // TO-277-style: anodes standing out 0.35 on the left, the cathode tab 0.25 on the right and 1.4 in.
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.UnequalStandOuts());
        Checks.AssertFillsEnvelope(m);
        double h = 5.91 / 2;
        Assert.Equal(-h - 0.35, m.Envelope.Bounds.Min.X, 9);
        Assert.Equal(h + 0.25, m.Envelope.Bounds.Max.X, 9);
        Assert.Equal(-h - 0.35, m.Body("pin1").Bounds.Min.X, 9);
        Assert.Equal(-h + 0.5, m.Body("pin1").Bounds.Max.X, 9);
        Assert.Equal(h + 0.25, m.Body("pin3").Bounds.Max.X, 9);
        Assert.Equal(h - 1.4, m.Body("pin3").Bounds.Min.X, 9);
        Assert.Equal(1.65 * 3.4, m.Pin("3").ContactArea, 9);
        Assert.Equal(0.85 * 0.9, m.Pin("1").ContactArea, 9);

        // A pad one piece with the cathode reaches to its tip, not past it.
        var p = new SotFlatLead
        {
            Kind = "TO-277", D = 4.6, E1 = 5.91, E = 6.50, A = 1.1, LeadThickness = 0.25, L = 0.5, LeadWidth = 0.9,
            Leads = [new(PackageSide.Left, 1.0) { StandOut = 0.35 }, new(PackageSide.Left, -1.0) { StandOut = 0.35 }, new(PackageSide.Right, 0, 3.4) { StandOut = 0.25, L = 1.4 }],
        };
        Checks.AssertClean((p with { Pads = [new FlatLeadPad(1.2, 0, 4.0, 3.4) { Joins = [3] }] }).Build(), export: false);
        Assert.Throws<ArgumentException>(() => (p with { Pads = [new FlatLeadPad(1.25, 0, 4.0, 3.4) { Joins = [3] }] }).Build());

        // Unset, every lead reaches E / 2 as before.
        ComponentModel even = Checks.AssertClean((p with { Leads = [new(PackageSide.Left, 1.0), new(PackageSide.Left, -1.0), new(PackageSide.Right, 0, 3.4)] }).Build(), export: false);
        Assert.Equal(3.25, even.Envelope.Bounds.Max.X, 9);
        Assert.Equal(-3.25, even.Body("pin1").Bounds.Min.X, 9);

        Assert.Throws<ArgumentException>(() => (p with { Leads = [new(PackageSide.Left, 1.0) { StandOut = -0.1 }, new(PackageSide.Right, 0)] }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Leads = [new(PackageSide.Left, 1.0) { StandOut = 0.3 }, new(PackageSide.Left, -1.0)], LeadCombs = [new LeadComb([1, 2], 0.1)] }).Build());
        Assert.Throws<ArgumentException>(() => (Sot23.Standard(3) with { Leads = [new(PackageSide.Left, 0) { StandOut = 0.3 }, new(PackageSide.Right, 0)] }).Build());
    }

    [Fact]
    public void Rounded_corners_must_outlast_the_draft()
    {
        // A PowerDI5-like flat-lead body, 10° draft from the parting line at c/2: the sides come in
        // (1.1 − 0.1) × tan 10° = 0.176 at the top, so the corners must be rounded more than that.
        SotFlatLead p = new()
        {
            Kind = "FLAT-LEAD",
            Leads = [new(PackageSide.Left, 0.92), new(PackageSide.Left, -0.92), new(PackageSide.Right, 0, 1.78)],
            D = 3.97, E1 = 5.07, E = 6.51, A = 1.10, Draft = 10,
            Pitch = 1.84, LeadWidth = 0.89, LeadThickness = 0.2, L = 0.28,
        };
        double inset = (1.1 - 0.1) * Math.Tan(10 * Math.PI / 180);
        ArgumentException e = Assert.Throws<ArgumentException>(() => (p with { CornerRadius = 0.15 }).Build());
        Assert.Contains("more than 0.176", e.Message);
        Assert.Throws<ArgumentException>(() => (p with { CornerRadius = inset }).Build());

        // Above it the body builds clean, the default top round kept to a third of the corners'
        // radius at the top (or left out when that is too small to show).
        ComponentModel m = Checks.AssertClean((p with { CornerRadius = 0.3 }).Build(), export: false);
        Assert.Equal((0.3 - inset) / 3, m.Report.Dimensions.Single(x => x.Name == "top round").Used, 9);
        m = Checks.AssertClean((p with { CornerRadius = 0.19 }).Build(), export: false);
        Assert.Equal(0, m.Report.Dimensions.Single(x => x.Name == "top round").Used);
        Assert.DoesNotContain(m.Body("body").Faces, f => f.Lineage?.Feature == "top round");
        Checks.AssertClean((Soic.Narrow(8) with { CornerRadius = 0.3 }).Build(), export: false);

        // Square corners are unaffected.
        Assert.Equal(0.1, Checks.AssertClean(p.Build(), export: false).Report.Dimensions.Single(x => x.Name == "top round").Used, 12);
    }

    [Fact]
    public void Leads_can_keep_their_place_numbers_when_places_are_omitted()
    {
        // SO-16 without places 11–14: pins 1–10, 15 and 16, each where its place is.
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.NumberedByPlace());
        Assert.Equal(["1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "15", "16"], m.Terminals.Select(t => t.Name));
        Assert.Equal("pin15", m.Pin("15").Body);
        Checks.AssertPinAt(m, "15", null, 3.175, 1e-9);
        Checks.AssertPinAt(m, "16", null, 4.445, 1e-9);
        Checks.AssertPinAt(m, "10", null, -3.175, 1e-9);
        Assert.Equal(0.60, m.Body("pin15").Bounds.Size.Y, 9);                       // PinWidths by place

        // By default the leads that remain are numbered in order, and pin widths go by those numbers.
        Soic so = Soic.Wide(16) with { Omit = [11, 12, 13, 14] };
        ComponentModel inOrder = Checks.AssertClean(so.Build(), export: false);
        Assert.Equal(Enumerable.Range(1, 12).Select(n => n.ToString(CultureInfo.InvariantCulture)), inOrder.Terminals.Select(t => t.Name));
        Checks.AssertPinAt(inOrder, "11", null, 3.175, 1e-9);
        Assert.Equal(so.Build().ToStep().ToText(), (so with { NumberByPlace = false }).Build().ToStep().ToText());

        // An exposed pad joined to a lead, and a comb, name it by its place: SOT-563 without place 2.
        SotFlatLead sot = SotFlatLead.Sot563() with
        {
            Omit = [2], NumberByPlace = true,
            D2 = 0.3, E2 = 0.65, PadX = 0.125, PadY = -0.3, PadJoins = [4],
        };
        m = Checks.AssertClean(sot.Build(), export: false);
        Assert.Equal(["1", "3", "4", "5", "6", "7"], m.Terminals.Select(t => t.Name));   // the pad after the last place
        Assert.Equal("pad", m.Pin("7").Body);
        Assert.Throws<ArgumentException>(() => (sot with { PadJoins = [3] }).Build());       // lead 3 is the left one now
        Assert.Throws<ArgumentException>(() => (sot with { PadJoins = [2] }).Build());       // no lead 2

        m = Checks.AssertClean((SotFlatLead.Sot563() with { Omit = [2], NumberByPlace = true, LeadCombs = [new LeadComb([4, 5, 6], 0.1)] }).Build(), export: false);
        Assert.Contains(m.Part.Bodies, b => b.Name == "comb 4-5");
        Assert.Contains(m.Part.Bodies, b => b.Name == "comb 5-6");

        Assert.Throws<ArgumentException>(() => (SotFlatLead.Sot723() with { NumberByPlace = true }).Build());   // Leads are numbered in order
    }

    [Fact]
    public void A_comb_joins_flat_leads_along_the_body_edge()
    {
        ComponentModel m = Checks.AssertClean(DocumentationExamples.Toll());
        Assert.Equal("TOLL-8", m.Part.Name);

        // The comb: from the body's side (−4.95) out 0.45, filling the six gaps between pins 2-8.
        string[] gaps = ["comb 2-3", "comb 3-4", "comb 4-5", "comb 5-6", "comb 6-7", "comb 7-8"];
        Assert.Equal(gaps, m.Part.Bodies.Select(b => b.Name).Where(n => n.StartsWith("comb", StringComparison.Ordinal)));
        Box3 comb = m.Body("comb 2-3").Bounds;
        Assert.Equal(-4.95 - 0.45, comb.Min.X, 9);
        Assert.Equal(-4.95, comb.Max.X, 9);
        Assert.Equal(2.6, comb.Max.Y, 9);   // pin 2's lower edge
        Assert.Equal(2.2, comb.Min.Y, 9);   // pin 3's upper edge
        Assert.Equal(0, comb.Min.Z, 12);

        // The drain: the tab and its pad, 6.95 of underside from the tab's tip.
        Assert.Equal(5.84 - 6.95, m.Body("pad").Bounds.Min.X, 9);
        Assert.DoesNotContain(m.Terminals, t => t.Body.StartsWith("comb", StringComparison.Ordinal));

        SotFlatLead p = new()
        {
            Kind = "TOLL",
            Leads = [.. new[] { 4.2, 3.0, 1.8, 0.6, -0.6, -1.8, -3.0, -4.2 }.Select(y => new LeadPlacement(PackageSide.Left, y)), new LeadPlacement(PackageSide.Right, 0, 8.0)],
            D = 10.38, E1 = 9.90, E = 11.68, A = 2.30, Pitch = 1.20, LeadWidth = 0.80, LeadThickness = 0.50, L = 0.30,
        };
        Assert.Throws<ArgumentException>(() => (p with { LeadCombs = [new LeadComb([1, 3], 0.45)] }).Build());   // across pin 2
        Assert.Throws<ArgumentException>(() => (p with { LeadCombs = [new LeadComb([8, 9], 0.45)] }).Build());   // two sides
        Assert.Throws<ArgumentException>(() => (p with { LeadCombs = [new LeadComb([2, 3], 0.89)] }).Build());   // to the tips
        Assert.Throws<ArgumentException>(() => (p with { LeadCombs = [new LeadComb([2], 0.45)] }).Build());
        Assert.Throws<ArgumentException>(() => (Soic.Narrow(8) with { LeadCombs = [new LeadComb([1, 2], 0.3)] }).Build());
    }

    [Fact]
    public void A_comb_can_join_flat_leads_under_the_moulding_beyond_their_slots()
    {
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.HsofComb());

        // The bar: 1.15 in from the tips (−5.55) to the leads' inner ends (−4.95 + 1.20), between pins.
        Box3 piece = m.Body("comb 4-5").Bounds;
        Assert.Equal(-5.55 + 1.15, piece.Min.X, 9);
        Assert.Equal(-4.95 + 1.20, piece.Max.X, 9);
        Assert.Equal(0.2, piece.Max.Y, 9);
        Assert.Equal(-0.2, piece.Min.Y, 9);
        Assert.Equal(0, piece.Min.Z, 12);
        Assert.Equal(6, m.Part.Bodies.Count(b => b.Name.StartsWith("comb", StringComparison.Ordinal)));

        // All under the moulding, inside its side at −4.95.
        Assert.True(piece.Min.X > -4.95);

        // Outside the moulding the leads keep open gaps between them.
        Assert.DoesNotContain(m.Part.Bodies, b => b.Name.StartsWith("comb", StringComparison.Ordinal) && b.Solid.Bounds.Min.X < -4.95 - 1e-9);

        // Run by Length, part way in.
        SotFlatLead p = new()
        {
            Kind = "HSOF",
            Leads = [.. new[] { 1.8, 0.6, -0.6, -1.8 }.Select(y => new LeadPlacement(PackageSide.Left, y)), .. new[] { 1.8, 0.6, -0.6, -1.8 }.Select(y => new LeadPlacement(PackageSide.Right, y))],
            D = 5.0, E1 = 5.0, E = 6.2, A = 1.0, Pitch = 1.20, LeadWidth = 0.80, LeadThickness = 0.30, L = 1.0,
        };
        ComponentModel partWay = Checks.AssertClean((p with { LeadCombs = [new LeadComb([1, 2, 3, 4], 0.3) { SlotLength = 0.9 }] }).Build(), export: false);
        Assert.Equal(-3.1 + 0.9, partWay.Body("comb 1-2").Bounds.Min.X, 9);
        Assert.Equal(-3.1 + 0.9 + 0.3, partWay.Body("comb 1-2").Bounds.Max.X, 9);

        // Under the moulding the body is cut away round the comb: it loses the comb's volume.
        double combs = partWay.Part.Bodies.Where(b => b.Name.StartsWith("comb", StringComparison.Ordinal)).Sum(b => b.Solid.MassProperties.Volume);
        Assert.Equal(3 * 0.4 * 0.3 * 0.3, combs, 9);
        Assert.Equal(p.Build().Body("body").MassProperties.Volume - combs, partWay.Body("body").MassProperties.Volume, 6);

        Assert.Throws<ArgumentException>(() => (p with { LeadCombs = [new LeadComb([1, 2], null) { SlotLength = 1.6 }] }).Build());   // past the leads' inner ends
        Assert.Throws<ArgumentException>(() => (p with { LeadCombs = [new LeadComb([1, 2], 0.7) { SlotLength = 1.0 }] }).Build());     // runs past them
        Assert.Throws<ArgumentException>(() => (p with { LeadCombs = [new LeadComb([1, 2])] }).Build());                                 // no reach
        Assert.Throws<ArgumentException>(() => (p with { LeadCombs = [new LeadComb([1, 2]) { SlotLength = 0 }] }).Build());
    }

    private static SotFlatLead PowerDi5Template() => new()
    {
        Kind = "PowerDI5",
        Leads = [new(PackageSide.Left, 0.92), new(PackageSide.Left, -0.92), new(PackageSide.Right, 0, 1.78)],
        D = 3.966, E1 = 5.37, E = 6.51, A = 1.10, Draft = 10,
        Pitch = 1.84, LeadWidth = 0.89, LeadThickness = 0.381, L = 0.28,
        E2 = 3.55, D2 = 3.05, PadX = 0.63, PadJoins = [3],
    };
    [Fact]
    public void A_dual_row_package_can_be_marked_with_a_band_on_its_flat_over_pin_1()
    {
        Soic so = Soic.Narrow(8) with { Pin1 = Pin1Mark.Band, Pin1BandWidth = 0.5 };
        ComponentModel m = Checks.AssertClean(so.Build(), export: false);
        Face band = Assert.Single(m.Body("body").Faces, f => f.Lineage?.Feature == "pin-1 band");
        Vec3[] ps = [.. band.OuterLoop.Coedges.Select(c => c.StartVertex.Point)];
        Box3 body = m.Body("body").Bounds;

        // On the left, within the top's flat, across it, 0.5 wide.
        Assert.Equal(0.5, ps.Max(p => p.X) - ps.Min(p => p.X), 9);
        Assert.True(ps.Min(p => p.X) > body.Min.X && ps.Max(p => p.X) < 0);
        Assert.Equal(-ps.Min(p => p.Y), ps.Max(p => p.Y), 9);
        Assert.True(ps.Max(p => p.Y) < body.Max.Y);
        Assert.All(ps, p => Assert.Equal(body.Max.Z, p.Z, 9));
        Assert.DoesNotContain(m.Body("body").Faces, f => f.Lineage?.Feature == "pin1");
        Assert.Throws<ArgumentException>(() => (so with { Pin1 = Pin1Mark.Dimple }).Build());
    }
    [Fact]
    public void A_dual_row_band_offset_moves_the_band_in_from_the_flats_edge()
    {
        Soic so = Soic.Narrow(8) with { Pin1 = Pin1Mark.Band, Pin1BandWidth = 0.5 };
        double MinX(ComponentModel m) => Assert.Single(m.Body("body").Faces, f => f.Lineage?.Feature == "pin-1 band").OuterLoop.Coedges.Min(c => c.StartVertex.Point.X);
        double byDefault = MinX(Checks.AssertClean(so.Build(), export: false));
        Assert.Equal(byDefault + 0.2, MinX(Checks.AssertClean((so with { Pin1BandOffset = 0.3 }).Build(), export: false)), 9);
        Assert.Equal(byDefault - 0.1, MinX(Checks.AssertClean((so with { Pin1BandOffset = 0 }).Build(), export: false)), 9);
        Assert.Throws<ArgumentException>(() => (so with { Pin1 = Pin1Mark.Dimple, Pin1BandWidth = null, Pin1BandOffset = 0.3 }).Build());
    }

    /// <summary>A TO-277A-style body: two anode leads on the left, a cathode lead on the right.</summary>
    private static SotFlatLead Smpc(params FlatLeadPad[] pads) => new()
    {
        Kind = "SMPC",
        Leads = [new(PackageSide.Left, 1.0), new(PackageSide.Left, -1.0), new(PackageSide.Right, 0, 3.0)],
        D = 6.0, E1 = 4.4, E = 4.8, A = 1.1, Pitch = 2.0, LeadWidth = 0.8, LeadThickness = 0.25, L = 0.6,
        Pads = pads,
    };

    [Fact]
    public void Flat_lead_pads_can_be_placed_one_by_one_and_run_out_past_the_moulding()
    {
        // The cathode pad joins lead 3; its tabs are tie-bar ears out through the long sides, and
        // a tie bar along the far end overlaps it, so all are one piece.
        var cathode = new FlatLeadPad(0.6, 0, 2.8, 4.6) { Joins = [3], Tabs = [new FlatNoLeadTab(0.6, 2.75, 0.6, 1.1), new FlatNoLeadTab(0.6, -2.75, 0.6, 1.1)] };
        var bar = new FlatLeadPad(1.2, 0, 0.4, 6.4);
        ComponentModel m = Checks.AssertClean(Smpc(cathode, bar).Build());
        Assert.Equal(["body", "pin1", "pin2", "pin3", "pad"], m.Part.Bodies.Select(x => x.Name));
        Assert.Equal("pad", m.Pin("4").Function);

        // The pad, the ears and the bar, less where lead 3 runs over the pad (1.6 to 2.0, 3.0 wide).
        double area = (2.8 * 4.6) + (2 * 0.6 * 1.0) + (2 * 0.4 * 0.9) - (0.4 * 3.0);
        Assert.Equal(area, m.Pin("4").ContactArea, 6);
        Box3 pad = m.Body("pad").Bounds;
        Assert.Equal(3.3, pad.Max.Y, 9);
        Assert.Equal(-3.3, pad.Min.Y, 9);
        Assert.Equal(3.3, m.Envelope.Bounds.Max.Y, 9);
        Assert.Equal(0, pad.Min.Z, 9);

        // Pads apart are separate bodies and terminals.
        m = Checks.AssertClean(Smpc(new FlatLeadPad(0.6, 0, 2.8, 4.6) { Joins = [3] }, new FlatLeadPad(-1.15, 0, 0.3, 0.8)).Build(), export: false);
        Assert.Equal(["body", "pin1", "pin2", "pin3", "pad 1", "pad 2"], m.Part.Bodies.Select(x => x.Name));
        Assert.Equal("pad", m.Pin("5").Function);
        Assert.Equal(0.3 * 0.8, m.Pin("5").ContactArea, 9);

        // What cannot be made.
        Assert.Throws<ArgumentException>(() => (Smpc(cathode) with { E2 = 1.0, D2 = 1.0 }).Build());                                                 // both ways
        Assert.Throws<ArgumentException>(() => Smpc(cathode with { Tabs = [new FlatNoLeadTab(0.6, 3.1, 0.6, 0.4)] }).Build());                        // a tab off the pad
        Assert.Throws<ArgumentException>(() => Smpc(cathode with { Tabs = [new FlatNoLeadTab(2.4, 2.0, 0.6, 0.4)] }).Build());                        // past the lead tips
        Assert.Throws<ArgumentException>(() => Smpc(cathode with { Joins = null }).Build());                                                         // over lead 3 unjoined
        Assert.Throws<ArgumentException>(() => Smpc(new FlatLeadPad(0, 0, 1.0, 1.0) { Joins = [3] }).Build());                                        // does not reach lead 3
        Assert.Throws<ArgumentException>(() => Smpc(new FlatLeadPad(0, 3.5, 1.0, 0.4)).Build());                                                     // not under the moulding
        Assert.Throws<ArgumentException>(() => Smpc(new FlatLeadPad(-1.4, 1.0, 1.0, 0.4)).Build());                                                  // onto lead 1
        Assert.Throws<ArgumentException>(() => Smpc(new FlatLeadPad(0, 0, 1.0, 1.0) { Joins = [4] }).Build());                                        // no such lead
    }

    [Fact]
    public void A_notch_can_mark_the_pin_1_end()
    {
        // Allegro SOIC-16W: an R0.76 notch at the +Y end, over pin 1, 0.345 deep (a quarter of the
        // 1.38 above the parting line). The 7° draft takes the end in 0.13 to 0.17 over that
        // depth, so the notch removes a circular segment a little less than a half disc.
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.NotchedSoic16W());
        Checks.AssertFillsEnvelope(m);
        Assert.True(m.Pin("1").Position.Y > 0 && m.Pin("1").Position.X < 0);
        Soic plain = Soic.Wide(16) with { Pin1 = Pin1Mark.None };
        double removed = plain.Build().Body("body").MassProperties.Volume - m.Body("body").MassProperties.Volume;
        double halfDisc = Math.PI * 0.76 * 0.76 / 2 * 0.345;
        Assert.InRange(removed, 0.65 * halfDisc, 0.85 * halfDisc);
        Assert.True(m.Body("body").Faces.Any(f => f.Surface is CylinderGeom c && Math.Abs(c.Radius - 0.76) < 1e-9), "no notch face");

        // With the default corner dimple as well, clear of it.
        Soic notched = plain with { NotchDiameter = 1.52 };
        ComponentModel dimpled = Checks.AssertClean((notched with { Pin1 = Pin1Mark.Dimple }).Build(), export: false);
        Assert.True(dimpled.Body("body").MassProperties.Volume < m.Body("body").MassProperties.Volume);

        // Rejected: as wide as half the end, as deep as the body above the parting line, a depth
        // with no notch, and a mark on it.
        Assert.Throws<ArgumentException>(() => (notched with { NotchDiameter = 3.8 }).Build());
        Assert.Throws<ArgumentException>(() => (notched with { NotchDepth = 1.5 }).Build());
        Assert.Throws<ArgumentException>(() => (plain with { NotchDepth = 0.2 }).Build());
        Assert.Throws<ArgumentException>(() => (notched with { Pin1 = Pin1Mark.Dot, Pin1At = new Vec2(0, 4.4) }).Build());
        Assert.Equal(plain.Build().ToStep().ToText(), (plain with { NotchDiameter = null }).Build().ToStep().ToText());
    }

    [Fact]
    public void The_body_can_be_drafted_differently_below_the_parting_line()
    {
        // Coto-style: 10° above the leads, 2° below. Below the parting line the body is a frustum
        // from E1 × D at the parting line, h = 0.725 down to the standoff:
        // V = E1·D·h − (E1 + D)·h²·tanθ + (4/3)·h³·tan²θ, so 2° keeps more of it than 10°.
        Soic p = Soic.Narrow(8) with { A = 2.5, ExitHeight = 0.9, Draft = 10, DraftBelow = 2, TopRound = 0, BottomRound = 0, Pin1 = Pin1Mark.None };
        ComponentModel m = Checks.AssertClean(p.Build());
        Checks.AssertFillsEnvelope(m);
        static double Frustum(double tanT) { const double w = 3.9, l = 4.9, h = 0.9 - 0.175; return (w * l * h) - ((w + l) * h * h * tanT) + (4.0 / 3 * h * h * h * tanT * tanT); }
        double expected = Frustum(Math.Tan(2 * Math.PI / 180)) - Frustum(Math.Tan(10 * Math.PI / 180));
        double actual = m.Body("body").MassProperties.Volume - (p with { DraftBelow = null }).Build().Body("body").MassProperties.Volume;
        Assert.InRange(actual, 0.98 * expected, 1.02 * expected);

        // The same draft both ways builds the one block as before; a draft of 45° or more is rejected.
        Assert.Equal((p with { DraftBelow = null }).Build().ToStep().ToText(), (p with { DraftBelow = 10 }).Build().ToStep().ToText());
        Assert.Throws<ArgumentException>(() => (p with { DraftBelow = 50 }).Build());
    }

    [Fact]
    public void A_gull_wing_lead_can_have_a_wide_shoulder()
    {
        // Coto-style: 1.2 wide from the body down to the lower bend, 0.5 along the foot.
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.CotoRelay());
        Checks.AssertFillsEnvelope(m);
        Box3 lead = m.Body("pin1").Bounds;
        Assert.Equal(1.2, lead.Max.Y - lead.Min.Y, 9);
        Solid foot = m.Body("pin1").CutPlane(new Vec3(0, 0, 0.2), Vec3.UnitZ);
        Assert.Equal(0.5, foot.Bounds.Max.Y - foot.Bounds.Min.Y, 9);

        // Rejected: narrower than the foot, as wide as the pitch, or on flat leads.
        Soic p = Soic.Narrow(8) with { ShoulderWidth = 0.8 };
        _ = Checks.AssertClean(p.Build(), export: false);
        Assert.Throws<ArgumentException>(() => (p with { ShoulderWidth = 0.3 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { ShoulderWidth = 1.27 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Form = LeadForm.Flat }).Build());
    }

    [Fact]
    public void A_gull_wing_lead_can_drop_at_an_angle()
    {
        // Toshiba LF4-style: the drop slopes at 45°, so along its straight the lead's upper face
        // moves out one for one as it comes down.
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.SlopedLeadCoupler());
        Checks.AssertFillsEnvelope(m);
        double At(double h) => m.Body("pin3").CutPlane(new Vec3(0, 0, h), Vec3.UnitZ).Bounds.Min.X;
        Assert.Equal(1.0, (At(0.7) - At(1.3)) / 0.6, 6);

        // Out of 20° to 90°, or with no room for the slope, it is rejected.
        Soic p = Soic.Narrow(8) with { LeadAngle = 45 };
        Assert.Throws<ArgumentException>(() => (p with { LeadAngle = 10 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { LeadAngle = 95 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { LeadAngle = 30, ExitHeight = 1.5 }).Build());
    }

    [Fact]
    public void A_short_lead_span_keeps_the_drawn_foot()
    {
        // onsemi SC-70 case 419 at its nominals: 0.43 from the body's side to the tip holds the
        // tightest 90° bends (0.198) and the foot (L 0.38 less the bend below the gauge plane) only
        // when the bend starts right at the body's side. That is allowed, rather than shortening the
        // foot: AssertClean fails on the shortening warning.
        ComponentModel m = Checks.AssertClean((Sot23.Sc70(3) with { D = 2.0, E1 = 1.24, E = 2.10, A = 0.9, A1 = 0.05, LeadThickness = 0.18, LeadWidth = 0.35, L = 0.38 }).Build());
        Assert.Equal(1.05, m.Body("pin3").Bounds.Max.X, 9);
        Assert.True(m.Body("pin3").Bounds.Min.X < 0.62 + 0.01);
    }

    [Fact]
    public void An_soj_has_j_leads_curled_under_the_body()
    {
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.AllianceSoj28());
        Checks.AssertFillsEnvelope(m);

        // The outer faces at E / 2 = 4.255; the curl on the board; the inner leg (centre line at
        // JSpan / 2 = 3.3675) under the body, stopping 0.05 below its underside at A1.
        Box3 lead = m.Body("pin28").Bounds;
        Assert.Equal(4.255, lead.Max.X, 6);
        Assert.Equal(0, lead.Min.Z, 6);
        Assert.Equal(3.3675 - (0.215 / 2), lead.Min.X, 6);
        Solid inner = m.Body("pin28").CutPlane(new Vec3(3.6, 0, 0), Vec3.UnitX);
        Assert.Equal(0.97 - 0.05, inner.Bounds.Max.Z, 6);

        // Wide at the body (0.735), narrow (0.46) at the board.
        Assert.Equal(0.735, lead.Max.Y - lead.Min.Y, 6);
        Box3 curl = m.Body("pin28").CutPlane(new Vec3(0, 0, 0.3), Vec3.UnitZ).Bounds;
        Assert.Equal(0.46, curl.Max.Y - curl.Min.Y, 6);

        // Pin 1 at the top of the left row; the contact under the curl, midway between the legs.
        Checks.AssertPinAt(m, "1", -((4.255 - 0.1075 + 3.3675) / 2), 13 * 1.27 / 2);
        Checks.AssertPinAt(m, "28", (4.255 - 0.1075 + 3.3675) / 2, 13 * 1.27 / 2);

        // A curl too tall for the standoff, inner legs no further in than the outer, JSpan or L-less
        // J leads on a gull-wing part: rejected.
        Soj p = Soj.Standard(28);
        Assert.Throws<ArgumentException>(() => (p with { A1 = 0.5 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { JSpan = 8.2 }).Build());
        Assert.Throws<ArgumentException>(() => (Soic.Narrow(8) with { JSpan = 4.0 }).Build());
    }

    [Fact]
    public void A_ceramic_flatpack_has_straight_leads_in_the_air()
    {
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.TiCfpW14());
        Checks.AssertFillsEnvelope(m);

        // The leads level at the exit height (0.90), reaching E / 2 = 10.8875, off the board.
        Box3 lead = m.Body("pin1").Bounds;
        Assert.Equal(0.90 - 0.075, lead.Min.Z, 6);
        Assert.Equal(0.90 + 0.075, lead.Max.Z, 6);
        Assert.Equal(-10.8875, lead.Min.X, 6);
        Assert.Equal(14, m.Terminals.Count);

        // Formed down to the board, they are ordinary gull-wing leads.
        ComponentModel formed = Checks.AssertClean(DocumentationSnippets.FormedCfpW14());
        Assert.Equal(0, formed.Body("pin1").Bounds.Min.Z, 6);

        // Straight leads outside the body's side, or given a shoulder: rejected.
        Assert.Throws<ArgumentException>(() => (Cfp.W14() with { ExitHeight = 0.05 }).Build());
        Assert.Throws<ArgumentException>(() => (Cfp.W14() with { ShoulderWidth = 0.6 }).Build());
    }

    [Fact]
    public void A_formed_under_lead_bends_in_under_the_body_to_a_flat_foot()
    {
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.MaximTsoc6());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(6, m.Terminals.Count);

        // Pin 4 on the right: outer face at E/2 = 2.145; the foot on the board from
        // 2.145 − 0.81 = 1.335 out to where the lower bend lifts. The 0.20 bend is tightened to
        // 0.175 to start outside the body's side (1.88), so that is 2.145 − 0.09 − 0.175 = 1.88.
        Box3 lead = m.Body("pin4").Bounds;
        Assert.Equal(2.145, lead.Max.X, 6);
        Assert.Equal(1.335, lead.Min.X, 6);
        Assert.Equal(0, lead.Min.Z, 6);
        (Vec2 min, Vec2 max) = m.Pin("4").ContactBounds;
        Assert.Equal(1.335, min.X, 6);
        Assert.Equal(1.88, max.X, 6);
        Assert.Equal(0.43, max.Y - min.Y, 6);

        // The feet are under the body, which stands clear of them.
        Assert.Equal(0.192, m.Body("body").Bounds.Min.Z, 6);

        // A body down on its feet, a foot too short to pass the lower bend or reaching past the
        // centre, a shoulder: rejected. Two-terminal mouldings do not take the form.
        Soj p = new() { Form = LeadForm.FormedUnder, PinsPerSide = 3, Pitch = 1.27, D = 3.94, E1 = 3.76, A = 1.40, E = 4.29, L = 0.81, LeadWidth = 0.43, LeadThickness = 0.18, ExitHeight = 0.926 };
        Checks.AssertClean(p.Build(), export: false);
        Assert.Throws<ArgumentException>(() => (p with { A1 = 0.15 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { L = 0.2 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { L = 2.2 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { ShoulderWidth = 0.6 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { ExitHeight = 1.4 }).Build());
        Assert.Throws<ArgumentException>(() => (Sod.Sma() with { Form = LeadForm.FormedUnder }).Build());
    }
}
