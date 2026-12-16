using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public sealed class RadialCapacitorTests
{
    /// <summary>The area of the 32-sided polygon a lead's seating contact is drawn as: (n/2) r² sin(2π/n).</summary>
    private static double ContactArea(double radius) => 16 * radius * radius * Math.Sin(Math.PI / 16);

    [Fact]
    public void Vertical_capacitors_stand_on_the_board_with_the_anode_on_the_left()
    {
        RadialCapacitor p = RadialCapacitor.Electrolytic(6.3, 11);
        ComponentModel m = Checks.AssertClean(p.Build());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("CAPPRD250W50D630H1100", m.Part.Name);
        Assert.Equal(["sleeve", "stripe", "top", "seal", "pin1", "pin2"], m.Part.Bodies.Select(b => b.Name));

        // Holes 2.5 apart on the X axis: the anode (pin 1) left, the cathode right.
        Checks.AssertPinAt(m, "1", -1.25, 0, 1e-12);
        Checks.AssertPinAt(m, "2", 1.25, 0, 1e-12);
        Assert.Equal("+", m.Pin("1").Function);
        Assert.Equal("-", m.Pin("2").Function);
        Assert.Equal(ContactArea(0.25), m.Pin("1").ContactArea, 12);

        // The body from the board to L; the leads straight down 3.0 below it, up to the recessed seal.
        Assert.Equal(0, m.Body("sleeve").Bounds.Min.Z, 9);
        Assert.Equal(11, m.Body("sleeve").Bounds.Max.Z, 9);
        Solid lead = m.Body("pin1");
        Assert.Equal(-3.0, lead.Bounds.Min.Z, 12);
        Assert.Equal(m.Body("seal").Bounds.Min.Z, lead.Bounds.Max.Z, 12);
        Assert.Equal(Math.PI * 0.0625 * lead.Bounds.Size.Z, lead.MassProperties.Volume, 9);

        // The stripe is on the cathode side, a 70° sector of the sleeve.
        Assert.True(m.Body("stripe").Bounds.Min.X > -1e-9 && m.Body("stripe").Bounds.Max.X > 3.1, $"stripe at {m.Body("stripe").Bounds}");
        double stripe = m.Body("stripe").MassProperties.Volume, sleeve = m.Body("sleeve").MassProperties.Volume;
        Assert.Equal(70.0 / 360, stripe / (stripe + sleeve), 9);
        Assert.Equal(Palette.Default.SleeveStripe, m.Body("stripe").Appearance);

        // A ϕ6.3 can has a vent cross pressed into its aluminium top.
        Assert.Contains(m.Body("top").Faces, f => f.Lineage?.Feature == "vent" && f.Appearance == Palette.Default.CanMarking);
    }

    [Fact]
    public void Lying_capacitors_put_their_holes_on_the_y_axis_with_the_anode_north()
    {
        ComponentModel right = Checks.AssertClean(RadialCapacitor.Electrolytic(8, 11.5, RadialMounting.Right).Build());
        Checks.AssertFillsEnvelope(right);
        Assert.Equal("CAPPRD350W60D800H1150-R", right.Part.Name);
        Checks.AssertPinAt(right, "1", 0, 1.75, 1e-9);
        Checks.AssertPinAt(right, "2", 0, -1.75, 1e-9);
        Assert.Equal("+", right.Pin("1").Function);

        // The body lies along +X from 1.8 (3ϕd) out, resting on the board with its axis at its radius.
        Box3 body = right.Body("sleeve").Bounds;
        Assert.Equal(1.8, body.Min.X, 9);
        Assert.Equal(1.8 + 11.5, body.Max.X, 9);
        Assert.Equal(0, body.Min.Z, 9);
        Assert.Equal(8, body.Max.Z, 9);

        // The stripe faces the cathode, to the south.
        Assert.True(right.Body("stripe").Bounds.Max.Y < 1e-9 && right.Body("stripe").Bounds.Min.Y < -3.9, $"stripe at {right.Body("stripe").Bounds}");

        // Each lead: out of the seal, a 90° bend of radius ϕd onto the hole, down through the board.
        // Pappus: the section's area times the centre line's length.
        Solid lead = right.Body("pin1");
        const double d = 0.6, r = 0.6, recess = 0.3;
        double path = (1.8 + recess - r) + (Math.PI * r / 2) + (4 - r + 3.0);
        Assert.Equal(Math.PI * d * d / 4 * path, lead.MassProperties.Volume, 6);
        Assert.Equal(-d / 2, lead.Bounds.Min.X, 9);
        Assert.Equal(-3.0, lead.Bounds.Min.Z, 9);
        Assert.Contains(lead.Faces, f => f.Surface is TorusGeom);
    }

    [Fact]
    public void Left_and_right_are_mirror_images()
    {
        ComponentModel left = Checks.AssertClean(RadialCapacitor.Electrolytic(5, 11, RadialMounting.Left).Build(), export: false);
        ComponentModel right = RadialCapacitor.Electrolytic(5, 11, RadialMounting.Right).Build();
        Checks.AssertFillsEnvelope(left);
        Assert.Equal("CAPPRD200W50D500H1100-L", left.Part.Name);

        // Every body mirrored across the YZ plane; the anode stays north.
        foreach (PartBody b in left.Part.Bodies)
        {
            Box3 l = b.Solid.Bounds, r = right.Body(b.Name).Bounds;
            Assert.True(l.Min.ApproximatelyEquals(new Vec3(-r.Max.X, r.Min.Y, r.Min.Z), 1e-9) && l.Max.ApproximatelyEquals(new Vec3(-r.Min.X, r.Max.Y, r.Max.Z), 1e-9),
                $"{b.Name}: left {l}, right {r}");
            Assert.Equal(right.Body(b.Name).MassProperties.Volume, b.Solid.MassProperties.Volume, 9);
        }

        Assert.True(left.Body("sleeve").Bounds.Max.X < 0);
        Checks.AssertPinAt(left, "1", 0, 1.0, 1e-9);
        Assert.Equal(-left.Envelope.Bounds.Max.X, right.Envelope.Bounds.Min.X, 12);
    }

    [Fact]
    public void Small_cans_have_no_vent_and_any_part_can_stand_off_the_board()
    {
        RadialCapacitor p = RadialCapacitor.Electrolytic(4, 7) with { Standoff = 0.5 };
        ComponentModel m = Checks.AssertClean(p.Build(), export: false);
        Checks.AssertFillsEnvelope(m);
        Assert.DoesNotContain(m.Body("top").Faces, f => f.Lineage?.Feature == "vent");
        Assert.Equal(0.5, m.Body("sleeve").Bounds.Min.Z, 9);
        Assert.Equal(7.5, m.Envelope.Height, 12);

        ComponentModel lying = Checks.AssertClean((p with { Mounting = RadialMounting.Right }).Build(), export: false);
        Assert.Equal(0.5, lying.Body("sleeve").Bounds.Min.Z, 9);
        Assert.Equal(4.5, lying.Envelope.Height, 12);
    }

    [Fact]
    public void A_cross_vent_lands_exactly_on_its_arm_ends_and_half_widths()
    {
        // Written point by point, not turned with sines, so the file carries no rounding noise.
        ComponentModel m = (RadialCapacitor.Electrolytic(10, 20) with { VentWidth = 0.3 }).Build();
        double[] corners = [.. m.Body("top").Faces.Where(f => f.Lineage?.Feature == "vent").SelectMany(f => f.Loops).SelectMany(l => l.Coedges)
            .SelectMany(c => (double[])[Math.Abs(c.Edge.Start.Point.X), Math.Abs(c.Edge.Start.Point.Y)]).Distinct()];
        Assert.Equal(2, corners.Length);
        Assert.Contains(0.15, corners);
    }

    [Theory]
    [InlineData(VentShape.Y)]
    [InlineData(VentShape.K)]
    public void Radial_vents_take_the_v_chip_shapes(VentShape shape)
    {
        ComponentModel m = Checks.AssertClean((RadialCapacitor.Electrolytic(10, 12.5) with { Vent = shape }).Build());
        Face[] vent = [.. m.Body("top").Faces.Where(f => f.Lineage?.Feature == "vent")];
        Assert.NotEmpty(vent);
        Assert.All(vent, f => Assert.Equal(Palette.Default.CanMarking, f.Appearance));

        // A Y has nine corners: three per arm. A K has eleven: the stem's four, the arms' four tips,
        // and where the arms meet the stem and each other.
        int corners = vent.SelectMany(f => f.Loops).SelectMany(l => l.Coedges).Select(c => c.Edge.Start).Distinct().Count();
        Assert.Equal(shape == VentShape.Y ? 9 : 11, corners);
    }

    [Fact]
    public void Formed_leads_joggle_out_under_the_base_to_the_holes()
    {
        // Rubycon TA style: a ϕ5 can, leads out of the seal at 2.0, formed out to holes 5.0 apart,
        // the can resting on the kinks 2.5 above the board.
        RadialCapacitor p = RadialCapacitor.Electrolytic(5, 11) with { FormedPitch = 5.0 };
        ComponentModel m = Checks.AssertClean(p.Build());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("CAPPRD500W50D500H1100-F200", m.Part.Name);
        Assert.Equal(2.5, m.Body("sleeve").Bounds.Min.Z, 9);

        // The terminals are at the holes: the formed pitch.
        Checks.AssertPinAt(m, "1", -2.5, 0, 1e-6);
        Checks.AssertPinAt(m, "2", 2.5, 0, 1e-6);

        // Each lead leaves the seal at the bulk pitch, reaches the hole and runs on below the board.
        Box3 lead = m.Body("pin2").Bounds;
        Assert.Equal(1.0 - 0.25, lead.Min.X, 6);
        Assert.Equal(2.5 + 0.25, lead.Max.X, 6);
        Assert.Equal(-3.0, lead.Min.Z, 9);
        Assert.Equal(-lead.Max.X, m.Body("pin1").Bounds.Min.X, 6);
        Assert.Contains(m.Body("pin2").Faces, f => f.Surface is TorusGeom);

        // Standing higher, the joggle stays under the base unless formed near the board: then the
        // lead is as long but runs further at the bulk pitch.
        ComponentModel high = Checks.AssertClean((p with { Standoff = 4.0 }).Build(), export: false);
        ComponentModel low = Checks.AssertClean((p with { Standoff = 4.0, FormHeight = 0.3 }).Build(), export: false);
        Assert.Equal(high.Body("pin2").MassProperties.Volume, low.Body("pin2").MassProperties.Volume, 9);
        Assert.True(low.Body("pin2").MassProperties.Centroid.X < high.Body("pin2").MassProperties.Centroid.X - 0.1);

        // Formed in works too.
        ComponentModel inward = Checks.AssertClean((RadialCapacitor.Electrolytic(10, 12.5) with { FormedPitch = 3.5, Standoff = 2.0 }).Build(), export: false);
        Checks.AssertPinAt(inward, "2", 1.75, 0, 1e-6);
        Assert.Equal(2.5 + 0.3, inward.Body("pin2").Bounds.Max.X, 6);
        Assert.Equal(1.75 - 0.3, inward.Body("pin2").Bounds.Min.X, 6);
    }

    [Fact]
    public void A_joggle_steepens_to_fit_a_low_standoff()
    {
        // Panasonic ECE-A figure A: 2.0 formed out to 5.0 within a 1.5 standoff. At 45° the joggle
        // drops about 1.91, so it leans further, just enough to fit, and says so.
        RadialCapacitor p = RadialCapacitor.Electrolytic(5, 11) with { FormedPitch = 5.0, Standoff = 1.5 };
        ComponentModel m = Checks.AssertClean(p.Build());
        UsedDimension angle = Assert.Single(m.Report.Dimensions, d => d.Name == "joggle angle");
        Assert.Equal(Provenance.Derived, angle.Value.Source);
        Assert.Equal(DimensionUnit.Degree, angle.Unit);
        Assert.InRange(angle.Used, 55, 65);
        Assert.Equal(0, m.Report.Dimensions.Single(d => d.Name == "form height").Used, 6);
        Checks.AssertPinAt(m, "2", 2.5, 0, 1e-6);
        Assert.Equal(1.5, m.Body("sleeve").Bounds.Min.Z, 9);

        // Where 45° fits it stays at 45°, as an assumption; a given angle is used as given.
        Assert.Equal(45, (p with { Standoff = 2.5 }).Build().Report.Dimensions.Single(d => d.Name == "joggle angle").Used);
        ComponentModel steep = Checks.AssertClean((p with { JoggleAngle = 80 }).Build(), export: false);
        Assert.Equal(Provenance.Datasheet, steep.Report.Dimensions.Single(d => d.Name == "joggle angle").Value.Source);
        Assert.True(steep.Report.Dimensions.Single(d => d.Name == "form height").Used > 0.3, "a steeper joggle drops less, so ends higher");

        // No lean up to 85° fits under a 0.8 standoff, and a given angle must fit too.
        Assert.Throws<ArgumentException>(() => (p with { Standoff = 0.8 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { JoggleAngle = 45 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { JoggleAngle = 90 }).Build());
    }

    [Fact]
    public void Formed_leads_that_do_not_fit_are_refused()
    {
        RadialCapacitor p = RadialCapacitor.Electrolytic(5, 11) with { FormedPitch = 5.0 };
        Assert.Throws<ArgumentException>(() => (p with { Standoff = 1.0 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { FormHeight = 1.0, JoggleAngle = 45 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { FormHeight = 1.8 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { FormHeight = -0.1 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Mounting = RadialMounting.Left }).Build());
        Assert.Throws<ArgumentException>(() => (p with { FormedPitch = 0.4 }).Build());
    }

    [Fact]
    public void The_report_gives_the_stripe_in_degrees()
    {
        ComponentModel m = RadialCapacitor.Electrolytic(6.3, 11).Build();
        UsedDimension stripe = Assert.Single(m.Report.Dimensions, d => d.Name == "stripe angle");
        Assert.Equal(DimensionUnit.Degree, stripe.Unit);
        Assert.Equal("°", stripe.UnitSymbol);
        Assert.Equal("mm", Assert.Single(m.Report.Dimensions, d => d.Name == "F").UnitSymbol);
        Assert.Contains("stripe angle = 70°  [assumed]", m.Report.ToText(), StringComparison.Ordinal);
        Checks.AssertUnits(m);
    }

    [Theory]
    [InlineData(RadialMounting.Vertical)]
    [InlineData(RadialMounting.Right)]
    public void A_bipolar_part_can_carry_its_stripe_on_both_sides(RadialMounting mounting)
    {
        ComponentModel m = Checks.AssertClean((RadialCapacitor.Electrolytic(8, 11.5, mounting) with { StripeBothSides = true }).Build(), export: mounting == RadialMounting.Vertical);
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(["sleeve", "sleeve 2", "stripe", "stripe 2", "top", "seal", "pin1", "pin2"], m.Part.Bodies.Select(b => b.Name));

        // Two 70° stripes opposite each other, over the cathode and the anode, and two 110° halves of sleeve.
        double s1 = m.Body("stripe").MassProperties.Volume, s2 = m.Body("stripe 2").MassProperties.Volume;
        double total = s1 + s2 + m.Body("sleeve").MassProperties.Volume + m.Body("sleeve 2").MassProperties.Volume;
        Assert.Equal(s1, s2, 9);
        Assert.Equal(70.0 / 360, s1 / total, 9);
        Assert.Equal(110.0 / 360, m.Body("sleeve 2").MassProperties.Volume / total, 9);
        Assert.Equal(Palette.Default.SleeveStripe, m.Body("stripe 2").Appearance);
        Vec3 c1 = m.Body("stripe").MassProperties.Centroid, c2 = m.Body("stripe 2").MassProperties.Centroid;
        if (mounting == RadialMounting.Vertical)
        {
            Assert.True(c1.X > 2 && c2.X < -2, $"stripes at {c1} and {c2}");
        }
        else
        {
            Assert.True(c1.Y < -2 && c2.Y > 2, $"stripes at {c1} and {c2}");
        }

        // Without a stripe the option changes nothing.
        ComponentModel plain = (RadialCapacitor.Electrolytic(8, 11.5) with { StripeAngle = 0, StripeBothSides = true }).Build();
        Assert.Equal(["sleeve", "top", "seal", "pin1", "pin2"], plain.Part.Bodies.Select(b => b.Name));
    }

    [Fact]
    public void Without_a_stripe_or_groove_the_sleeve_is_one_turned_body()
    {
        RadialCapacitor p = RadialCapacitor.Electrolytic(10, 12.5) with { StripeAngle = 0, GrooveRadius = 0, Vent = VentShape.None };
        ComponentModel m = Checks.AssertClean(p.Build(), export: false);
        Assert.DoesNotContain(m.Part.Bodies, b => b.Name == "stripe");
        Assert.DoesNotContain(m.Report.Dimensions, d => d.Name is "groove height" or "vent width");
        Assert.Equal(10, m.Body("sleeve").Bounds.Size.X, 9);
    }

    [Fact]
    public void Turned_parts_take_their_lead_contacts_with_them()
    {
        ComponentModel m = Checks.AssertClean((RadialCapacitor.Electrolytic(6.3, 11, RadialMounting.Right) with { Rotation = 90 }).Build(), export: false);

        // A quarter turn anticlockwise takes the north anode to the west, the body to the north.
        Checks.AssertPinAt(m, "1", -1.25, 0, 1e-12);
        Assert.True(m.Body("sleeve").Bounds.Min.Y > 0);
    }

    [Fact]
    public void Maximum_material_builds_take_the_largest_can()
    {
        ComponentModel m = Checks.AssertClean(RadialCapacitor.Electrolytic(6.3, 11).Build(new ComponentBuildOptions(BuildVariant.MaxMaterial)), export: false);
        Assert.Equal(6.8, m.ActualBounds.Size.X, 9);
        Assert.Equal(6.8, m.Body("sleeve").Bounds.Size.Y, 9);
        Assert.Equal(12.5, m.Envelope.Bounds.Max.Z, 12);
        Checks.AssertPinAt(m, "2", 1.25, 0, 1e-12); // the pitch is the holes', not a size to grow
    }

    [Fact]
    public void Radial_capacitors_reject_parts_that_do_not_fit_together()
    {
        RadialCapacitor ok = RadialCapacitor.Electrolytic(5, 11);
        Assert.Throws<ArgumentException>(() => (ok with { F = 4.5 }).Build());                // leads outside the seal
        Assert.Throws<ArgumentException>(() => (ok with { LeadDiameter = 2.2 }).Build());     // leads touching
        Assert.Throws<ArgumentException>(() => (ok with { L = 1.0 }).Build());                // no room for seal and top
        Assert.Throws<ArgumentException>(() => (ok with { StripeAngle = 180 }).Build());
        Assert.Throws<ArgumentException>(() => (ok with { TopRim = 0.1, TopRound = 0.2 }).Build());
        Assert.Throws<ArgumentException>(() => (ok with { Mounting = RadialMounting.Left, BendRadius = 0.2 }).Build());   // tighter than the wire
        Assert.Throws<ArgumentException>(() => (ok with { Mounting = RadialMounting.Left, BendRadius = 3.0 }).Build());   // wider than the room to the seal
        Assert.Throws<ArgumentOutOfRangeException>(() => RadialCapacitor.Electrolytic(7, 11));
    }

    [Fact]
    public void A_radial_can_can_be_marked_on_its_top_instead_of_its_sleeve()
    {
        // ϕ10 standing: no stripe; the top printed beyond a chord 0.5 (0.1r) toward the cathode (+X),
        // the vent bare within the print and dark outside it.
        RadialCapacitor p = RadialCapacitor.Electrolytic(10, 12.5) with { PolarityMark = RadialPolarityMark.Top };
        ComponentModel m = Checks.AssertClean(p.Build());
        Assert.DoesNotContain(m.Part.Bodies, b => b.Name.StartsWith("stripe", StringComparison.Ordinal));
        Face[] mark = [.. m.Body("top").Faces.Where(f => f.Lineage?.Feature == "polarity mark" && f.Lineage?.Role == FaceRole.Imprint)];
        Assert.NotEmpty(mark);
        Assert.All(mark, f => Assert.Equal(Palette.Default.CanMarking, f.Appearance));
        Assert.Equal(0.5, mark.SelectMany(f => f.Loops[0].Coedges).Min(c => c.StartVertex.Point.X), 9);
        Face[] vent = [.. m.Body("top").Faces.Where(f => f.Lineage?.Feature == "vent" && f.Lineage?.Role == FaceRole.Imprint)];
        Assert.Contains(vent, f => f.Appearance == Palette.Default.Aluminium);
        Assert.Contains(vent, f => f.Appearance == Palette.Default.CanMarking);

        // A narrower band: the chord further out.
        m = Checks.AssertClean((p with { TopMarkInset = 3.0 }).Build(), export: false);
        Assert.Equal(3.0, m.Body("top").Faces.Where(f => f.Lineage?.Feature == "polarity mark").SelectMany(f => f.Loops[0].Coedges).Min(c => c.StartVertex.Point.X), 9);

        // Lying, the mark faces the cathode as the stripe would: toward −Y.
        m = Checks.AssertClean((RadialCapacitor.Electrolytic(8, 11.5, RadialMounting.Right) with { PolarityMark = RadialPolarityMark.Top }).Build(), export: false);
        Assert.All(m.Body("top").Faces.Where(f => f.Lineage?.Feature == "polarity mark").SelectMany(f => f.Loops[0].Coedges), c => Assert.True(c.StartVertex.Point.Y < 0));

        Assert.Throws<ArgumentException>(() => (p with { StripeBothSides = true }).Build());
        Assert.Throws<ArgumentException>(() => (p with { StripeAngle = 70 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { TopMarkInset = 4.5 }).Build());                 // off the top
        Assert.Throws<ArgumentException>(() => (p with { PolarityMark = RadialPolarityMark.Stripe, TopMarkInset = 1.0 }).Build());
    }
}
