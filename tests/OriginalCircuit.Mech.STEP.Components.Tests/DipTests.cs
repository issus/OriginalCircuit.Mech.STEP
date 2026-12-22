using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

/// <summary>Dual in-line through-hole packages.</summary>
public sealed class DipTests
{
    [Fact]
    public void A_pdip_stands_its_tails_on_the_holes()
    {
        ComponentModel m = Checks.AssertClean(DocumentationExamples.Pdip8());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(["body", "pin1", "pin2", "pin3", "pin4", "pin5", "pin6", "pin7", "pin8"], m.Part.Bodies.Select(b => b.Name));

        // Pin 1 at the top of the left row, down the left, up the right; the holes on eA 7.62 by 2.54.
        Checks.AssertPinAt(m, "1", -3.81, 3.81);
        Checks.AssertPinAt(m, "4", -3.81, -3.81);
        Checks.AssertPinAt(m, "5", 3.81, -3.81);
        Checks.AssertPinAt(m, "8", 3.81, 3.81);
        Assert.All(m.Terminals, t => Assert.Equal(0.46 * 0.25, t.ContactArea, 9));

        // The body A1 off the board, A2 thick; the tails L below the seating plane.
        Box3 body = m.Body("body").Bounds;
        Assert.Equal(0.38, body.Min.Z, 9);
        Assert.Equal(0.38 + 3.30, body.Max.Z, 9);
        Box3 lead = m.Body("pin8").Bounds;
        Assert.Equal(-3.30, lead.Min.Z, 9);
        Assert.Equal(1.52, lead.Size.Y, 9);
        Assert.Equal(3.81 + 0.125, lead.Max.X, 9);

        // The pin-1 end carries the notch and the dimple.
        Assert.Contains(m.Body("body").Faces, f => f.Lineage?.Feature == "notch");
        Assert.Contains(m.Body("body").Faces, f => f.Lineage?.Feature == "pin1");
    }

    [Fact]
    public void Each_lead_is_a_wide_shoulder_on_a_narrow_tail()
    {
        ComponentModel m = Dip.Standard(8).Build();
        Solid lead = m.Body("pin5");

        // The tail is b x c x L; the shoulder above it is b2 wide, its step on the seating plane.
        double tail = 0.46 * 0.25 * 3.30;
        Solid below = lead.Intersect(Primitives.Box(new Vec3(-10, -10, -10), new Vec3(10, 10, 0)));
        Assert.Equal(tail, below.MassProperties.Volume, 9);
        Assert.Equal(1.52, lead.Intersect(Primitives.Box(new Vec3(-10, -10, 0), new Vec3(10, 10, 0.1))).Bounds.Size.Y, 9);
    }

    [Fact]
    public void Omitted_places_keep_their_numbers_unless_asked_not_to()
    {
        ComponentModel kept = Checks.AssertClean(DocumentationSnippets.DipOmitted());
        Assert.Equal(["1", "2", "3", "4", "5", "7", "8"], kept.Terminals.Select(t => t.Name));
        Checks.AssertPinAt(kept, "7", 3.81, 1.27);

        ComponentModel renumbered = (Dip.Standard(8) with { Omit = [6], NumberByPlace = false }).Build();
        Assert.Equal("PDIP-7", renumbered.Part.Name);
        Assert.Equal(["1", "2", "3", "4", "5", "6", "7"], renumbered.Terminals.Select(t => t.Name));
        Checks.AssertPinAt(renumbered, "6", 3.81, 1.27);
    }

    [Fact]
    public void Presets_build_clean_at_nominal_and_maximum_material()
    {
        var max = new ComponentBuildOptions(Variant: BuildVariant.MaxMaterial);
        foreach (Dip dip in new[] { 8, 14, 16, 18, 20 }.Select(Dip.Standard).Concat(new[] { 24, 28, 40 }.Select(Dip.Wide)))
        {
            Checks.AssertFillsEnvelope(Checks.AssertClean(dip.Build(), export: dip.PinsPerSide <= 8));
            Checks.AssertClean(dip.Build(max), export: false);
        }

        ComponentModel wide = Dip.Wide(28).Build();
        Assert.Equal("PDIP-28-600MIL", wide.Part.Name);
        Checks.AssertPinAt(wide, "1", -7.62, 16.51);
        Checks.AssertPinAt(wide, "28", 7.62, 16.51);
        Assert.Equal("PDIP-16", Dip.Standard(16).Build().Part.Name);
        Assert.Throws<ArgumentOutOfRangeException>(() => Dip.Standard(10));
    }

