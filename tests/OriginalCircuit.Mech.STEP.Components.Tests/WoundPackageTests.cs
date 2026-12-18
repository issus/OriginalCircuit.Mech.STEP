using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public sealed class WoundPackageTests
{
    public static TheoryData<double, double> Cans => new()
    {
        { 4, 5.4 }, { 5, 5.4 }, { 6.3, 5.4 }, { 6.3, 7.7 }, { 8, 6.2 }, { 8, 10.2 }, { 10, 10.2 },
    };

    [Theory]
    [MemberData(nameof(Cans))]
    public void Electrolytics_stand_a_can_on_a_chamfered_seat_plate(double diameter, double height)
    {
        AluminiumElectrolytic p = AluminiumElectrolytic.Can(diameter, height);
        ComponentModel m = Checks.AssertClean(p.Build(), export: diameter == 6.3 && height == 5.4);
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("+", m.Pin("1").Function);

        // The terminals run from P/2 to C/2 on the seating plane, W wide.
        double c = p.C.Nominal, w = p.W.Nominal, gap = p.P.Nominal;
        Assert.Equal(((c - gap) / 2) * w, m.Pin("2").ContactArea, 9);
        Checks.AssertPinAt(m, "1", -(c + gap) / 4, 0);

        // The can is D across and reaches H; its top is printed over the negative (right) half.
        Solid can = m.Body("can");
        Assert.Equal(diameter, can.Bounds.Size.X, 9);
        Assert.Equal(height, can.Bounds.Max.Z, 9);
        Face mark = Assert.Single(can.Faces, f => f.Appearance == Palette.Default.CanMarking && f.Lineage?.Feature == "polarity mark");
        Assert.True(mark.Loops[0].Coedges.Min(x => x.Edge.Start.Point.X) > 0);

        // Cans of ϕ8 and up have a cross vent stamped into the top; smaller ones are plain.
        Assert.Equal(diameter >= 8, can.Faces.Any(f => f.Lineage?.Feature == "vent" && f.Appearance == Palette.Default.CanMarking));

        // The seat plate's chamfered corners are on the positive side.
        Solid seat = m.Body("seat plate");
        Assert.Equal(6, seat.Faces.Count(f => f.Lineage?.Role == FaceRole.Side && f.Surface is PlaneGeom));
        Assert.Contains(seat.Vertices, v => v.Point.X < -p.A.Nominal / 2 + 1e-9 && Math.Abs(v.Point.Y) < p.A.Nominal / 2 - 0.1);
    }

    [Theory]
    [InlineData(VentShape.Cross)]
    [InlineData(VentShape.Y)]
    [InlineData(VentShape.K)]
    public void Electrolytic_vents_are_stamped_within_the_flat_of_the_top(VentShape shape)
    {
        AluminiumElectrolytic p = AluminiumElectrolytic.Can(10, 10.2) with { Vent = shape, VentWidth = 0.3 };
        ComponentModel m = Checks.AssertClean(p.Build());
        Face[] vent = [.. m.Body("can").Faces.Where(f => f.Lineage?.Feature == "vent")];
        Assert.NotEmpty(vent);

        // Printed dark on the bare half; within the polarity mark (x > 0.1r) the score shows bare
        // metal, as the print does not fill it, so it stays visible there.
        static bool InMark(Face f) => f.Loops.SelectMany(l => l.Coedges).All(c => c.StartVertex.Point.X > 0.5 - 1e-9);
        Assert.Contains(vent, InMark);
        Assert.Contains(vent, f => !InMark(f));
        Assert.All(vent, f => Assert.Equal(InMark(f) ? Palette.Default.Aluminium : Palette.Default.CanMarking, f.Appearance));

        // Every corner of the score lies on the top, inside its flat (ϕ10 less the top round).
        double flat = 5 - Math.Min(0.4, 0.06 * 10);
        Assert.All(vent.SelectMany(f => f.Loops).SelectMany(l => l.Coedges), c =>
        {
            Vec3 q = c.Edge.Start.Point;
            Assert.Equal(10.2, q.Z, 9);
            Assert.True(Math.Sqrt((q.X * q.X) + (q.Y * q.Y)) < flat, $"{shape}: {q} is off the flat");
        });
    }

    [Fact]
    public void Electrolytic_vents_can_be_left_off_or_refused_when_too_wide()
    {
        ComponentModel plain = Checks.AssertClean((AluminiumElectrolytic.Can(10, 10.2) with { Vent = VentShape.None }).Build(), export: false);
        Assert.DoesNotContain(plain.Body("can").Faces, f => f.Lineage?.Feature == "vent");
        Assert.DoesNotContain(plain.Report.Dimensions, d => d.Name == "vent width");

        ComponentModel small = Checks.AssertClean((AluminiumElectrolytic.Can(4, 5.4) with { Vent = VentShape.Cross }).Build(), export: false);
        Assert.Contains(small.Body("can").Faces, f => f.Lineage?.Feature == "vent");
        Assert.Throws<ArgumentException>(() => (AluminiumElectrolytic.Can(4, 5.4) with { Vent = VentShape.Y, VentWidth = 0.8 }).Build());
    }

    [Fact]
    public void Anti_vibration_electrolytics_have_a_holder_and_four_dummy_terminals()
    {
        // KEMET A783 MN (anti-vibration): plate 10.3 across, 10.8 along, 10.4 high, J 3.2.
        AluminiumElectrolytic p = AluminiumElectrolytic.Can(10, 10.2) with
        {
            AntiVibration = true, B = Dim.Range(10.6, 11.0, 10.8), H = Dim.Range(10.2, 10.6, 10.4), C = Dim.Range(11.0, 11.4, 11.2), DummySpan = 3.2,
        };
        ComponentModel m = Checks.AssertClean(p.Build());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("CAPAE1030X1040V", m.Part.Name);
        Assert.Equal(["1", "2", "D1", "D2", "D3", "D4"], m.Terminals.Select(x => x.Name));
        Assert.All(m.Terminals.Skip(2), x => Assert.Equal("dummy", x.Function));

        // Each dummy is flush in the plate's underside, beside a terminal, within the span J;
        // D1 and D2 beside pin 1 (−X), D3 and D4 beside pin 2.
        double dw = (3.2 - 0.9 - 0.3) / 2;
        Assert.Equal(dw, m.Report.Dimensions.Single(d => d.Name == "dummy width").Used, 9);
        foreach ((string name, double sx, double sy) in (ReadOnlySpan<(string, double, double)>)[("D1", -1, -1), ("D2", -1, 1), ("D3", 1, -1), ("D4", 1, 1)])
        {
            Terminal d = m.Pin(name);
            Assert.True(Math.Sign(d.Position.X) == sx && Math.Sign(d.Position.Y) == sy, $"{name} at {d.Position}");
            Assert.Equal(1.6 - (dw / 2), Math.Abs(d.Position.Y), 9);
            Assert.True(d.ContactArea > 0.5, $"{name} has {d.ContactArea}");
            Box3 bounds = m.Body(d.Body).Bounds;
            Assert.Equal(0, bounds.Min.Z, 9);
            Assert.True(bounds.Max.X < 5.4 && bounds.Min.X > -5.4);
        }

        // The holder's four corner posts rise to 0.4H beside the can, which still stands on the plate.
        Solid seat = m.Body("seat plate");
        Face[] underside = [.. seat.Faces.Where(f => f.Surface is PlaneGeom && f.Loops.SelectMany(l => l.Coedges).All(c => Math.Abs(c.Edge.Start.Point.Z) < 1e-9))];
        Assert.Equal(4, underside.Sum(f => f.Loops.Count - 1));
        Assert.Equal(0.4 * 10.4, seat.Bounds.Max.Z, 9);
        Assert.Equal(10.8, seat.Bounds.Size.X, 9);
        Assert.Equal(10.3, seat.Bounds.Size.Y, 9);
        Assert.Equal(1.0, m.Body("can").Bounds.Min.Z, 9);

        // The plain can is unchanged by the new options' defaults.
        Assert.Equal(["1", "2"], AluminiumElectrolytic.Can(10, 10.2).Build().Terminals.Select(x => x.Name));
    }

    [Fact]
    public void Anti_vibration_dummies_may_reach_the_plate_edges()
    {
        // Nichicon PCR style: the dummies' outer ends on the plate's ends, and a pair's outer
        // edges on its sides where the span is the plate's width.
        AluminiumElectrolytic p = AluminiumElectrolytic.Can(10, 10.2) with { AntiVibration = true, DummyLength = 0.8, DummyGap = 10.3 - 1.6, DummyWidth = 1.0 };
        ComponentModel m = Checks.AssertClean(p.Build());
        Assert.Equal(-5.15, m.Body("dummy1").Bounds.Min.X, 9);
        Assert.Equal(5.15, m.Body("dummy4").Bounds.Max.X, 9);
        Assert.Equal(0.8 * 1.0, m.Pin("D4").ContactArea, 9);

        // Past the edge, or into the chamfers on the positive corners, is refused.
        Assert.Throws<ArgumentException>(() => (p with { DummyLength = 0.9 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { DummyWidth = 4.5, DummySpan = 10.3 }).Build());
    }

    [Fact]
    public void The_holder_posts_can_be_rounded()
    {
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.RoundedHolderElectrolytic());
        Checks.AssertFillsEnvelope(m);
        Solid seat = m.Body("seat plate");

        // Each of the four posts: its vertical outer corners (one at a square corner, two either
        // side of the plate's chamfer) rounded 0.6, three times the top's outer edges' 0.2.
        Face[] corners = [.. seat.Faces.Where(f => f.Lineage?.Feature == "holder corner round")];
        Assert.Equal(2 + 2 + 1 + 1, corners.Length);
        Assert.All(corners, f => Assert.Equal(0.6, Assert.IsType<CylinderGeom>(f.Surface).Radius, 9));
        Assert.Contains(seat.Faces, f => f.Lineage?.Feature == "holder round" && f.Surface is not PlaneGeom);
        Assert.Equal(0.4 * 10.2, seat.Bounds.Max.Z, 9);

        // Unset, the posts stay square and the part is as before.
        AluminiumElectrolytic p = AluminiumElectrolytic.Can(10, 10.2) with { AntiVibration = true };
        Solid square = p.Build().Body("seat plate");
        Assert.DoesNotContain(square.Faces, f => f.Lineage?.Feature is "holder round" or "holder corner round");
        Assert.Equal(square.Faces.Count, (p with { HolderRound = null }).Build().Body("seat plate").Faces.Count);

        Assert.Throws<ArgumentException>(() => (p with { HolderRound = 0.4 }).Build());          // the posts' wall beside the can
        Assert.Throws<ArgumentException>(() => (p with { HolderRound = -0.1 }).Build());
        Assert.Throws<ArgumentException>(() => (AluminiumElectrolytic.Can(10, 10.2) with { HolderRound = 0.2 }).Build()); // no holder
    }

    [Fact]
    public void Anti_vibration_parts_that_do_not_fit_are_refused()
    {
        AluminiumElectrolytic p = AluminiumElectrolytic.Can(10, 10.2) with { AntiVibration = true };
        Checks.AssertClean(p.Build(), export: false);
        Assert.Throws<ArgumentException>(() => (p with { HolderHeight = 0.5 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { HolderHeight = 10 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { DummySpan = 1.0 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { DummySpan = 11 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { DummyGap = 9.5 }).Build());
    }

    [Fact]
    public void The_polarity_mark_can_take_its_own_colour()
    {
        Appearance red = Appearance.FromHex("#C0282D", "red mark");
        AluminiumElectrolytic p = AluminiumElectrolytic.Can(10, 10.2);
        ComponentModel m = p.Build(new ComponentBuildOptions { Palette = Palette.Default with { PolarityMark = red } });
        Solid can = m.Body("can");
        Assert.All(can.Faces.Where(f => f.Lineage?.Feature == "polarity mark" && f.Lineage?.Role == FaceRole.Imprint), f => Assert.Equal(red, f.Appearance));
        Assert.All(can.Faces.Where(f => f.Lineage?.Feature == "vent" && f.Lineage?.Role == FaceRole.Imprint),
            f => Assert.Contains(f.Appearance, new[] { Palette.Default.CanMarking, Palette.Default.Aluminium }));
        Assert.Contains(can.Faces, f => f.Lineage?.Feature == "vent" && f.Appearance == Palette.Default.CanMarking);
    }

    [Fact]
    public void Shielded_inductors_have_l_shaped_terminals_cut_flush_into_the_ferrite()
    {
        foreach ((double size, double height) in (ReadOnlySpan<(double, double)>)[(3, 1.5), (4, 2), (6, 3), (10, 4), (12, 6)])
        {
            WireWoundInductor p = WireWoundInductor.Shielded(size, height);
            ComponentModel m = Checks.AssertClean(p.Build(), export: size == 6);
            Checks.AssertFillsEnvelope(m);
            Assert.Equal(p.TerminalLength.Nominal * p.TerminalWidth.Nominal, m.Pin("1").ContactArea, 9);
            Assert.True(m.Body("pin2").Bounds.Max.Z > 0.3 * height);

            // Ferrite and terminals fill the chamfered block, less its top round.
            double k = 0.1 * size, block = ((size * size) - (2 * k * k)) * p.H.Nominal;
            double total = m.Part.Bodies.Sum(b => b.Solid.MassProperties.Volume);
            Assert.True(total < block && total > 0.99 * block, $"{size}: {total} of {block}");
        }
    }

    [Fact]
    public void Unshielded_inductors_show_their_winding_between_base_and_flange()
    {
        WireWoundInductor p = WireWoundInductor.Unshielded(5.8, 5.2, 4.5);
        ComponentModel m = Checks.AssertClean(p.Build());
        Checks.AssertFillsEnvelope(m);
        Solid winding = m.Body("winding"), flange = m.Body("flange"), core = m.Body("base");
        Assert.Equal(Palette.Default.Copper, winding.Appearance);
        Assert.Equal(core.Bounds.Max.Z, winding.Bounds.Min.Z, 12);
        Assert.Equal(flange.Bounds.Min.Z, winding.Bounds.Max.Z, 12);
        Assert.Contains(flange.Faces, f => f.Surface is TorusGeom);
        Assert.True(m.Pin("1").Position.X < 0 && m.Pin("2").Position.X > 0);
    }

    [Fact]
    public void Semi_shielded_drums_fill_their_waist_with_resin_and_carry_flat_terminals_underneath()
    {
        ComponentModel m = Checks.AssertClean(DocumentationExamples.SemiShieldedInductor());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(["core", "resin", "pin1", "pin2"], m.Part.Bodies.Select(x => x.Name));

        // The terminals: the underside from each end in by 1.75 (2.5 apart), across the whole width
        // where the rounded corners allow, notched in the middle of the end.
        Terminal pin2 = m.Pin("2");
        Assert.Equal(1.25, pin2.ContactBounds.Min.X, 9);
        Assert.Equal(3.0, pin2.ContactBounds.Max.X, 9);
        Assert.Equal(-3.0, pin2.ContactBounds.Min.Y, 9);
        Assert.Equal(pin2.ContactArea, m.Pin("1").ContactArea, 9);
        Assert.Equal(0.10, m.Body("pin2").Bounds.Max.Z, 12);

        // The resin between the flanges, 0.35 inside them; the corners cut by the 3.4 circle.
        Box3 resin = m.Body("resin").Bounds;
        Assert.Equal(1.35, resin.Min.Z, 9);
        Assert.Equal(4.5 - 0.99, resin.Max.Z, 9);
        Assert.Equal(3.0 - 0.35, resin.Max.X, 9);
        Assert.Contains(m.Body("core").Faces, f => f.Surface is CylinderGeom c && Math.Abs(c.Radius - 3.4) < 1e-9);
        // The wire slots: 1.4 wide and 0.3 deep in each terminal side, through both flanges.
        Assert.Contains(m.Body("core").Faces, f => f.Surface is PlaneGeom pl && Math.Abs(Math.Abs(pl.Frame.Z.X) - 1) < 1e-9 && Math.Abs(pl.Frame.Origin.X - 2.7) < 1e-9);
        Assert.Contains(m.Body("core").Faces, f => f.Surface is PlaneGeom pl && Math.Abs(Math.Abs(pl.Frame.Z.X) - 1) < 1e-9 && Math.Abs(pl.Frame.Origin.X + 2.7) < 1e-9);
        Assert.Equal((1.75 * 6.0) - (0.3 * 1.4), pin2.ContactArea + CornerLoss(), 2);   // the contact outline is meshed

        // The rounded corners take the region of the 3 × 3 quadrant beyond the 3.4 circle, both corners of each end.
        static double CornerLoss()
        {
            double f = Math.Sqrt((3.4 * 3.4) - 9), a = 3.4;
            double sector = 0.5 * a * a * (Math.Atan2(3, f) - Math.Atan2(f, 3));
            double inside = (3 * 3) - (2 * 0.5 * 3 * f) - sector;   // the square corner region outside the circle
            return 2 * inside;
        }

        // From the preset, and what cannot be made.
        WireWoundInductor p = WireWoundInductor.SemiShieldedDrum(6.0, 4.5);
        Checks.AssertClean(p.Build(), export: false);
        Assert.Throws<ArgumentException>(() => (p with { FlangeRadius = 2.9 }).Build());      // inside the sides
        Assert.Throws<ArgumentException>(() => (p with { FlangeRadius = 4.3 }).Build());      // past the corners
        Assert.Throws<ArgumentException>(() => (p with { BaseHeight = 2.5, TopFlangeHeight = 2.0 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { WireNotchWidth = 1.4, WireNotchDepth = 1.6 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { WireNotchDepth = 0.3 }).Build());
    }

    private static bool HasPlane(Solid s, Vec3 axis, double at) =>
        s.Faces.Any(f => f.Surface is PlaneGeom pl && Math.Abs(Math.Abs(pl.Frame.Z.Dot(axis)) - 1) < 1e-9 && Math.Abs(pl.Frame.Origin.Dot(axis) - at) < 1e-9);

    [Fact]
    public void A_semi_shielded_top_flange_can_be_smaller_than_the_bottom_one()
    {
        // An ASPI-0315FS-style drum: a 2.6 square top flange on a 3.0 square bottom one.
        var p = new WireWoundInductor
        {
            Style = InductorStyle.SemiShielded, L = 3.0, W = 3.0, H = 1.5, TerminalWidth = 1.0, TerminalLength = 0.7,
            BaseHeight = 0.45, TopFlangeHeight = 0.33, TopFlangeLength = 2.6, TopFlangeWidth = 2.6,
        };
        ComponentModel m = Checks.AssertClean(p.Build());
        Checks.AssertFillsEnvelope(m);
        Solid core = m.Body("core");
        Assert.True(HasPlane(core, Vec3.UnitX, 1.3) && HasPlane(core, Vec3.UnitX, 1.5));

        // The top corners are rounded by the bottom's radius scaled to the top's size, and the
        // resin is inset (0.18) from the smaller, top flange.
        double radius = 0.8 * Math.Sqrt(2 * 1.5 * 1.5);
        Assert.Contains(core.Faces, f => f.Surface is CylinderGeom c && Math.Abs(c.Radius - (radius * 1.3 / 1.5)) < 1e-9);
        Assert.Contains(core.Faces, f => f.Surface is CylinderGeom c && Math.Abs(c.Radius - radius) < 1e-9);
        Assert.Equal(1.3 - 0.18, m.Body("resin").Bounds.Max.X, 9);

        Checks.AssertClean((p with { TopFlangeRadius = 1.6 }).Build(), export: false);
        Assert.Throws<ArgumentException>(() => (p with { TopFlangeLength = 3.2 }).Build());   // larger than the bottom
        Assert.Throws<ArgumentException>(() => (p with { TopFlangeRadius = 1.2 }).Build());   // inside its sides
        Assert.Throws<ArgumentException>(() => (p with { TopFlangeRadius = 1.9 }).Build());   // past its corners
        Assert.Throws<ArgumentException>(() => (p with { WaistInset = 0.66 }).Build());       // a quarter of the top's side
    }

    [Fact]
    public void Semi_shielded_flanges_can_be_notched_at_their_corners()
    {
        // 1.0 square notches in from each corner of a 6 × 6 drum, both flanges; the resin's
        // rounded corners reach into them, so it is cut too.
        WireWoundInductor p = WireWoundInductor.SemiShieldedDrum(6.0, 4.5) with { CornerNotchWidth = 1.0 };
        ComponentModel m = Checks.AssertClean(p.Build());
        Checks.AssertFillsEnvelope(m);
        Solid core = m.Body("core");
        foreach (double at in new[] { 2.0, -2.0 })
        {
            Assert.True(HasPlane(core, Vec3.UnitX, at) && HasPlane(core, Vec3.UnitY, at));
        }

        Assert.True(HasPlane(m.Body("resin"), Vec3.UnitX, 2.0));
        Assert.Equal(m.Pin("1").ContactArea, m.Pin("2").ContactArea, 9);
        Assert.Equal(1.5 * 2.4, m.Pin("2").ContactArea, 9);   // the terminals clear of the notches

        // Shallower notches stay clear of the resin; a depth of its own; the top flange alone.
        ComponentModel shallow = Checks.AssertClean((p with { CornerNotchWidth = 0.8 }).Build(), export: false);
        Assert.False(HasPlane(shallow.Body("resin"), Vec3.UnitX, 2.2));
        Assert.True(HasPlane(shallow.Body("core"), Vec3.UnitX, 2.2));
        ComponentModel deep = Checks.AssertClean((p with { CornerNotchWidth = 0.8, CornerNotchDepth = 1.2 }).Build(), export: false);
        Assert.True(HasPlane(deep.Body("core"), Vec3.UnitY, 1.8));

        // With terminals the full width, only the top flange can be notched.
        var srn = new WireWoundInductor { Style = InductorStyle.SemiShielded, L = 6.0, W = 6.0, H = 4.5, TerminalWidth = 6.0, TerminalLength = 1.75, CornerNotchWidth = 0.8 };
        Assert.Throws<ArgumentException>(() => srn.Build());
        Checks.AssertClean((srn with { CornerNotchFlanges = CornerNotchFlanges.Top }).Build(), export: false);

        Assert.Throws<ArgumentException>(() => (p with { CornerNotchWidth = 0.3 }).Build());     // wholly in the rounded-off corner
        Assert.Throws<ArgumentException>(() => (p with { CornerNotchWidth = 3.0 }).Build());     // to the middle of a side
        Assert.Throws<ArgumentException>(() => (p with { CornerNotchWidth = 0.8, CornerNotchDepth = 1.9 }).Build());   // into the terminals
        Assert.Throws<ArgumentException>(() => (p with { CornerNotchWidth = null, CornerNotchDepth = 0.8 }).Build());
    }

    [Fact]
    public void An_electrolytic_top_mark_can_be_a_narrower_band()
    {
        AluminiumElectrolytic p = AluminiumElectrolytic.Can(10, 10.2) with { TopMarkInset = 2.5 };
        ComponentModel m = Checks.AssertClean(p.Build(), export: false);
        Face mark = Assert.Single(m.Body("can").Faces, f => f.Appearance == Palette.Default.CanMarking && f.Lineage?.Feature == "polarity mark");
        Assert.Equal(2.5, mark.Loops[0].Coedges.Min(c => c.StartVertex.Point.X), 9);
        Assert.Throws<ArgumentException>(() => (p with { TopMarkInset = 4.6 }).Build());   // past the flat
        Assert.Throws<ArgumentException>(() => (p with { TopMarkInset = -0.1 }).Build());
    }
}
