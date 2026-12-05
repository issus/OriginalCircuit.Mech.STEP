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
        Face mark = Assert.Single(can.Faces, f => f.Appearance == Palette.Default.CanMarking);
        Assert.True(mark.Loops[0].Coedges.Min(x => x.Edge.Start.Point.X) > 0);

        // The seat plate's chamfered corners are on the positive side.
        Solid seat = m.Body("seat plate");
        Assert.Equal(6, seat.Faces.Count(f => f.Lineage?.Role == FaceRole.Side && f.Surface is PlaneGeom));
        Assert.Contains(seat.Vertices, v => v.Point.X < -p.A.Nominal / 2 + 1e-9 && Math.Abs(v.Point.Y) < p.A.Nominal / 2 - 0.1);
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
