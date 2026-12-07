using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public sealed class ChipLedTests
{
    /// <summary>The area a castellation of radius r takes out of a termination's band.</summary>
    private static double HalfDisc(double r) => Math.PI * r * r / 2;

    [Fact]
    public void Top_emitting_chip_leds_sit_on_their_terminations_with_the_cathode_on_the_left()
    {
        ComponentModel m = Checks.AssertClean(ChipLed.Standard("0603").Build());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("LEDC1608X80", m.Part.Name);
        Assert.Equal(["substrate", "lens", "pin1", "pin2"], m.Part.Bodies.Select(b => b.Name));
        Assert.Equal("K", m.Pin("1").Function);
        Assert.Equal("A", m.Pin("2").Function);

        // Each termination's underside: a band 0.35 along by the full 0.8, less the castellation
        // (the contact's arcs are drawn as polygons).
        Assert.True(m.Pin("1").Position.X < 0);
        Assert.Equal(-m.Pin("2").Position.X, m.Pin("1").Position.X, 9);
        Assert.Equal((0.35 * 0.8) - HalfDisc(0.15), m.Pin("1").ContactArea, 3);
        Assert.Equal(0.3, m.Body("pin1").Bounds.Max.Z, 12);

        // A clear lens on the 0.3 substrate, sawn flush with its sides, 1.1 long at its base.
        Box3 lens = m.Body("lens").Bounds;
        Assert.Equal(0.3, lens.Min.Z, 12);
        Assert.Equal(0.8, lens.Max.Z, 12);
        Assert.Equal(1.1, lens.Size.X, 12);
        Assert.Equal(0.8, lens.Size.Y, 12);
        Assert.Equal(Palette.Default.ClearLens, m.Body("lens").Appearance);

        // The cathode bar printed on the underside, on the cathode's side of the middle.
        Face bar = Assert.Single(m.Body("substrate").Faces, f => f.Lineage?.Feature == "mark");
        Assert.Equal(Palette.Default.CathodeMark, bar.Appearance);
    }

    [Fact]
    public void A_sharp_block_lens_is_a_trapezoid_carried_across_the_width()
    {
        ComponentModel m = Checks.AssertClean((ChipLed.Standard("0603") with { LensRound = 0 }).Build(), export: false);

        // 1.1 at the base, 1.0 at the top, 0.5 high, 0.8 across.
        Assert.Equal((1.1 + 1.0) / 2 * 0.5 * 0.8, m.Body("lens").MassProperties.Volume, 12);
    }

    [Fact]
    public void Reverse_mount_parts_hang_their_lens_through_the_board_and_seat_on_the_lens_face()
    {
        ChipLed p = ChipLed.Standard("0805") with { Mounting = ChipLedMounting.Reverse, TopTerminalLength = 0.5 };
        ComponentModel m = Checks.AssertClean(p.Build());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("LEDC2012X80-RV", m.Part.Name);

        // The substrate rests on the board, the lens below it.
        Assert.Equal(0, m.Body("substrate").Bounds.Min.Z, 12);
        Assert.Equal(0.3, m.Body("substrate").Bounds.Max.Z, 12);
        Assert.Equal(0, m.Body("lens").Bounds.Max.Z, 12);
        Assert.Equal(-0.5, m.Body("lens").Bounds.Min.Z, 12);
        Assert.Equal(-0.5, m.Envelope.Bounds.Min.Z, 12);

        // The terminations solder by their bands on the lens face: 0.5 along, not the 0.4 underneath.
        Assert.Equal((0.5 * 1.25) - HalfDisc(0.15), m.Pin("1").ContactArea, 3);
        Assert.True(m.Pin("1").Position.X < 0);
    }

    [Fact]
    public void Right_angle_parts_stand_on_an_edge_with_the_lens_to_the_front()
    {
        ChipLed p = ChipLed.Standard("1206") with { Mounting = ChipLedMounting.RightAngle, Lens = ChipLedLens.Dome };
        ComponentModel m = Checks.AssertClean(p.Build());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("LEDC3216X110-RA", m.Part.Name);

        // W stands up; the 1.1 built height runs front to back, the lens in front (−Y).
        Assert.Equal(1.6, m.Envelope.Height, 12);
        Assert.Equal(1.6, m.Body("substrate").Bounds.Max.Z, 12);
        Assert.Equal(0.55, m.Body("substrate").Bounds.Max.Y, 12);
        Assert.Equal(0.05, m.Body("substrate").Bounds.Min.Y, 12);
        Assert.Equal(-0.55, m.Body("lens").Bounds.Min.Y, 12);

        // Each termination touches the board along its edge: the plating's C-shaped section.
        const double c = 0.03, band = 0.5, t = 0.5;
        Assert.Equal(c * (band + band + t - (2 * c)), m.Pin("1").ContactArea, 12);
        Assert.True(m.Pin("1").Position.X < 0);

        // The dome: a circular segment 2.2 across and 0.6 high, carried 1.6 across.
        double chord = 2.2, rise = 0.6, r = ((chord * chord / 4) + (rise * rise)) / (2 * rise);
        double theta = 2 * Math.Asin(chord / 2 / r);
        Assert.Equal(r * r / 2 * (theta - Math.Sin(theta)) * 1.6, m.Body("lens").MassProperties.Volume, 9);
        Assert.Contains(m.Body("lens").Faces, f => f.Surface is CylinderGeom);
    }

    [Fact]
    public void A_cathode_tab_is_plating_and_widens_the_cathode_contact()
    {
        ChipLed p = ChipLed.Standard("0603") with { BottomMark = ChipLedBottomMark.Tab, BottomMarkSize = 0.2, NotchDiameter = 0 };
        ComponentModel m = Checks.AssertClean(p.Build());
        Assert.Equal(0.35 * 0.8, m.Pin("2").ContactArea, 12);
        Assert.Equal((0.35 * 0.8) + (0.2 * 0.2), m.Pin("1").ContactArea, 12);
        Assert.Equal(-0.45 + 0.2, m.Body("pin1").Bounds.Max.X, 12);
        Assert.DoesNotContain(m.Body("substrate").Faces, f => f.Lineage?.Feature == "mark");
    }

    [Fact]
    public void Anode_first_parts_turn_end_for_end()
    {
        ChipLed p = ChipLed.Standard("0603") with { AnodeFirst = true, BottomMark = ChipLedBottomMark.Tab, BottomMarkSize = 0.2, NotchDiameter = 0 };
        ComponentModel m = Checks.AssertClean(p.Build(), export: false);
        Assert.Equal("A", m.Pin("1").Function);
        Assert.Equal("K", m.Pin("2").Function);
        Assert.True(m.Pin("1").Position.X < 0);
        Assert.Equal((0.35 * 0.8) + (0.2 * 0.2), m.Pin("2").ContactArea, 12);   // the tab goes with the cathode
        Assert.Equal(0.45 - 0.2, m.Body("pin2").Bounds.Min.X, 12);
    }

    [Fact]
    public void A_lens_narrower_than_the_substrate_is_drafted_all_round()
    {
        ChipLed p = ChipLed.Standard("0805") with { LensWidth = 1.0, BottomMark = ChipLedBottomMark.Triangle, TopTerminalLength = 0.6 };
        ComponentModel m = Checks.AssertClean(p.Build());
        Assert.Equal(1.0, m.Body("lens").Bounds.Size.Y, 12);
        Assert.Equal(1.5, m.Body("lens").Bounds.Size.X, 12);
        Assert.DoesNotContain(m.Body("lens").Faces, f => f.Lineage?.Feature == "mark");
        Assert.Contains(m.Body("substrate").Faces, f => f.Lineage?.Feature == "mark");
    }

    /// <summary>A 1.0 square RGB part with a termination in each corner, castellated at the corner.</summary>
    private static ChipLed CornerRgb() => new()
    {
        L = 1.0,
        W = 1.0,
        A = 0.65,
        SubstrateThickness = 0.3,
        TerminalLength = 0.29,
        NotchDiameter = 0.2,
        LensLength = 1.0,
        LensTopLength = 1.0,
        LensRound = 0,
        BottomMark = ChipLedBottomMark.None,
        Terminals =
        [
            new(PackageSide.Right, 0.355, 0.29) { Castellation = ChipLedCastellation.Corner },
            new(PackageSide.Right, -0.355, 0.29) { Castellation = ChipLedCastellation.Corner },
            new(PackageSide.Left, -0.355, 0.29) { Castellation = ChipLedCastellation.Corner },
            new(PackageSide.Left, 0.355, 0.29) { Castellation = ChipLedCastellation.Corner },
        ],
        PinFunctions = ["A", "R", "G", "B"],
    };

    [Fact]
    public void Multi_colour_parts_place_their_terminations_and_castellate_the_corners()
    {
        ComponentModel m = Checks.AssertClean(CornerRgb().Build());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("LEDC1010X65-4", m.Part.Name);
        Assert.Equal(["substrate", "lens", "pin1", "pin2", "pin3", "pin4"], m.Part.Bodies.Select(b => b.Name));
        Assert.Equal(["A", "R", "G", "B"], m.Terminals.Select(t => t.Function));

        // Each termination in its corner, its contact the band less a quarter of the castellation.
        (double X, double Y)[] quadrants = [(1, 1), (1, -1), (-1, -1), (-1, 1)];
        for (int i = 0; i < 4; i++)
        {
            Terminal pin = m.Pin((i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture));
            Assert.True(Math.Sign(pin.Position.X) == quadrants[i].X && Math.Sign(pin.Position.Y) == quadrants[i].Y, $"pin {i + 1} at {pin.Position}");
            Assert.Equal((0.29 * 0.29) - (Math.PI * 0.01 / 4), pin.ContactArea, 3);
        }

        // The pins are mirror images of each other, the substrate cut back at each corner.
        Assert.Equal(m.Body("pin1").MassProperties.Volume, m.Body("pin3").MassProperties.Volume, 12);
        Assert.Equal(0.5, m.Body("pin1").Bounds.Max.Y, 12);
        Assert.Equal(0.355 - 0.145, m.Body("pin1").Bounds.Min.Y, 12);
    }

    [Fact]
    public void Underside_pads_do_not_wrap_round_the_ends()
    {
        ChipLed p = CornerRgb() with { WrapRound = false, NotchDiameter = null, CoatThickness = 0.02, TerminalLength = 0.35, Terminals = [.. CornerRgb().Terminals!.Select(t => t with { Offset = Math.Sign(t.Offset) * 0.325, Width = 0.35 })] };
        ComponentModel m = Checks.AssertClean(p.Build());
        Assert.All(m.Part.Bodies.Where(b => b.Name.StartsWith("pin", StringComparison.Ordinal)), b => Assert.Equal(0.02, b.Solid.Bounds.Max.Z, 12));
        Assert.Equal(0.35 * 0.35, m.Pin("2").ContactArea, 12);
        Assert.DoesNotContain(m.Report.Dimensions, d => d.Name is "notch diameter" or "top terminal length");
        Assert.Throws<ArgumentException>(() => (p with { Mounting = ChipLedMounting.Reverse }).Build());
        Assert.Throws<ArgumentException>(() => (p with { NotchDiameter = 0.2 }).Build());
    }

    [Fact]
    public void Terminations_on_one_end_must_keep_apart_and_corner_castellations_reach_a_side()
    {
        ChipLed ok = CornerRgb();
        Assert.Throws<ArgumentException>(() => (ok with { Terminals = [new(PackageSide.Right, 0.2, 0.29), new(PackageSide.Right, -0.05, 0.29)], PinFunctions = null }).Build());
        Assert.Throws<ArgumentException>(() => (ok with { Terminals = [new(PackageSide.Right, 0.2, 0.29) { Castellation = ChipLedCastellation.Corner }], PinFunctions = null }).Build());
        Assert.Throws<ArgumentException>(() => (ok with { Terminals = [new(PackageSide.Top, 0, 0.29)], PinFunctions = null }).Build());
        Assert.Throws<ArgumentException>(() => (ok with { AnodeFirst = true }).Build());
        Assert.Throws<ArgumentException>(() => (ok with { PinFunctions = ["A", "R", "G"] }).Build());
    }

    [Fact]
    public void Thin_parts_get_a_thinner_substrate_and_plating()
    {
        ComponentModel m = Checks.AssertClean(ChipLed.Standard("0603", 0.4).Build(), export: false);
        Assert.Equal("LEDC1608X40", m.Part.Name);
        Assert.Equal(0.16, m.Body("lens").Bounds.Min.Z, 12);
        Assert.Contains(m.Report.Dimensions, d => d.Name == "coat thickness" && Math.Abs(d.Used - 0.016) < 1e-12);
    }

    [Fact]
    public void Maximum_material_builds_take_the_largest_part()
    {
        ComponentModel m = Checks.AssertClean(ChipLed.Standard("0805").Build(new ComponentBuildOptions(BuildVariant.MaxMaterial)), export: false);
        Assert.Equal(2.1, m.ActualBounds.Size.X, 9);
        Assert.Equal(1.35, m.ActualBounds.Size.Y, 9);
        Assert.Equal(0.9, m.ActualBounds.Size.Z, 9);
    }

    [Fact]
    public void Chip_leds_reject_parts_that_do_not_fit_together()
    {
        ChipLed ok = ChipLed.Standard("0805");
        Assert.Throws<ArgumentException>(() => (ok with { SubstrateThickness = 0.8 }).Build());                  // no room for the lens
        Assert.Throws<ArgumentException>(() => (ok with { TerminalLength = 1.0 }).Build());                      // terminations meet
        Assert.Throws<ArgumentException>(() => (ok with { NotchDiameter = 0.8 }).Build());                       // castellation outside the band
        Assert.Throws<ArgumentException>(() => (ok with { LensWidth = 1.5 }).Build());                           // wider than the substrate
        Assert.Throws<ArgumentException>(() => (ok with { LensTopLength = 1.6 }).Build());                       // wider at the top
        Assert.Throws<ArgumentException>(() => (ok with { Lens = ChipLedLens.Dome, LensLength = 0.8 }).Build());  // more than a half round
        Assert.Throws<ArgumentException>(() => (ok with { Fill = LedFill.None }).Build());
        Assert.Throws<ArgumentException>(() => (ok with { BottomMark = ChipLedBottomMark.Bar, BottomMarkSize = 0.7 }).Build());
        Assert.Throws<ArgumentOutOfRangeException>(() => ChipLed.Standard("0402"));
    }
}
