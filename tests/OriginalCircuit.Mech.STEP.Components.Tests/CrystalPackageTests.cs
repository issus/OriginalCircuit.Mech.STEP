using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public sealed class CrystalPackageTests
{
    public static TheoryData<string> FourPadSizes => ["2016", "2520", "3225", "5032", "7050"];

    [Theory]
    [MemberData(nameof(FourPadSizes))]
    public void Oscillators_have_four_corner_pads_numbered_anticlockwise_from_the_top_left(string size)
    {
        CrystalPackage p = CrystalPackage.Oscillator(size);
        ComponentModel m = Checks.AssertClean(p.Build());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("OSC", m.Family);
        Assert.Equal(4, m.Terminals.Count);

        // IPC zero orientation: the drawing turned a quarter clockwise, so L runs along Y and
        // pins 1 and 2 down the left. The pads' outer corners are bitten by the corner
        // castellations, so check their extents.
        Assert.Equal(p.W.Nominal, m.Envelope.Length, 12);
        Assert.Equal(p.L.Nominal, m.Envelope.Width, 12);
        double ex = p.PitchX.Nominal / 2, ey = p.PitchY!.Value.Nominal / 2, hl = p.PadLength.Nominal / 2, hw = p.PadWidth.Nominal / 2;
        foreach ((string pin, double sx, double sy) in new[] { ("1", -1.0, 1.0), ("2", -1.0, -1.0), ("3", 1.0, -1.0), ("4", 1.0, 1.0) })
        {
            (Vec2 min, Vec2 max) = m.Pin(pin).ContactBounds;
            Assert.Equal((sx * ey) - hw, min.X, 9);
            Assert.Equal((sx * ey) + hw, max.X, 9);
            Assert.Equal((sy * ex) - hl, min.Y, 9);
            Assert.Equal((sy * ex) + hl, max.Y, 9);
        }

        // Pad 1 is indexed by the chamfer on its inner corner.
        Assert.True(m.Pin("1").ContactArea < m.Pin("3").ContactArea - 1e-6);
        Assert.Equal(m.Pin("2").ContactArea, m.Pin("3").ContactArea, 9);
    }

    [Fact]
    public void Another_pad_can_carry_the_index_on_its_inner_corner()
    {
        CrystalPackage p = CrystalPackage.Oscillator("2016") with { ChamferedPad = 4, Pin1Chamfer = 0.15 };
        ComponentModel m = Checks.AssertClean(p.Build());
        double full = m.Pin("1").ContactArea;
        Assert.Equal(full, m.Pin("2").ContactArea, 9);
        Assert.Equal(full - (0.15 * 0.15 / 2), m.Pin("4").ContactArea, 9);

        // The bevel is on pad 4's corner towards the centre: its outline loses that corner.
        foreach (string pin in new[] { "1", "2", "3", "4" })
        {
            (Vec2 min, Vec2 max) = m.Pin(pin).ContactBounds;
            var inner = new Vec2(Math.Abs(min.X) < Math.Abs(max.X) ? min.X : max.X, Math.Abs(min.Y) < Math.Abs(max.Y) ? min.Y : max.Y);
            bool cornered = m.Pin(pin).SeatingContact.SelectMany(c => c).Any(v => (v - inner).Length < 1e-9);
            Assert.Equal(pin != "4", cornered);
        }

        Assert.Throws<ArgumentException>(() => (p with { ChamferedPad = 5 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { ChamferedPad = 0 }).Build());
        Assert.Throws<ArgumentException>(() => (CrystalPackage.Crystal("3215", pads: 2) with { ChamferedPad = 3 }).Build());
    }

    [Fact]
    public void The_lid_sits_on_a_gold_seal_ring_on_the_ceramic_base()
    {
        ComponentModel m = Checks.AssertClean(CrystalPackage.Oscillator("5032").Build());
        Box3 baseBox = m.Body("base").Bounds, ring = m.Body("seal ring").Bounds, lid = m.Body("lid").Bounds;
        Assert.Equal(0.02, baseBox.Min.Z, 12);
        Assert.Equal(baseBox.Max.Z, ring.Min.Z, 12);
        Assert.Equal(ring.Max.Z, lid.Min.Z, 12);
        Assert.Equal(1.2, lid.Max.Z, 12);
        Assert.Equal(2.45, ring.Max.Y, 12); // L along Y
        Assert.Equal(2.31, lid.Max.Y, 12); // inset 6 % of the 3.2 width
        Assert.Equal(1.41, lid.Max.X, 12);

        Assert.Equal(Palette.Default.CeramicPackage, m.Body("base").Appearance);
        Assert.Equal(Palette.Default.Gold, m.Body("seal ring").Appearance);
        Assert.Equal(Palette.Default.Lid, m.Body("lid").Appearance);
        Assert.Equal(Palette.Default.Gold, m.Body("pin1").Appearance);
        Assert.Contains(m.Body("lid").Faces, f => f.Lineage?.Feature == "pin1dot" && f.Appearance == Palette.Default.LidMarking);
        Assert.Contains(m.Body("lid").Faces, f => f.Lineage?.Role == FaceRole.Fillet);
    }

    [Fact]
    public void Corner_castellations_are_plated_through_the_base_and_meet_the_pads()
    {
        ComponentModel m = Checks.AssertClean(CrystalPackage.Oscillator("3225").Build());
        Solid lining = m.Body("castellation corner 3"); // at pad 3, the bottom right
        double r = 0.18, c = 0.03;
        Assert.Equal(0, lining.Bounds.Min.Z, 12);
        Assert.Equal(m.Body("base").Bounds.Max.Z, lining.Bounds.Max.Z, 12);
        Assert.Equal(-1.6, lining.Bounds.Min.Y, 9);
        Assert.Equal(-1.6 + r, lining.Bounds.Max.Y, 9);
        Assert.Equal(1.25 - r, lining.Bounds.Min.X, 9);
        double height = lining.Bounds.Max.Z;
        Assert.Equal(Math.PI / 4 * ((r * r) - ((r - c) * (r - c))) * height, lining.MassProperties.Volume, 9);
        Assert.Contains(lining.Faces, f => f.Surface is CylinderGeom);

        // Pads 0.10 in from the edges reach into the corner notches and stop at their wall.
        Assert.Contains(m.Body("pin3").Faces, f => f.Surface is CylinderGeom);
    }

    [Fact]
    public void Plating_can_stop_short_of_the_top_of_a_full_height_notch()
    {
        // Pads flush with the ends, bitten by the corner castellations; plating only at the foot.
        CrystalPackage p = CrystalPackage.Crystal("3215", pads: 2) with { PadLength = 0.75, PitchX = 2.45, CornerCastellation = 0.15, PlatingHeight = 0.30 };
        ComponentModel m = Checks.AssertClean(p.Build());
        Solid lining = m.Body("castellation corner 4"), ceramic = m.Body("base");
        Assert.Equal(0.30, lining.Bounds.Max.Z, 12);
        Assert.Equal(Math.PI / 4 * ((0.15 * 0.15) - (0.12 * 0.12)) * 0.30, lining.MassProperties.Volume, 9);

        // The notch still runs up the whole base: its wall reaches the base's top.
        double top = ceramic.Bounds.Max.Z;
        Assert.Contains(ceramic.Faces, f => f.Surface is CylinderGeom && f.Loops.SelectMany(l => l.Coedges).Any(c => Math.Abs(c.Edge.Start.Point.Z - top) < 1e-9));
        Checks.AssertPinAt(m, "2", null, 0, 1e-6);
        Assert.Equal(1.6, m.Pin("2").ContactBounds.Max.X, 9);
    }

    [Fact]
    public void Two_pad_crystals_have_end_pads_and_no_index()
    {
        CrystalPackage p = CrystalPackage.Crystal("5032", pads: 2);
        ComponentModel m = Checks.AssertClean(p.Build());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("XTAL500X320X100-2", m.Part.Name);
        Assert.Equal(2, m.Terminals.Count);
        Checks.AssertPinAt(m, "1", -1.6, 0, 1e-9);
        Checks.AssertPinAt(m, "2", 1.6, 0, 1e-9);
        Assert.Equal(1.6 * 2.4, m.Pin("1").ContactArea, 9);
        Assert.DoesNotContain(m.Body("lid").Faces, f => f.Lineage?.Feature == "pin1dot");
    }

    [Fact]
    public void Side_castellations_can_be_half_round_or_rectangular()
    {
        CrystalPackage p = CrystalPackage.Oscillator("5032") with
        {
            LidInset = 0.35,
            Castellations = [new(PackageSide.Bottom, -0.3, 0.4, 0.25), new(PackageSide.Bottom, 0.3, 0.4, 0.25), new(PackageSide.Left, 0, 0.4)],
        };
        ComponentModel m = Checks.AssertClean(p.Build());
        // Sides are named in the drawing's frame: its bottom side (pins 1 and 2) is the left in IPC orientation.
        Solid slot = m.Body("castellation side 1"), round = m.Body("castellation side 3");
        Assert.Equal(-1.6, slot.Bounds.Min.X, 9);
        Assert.Equal(-1.6 + 0.25, slot.Bounds.Max.X, 9);
        Assert.Equal(0.1, slot.Bounds.Min.Y, 9);
        double h = slot.Bounds.Max.Z, c = 0.03;
        Assert.Equal(((0.4 * 0.25) - ((0.4 - (2 * c)) * (0.25 - c))) * h, slot.MassProperties.Volume, 9);
        Assert.Equal(Math.PI / 2 * ((0.2 * 0.2) - (0.17 * 0.17)) * h, round.MassProperties.Volume, 9);
        Assert.Equal(2.5, round.Bounds.Max.Y, 9);
    }

    public static TheoryData<string> Examples => ["Oscillator5032", "Oscillator3225", "Oscillator7050", "CrystalAbs07", "CrystalNx3215", "CrystalSc32s"];

    [Theory]
    [MemberData(nameof(Examples))]
    public void The_documented_examples_export_watertight(string example)
    {
        var m = (ComponentModel)typeof(DocumentationExamples).GetMethod(example)!.Invoke(null, null)!;
        Checks.AssertClean(m);
    }

    [Fact]
    public void A_quarter_turn_back_gives_the_drawing_orientation()
    {
        CrystalPackage p = CrystalPackage.Oscillator("3225") with { Rotation = 90 };
        ComponentModel m = Checks.AssertClean(p.Build(), export: false);
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(3.2, m.Envelope.Length, 12);
        (Vec2 min, Vec2 max) = m.Pin("1").ContactBounds;
        Assert.Equal(-1.05 - 0.45, min.X, 9);
        Assert.Equal(-0.825 - 0.325, min.Y, 9);
        Assert.True(m.Pin("2").Position.X > 0 && m.Pin("2").Position.Y < 0);
    }

    [Fact]
    public void Two_pad_parts_stay_with_pin_1_on_the_left_unless_turned()
    {
        CrystalPackage p = CrystalPackage.Crystal("3215", pads: 2);
        Assert.True(p.Build().Pin("1").Position.X < 0);
        ComponentModel turned = (p with { Rotation = 180 }).Build();
        Assert.True(turned.Pin("1").Position.X > 0);
        Assert.Equal(-1.6, turned.ActualBounds.Min.X, 12);
    }

    [Fact]
    public void Pin_functions_name_the_terminals()
    {
        ComponentModel m = (CrystalPackage.Oscillator("3225") with { PinFunctions = ["OE", "GND", "OUT", "VDD"] }).Build();
        Assert.Equal(["OE", "GND", "OUT", "VDD"], m.Terminals.Select(t => t.Function));
    }

    [Fact]
    public void Crystal_packages_reject_parts_that_do_not_fit()
    {
        CrystalPackage p = CrystalPackage.Oscillator("3225");
        Assert.Throws<ArgumentException>(() => (p with { Pads = 3 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { PitchX = 2.5 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { PitchY = 0.6 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { PitchY = null }).Build());
        Assert.Throws<ArgumentException>(() => (p with { LidInset = 0.02 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Pin1 = Pin1Mark.Dimple }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Pin1 = Pin1Mark.Square }).Build());
        Assert.Throws<ArgumentException>(() => (p with { PinFunctions = ["OE"] }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Castellations = [new(PackageSide.Top, 1.5, 0.4)] }).Build());
    }

    [Fact]
    public void Simplified_builds_leave_out_the_lid_round_and_dot()
    {
        ComponentModel m = Checks.AssertClean(CrystalPackage.Oscillator("2520").Build(new ComponentBuildOptions(Detail: DetailLevel.Simplified)), export: false);
        Assert.DoesNotContain(m.Body("lid").Faces, f => f.Lineage?.Role == FaceRole.Fillet || f.Lineage?.Feature == "pin1dot");
    }
}
