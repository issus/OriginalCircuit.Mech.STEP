using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public sealed class NoLeadPackageTests
{
    public static TheoryData<int, double, double> Qfns => new()
    {
        { 16, 3, 0.5 }, { 20, 3, 0.4 }, { 24, 4, 0.5 }, { 32, 5, 0.5 }, { 48, 7, 0.5 }, { 20, 5, 0.65 },
    };

    [Theory]
    [MemberData(nameof(Qfns))]
    public void Qfns_set_their_terminals_flush_in_the_underside_round_the_edge(int pins, double body, double pitch)
    {
        FlatNoLead p = FlatNoLead.Qfn(pins, body, pitch);
        ComponentModel m = Checks.AssertClean(p.Build(), export: pins <= 32);
        Assert.Equal($"QFN-{pins}-EP", m.Part.Name);
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(pins + 1, m.Terminals.Count);

        // Terminals b × L flush with the sides; pin 1 at the top of the left side.
        int n = pins / 4;
        double end = (n - 1) * pitch / 2, half = body / 2, l = p.L.Nominal, b = p.LeadWidth.Nominal;
        Checks.AssertPinAt(m, "1", -half + (l / 2), end, 1e-9);
        Checks.AssertPinAt(m, $"{n + 1}", -end, -half + (l / 2), 1e-9);
        Checks.AssertPinAt(m, $"{pins}", -end, half - (l / 2), 1e-9);
        Assert.All(m.Terminals.Take(pins), t => Assert.Equal(b * l, t.ContactArea, 9));
        Assert.Equal(-half, m.Body("pin1").Bounds.Min.X, 12);

        // The exposed pad, its pin-1 corner chamfered, and the moulding standing A1 off the plane.
        double pad = p.E2!.Value.Nominal, k = p.PadChamfer!.Value.Nominal;
        Assert.Equal((pad * pad) - (k * k / 2), m.Pin($"{pins + 1}").ContactArea, 9);
        Assert.Equal("pad", m.Pin($"{pins + 1}").Function);
        Assert.Equal(0.02, m.Body("body").Bounds.Min.Z, 12);
        Assert.Contains(m.Body("body").Faces, f => f.Lineage?.Feature == "pin1dot" && f.Appearance == Palette.Default.Marking);
    }

    [Fact]
    public void Dfns_have_terminals_on_the_left_and_right_only()
    {
        FlatNoLead p = FlatNoLead.Dfn(8, 3, 3, 0.65);
        ComponentModel m = Checks.AssertClean(p.Build());
        Assert.Equal("DFN-8-EP", m.Part.Name);
        Checks.AssertFillsEnvelope(m);
        Checks.AssertPinAt(m, "4", -1.3, -0.975, 1e-9);
        Checks.AssertPinAt(m, "5", 1.3, -0.975, 1e-9);
        Checks.AssertPinAt(m, "8", 1.3, 0.975, 1e-9);
        Assert.Equal(2.4 * 1.6 - (0.2 * 0.2 / 2), m.Pin("9").ContactArea, 9);
    }

    [Fact]
    public void Pulled_back_rounded_terminals_stop_short_of_the_edge()
    {
        FlatNoLead p = FlatNoLead.Qfn(24, 4, 0.5) with { PullBack = 0.1, RoundedTerminals = true };
        ComponentModel m = Checks.AssertClean(p.Build());
        double b = 0.25, l = 0.40;
        double area = ((l - (b / 2)) * b) + (Math.PI * b * b / 8);
        Assert.Equal(area, m.Pin("1").ContactArea, 0.01 * area); // the half-round end is polygonised
        Assert.Equal(-1.9, m.Pin("1").ContactBounds.Min.X, 9);
        Assert.Contains(m.Body("pin1").Faces, f => f.Surface is CylinderGeom);
    }

    [Fact]
    public void No_lead_packages_reject_terminals_that_collide()
    {
        Assert.Throws<ArgumentException>(() => FlatNoLead.Qfn(40, 4, 0.5).Build());
        Assert.Throws<ArgumentException>(() => (FlatNoLead.Qfn(32, 5, 0.5) with { E2 = 4.5 }).Build());

        // 4 × 4 at 0.4, 0.6 long, on a 2 × 2 body: the side and end rows both run past each
        // other's inner ends, and the corner terminals cross.
        Assert.Throws<ArgumentException>(() => (Oblong16 with { E = 2 }).Build());
    }

    // A 3 × 2 WQFN-16 (TI RTR0016A): 4 × 4 at 0.4, 0.6 long, with no exposed pad.
    private static FlatNoLead Oblong16 => new()
    {
        Kind = "WQFN", E = 3, D = 2, A = 0.75, ND = 4, NE = 4, Pitch = 0.4, LeadWidth = 0.2, L = 0.6,
    };

    [Fact]
    public void Oblong_quads_whose_end_rows_stop_short_of_the_side_rows_fit()
    {
        // The left terminals (|y| ≤ 0.7) run past the top row's inner ends (y = 0.4), but the top
        // terminals (|x| ≤ 0.7) stop 0.2 short of the left row's (x = −0.9), so the corners clear.
        ComponentModel m = Checks.AssertClean(Oblong16.Build());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("WQFN-16", m.Part.Name);
        Checks.AssertPinAt(m, "1", -1.2, 0.6, 1e-9);
        Checks.AssertPinAt(m, "5", -0.6, -0.7, 1e-9);
        Checks.AssertPinAt(m, "16", -0.6, 0.7, 1e-9);
        Assert.Equal(0.2, m.Body("pin16").Bounds.Min.X - m.Body("pin1").Bounds.Max.X, 9);
        Assert.All(m.Terminals, t => Assert.Equal(0.2 * 0.6, t.ContactArea, 9));

        // The same layout as perimeter lands on an LGA.
        var lga = new Lga { E = 3, D = 2, A = 0.8, ND = 4, NE = 4, Pitch = 0.4, LeadWidth = 0.2, L = 0.5 };
        Assert.Equal(16, Checks.AssertClean(lga.Build(), export: false).Terminals.Count);
        Assert.Throws<ArgumentException>(() => (lga with { E = 2 }).Build());
    }

    [Fact]
    public void A_lidded_body_stands_a_drafted_lid_on_a_full_size_base()
    {
        // MACOM AQFN-12: base 3.00 square to 0.52, the lid 2.70 square at its top (1.10), drafted 10°.
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.LiddedQfn());
        Checks.AssertFillsEnvelope(m);
        Solid body = m.Body("body");
        Assert.Equal(3.0, body.Bounds.Size.X, 9);
        Assert.Equal(1.10, body.Bounds.Max.Z, 9);

        // The lid's top, 2.70 square at A; its foot, 2 × 0.58 × tan 10° wider, on the base's top at 0.52.
        Box3 TopOf(double z) => body.Faces.Where(f => f.Surface is PlaneGeom pl && Math.Abs(pl.Frame.Origin.Z - z) < 1e-9 && Math.Abs(Math.Abs(pl.Frame.Z.Z) - 1) < 1e-9)
            .SelectMany(f => f.OuterLoop.Coedges.Select(c => c.StartVertex.Point)).Aggregate(Box3.Empty, (b, p) => b.Union(p));
        Assert.Equal(2.70, TopOf(1.10).Size.X, 6);
        Assert.Equal(3.0, TopOf(0.52).Size.X, 6);
        double grow = 0.58 * Math.Tan(10 * Math.PI / 180);
        Assert.Contains(body.Faces, f => f.Lineage?.Feature == "lid" && f.OuterLoop.Coedges.Any(c => Math.Abs(c.StartVertex.Point.X - (1.35 + grow)) < 1e-9));

        // The pin-1 dot sits on the lid's top; the terminals are unchanged.
        FlatNoLead p = FlatNoLead.Qfn(12, 3.0, 0.5, pad: 1.5) with { A = 1.10 };
        Assert.Equal(Checks.AssertClean(p.Build(), export: false).Pin("1").ContactArea, m.Pin("1").ContactArea, 9);
        Assert.Throws<ArgumentException>(() => (p with { BaseHeight = 0.52 }).Build());                       // no lid size
        Assert.Throws<ArgumentException>(() => (p with { BaseHeight = 1.2, LidD = 2.7, LidE = 2.7 }).Build()); // above A
        Assert.Throws<ArgumentException>(() => (p with { BaseHeight = 0.1, LidD = 2.7, LidE = 2.7 }).Build()); // into the lead frame
        Assert.Throws<ArgumentException>(() => (p with { BaseHeight = 0.52, LidD = 2.9, LidE = 2.7 }).Build()); // its foot past the base
        Assert.Throws<ArgumentException>(() => (p with { BaseHeight = 0.52, LidD = 2.7, LidE = 2.7, LidDraft = 50 }).Build());
    }

    [Fact]
    public void The_top_perimeter_and_a_lids_top_can_be_rounded()
    {
        static Box3 FlatAt(Solid body, double z) => body.Faces
            .Where(f => f.Surface is PlaneGeom pl && Math.Abs(pl.Frame.Origin.Z - z) < 1e-9 && Math.Abs(Math.Abs(pl.Frame.Z.Z) - 1) < 1e-9)
            .SelectMany(f => f.OuterLoop.Coedges.Select(c => c.StartVertex.Point)).Aggregate(Box3.Empty, (b, p) => b.Union(p));

        // A 3 × 2 DFN rounded 0.1: the flat of the top shrinks by the round, the body's bounds do not.
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.RoundedDfn());
        Checks.AssertFillsEnvelope(m);
        Solid body = m.Body("body");
        Assert.Equal(2.0, body.Bounds.Size.X, 9);
        Assert.Equal(0.85, body.Bounds.Max.Z, 9);
        Assert.Equal(1.8, FlatAt(body, 0.85).Size.X, 6);
        Assert.Equal(2.8, FlatAt(body, 0.85).Size.Y, 6);
        Assert.Contains(body.Faces, f => f.Lineage?.Feature == "top round" && f.Surface is not PlaneGeom);

        // Unset, the edges stay square and the model is as before.
        FlatNoLead plain = FlatNoLead.Dfn(8, 3.0, 2.0, 0.5) with { A = 0.85 };
        ComponentModel square = Checks.AssertClean(plain.Build(), export: false);
        Assert.Equal(2.0, FlatAt(square.Body("body"), 0.85).Size.X, 6);
        Assert.Equal(square.Body("body").Faces.Count, (plain with { TopRound = null, LidRound = null }).Build().Body("body").Faces.Count);

        // A lidded body: the base's top perimeter rounded 0.04 (clear of the lid's 2.905 foot), the lid's 0.1.
        FlatNoLead lidded = FlatNoLead.Qfn(12, 3.0, 0.5, pad: 1.5) with { A = 1.10, BaseHeight = 0.52, LidD = 2.70, LidE = 2.70, TopRound = 0.04, LidRound = 0.1 };
        m = Checks.AssertClean(lidded.Build(), export: false);
        body = m.Body("body");
        // The top meets the 10°-drafted side at 100°, so the round sets back 0.1 / tan 50° from its edge.
        Assert.Equal(2.70 - (2 * 0.1 / Math.Tan(50 * Math.PI / 180)), FlatAt(body, 1.10).Size.X, 6);
        Assert.Contains(body.Faces, f => f.Lineage?.Feature == "lid round" && f.Surface is not PlaneGeom);
        Assert.Contains(body.Faces, f => f.Lineage?.Feature == "top round" && f.Surface is not PlaneGeom);

        Assert.Throws<ArgumentException>(() => (plain with { TopRound = 1.0 }).Build());                     // half the body
        Assert.Throws<ArgumentException>(() => (plain with { TopRound = 0.7 }).Build());                     // into the lead frame
        Assert.Throws<ArgumentException>(() => (plain with { LidRound = 0.1 }).Build());                     // no lid
        Assert.Throws<ArgumentException>(() => (lidded with { LidRound = 0.6 }).Build());                    // the lid's height
        Assert.Throws<ArgumentException>(() => (lidded with { TopRound = 0.1, LidD = 2.85 }).Build());       // the lid's foot on the round
    }

    [Fact]
    public void Wettable_flanks_step_cut_each_terminal_and_corner_terminals_are_chamfered()
    {
        // A QFN-56 8 × 8 (Skyworks SKY62101A): the row ends chamfered 0.17 at their inner corners.
        FlatNoLead p = FlatNoLead.Qfn(56, 8, 0.5) with { WettableFlankDepth = 0.1, WettableFlankHeight = 0.1, CornerChamfer = 0.17 };
        ComponentModel m = Checks.AssertClean(p.Build(), export: false);
        Checks.AssertFillsEnvelope(m);
        double b = 0.25, l = 0.40, depth = 0.1, c = 0.17, step = b * (l - depth);

        // The seating face stops the step's depth short of the edge, but the terminal still reaches it above the step.
        Assert.Equal(step, m.Pin("2").ContactArea, 9);
        Assert.Equal(-4 + depth, m.Pin("2").ContactBounds.Min.X, 9);
        Assert.Equal(-4, m.Body("pin2").Bounds.Min.X, 9);
        Assert.Contains(m.Body("pin2").Faces, f => f.Surface is PlaneGeom pl && Math.Abs(pl.Frame.Z.Z) > 0.99 && Math.Abs(pl.Frame.Origin.Z - 0.1) < 1e-9);

        // Each row's first and last terminal lose the inner corner facing the package corner.
        int[] ends = [1, 14, 15, 28, 29, 42, 43, 56];
        Assert.All(ends, n => Assert.Equal(step - (c * c / 2), m.Pin($"{n}").ContactArea, 9));
        Assert.All(Enumerable.Range(1, 56).Except(ends), n => Assert.Equal(step, m.Pin($"{n}").ContactArea, 9));
        double inner = -4 + l, top = (13 * 0.25) + (b / 2);
        Assert.Contains(m.Pin("1").SeatingContact[0], v => Near(v, new Vec2(inner, top - c)));
        Assert.Contains(m.Pin("1").SeatingContact[0], v => Near(v, new Vec2(inner - c, top)));
        Assert.Contains(m.Pin("56").SeatingContact[0], v => Near(v, new Vec2(-top + c, 4 - l)));

        // The exposed pad is left alone.
        double pad = p.E2!.Value.Nominal, k = p.PadChamfer!.Value.Nominal;
        Assert.Equal((pad * pad) - (k * k / 2), m.Pin("57").ContactArea, 9);

        // Placed terminals take the step too, on whichever side they run out to.
        var placed = new FlatNoLead
        {
            Kind = "DFN", D = 2, E = 2, A = 0.75,
            Terminals = [new FlatNoLeadTerminal(PackageSide.Left, -0.8, 0.5, 0.4, 0.3), new FlatNoLeadTerminal(PackageSide.Top, 0.5, 0.8, 0.3, 0.4)],
            WettableFlankDepth = 0.1,
        };
        ComponentModel q = Checks.AssertClean(placed.Build());
        Assert.Equal(0.3 * 0.3, q.Pin("1").ContactArea, 9);
        Assert.Equal(-0.9, q.Pin("1").ContactBounds.Min.X, 9);
        Assert.Equal(0.9, q.Pin("2").ContactBounds.Max.Y, 9);
        Assert.Contains(q.Report.Dimensions, d => d.Name == "wettable flank height" && Math.Abs(d.Used - 0.1) < 1e-12);

        static bool Near(Vec2 a, Vec2 b) => Math.Abs(a.X - b.X) < 1e-9 && Math.Abs(a.Y - b.Y) < 1e-9;
    }

    [Fact]
    public void Wettable_flanks_and_corner_chamfers_that_cannot_be_made_are_refused()
    {
        FlatNoLead qfn = FlatNoLead.Qfn(24, 4, 0.5);
        Assert.Throws<ArgumentException>(() => (qfn with { WettableFlankDepth = 0.1, PullBack = 0.05 }).Build());
        Assert.Throws<ArgumentException>(() => (qfn with { WettableFlankDepth = 0.1, WettableFlankHeight = 0.2 }).Build());
        Assert.Throws<ArgumentException>(() => (qfn with { WettableFlankDepth = 0.4 }).Build());
        Assert.Throws<ArgumentException>(() => (qfn with { WettableFlankHeight = 0.1 }).Build());
        Assert.Throws<ArgumentException>(() => (qfn with { CornerChamfer = 0.25 }).Build());
        Assert.Throws<ArgumentException>(() => (qfn with { CornerChamfer = 0.1, RoundedTerminals = true }).Build());
        var placed = new FlatNoLead
        {
            D = 2, E = 2, A = 0.75, CornerChamfer = 0.1,
            Terminals = [new FlatNoLeadTerminal(PackageSide.Left, -0.8, 0.5, 0.4, 0.3)],
        };
        Assert.Throws<ArgumentException>(() => placed.Build());

        // A row of one has both inner corners chamfered.
        var single = new FlatNoLead { E = 2, D = 2, A = 0.75, ND = 1, Pitch = 0.5, LeadWidth = 0.4, L = 0.4, CornerChamfer = 0.1 };
        Assert.All(Checks.AssertClean(single.Build()).Terminals, t => Assert.Equal((0.4 * 0.4) - 0.01, t.ContactArea, 9));
    }

    [Theory]
    [InlineData(0, 0, "A1")]
    [InlineData(7, 3, "H4")]
    [InlineData(8, 0, "J1")]
    [InlineData(19, 1, "Y2")]
    [InlineData(20, 0, "AA1")]
    [InlineData(41, 9, "BB10")]
    [InlineData(40, 0, "BA1")]
    public void Grid_names_skip_the_letters_jedec_leaves_out(int row, int column, string name) => Assert.Equal(name, Lga.GridName(row, column));

    [Fact]
    public void Grid_lgas_name_their_lands_like_a_bga()
    {
        var p = new Lga { D = 5, E = 5, A = 0.9, Pitch = 0.8, Rows = 6, Columns = 6, LandSize = 0.4, Omit = ["A1"], SubstrateThickness = 0.3 };
        ComponentModel m = Checks.AssertClean(p.Build());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("LGA-35", m.Part.Name);
        Assert.Equal(35, m.Terminals.Count);
        Checks.AssertPinAt(m, "A2", -1.2, 2.0, 1e-9);
        Checks.AssertPinAt(m, "F6", 2.0, -2.0, 1e-9);
        Assert.Equal(Math.PI * 0.04, m.Pin("C3").ContactArea, 0.01 * Math.PI * 0.04); // a polygonised circle
        Assert.Equal(Palette.Default.Substrate, m.Body("substrate").Appearance);
        Assert.Equal(0.32, m.Body("cap").Bounds.Min.Z, 12);
    }

    [Fact]
    public void Ringed_grids_leave_the_middle_empty()
    {
        var p = new Lga { D = 6, E = 6, A = 1.0, Pitch = 0.5, Rows = 10, Columns = 10, Rings = 2, RoundLands = false, LandSize = 0.25 };
        ComponentModel m = Checks.AssertClean(p.Build(), export: false);
        Assert.Equal(100 - 36, m.Terminals.Count);
        Assert.DoesNotContain(m.Terminals, t => t.Name == "E5");
        Assert.Contains(m.Terminals, t => t.Name == "B5");
        Assert.Equal(0.0625, m.Pin("A1").ContactArea, 9);
    }

    [Fact]
    public void Perimeter_lgas_are_qfns_whose_lands_stop_short_of_the_edge()
    {
        var p = new Lga { D = 3, E = 3, A = 1.0, Pitch = 0.5, ND = 4, NE = 4, LeadWidth = 0.25, L = 0.35, D2 = 1.2, E2 = 1.2 };
        ComponentModel m = Checks.AssertClean(p.Build());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("LGA-16", m.Part.Name);
        Assert.Equal(17, m.Terminals.Count);
        Assert.Equal(-1.4, m.Pin("1").ContactBounds.Min.X, 9);
        Checks.AssertPinAt(m, "1", null, 0.75, 1e-9);
        Assert.Equal(1.44, m.Pin("17").ContactArea, 9);

        // Lands on two sides only (Skyworks MCM-6 2.3 × 1.7): the pad clears them across X and is
        // bounded only by the body along Y, where there are none.
        var sides = new Lga { E = 2.3, D = 1.7, A = 0.8, Pitch = 0.5, ND = 3, NE = 0, LeadWidth = 0.25, L = 0.35, E2 = 1.08, D2 = 1.4 };
        Assert.Equal(1.08 * 1.4, Checks.AssertClean(sides.Build(), export: false).Pin("7").ContactArea, 9);
        Assert.Throws<ArgumentException>(() => (sides with { E2 = 1.4 }).Build());              // into the side lands
        Assert.Throws<ArgumentException>(() => (sides with { D2 = 1.7 }).Build());              // off the body
        var ends = sides with { E = 1.7, D = 2.3, ND = 0, NE = 3, E2 = 1.4, D2 = 1.08 };
        Assert.Equal(7, Checks.AssertClean(ends.Build(), export: false).Terminals.Count);
        Assert.Throws<ArgumentException>(() => (ends with { D2 = 1.4 }).Build());
    }

    [Fact]
    public void Explicit_lands_go_where_they_are_put()
    {
        var p = new Lga
        {
            D = 2.5, E = 2.0, A = 0.8,
            Lands = [new("1", -0.6, 0.8, 0.3, 0.5), new("2", 0.6, 0.8, 0.3, 0.5), new("GND", 0, -0.5, 0.8, 0.8, Round: true)],
        };
        ComponentModel m = Checks.AssertClean(p.Build());
        Checks.AssertPinAt(m, "GND", 0, -0.5, 1e-9);
        Assert.Equal(Math.PI * 0.16, m.Pin("GND").ContactArea, 0.01 * Math.PI * 0.16); // a polygonised circle
        Assert.Throws<ArgumentException>(() => (p with { Lands = [new("1", 0.95, 0, 0.3, 0.3)] }).Build());
    }

    [Fact]
    public void Exposed_metal_can_be_set_into_the_top()
    {
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.TopCooledDfn());
        Checks.AssertFillsEnvelope(m);
        double a = m.Envelope.Bounds.Max.Z;
        Box3 clip = m.Body("top pad").Bounds;
        Assert.Equal(a, clip.Max.Z, 12);
        Assert.Equal(a - Math.Min(0.1, a / 4), clip.Min.Z, 12);
        Assert.Equal(3.8, clip.Size.X, 9);
        Assert.Equal(0.2 + 2.1, clip.Max.Y, 9);
        Assert.DoesNotContain(m.Terminals, t => t.Body == "top pad");

        // A hair proud: the envelope grows by it. Two pads are numbered.
        FlatNoLead p = FlatNoLead.Dfn(8, 5.0, 6.0, 0.95) with { Pin1 = Pin1Mark.None, TopPads = [new TopPad(-1, 0, 1.5, 3), new TopPad(1, 0, 1.5, 3)], TopPadProtrusion = 0.02 };
        ComponentModel proud = Checks.AssertClean(p.Build(), export: false);
        Checks.AssertFillsEnvelope(proud);
        Assert.Equal(a + 0.02, proud.Body("top pad 2").Bounds.Max.Z, 12);

        Assert.Throws<ArgumentException>(() => (p with { TopPads = [new TopPad(0, 0, 6.2, 1)] }).Build());                             // off the top
        Assert.Throws<ArgumentException>(() => (p with { TopPads = [new TopPad(0, 0, 2, 2), new TopPad(0.5, 0, 2, 2)] }).Build());       // overlapping
        Assert.Throws<ArgumentException>(() => (p with { TopPads = [new TopPad(0, 0, 2, 2) { CornerRadius = 1 }] }).Build());
        Assert.Throws<ArgumentException>(() => (p with { TopPadThickness = 0.5 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { TopPads = null }).Build());                                                   // a protrusion with no pads
    }
    /// <summary>The X and Y ranges of the face cut by <paramref name="feature"/> on <paramref name="body"/>.</summary>
    private static (double X0, double X1, double Y0, double Y1) FaceRange(ComponentModel m, string body, string feature)
    {
        Face f = Assert.Single(m.Body(body).Faces, x => x.Lineage?.Feature == feature);
        Vec3[] ps = [.. f.OuterLoop.Coedges.Select(c => c.StartVertex.Point)];
        return (ps.Min(p => p.X), ps.Max(p => p.X), ps.Min(p => p.Y), ps.Max(p => p.Y));
    }

    [Fact]
    public void A_two_terminal_dfn_can_be_marked_with_a_band_over_pin_1()
    {
        // 1.0 × 0.6 with a terminal at each end: the band runs across the top at pin 1's (left)
        // end, 0.15 wide, 0.05 in from the end.
        var p = new FlatNoLead { Kind = "DFN", E = 1.0, D = 0.6, A = 0.4, ND = 1, Pitch = 0.5, LeadWidth = 0.4, L = 0.3, Pin1 = Pin1Mark.Band };
        ComponentModel m = Checks.AssertClean(p.Build(), export: false);
        (double x0, double x1, double y0, double y1) = FaceRange(m, "body", "pin-1 band");
        Assert.Equal(-0.45, x0, 9);
        Assert.Equal(-0.30, x1, 9);
        Assert.Equal(-0.3, y0, 9);
        Assert.Equal(0.3, y1, 9);
        Assert.Equal(Palette.Default.Marking, Assert.Single(m.Body("body").Faces, f => f.Lineage?.Feature == "pin-1 band").Appearance);
        Assert.DoesNotContain(m.Body("body").Faces, f => f.Lineage?.Feature == "pin1dot");

        // With placed terminals the band is over whichever end pin 1's terminal leaves by.
        var placed = new FlatNoLead
        {
            Kind = "DFN", E = 1.0, D = 1.6, A = 0.4, Pin1 = Pin1Mark.Band,
            Terminals = [new FlatNoLeadTerminal(PackageSide.Top, 0, 0.6, 0.6, 0.4), new FlatNoLeadTerminal(PackageSide.Bottom, 0, -0.6, 0.6, 0.4)],
        };
        m = Checks.AssertClean(placed.Build(), export: false);
        (x0, x1, y0, y1) = FaceRange(m, "body", "pin-1 band");
        Assert.Equal(-0.5, x0, 9);
        Assert.Equal(0.5, x1, 9);
        Assert.Equal(0.8 - 0.08 - 0.24, y0, 9);
        Assert.Equal(0.8 - 0.08, y1, 9);

        // An explicit width; a width with no band, a band past the middle, or a top pad over it, is rejected.
        m = Checks.AssertClean((p with { Pin1BandWidth = 0.2 }).Build(), export: false);
        Assert.Equal(-0.25, FaceRange(m, "body", "pin-1 band").X1, 9);
        Assert.Throws<ArgumentException>(() => (p with { Pin1 = Pin1Mark.Dot, Pin1BandWidth = 0.2 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Pin1BandWidth = 0.5 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { TopPads = [new TopPad(-0.3, 0, 0.2, 0.3)] }).Build());

        // Templates that cannot draw a band reject it.
        var lga = new Lga { E = 2, D = 2, A = 0.8, Lands = [new LgaLand("1", 0, 0, 0.5, 0.5)] };
        lga.Build();
        Assert.Contains("band", Assert.Throws<ArgumentException>(() => (lga with { Pin1 = Pin1Mark.Band }).Build()).Message);
    }
    [Fact]
    public void Dfn_terminals_can_climb_the_end_faces_and_the_band_sit_at_the_end()
    {
        // A CDBU0240-style chip diode: 0.05 plating terminals 0.35 under the body, climbing 0.30
        // up each end face; the band right at pin 1's end.
        var p = new FlatNoLead
        {
            Kind = "DFN", E = 1.0, D = 0.6, A = 0.4, A3 = 0.05, ND = 1, Pitch = 0.5, LeadWidth = 0.5, L = 0.35,
            TerminalRise = 0.30, Pin1 = Pin1Mark.Band, Pin1BandOffset = 0,
        };
        ComponentModel m = Checks.AssertClean(p.Build());
        Checks.AssertFillsEnvelope(m);
        Box3 pin1 = m.Body("pin1").Bounds;
        Assert.Equal(-0.5, pin1.Min.X, 9);
        Assert.Equal(0.30, pin1.Max.Z, 9);
        Assert.Equal((0.35 * 0.5 * 0.05) + (0.03 * 0.5 * (0.30 - 0.05)), m.Body("pin1").MassProperties.Volume, 12);
        Assert.Equal(m.Body("pin1").MassProperties.Volume, m.Body("pin2").MassProperties.Volume, 12);
        Assert.Equal(0.35 * 0.5, m.Pin("1").ContactArea, 9);
        Assert.Contains(m.Body("pin2").Faces, f => f.Surface is PlaneGeom pl && Math.Abs(pl.Frame.Z.X) > 0.999 && Math.Abs(pl.Frame.Origin.X - 0.47) < 1e-9);

        (double x0, double x1, _, _) = FaceRange(m, "body", "pin-1 band");
        Assert.Equal(-0.5, x0, 9);
        Assert.Equal(-0.35, x1, 9);

        // Placed terminals climb the face they exit by.
        var placed = new FlatNoLead
        {
            Kind = "DFN", E = 0.6, D = 1.0, A = 0.4, A3 = 0.05, TerminalRise = 0.25, TerminalRiseThickness = 0.04,
            Terminals = [new FlatNoLeadTerminal(PackageSide.Top, 0, 0.325, 0.5, 0.35), new FlatNoLeadTerminal(PackageSide.Bottom, 0, -0.325, 0.5, 0.35)],
        };
        m = Checks.AssertClean(placed.Build(), export: false);
        Assert.Equal(0.25, m.Body("pin1").Bounds.Max.Z, 9);
        Assert.Equal((0.35 * 0.5 * 0.05) + (0.04 * 0.5 * 0.20), m.Body("pin1").MassProperties.Volume, 12);

        Assert.Throws<ArgumentException>(() => (p with { TerminalRise = 0.40 }).Build());              // to the top
        Assert.Throws<ArgumentException>(() => (p with { TerminalRise = 0.05 }).Build());              // no higher than A3
        Assert.Throws<ArgumentException>(() => (p with { WettableFlankDepth = 0.1 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { TerminalRiseThickness = 0.35 }).Build());     // as thick as the terminal is long
        Assert.Throws<ArgumentException>(() => (p with { TerminalRise = null, TerminalRiseThickness = 0.03 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { TerminalRise = null, TerminalRiseWidth = 0.2 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Pin1BandOffset = -0.01 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Pin1BandOffset = 0.40 }).Build());            // past the middle
        Assert.Throws<ArgumentException>(() => (p with { Pin1 = Pin1Mark.Dot }).Build());              // an offset with no band
    }

    [Fact]
    public void A_pulled_back_dfn_terminal_can_reach_the_end_by_a_narrow_strip_and_climb_it()
    {
        // A PMEG4020EPK-style DFN: terminals 0.3 long stop 0.05 short of each end; a strip 0.25
        // wide, A3 thick, joins each to the end, and the plating climbs the end face as wide.
        var p = new FlatNoLead
        {
            Kind = "DFN", E = 1.0, D = 0.6, A = 0.4, A3 = 0.05, ND = 1, Pitch = 0.5, LeadWidth = 0.5, L = 0.3,
            PullBack = 0.05, TerminalRise = 0.30, TerminalRiseWidth = 0.25,
        };
        ComponentModel m = Checks.AssertClean(p.Build());
        Checks.AssertFillsEnvelope(m);
        Box3 pin1 = m.Body("pin1").Bounds;
        Assert.Equal(-0.5, pin1.Min.X, 9);
        Assert.Equal(0.5, pin1.Size.Y, 9);
        Assert.Equal(0.30, pin1.Max.Z, 9);

        // At the end face, only the strip's width reaches it.
        double[] ys = [.. m.Body("pin1").Faces
            .Where(f => f.Surface is PlaneGeom pl && Math.Abs(pl.Frame.Z.X) > 0.999 && Math.Abs(pl.Frame.Origin.X + 0.5) < 1e-9)
            .SelectMany(f => f.OuterLoop.Coedges.Select(c => c.StartVertex.Point.Y))];
        Assert.Equal(-0.125, ys.Min(), 9);
        Assert.Equal(0.125, ys.Max(), 9);

        // The pad, the strip across the pull-back, and the plating above the strip.
        double pad = 0.3 * 0.5 * 0.05, strip = 0.05 * 0.25 * 0.05, plating = 0.03 * 0.25 * (0.30 - 0.05);
        Assert.Equal(pad + strip + plating, m.Body("pin1").MassProperties.Volume, 12);
        Assert.Equal(m.Body("pin1").MassProperties.Volume, m.Body("pin2").MassProperties.Volume, 12);

        // The strip is bare lead frame on the underside, so it seats with the pad.
        Assert.Equal((0.3 * 0.5) + (0.05 * 0.25), m.Pin("1").ContactArea, 9);

        // Without a width the strip is the terminal's own width; a narrow rise works flush too.
        m = Checks.AssertClean((p with { TerminalRiseWidth = null }).Build(), export: false);
        Assert.Equal(pad + (0.05 * 0.5 * 0.05) + (0.03 * 0.5 * (0.30 - 0.05)), m.Body("pin1").MassProperties.Volume, 12);
        m = Checks.AssertClean((p with { PullBack = 0, L = 0.35 }).Build(), export: false);
        Assert.Equal((0.35 * 0.5 * 0.05) + (0.03 * 0.25 * (0.30 - 0.05)), m.Body("pin1").MassProperties.Volume, 12);

        Assert.Throws<ArgumentException>(() => (p with { TerminalRiseWidth = 0.6 }).Build());   // wider than the terminal
        Assert.Throws<ArgumentException>(() => (p with { TerminalRiseWidth = 0 }).Build());
    }

    [Fact]
    public void A_pqfn_with_no_edge_terminals_has_its_pads_as_the_pins()
    {
        // An EPC-style PQFN: three bars across the body, each necked down to both long edges.
        static FlatNoLeadPad Bar(double x) => new(x, 0, 0.5, 1.6)
        {
            Tabs = [new FlatNoLeadTab(x, 0.9, 0.3, 0.2), new FlatNoLeadTab(x, -0.9, 0.3, 0.2)],
        };
        var p = new FlatNoLead { Kind = "PQFN", E = 3.0, D = 2.0, A = 0.6, Terminals = [], Pads = [Bar(-1), Bar(0), Bar(1)] };
        ComponentModel m = Checks.AssertClean(p.Build());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("PQFN-3", m.Part.Name);
        Assert.Equal(["1", "2", "3"], m.Terminals.Select(t => t.Name));
        Assert.All(m.Terminals, t => Assert.Equal("pad", t.Function));
        Assert.Equal((0.5 * 1.6) + (2 * 0.3 * 0.2), m.Pin("1").ContactArea, 9);
        Assert.Equal(-1.0, m.Pin("1").ContactBounds.Min.Y, 9);
        Assert.Equal(1.0, m.Pin("3").ContactBounds.Max.Y, 9);
        Assert.Contains(m.Body("body").Faces, f => f.Lineage?.Feature == "pin1dot");

        Assert.Throws<ArgumentException>(() => (p with { Pads = null }).Build());                          // nothing to be the pins
        Assert.Throws<ArgumentException>(() => (p with { TerminalRise = 0.3 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { ND = 2 }).Build());
    }

    [Fact]
    public void A_lid_on_a_chamfered_body_is_chamfered_to_clear_it()
    {
        // 3 × 3, chamfered 0.3; the lid 2.70 at its top, drafted 10° over 0.58, so its foot is
        // 1.4523 from the centre, 0.0477 in from the base's sides. Its chamfer is the base's offset
        // in by that inset: 0.3 − 0.0477 × (2 − √2).
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.ChamferedLidQfn());
        Checks.AssertFillsEnvelope(m);
        double grow = 0.58 * Math.Tan(10 * Math.PI / 180), inset = 1.5 - (1.35 + grow);
        UsedDimension used = Assert.Single(m.Report.Dimensions, u => u.Name == "lid chamfer");
        Assert.Equal(0.3 - (inset * (2 - Math.Sqrt(2))), used.Used, 9);

        // Four diagonal faces on the lid, above the base's top (0.52): its corners are cut.
        Assert.Equal(4, m.Body("body").Faces.Count(f => f.Surface is PlaneGeom p && Math.Abs(Math.Abs(p.Frame.Z.X) - Math.Abs(p.Frame.Z.Y)) < 1e-6 && Math.Abs(p.Frame.Z.X) > 0.4
            && f.Loops.SelectMany(l => l.Coedges).All(c => c.Edge.Start.Point.Z >= 0.52 - 1e-9)));

        // Too small a lid chamfer, a lid chamfer with no lid, or a band across the chamfered lid.
        FlatNoLead p = FlatNoLead.Qfn(12, 3.0, 0.5, pad: 1.5) with { A = 1.10, BaseHeight = 0.52, LidD = 2.70, LidE = 2.70, BodyChamfer = 0.3 };
        Assert.Throws<ArgumentException>(() => (p with { LidChamfer = 0.1 }).Build());
        Assert.Throws<ArgumentException>(() => (FlatNoLead.Qfn(12, 3.0, 0.5) with { LidChamfer = 0.2 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { BodyChamfer = null, LidChamfer = 0.05 }).Build());   // worn away by the draft
        Assert.Throws<ArgumentException>(() => (p with { Pin1 = Pin1Mark.Band }).Build());

        // A lid chamfer is allowed on a square base too.
        Checks.AssertClean((p with { BodyChamfer = null, LidChamfer = 0.2 }).Build(), export: false);
    }

    [Fact]
    public void A_pin_1_band_with_no_edge_terminals_goes_at_pad_1s_end()
    {
        static FlatNoLeadPad Bar(double x, double y = 0) => new(x, y, 0.5, 1.0);
        static (double Min, double Max) BandX(ComponentModel m)
        {
            Vec3[] corners = [.. m.Body("body").Faces.Where(f => f.Lineage?.Feature == "pin-1 band" && f.Appearance == Palette.Default.Marking)
                .SelectMany(f => f.Loops.SelectMany(l => l.Coedges).Select(c => c.Edge.Start.Point))];
            Assert.NotEmpty(corners);
            return (corners.Min(p => p.X), corners.Max(p => p.X));
        }

        // Pad 1 at −X: the band across the −X end of the 3.0 top, 0.45 wide, 0.1 in from the end.
        var p = new FlatNoLead { Kind = "PQFN", E = 3.0, D = 2.0, A = 0.6, Terminals = [], Pads = [Bar(-1), Bar(1)], Pin1 = Pin1Mark.Band };
        ComponentModel m = Checks.AssertClean(p.Build());
        (double min, double max) = BandX(m);
        Assert.True(min < -1.0 && max < 0, $"band {min}..{max}");

        // Pad 1 at +X: the +X end.
        (min, max) = BandX(Checks.AssertClean((p with { Pads = [Bar(1), Bar(-1)] }).Build(), export: false));
        Assert.True(min > 0 && max > 1.0, $"band {min}..{max}");

        // Pad 1 off centre in Y further than in X, for its half-size: the +Y end, across X.
        (min, max) = BandX(Checks.AssertClean((p with { E = 2.0, D = 3.0, Pads = [Bar(0, 0.8), Bar(0, -0.8)] }).Build(), export: false));
        Assert.True(min < -0.9 && max > 0.9, $"band {min}..{max}");
    }

    /// <summary>The centre of the pin-1 dot's outline on <paramref name="body"/>.</summary>
    internal static Vec2 DotCentre(Solid body)
    {
        // The dot's outline is the only circle on the top (it may be split into arcs).
        Vec3[] origins = [.. body.Edges.Select(e => e.Curve).OfType<CircleGeom>()
            .Where(c => Math.Abs(c.Frame.Origin.Z - body.Bounds.Max.Z) < 1e-9).Select(c => c.Frame.Origin)];
        Assert.NotEmpty(origins);
        Assert.All(origins, o => Assert.True(o.ApproximatelyEquals(origins[0], 1e-9)));
        return new Vec2(origins[0].X, origins[0].Y);
    }

    [Fact]
    public void The_pin_1_mark_can_be_placed_anywhere_on_the_top()
    {
        // LGA: in the middle of the left side, 0.28 in (the default dot 0.24 across, 0.16 from the edge).
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.MidSideMarkLga());
        Assert.True(DotCentre(m.Body("body")).ApproximatelyEquals(new Vec2(-1.7, 0), 1e-9));
        var lga = new Lga { E = 4.0, D = 2.0, A = 0.9, Lands = [new LgaLand("1", -1.4, 0.6, 0.5, 0.5)] };
        Assert.True(DotCentre(lga.Build().Body("body")).ApproximatelyEquals(new Vec2(-1.72, 0.72), 1e-9));   // the corner, unset
        Assert.True(DotCentre((lga with { Pin1At = new Vec2(-1.72, 0.72) }).Build().Body("body")).ApproximatelyEquals(new Vec2(-1.72, 0.72), 1e-9));
        Assert.True(DotCentre((lga with { Pin1At = new Vec2(1.72, -0.72) }).Build().Body("body")).ApproximatelyEquals(new Vec2(1.72, -0.72), 1e-9));
        Assert.Throws<ArgumentException>(() => (lga with { Pin1At = new Vec2(-1.8, 0) }).Build());                 // nearer the edge than the corner mark
        Assert.Throws<ArgumentException>(() => (lga with { Pin1At = new Vec2(0, 0.8) }).Build());
        Assert.Throws<ArgumentException>(() => (lga with { Pin1 = Pin1Mark.None, Pin1At = new Vec2(0, 0) }).Build());
        Assert.Equal(lga.Build().ToStep().ToText(), (lga with { Pin1At = null }).Build().ToStep().ToText());

        // Flat no-lead: anywhere on the top's flat, clear of top pads; not with a band.
        FlatNoLead qfn = FlatNoLead.Qfn(16, 3.0, 0.5);
        Assert.True(DotCentre(Checks.AssertClean((qfn with { Pin1At = new Vec2(0, 1.0) }).Build(), export: false).Body("body")).ApproximatelyEquals(new Vec2(0, 1.0), 1e-9));
        Assert.Throws<ArgumentException>(() => (qfn with { Pin1At = new Vec2(0, 1.5) }).Build());
        Assert.Throws<ArgumentException>(() => (qfn with { Pin1 = Pin1Mark.Band, Pin1At = new Vec2(0, 1.0) }).Build());
        Assert.Throws<ArgumentException>(() => (qfn with { Pin1At = new Vec2(0, 0), TopPads = [new TopPad(0, 0, 1.0, 1.0)] }).Build());

        // Dual-row: on the flat inside the drafted sides and the round.
        Soic so = Soic.Narrow(8);
        Assert.True(DotCentre(Checks.AssertClean((so with { Pin1At = new Vec2(-1.0, 0) }).Build(), export: false).Body("body")).ApproximatelyEquals(new Vec2(-1.0, 0), 1e-9));
        Assert.Throws<ArgumentException>(() => (so with { Pin1At = new Vec2(-1.9, 0) }).Build());
        Assert.Throws<ArgumentException>(() => (so with { Pin1 = Pin1Mark.Band, Pin1At = new Vec2(0, 0) }).Build());
        Assert.Equal(so.Build().ToStep().ToText(), (so with { Pin1At = null }).Build().ToStep().ToText());
    }

    [Fact]
    public void A_punched_body_has_its_corners_chamfered()
    {
        // Four corner prisms, 0.3 along each side, from the standoff to the top, come off the body.
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.PunchedVqfn20());
        Checks.AssertFillsEnvelope(m);
        FlatNoLead plain = FlatNoLead.Qfn(20, 4.0, 0.5) with { Kind = "VQFN" };
        ComponentModel square = plain.Build();
        double a = square.Body("body").Bounds.Max.Z, a1 = square.Body("body").Bounds.Min.Z;
        Assert.Equal(4 * (0.3 * 0.3 / 2) * (a - a1), square.Body("body").MassProperties.Volume - m.Body("body").MassProperties.Volume, 9);
        Assert.Equal(m.Terminals.Count, square.Terminals.Count);

        // Unset, nothing changes; a chamfer that reaches a terminal, a pad or the lid is rejected,
        // and so are a band and a placed mark on it.
        Assert.Equal(square.ToStep().ToText(), (plain with { BodyChamfer = null }).Build().ToStep().ToText());
        Assert.Throws<ArgumentException>(() => (plain with { BodyChamfer = 1.0 }).Build());
        Assert.Throws<ArgumentException>(() => (plain with { BodyChamfer = 0.3, Pin1 = Pin1Mark.Band }).Build());
        Assert.Throws<ArgumentException>(() => (plain with { BodyChamfer = 0.3, Pin1At = new Vec2(-1.55, 1.55) }).Build());
        Assert.Throws<ArgumentException>(() => (plain with { BodyChamfer = 0.3, BaseHeight = 0.4, LidD = 3.9, LidE = 3.9, LidDraft = 0, LidChamfer = 0.1 }).Build());

        // A large chamfer moves the default corner mark in along the diagonal.
        FlatNoLead big = FlatNoLead.Qfn(16, 5.0, 0.5) with { BodyChamfer = 1.0 };
        Vec2 at = NoLeadPackageTests.DotCentre(Checks.AssertClean(big.Build(), export: false).Body("body"));
        Vec2 corner = DotCentre(FlatNoLead.Qfn(16, 5.0, 0.5).Build().Body("body"));
        Assert.True(at.X > corner.X && at.Y < corner.Y && Math.Abs((at.X - corner.X) + (at.Y - corner.Y)) < 1e-9, $"{at} vs {corner}");
    }

    [Fact]
    public void A_lid_can_stand_flush_with_the_lead_frame()
    {
        // The base is only the lead frame's moulding (A3 = Ab = 0.2): the lid stands on it, and
        // the terminals' tops show beside the lid, flush with the base's top.
        FlatNoLead p = FlatNoLead.Dfn(8, 3.0, 3.0, 0.65) with { A = 0.85, A3 = 0.2, BaseHeight = 0.2, LidD = 2.7, LidE = 2.4, LidDraft = 8 };
        ComponentModel m = Checks.AssertClean(p.Build());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(0.2, m.Body("pin1").Bounds.Max.Z, 9);
        Assert.Contains(m.Body("body").Faces, f => f.Surface is PlaneGeom pl && Math.Abs(pl.Frame.Origin.Z - 0.2) < 1e-9);

        // A top round on such a base has nowhere to go; a base below the frame is still rejected.
        Assert.Throws<ArgumentException>(() => (p with { TopRound = 0.05 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { BaseHeight = 0.15 }).Build());
    }

    [Fact]
    public void A_lid_a_hair_too_large_is_fitted_to_the_base()
    {
        // Micron VFQFPN8 6 × 5: a 5.75 × 4.75 lid at 12°, 0.6 tall, grows 0.1275 a side, so its foot
        // would overhang by 0.0025 a side. Its top is taken in so the foot meets the base's edges.
        FlatNoLead p = new()
        {
            Kind = "VFQFPN", D = 6.0, E = 5.0, A = 1.0, A3 = 0.2, Pitch = 1.27, LeadWidth = 0.4, L = 0.6, ND = 4, NE = 0,
            BaseHeight = 0.4, LidD = 5.75, LidE = 4.75, LidDraft = 12,
        };
        ComponentModel m = Checks.AssertClean(p.Build());
        Checks.AssertFillsEnvelope(m);
        Box3 body = m.Body("body").Bounds;
        Assert.Equal(3.0, body.Max.Y, 9);
        Assert.Equal(2.5, body.Max.X, 9);

        // Further over than 0.01 a side is still rejected.
        Assert.Throws<ArgumentException>(() => (p with { BaseHeight = 0.3 }).Build());
    }

    [Fact]
    public void A_placed_terminal_can_have_a_rounded_inner_end()
    {
        // Pins 2 to 6 end in a half round of radius 0.15 (half their 0.3 width); pin 1 is square.
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.RoundedEndUdfn6());
        Checks.AssertFillsEnvelope(m);
        double square = 0.4 * 0.3 * 0.15, rounded = ((0.4 - 0.15) * 0.3 * 0.15) + (Math.PI * 0.15 * 0.15 / 2 * 0.15);
        Assert.Equal(square, m.Body("pin1").MassProperties.Volume, 9);
        foreach (string pin in new[] { "pin2", "pin3", "pin4", "pin5", "pin6" })
        {
            Assert.Equal(rounded, m.Body(pin).MassProperties.Volume, 9);
        }

        // Each end is at the body's edge and its round inward, whichever side it exits.
        Assert.Equal(-1.0, m.Body("pin2").Bounds.Min.X, 9);
        Assert.Equal(-0.6, m.Body("pin2").Bounds.Max.X, 9);
        FlatNoLead top = new() { D = 2.0, E = 2.0, A = 0.55, A3 = 0.15, Terminals = [new(PackageSide.Top, 0, 0.8, 0.3, 0.4) { RoundedEnd = true }, new(PackageSide.Bottom, 0, -0.8, 0.3, 0.4) { RoundedEnd = true }] };
        ComponentModel t = Checks.AssertClean(top.Build(), export: false);
        Assert.Equal(rounded, t.Body("pin1").MassProperties.Volume, 9);
        Assert.Equal(1.0, t.Body("pin1").Bounds.Max.Y, 9);
        Assert.Equal(-1.0, t.Body("pin2").Bounds.Min.Y, 9);

        // Rejected with Corners, or on a terminal no longer than half its width.
        Assert.Throws<ArgumentException>(() => (top with { Terminals = [new(PackageSide.Top, 0, 0.8, 0.3, 0.4) { RoundedEnd = true, Corners = [new LandCorner(PackageCorner.TopLeft, LandCornerShape.Chamfer, 0.05)] }] }).Build());
        Assert.Throws<ArgumentException>(() => (top with { Terminals = [new(PackageSide.Top, 0, 0.95, 0.4, 0.1) { RoundedEnd = true }] }).Build());
    }
}
