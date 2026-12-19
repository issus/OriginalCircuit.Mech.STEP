using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public sealed class MicroXTests
{
    [Fact]
    public void A_micro_x_has_four_leads_in_a_cross_counter_clockwise_from_the_left()
    {
        // NBB-300: 5.08 over the tips, the RF leads 0.51 wide and the ground leads 1.02, in from 0.6.
        ComponentModel m = Checks.AssertClean(DocumentationExamples.MicroXAmplifier());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("NBB-300", m.Part.Name);
        Assert.Equal(["1", "2", "3", "4"], m.Terminals.Select(t => t.Name));
        Assert.Equal(["pin1", "pin2", "pin3", "pin4"], m.Terminals.Select(t => t.Body));

        Box3 p2 = m.Body("pin2").Bounds, p3 = m.Body("pin3").Bounds, p4 = m.Body("pin4").Bounds;
        Assert.True(p2.Min.ApproximatelyEquals(new Vec3(-0.51, -2.54, 0), 1e-9), $"{p2.Min}");
        Assert.True(p2.Max.ApproximatelyEquals(new Vec3(0.51, -0.6, 0.13), 1e-9), $"{p2.Max}");
        Assert.Equal(0.6, p3.Min.X, 9);
        Assert.Equal(2.54, p3.Max.X, 9);
        Assert.Equal(0.51, p3.Size.Y, 9);
        Assert.Equal(2.54, p4.Max.Y, 9);
        Checks.AssertPinAt(m, "3", null, 0, 1e-9);
        Assert.Equal(1.94 * 0.51, m.Pin("3").ContactArea, 9);
        Assert.Equal(1.94 * 1.02, m.Pin("4").ContactArea, 9);

        // Pin 1 at the left, its tip's corner toward +Y cut 0.2 by 0.2.
        Box3 p1 = m.Body("pin1").Bounds;
        Assert.Equal(-2.54, p1.Min.X, 9);
        Assert.Equal((1.94 * 0.51) - (0.2 * 0.2 / 2), m.Pin("1").ContactArea, 9);
        Assert.True(m.Pin("1").Position.Y < 0);

        // The base flush with the leads' underside, the leads set into it; the lid above.
        Assert.Equal(0, m.Body("body").Bounds.Min.Z, 12);
        Assert.Equal(1.40 - 0.65, m.Body("body").Bounds.Max.Z, 12);
        Assert.Equal(1.78, m.Body("body").Bounds.Size.Y, 9);
        Assert.Equal(1.40, m.Body("lid").Bounds.Max.Z, 12);
        Assert.Equal(8 + 2, m.Body("lid").Faces.Count);                                            // an octagonal prism
        Assert.Equal(1.78, m.Body("lid").Bounds.Size.X, 9);
    }

    [Fact]
    public void A_round_micro_x_needs_only_its_sizes()
    {
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.RoundMicroX());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("MICROX-500X120", m.Part.Name);
        Assert.DoesNotContain(m.Part.Bodies, b => b.Name == "lid");
        Assert.Equal(Math.PI, m.Body("body").Bounds.Size.X * Math.PI / 2, 9);
        Assert.Equal(1.2, m.Body("body").Bounds.Max.Z, 12);

        // By default the leads reach in to 0.6 (0.3 of the body) and pin 1 is cut 0.2 (0.4 of its width).
        Assert.Equal(-0.6, m.Body("pin1").Bounds.Max.X, 9);
        Assert.Equal((1.9 * 0.5) - (0.2 * 0.2 / 2), m.Pin("1").ContactArea, 9);
        Assert.Equal(1.9 * 0.5, m.Pin("3").ContactArea, 9);
    }

    [Fact]
    public void Micro_x_parts_that_do_not_fit_are_refused()
    {
        MicroX p = new() { BodyAcross = 2.0, A = 1.2, LeadSpan = 5.0, LeadWidth = 0.5, LeadThickness = 0.1 };
        Assert.Throws<ArgumentException>(() => (p with { LeadSpan = 1.8 }).Build());                   // tips inside the body
        Assert.Throws<ArgumentException>(() => (p with { LeadSpanY = 2.0 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { LeadWidth = 2.2 }).Build());                  // wider than the body
        Assert.Throws<ArgumentException>(() => (p with { LeadReach = 1.0 }).Build());                  // inner ends not under it
        Assert.Throws<ArgumentException>(() => (p with { LeadReach = 0.2 }).Build());                  // leads meet
        Assert.Throws<ArgumentException>(() => (p with { PinWidths = new Dictionary<int, Dim> { [5] = 0.3 } }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Pin1Chamfer = 0.5 }).Build());                // the whole width
        Assert.Throws<ArgumentException>(() => (p with { Pin1Chamfer = -0.1 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { LidHeight = 1.15 }).Build());                 // no base above the leads
        Assert.Throws<ArgumentException>(() => (p with { LidColour = Appearance.FromHex("#000000", "black") }).Build());

        // Without a chamfer pin 1 is a plain strip.
        Assert.Equal(1.9 * 0.5, Checks.AssertClean((p with { Pin1Chamfer = 0 }).Build(), export: false).Pin("1").ContactArea, 9);
    }
}
