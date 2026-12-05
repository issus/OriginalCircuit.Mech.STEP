using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public sealed class QuadFlatPackTests
{
    public static TheoryData<string, int, double, double> Sizes => new()
    {
        { "LQFP", 32, 7, 0.8 },
        { "LQFP", 48, 7, 0.5 },
        { "LQFP", 64, 10, 0.5 },
        { "TQFP", 44, 10, 0.8 },
        { "LQFP", 100, 14, 0.5 },
        { "TQFP", 64, 7, 0.4 },
    };

    [Theory]
    [MemberData(nameof(Sizes))]
    public void Quad_flat_packs_number_their_leads_round_the_body(string kind, int pins, double body, double pitch)
    {
        QuadFlatPack p = kind == "LQFP" ? QuadFlatPack.Lqfp(pins, body, pitch) : QuadFlatPack.Tqfp(pins, body, pitch);
        ComponentModel m = Checks.AssertClean(p.Build(), export: pins <= 48);
        Assert.Equal($"{kind}-{pins}", m.Part.Name);
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(pins, m.Terminals.Count);

        // Pin 1 at the top of the left side; then the bottom left-to-right, the right upwards, the
        // top right-to-left; every foot b wide, ending at the lead tip, all alike.
        int n = pins / 4;
        double end = (n - 1) * pitch / 2, tip = p.E.Nominal / 2, b = p.LeadWidth.Nominal;
        Checks.AssertPinAt(m, "1", null, end, 1e-6);
        Checks.AssertPinAt(m, $"{n + 1}", -end, null, 1e-6);
        Checks.AssertPinAt(m, $"{(2 * n) + 1}", null, -end, 1e-6);
        Checks.AssertPinAt(m, $"{pins}", -end, null, 1e-6);
        Assert.Equal(-tip, m.Pin("1").ContactBounds.Min.X, 9);
        Assert.Equal(tip, m.Pin($"{pins}").ContactBounds.Max.Y, 9);
        Assert.Equal(b, m.Pin("1").ContactBounds.Max.Y - m.Pin("1").ContactBounds.Min.Y, 9);
        Assert.All(m.Terminals, t => Assert.Equal(m.Pin("1").ContactArea, t.ContactArea, 6));

        // The leads come out of the body level, bend once clear, and meet JEDEC's L at the gauge plane.
        Checks.AssertGullWing(m, "1", p.E1.Nominal / 2, p.LeadThickness.Nominal, tip, p.L.Nominal);
        Checks.AssertGullWing(m, $"{(2 * n) + 1}", p.E1.Nominal / 2, p.LeadThickness.Nominal, tip, p.L.Nominal);

        Assert.Contains(m.Body("body").Faces, f => f.Lineage?.Feature == "pin1" && f.Surface is SphereGeom && f.Appearance == Palette.Default.Marking);
    }

    [Fact]
    public void Rectangular_quad_packs_use_their_own_lead_for_each_pair_of_sides()
    {
        // QFP-100 14 × 20 at 0.65: 30 leads on each long side, 20 on each short one.
        var p = new QuadFlatPack
        {
            ND = 30, NE = 20,
            D = 23.2, D1 = 20, E = 17.2, E1 = 14, A = 3.0, A1 = 0.25,
            Pitch = 0.65, LeadWidth = 0.30, LeadThickness = 0.15, L = 0.80,
        };
        ComponentModel m = Checks.AssertClean(p.Build(), export: false);
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("QFP-100", m.Part.Name);
        Checks.AssertPinAt(m, "31", -19 * 0.65 / 2, null, 1e-6);
        Assert.Equal(-11.6, m.Pin("31").ContactBounds.Min.Y, 9);
        Assert.Equal(11.6, m.Body("pin81").Bounds.Max.Y, 9);
    }

    [Fact]
    public void An_exposed_pad_is_a_terminal_flush_with_the_body_underside()
    {
        QuadFlatPack p = QuadFlatPack.Tqfp(48, 7, 0.5) with { D2 = 5.0, E2 = 5.0, IndexChamfer = 0.5 };
        ComponentModel m = Checks.AssertClean(p.Build());
        Assert.Equal("TQFP-48-EP", m.Part.Name);
        Terminal pad = m.Pin("49");
        Assert.Equal(25.0, pad.ContactArea, 9);
        Assert.Equal(0.10, m.Body("pad").Bounds.Min.Z, 12);
        Assert.Equal(m.Body("body").Bounds.Min.Z, m.Body("pad").Bounds.Min.Z, 12);

        // The chamfered pin-1 corner cuts across the top-left of the body.
        Assert.DoesNotContain(m.Body("body").Vertices, v => v.Point.X < -3.4 && v.Point.Y > 3.4);
    }

    [Fact]
    public void Quad_flat_packs_reject_leads_that_overrun_the_sides()
    {
        Assert.Throws<ArgumentException>(() => (QuadFlatPack.Lqfp(64, 7, 0.5)).Build());
        Assert.Throws<ArgumentOutOfRangeException>(() => QuadFlatPack.Lqfp(30, 7, 0.5));
    }
}
