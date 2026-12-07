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
}
