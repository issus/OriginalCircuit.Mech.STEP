using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public sealed class To92Tests
{
    [Fact]
    public void Straight_leads_run_down_from_the_underside_through_the_board()
    {
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.To92Straight());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("TO-92-3", m.Part.Name);
        Assert.Equal(3, m.Terminals.Count);

        // D 3.68 deep about the origin; the leads 2.35 in from the back, at 1.27, pin 1 at −X.
        To92 p = To92.Standard();
        double hd = p.D.Nominal / 2, yl = hd - p.D1!.Value.Nominal, b = p.LeadWidth.Nominal, c = p.LeadThickness.Nominal;
        Checks.AssertPinAt(m, "1", -1.27, yl, 1e-9);
        Checks.AssertPinAt(m, "2", 0, yl, 1e-9);
        Checks.AssertPinAt(m, "3", 1.27, yl, 1e-9);
        Assert.All(m.Terminals, t => Assert.Equal(b * c, t.ContactArea, 9));

        // The body rests on the board, 4.83 tall; the leads reach 12.7 below it.
        Box3 body = m.Body("body").Bounds;
        Assert.True(new Vec3(-p.E.Nominal / 2, -hd, 0).DistanceTo(body.Min) < 1e-9);
        Assert.True(new Vec3(p.E.Nominal / 2, hd, p.A.Nominal).DistanceTo(body.Max) < 1e-9);
        Box3 lead = m.Body("pin1").Bounds;
        Assert.Equal(-12.7, lead.Min.Z, 9);
        Assert.Equal(0, lead.Max.Z, 9);
        Assert.Equal(b, lead.Max.X - lead.Min.X, 9);
        Assert.Equal(c, lead.Max.Y - lead.Min.Y, 9);

        // A flat face toward −Y and a half-round back.
        Assert.Contains(m.Body("body").Faces, f => f.Surface is PlaneGeom pl && Math.Abs(Math.Abs(pl.Frame.Z.Y) - 1) < 1e-9 && Math.Abs(pl.Frame.Origin.Y + hd) < 1e-9);
        Assert.Contains(m.Body("body").Faces, f => f.Surface is CylinderGeom cy && Math.Abs(cy.Radius - (p.E.Nominal / 2)) < 1e-9);
    }

    [Fact]
    public void Formed_leads_splay_out_to_the_formed_pitch_above_the_board()
    {
        ComponentModel m = Checks.AssertClean(DocumentationExamples.To92Formed());
        Checks.AssertFillsEnvelope(m);
        double yl = 1.84 - 2.35;

        // At the board the leads are 2.54 apart; under the body still 1.27.
        Checks.AssertPinAt(m, "1", -2.54, yl, 1e-9);
        Checks.AssertPinAt(m, "2", 0, yl, 1e-9);
        Checks.AssertPinAt(m, "3", 2.54, yl, 1e-9);
        Assert.All(m.Terminals, t => Assert.Equal(0.46 * 0.39, t.ContactArea, 9));
        Box3 pin1 = m.Body("pin1").Bounds, pin3 = m.Body("pin3").Bounds;
        Assert.Equal(-2.54 - 0.23, pin1.Min.X, 9);
        Assert.Equal(-1.27 + 0.23, pin1.Max.X, 9);
        Assert.Equal(2.54 + 0.23, pin3.Max.X, 9);
        Assert.Equal(0.39, pin1.Max.Y - pin1.Min.Y, 9);
        Assert.Equal(3.0 - 12.7, pin1.Min.Z, 9);
        Assert.Equal(3.0, pin1.Max.Z, 9);
        Assert.Equal(3.0, m.Body("body").Bounds.Min.Z, 9);

        // Unset, the body stands 3.0 up and the splay sits midway; two leads splay both ways.
        To92 formed = To92.Standard() with { FormedPitch = 2.54 };
        ComponentModel d = Checks.AssertClean(formed.Build(), export: false);
        Assert.Equal("TO-92-3-F254", d.Part.Name);
        Assert.Contains(d.Report.Assumptions, x => x.Name == "A1" && x.Used == 3.0);
        Assert.Contains(d.Report.Dimensions, x => x.Name == "form height" && x.Value.Source == Provenance.Derived);
        ComponentModel two = Checks.AssertClean((To92.Standard(2) with { FormedPitch = 2.54 }).Build(), export: false);
        Checks.AssertPinAt(two, "1", -1.27, null, 1e-9);
        Checks.AssertPinAt(two, "2", 1.27, null, 1e-9);
        Assert.Equal(-0.635 + (0.465 / 2), two.Body("pin1").Bounds.Max.X, 9);
    }

    [Fact]
    public void A_narrower_flat_face_slants_the_sides()
    {
        ComponentModel m = Checks.AssertClean((To92.Standard() with { E1 = 3.6 }).Build());
        Checks.AssertFillsEnvelope(m);
        Assert.Contains(m.Body("body").Faces, f => f.Surface is PlaneGeom pl && Math.Abs(pl.Frame.Z.X) > 0.1 && Math.Abs(pl.Frame.Z.Y) > 0.1);
    }

    [Fact]
    public void Bodies_and_leads_that_cannot_be_made_are_refused()
    {
        To92 p = To92.Standard();
        Assert.Throws<ArgumentException>(() => (p with { D = 2.4 }).Build());                     // D ≤ E/2
        Assert.Throws<ArgumentException>(() => (p with { E1 = 5.0 }).Build());                    // E1 > E
        Assert.Throws<ArgumentException>(() => (p with { D1 = 3.68 }).Build());                   // D1 ≥ D
        Assert.Throws<ArgumentException>(() => (p with { FormedPitch = 1.0 }).Build());           // formed in
        Assert.Throws<ArgumentException>(() => (p with { Pitch = 2.3 }).Build());                 // outer leads past the body
        Assert.Throws<ArgumentException>(() => (p with { Leads = 4 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { FormedPitch = 2.54, L = 2.5 }).Build()); // short of the board
        Assert.Throws<ArgumentException>(() => (p with { FormedPitch = 2.54, A1 = 1.0 }).Build()); // no room for the splay
    }
}
