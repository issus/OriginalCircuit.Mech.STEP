using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public sealed class Do218Tests
{
    /// <summary>Vishay's DO-218AC at nominal, lead end the cathode.</summary>
    private static Do218 Vishay => new()
    {
        E = 13.5, D = 8.5, A = 4.85, A1 = 0.10, H = 15.5, E2 = 9.0, E3 = 10.0, D2 = 10.0, HeatSinkThickness = 1.90,
        LeadWidth = 2.7, LeadThickness = 0.6, A2 = 3.0, L = 2.0, Band = Do218Band.Lead,
    };

    /// <summary>The X range of the face cut by <paramref name="feature"/> on the body.</summary>
    private static (double Min, double Max) XRange(ComponentModel m, string feature)
    {
        Face f = Assert.Single(m.Body("body").Faces, x => x.Lineage?.Feature == feature);
        double[] xs = [.. f.OuterLoop.Coedges.Select(c => c.StartVertex.Point.X)];
        return (xs.Min(), xs.Max());
    }

    /// <summary>The flat of the top at X: the half-length less the draft over the rise from the heat sink, less the round.</summary>
    private static double Flat => 6.75 - ((4.85 - 1.90) * Math.Tan(5 * Math.PI / 180)) - 0.24;

    [Fact]
    public void A_do218_has_a_heat_sink_underneath_and_a_j_bend_lead_folded_back_under_its_end()
    {
        ComponentModel m = Checks.AssertClean(Vishay.Build());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(["body", "pin1", "pin2"], m.Part.Bodies.Select(b => b.Name));
        Assert.Equal("K", m.Pin("1").Function);
        Assert.Equal("A", m.Pin("2").Function);

        // The envelope runs from the moulding's left-hand end to the lead's tip, and across the heat sink's ears.
        Assert.Equal(-6.75, m.Envelope.Bounds.Min.X, 9);
        Assert.Equal(8.75, m.Envelope.Bounds.Max.X, 9);
        Assert.Equal(5.0, m.Envelope.Bounds.Max.Y, 9);

        // The heat sink: 9.0 × 10.0, from 1.0 in from the left-hand end, on the seating plane.
        Box3 sink = m.Body("pin2").Bounds;
        Assert.Equal(-5.75, sink.Min.X, 9);
        Assert.Equal(3.25, sink.Max.X, 9);
        Assert.Equal(1.90, sink.Max.Z, 9);
        Assert.Equal(9.0 * 10.0, m.Pin("2").ContactArea, 9);

        // The lead: its top at A2, the tip at H, its foot on the board from the bend's centre
        // (1.5 in from the tip) back to 2.0 in from the tip.
        Box3 lead = m.Body("pin1").Bounds;
        Assert.Equal(3.0, lead.Max.Z, 9);
        Assert.Equal(8.75, lead.Max.X, 9);
        Assert.Equal(2.7, lead.Size.Y, 9);
        Assert.Equal(0.5 * 2.7, m.Pin("1").ContactArea, 9);
        Assert.Contains(m.Body("pin1").Faces, f => f.Surface is CylinderGeom c && Math.Abs(c.Radius - 1.5) < 1e-9);

        // The moulding stands 0.1 off the board and steps up over the foot, 0.2 under the lead.
        Assert.Equal(0.10, m.Body("body").Bounds.Min.Z, 9);
        Assert.Contains(m.Body("body").Faces, f => f.Surface is PlaneGeom pl && Math.Abs(Math.Abs(pl.Frame.Z.Z) - 1) < 1e-9 && Math.Abs(pl.Frame.Origin.Z - 2.2) < 1e-9);

        // The band at the lead's end of the top, 1.35 wide (10 % of E), 0.5 in from the flat's end.
        (double min, double max) = XRange(m, "cathode band");
        Assert.Equal(Flat - 0.5, max, 6);
        Assert.Equal(Flat - 0.5 - 1.35, min, 6);
        Assert.Equal(Palette.Default.Band, Assert.Single(m.Body("body").Faces, f => f.Lineage?.Feature == "cathode band").Appearance);
    }

    [Fact]
    public void The_band_can_mark_the_heat_sink_end_or_be_left_off()
    {
        ComponentModel m = Checks.AssertClean((Vishay with { Band = Do218Band.HeatSink, BandWidth = 1.0, BandOffset = 0.3 }).Build(), export: false);
        Assert.Equal("A", m.Pin("1").Function);
        Assert.Equal("K", m.Pin("2").Function);
        (double min, double max) = XRange(m, "cathode band");
        Assert.Equal(-Flat + 0.3, min, 6);
        Assert.Equal(-Flat + 1.3, max, 6);

        m = Checks.AssertClean((Vishay with { Band = Do218Band.None }).Build(), export: false);
        Assert.All(m.Terminals, t => Assert.Null(t.Function));
        Assert.DoesNotContain(m.Body("body").Faces, f => f.Lineage?.Feature == "cathode band");
    }

    [Fact]
    public void A_do218_rejects_dimensions_that_do_not_fit()
    {
        Vishay.Build();
        Assert.Throws<ArgumentException>(() => (Vishay with { H = 13.0 }).Build());                  // the tip inside the moulding
        Assert.Throws<ArgumentException>(() => (Vishay with { E2 = 10.5 }).Build());                 // longer than its reach
        Assert.Throws<ArgumentException>(() => (Vishay with { E3 = 14.0 }).Build());                 // past the right-hand end
        Assert.Throws<ArgumentException>(() => (Vishay with { LeadWidth = 9.0 }).Build());           // wider than D
        Assert.Throws<ArgumentException>(() => (Vishay with { L = 5.6 }).Build());                   // the foot under the heat sink
        Assert.Throws<ArgumentException>(() => (Vishay with { L = 1.4 }).Build());                   // no foot past the bend
        Assert.Throws<ArgumentException>(() => (Vishay with { A2 = 1.1 }).Build());                  // no room to bend
        Assert.Throws<ArgumentException>(() => (Vishay with { HeatSinkThickness = 2.5 }).Build());   // up into the lead
        Assert.Throws<ArgumentException>(() => (Vishay with { A2 = 5.0 }).Build());                  // over the top
        Assert.Throws<ArgumentException>(() => (Vishay with { BandWidth = 6.0 }).Build());           // past the middle
        Assert.Throws<ArgumentException>(() => (Vishay with { Band = Do218Band.None, BandWidth = 1.0 }).Build());
    }
}
