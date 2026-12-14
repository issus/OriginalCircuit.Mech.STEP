using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public sealed class ChipDiodeTests
{
    private static readonly ChipDiode Castellated0805 = new()
    {
        L = Dim.Range(1.90, 2.10, 2.00),
        W = Dim.Range(1.15, 1.35, 1.25),
        A = Dim.Range(0.90, 1.10, 1.00),
        TerminalLength = 0.40,
        TopTerminalLength = 0.35,
        NotchDiameter = 0.30,
    };

    /// <summary>The X range of the face cut by <paramref name="feature"/> on <paramref name="body"/>.</summary>
    private static (double Min, double Max) XRange(ComponentModel m, string body, string feature)
    {
        Face f = Assert.Single(m.Body(body).Faces, x => x.Lineage?.Feature == feature);
        double[] xs = [.. f.OuterLoop.Coedges.Select(c => c.StartVertex.Point.X)];
        return (xs.Min(), xs.Max());
    }

    [Fact]
    public void A_chip_diode_is_a_black_block_with_wrapped_ends_and_a_cathode_band_at_pin_1()
    {
        ComponentModel m = Checks.AssertClean(Castellated0805.Build());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("DIOC2012X100", m.Part.Name);
        Assert.Equal(["body", "pin1", "pin2"], m.Part.Bodies.Select(b => b.Name));
        Assert.Equal(Palette.Default.Epoxy, m.Body("body").Appearance);
        Assert.Equal("K", m.Pin("1").Function);
        Assert.Equal("A", m.Pin("2").Function);
        Assert.True(m.Pin("1").Position.X < 0);

        // Each termination wraps the full height, 0.40 under and 0.35 on top, castellated.
        Assert.Equal(1.0, m.Body("pin1").Bounds.Max.Z, 12);
        Assert.Equal((0.40 * 1.25) - (Math.PI * 0.15 * 0.15 / 2), m.Pin("1").ContactArea, 3);
        Assert.Contains(m.Body("pin1").Faces, f => f.Surface is CylinderGeom);

        // Body and terminations fill the block, less the castellations' cores.
        double cores = 2 * Math.PI * 0.15 * 0.15 / 2 * 1.0;
        Assert.Equal((2.00 * 1.25 * 1.00) - cores, m.Part.Bodies.Sum(b => b.Solid.MassProperties.Volume), 9);

        // The band, 15 % of L, starts 0.05 inside the cathode's top termination.
        (double min, double max) = XRange(m, "body", "cathode band");
        Assert.Equal(-1.0 + 0.35 + 0.05, min, 9);
        Assert.Equal(-1.0 + 0.35 + 0.05 + 0.30, max, 9);
        Assert.Equal(Palette.Default.Band, Assert.Single(m.Body("body").Faces, f => f.Lineage?.Feature == "cathode band").Appearance);
        Assert.DoesNotContain(m.Body("body").Faces, f => f.Lineage?.Feature == "mark");
    }

    [Fact]
    public void Anode_first_turns_the_diode_end_for_end()
    {
        ComponentModel m = Checks.AssertClean((Castellated0805 with { AnodeFirst = true }).Build(), export: false);
        Assert.Equal("A", m.Pin("1").Function);
        Assert.Equal("K", m.Pin("2").Function);
        Assert.True(m.Pin("1").Position.X < 0);
        (double min, double max) = XRange(m, "body", "cathode band");
        Assert.Equal(1.0 - 0.35 - 0.05 - 0.30, min, 9);
        Assert.Equal(1.0 - 0.35 - 0.05, max, 9);
    }

    [Fact]
    public void A_chip_diode_can_sit_on_underside_pads_with_a_bottom_mark()
    {
        var p = new ChipDiode { L = 0.60, W = 0.30, A = 0.30, WrapRound = false, TerminalLength = 0.15, BandWidth = 0.08, BottomMark = ChipLedBottomMark.Bar };
        ComponentModel m = Checks.AssertClean(p.Build(), export: false);
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("DIOC0603X30", m.Part.Name);

        // Pads set into the underside, the coat thick (0.03), and nothing on the ends.
        Assert.Equal(0.03, m.Body("pin1").Bounds.Max.Z, 12);
        Assert.Equal(0.15 * 0.30, m.Pin("1").ContactArea, 9);
        Assert.Equal(0.60 * 0.30 * 0.30, m.Part.Bodies.Sum(b => b.Solid.MassProperties.Volume), 12);

        // Without top terminations, the band starts 0.05 in from the cathode's end.
        (double min, double max) = XRange(m, "body", "cathode band");
        Assert.Equal(-0.30 + 0.05, min, 9);
        Assert.Equal(-0.30 + 0.05 + 0.08, max, 9);
        Assert.Equal(Palette.Default.CathodeMark, Assert.Single(m.Body("body").Faces, f => f.Lineage?.Feature == "mark").Appearance);
    }

    [Fact]
    public void A_band_width_of_0_leaves_the_top_plain()
    {
        ComponentModel m = Checks.AssertClean((Castellated0805 with { BandWidth = 0, NotchDiameter = 0 }).Build(), export: false);
        Assert.DoesNotContain(m.Body("body").Faces, f => f.Lineage?.Feature == "cathode band");
        Assert.DoesNotContain(m.Body("pin1").Faces, f => f.Surface is CylinderGeom);
        Assert.Equal(2.00 * 1.25 * 1.00, m.Part.Bodies.Sum(b => b.Solid.MassProperties.Volume), 9);
    }

    [Fact]
    public void A_chip_diode_rejects_parts_that_do_not_fit()
    {
        Castellated0805.Build();
        Assert.Throws<ArgumentException>(() => (Castellated0805 with { TerminalLength = 0.96 }).Build());
        Assert.Throws<ArgumentException>(() => (Castellated0805 with { TopTerminalLength = 0.96 }).Build());
        Assert.Throws<ArgumentException>(() => (Castellated0805 with { CoatThickness = 0.34 }).Build());
        Assert.Throws<ArgumentException>(() => (Castellated0805 with { NotchDiameter = 0.60 }).Build());
        Assert.Throws<ArgumentException>(() => (Castellated0805 with { NotchDiameter = -0.1 }).Build());
        Assert.Throws<ArgumentException>(() => (Castellated0805 with { WrapRound = false }).Build());
        Assert.Throws<ArgumentException>(() => (Castellated0805 with { BandWidth = 1.30 }).Build());
        Assert.Throws<ArgumentException>(() => (Castellated0805 with { PinFunctions = ["K"] }).Build());
        Assert.Throws<ArgumentException>(() => (Castellated0805 with { BottomMark = ChipLedBottomMark.Bar, BottomMarkSize = 0.6 }).Build());
    }

    [Fact]
    public void A_chip_diode_can_have_narrower_terminations_and_a_set_band_offset()
    {
        // An SD0805-style part: 1.00 castellated terminations on a 1.30 body, the band 0.585 from the cathode's end.
        ChipDiode p = Castellated0805 with { W = 1.30, TerminalWidth = 1.00, BandOffset = 0.585 };
        ComponentModel m = Checks.AssertClean(p.Build());
        Checks.AssertFillsEnvelope(m);

        // Centred across the width, on the underside, the end and the top.
        Box3 pin = m.Body("pin1").Bounds;
        Assert.Equal(-0.5, pin.Min.Y, 9);
        Assert.Equal(0.5, pin.Max.Y, 9);
        Assert.Equal(1.0, pin.Max.Z, 9);
        Assert.Equal((0.40 * 1.00) - (Math.PI * 0.15 * 0.15 / 2), m.Pin("1").ContactArea, 3);
        double cores = 2 * Math.PI * 0.15 * 0.15 / 2 * 1.0;
        Assert.Equal((2.00 * 1.30 * 1.00) - cores, m.Part.Bodies.Sum(b => b.Solid.MassProperties.Volume), 9);

        (double min, double max) = XRange(m, "body", "cathode band");
        Assert.Equal(-1.0 + 0.585, min, 9);
        Assert.Equal(-1.0 + 0.585 + 0.30, max, 9);

        // Too wide or no width; a band over the cathode's top termination or past the middle.
        Assert.Throws<ArgumentException>(() => (p with { TerminalWidth = 1.31 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { TerminalWidth = 0 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { TerminalWidth = 0.40 }).Build());   // too narrow for the castellation
        Assert.Throws<ArgumentException>(() => (p with { BandOffset = 0.30 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { BandOffset = 0.75 }).Build());
    }
}
