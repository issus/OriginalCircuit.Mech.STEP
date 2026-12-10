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
        Assert.All(vent, f => Assert.Equal(Palette.Default.CanMarking, f.Appearance));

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
    public void The_polarity_mark_can_take_its_own_colour()
    {
        Appearance red = Appearance.FromHex("#C0282D", "red mark");
        AluminiumElectrolytic p = AluminiumElectrolytic.Can(10, 10.2);
        ComponentModel m = p.Build(new ComponentBuildOptions { Palette = Palette.Default with { PolarityMark = red } });
        Solid can = m.Body("can");
        Assert.All(can.Faces.Where(f => f.Lineage?.Feature == "polarity mark" && f.Lineage?.Role == FaceRole.Imprint), f => Assert.Equal(red, f.Appearance));
        Assert.All(can.Faces.Where(f => f.Lineage?.Feature == "vent" && f.Lineage?.Role == FaceRole.Imprint), f => Assert.Equal(Palette.Default.CanMarking, f.Appearance));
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
}