    [Fact]
    public void The_build_rejects_leads_that_do_not_fit()
    {
        Dip p = Dip.Standard(8);
        Assert.Throws<ArgumentException>(() => (p with { E1 = 7.5 }).Build());                 // rows inside the body
        Assert.Throws<ArgumentException>(() => (p with { ShoulderWidth = 0.4 }).Build());      // shoulder narrower than the tail
        Assert.Throws<ArgumentException>(() => (p with { ShoulderWidth = 2.6, LeadWidth = 0.5 }).Build()); // shoulders overlap
        Assert.Throws<ArgumentException>(() => (p with { BendRadius = 1.0 }).Build());         // bend inside the body
        Assert.Throws<ArgumentException>(() => (p with { Omit = [9] }).Build());
        Assert.Throws<ArgumentException>(() => (p with { NotchDiameter = 4 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { PinsPerSide = 0 }).Build());

        // No notch; and a body taller than the seated height is built, with a warning.
        Assert.DoesNotContain((p with { NotchDiameter = 0 }).Build().Body("body").Faces, f => f.Lineage?.Feature == "notch");
        Assert.Single((p with { A = 3.0 }).Build().Report.Warnings);
    }

    [Fact]
    public void Dip_leads_can_splay_out_to_wider_rows()
    {
        // The leads bend down at 7.62 and their tails stand at 10.16: the holes are 10.16 apart.
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.SplayedDip4());
        Checks.AssertFillsEnvelope(m);
        Checks.AssertPinAt(m, "1", -5.08, 1.27);
        Checks.AssertPinAt(m, "3", 5.08, -1.27);
        Box3 lead = m.Body("pin3").Bounds;
        Assert.Equal(5.08 + 0.125, lead.Max.X, 9);
        Solid tail = m.Body("pin3").CutPlane(new Vec3(0, 0, 0), Vec3.UnitZ);
        Assert.Equal(5.08 - 0.125, tail.Bounds.Min.X, 9);

        // No wider than eA, or too far to reach in the drop, is rejected.
        Dip p = Dip.Standard(8) with { PinsPerSide = 2, D = 4.58 };
        Assert.Throws<ArgumentException>(() => (p with { SplayedRowSpacing = 7.0 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { SplayedRowSpacing = 20.0 }).Build());
    }

    [Fact]
    public void A_dip_can_have_a_bevelled_pin_1_edge()
    {
        // A 45° cut along the −X top edge, 0.4 in across the top: the body loses about the
        // triangle 0.4 × 0.4/(1 − tan 8°) / 2 along its length.
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.BevelledDip4());
        Checks.AssertFillsEnvelope(m);
        Dip plain = Dip.Standard(8) with { PinsPerSide = 2, D = 4.58, NotchDiameter = 0 };
        double lost = plain.Build().Body("body").MassProperties.Volume - m.Body("body").MassProperties.Volume;
        double tri = 0.4 * (0.4 / (1 - Math.Tan(8 * Math.PI / 180))) / 2 * 4.58;
        Assert.InRange(lost, 0.8 * tri, 1.1 * tri);
        Assert.True(m.Body("body").Bounds.Min.X < -3.0);

        // Too deep for the leads below it is rejected.
        Assert.Throws<ArgumentException>(() => (plain with { Pin1Bevel = 2.0 }).Build());

        // With the default notch too: the bevel is cut before the top is rounded.
        _ = Checks.AssertClean((Dip.Standard(8) with { D = 9.59, A1 = 0.51, A2 = 3.3, Pin1Bevel = 0.3 }).Build(), export: false);
    }

    [Fact]
    public void A_dips_end_leads_can_have_their_own_shoulder_width()
    {
        // Pins 1, 8, 9 and 16 (the ends of each row) 0.99 wide at the shoulder; the rest 1.52.
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.TiNfgPdip16());
        Checks.AssertFillsEnvelope(m);
        foreach (int pin in new[] { 1, 8, 9, 16 })
        {
            Assert.Equal(0.99, m.Body($"pin{pin}").Bounds.Size.Y, 6);
        }

        foreach (int pin in new[] { 2, 7, 10, 15 })
        {
            Assert.Equal(1.52, m.Body($"pin{pin}").Bounds.Size.Y, 6);
        }

        // Unset, nothing changes; an omitted end place leaves its neighbour the ordinary width.
        Dip plain = Dip.Standard(16);
        Assert.Equal(plain.Build().ToStep().ToText(), (plain with { EndShoulderWidth = plain.ShoulderWidth }).Build().ToStep().ToText());
        ComponentModel omitted = (plain with { EndShoulderWidth = 0.99, Omit = [1] }).Build();
        Assert.Equal(plain.ShoulderWidth.Nominal, omitted.Body("pin2").Bounds.Size.Y, 6);

        // No narrower than the tail, and clear of the next lead.
        Assert.Throws<ArgumentException>(() => (plain with { EndShoulderWidth = 0.4 }).Build());
        Assert.Throws<ArgumentException>(() => (plain with { EndShoulderWidth = 3.6 }).Build());
    }
}
