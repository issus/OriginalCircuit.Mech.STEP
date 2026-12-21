using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public sealed class BgaTests
{
    /// <summary>The area of the 32-sided polygon a ball's seating contact is drawn as: (n/2) r² sin(2π/n).</summary>
    private static double ContactArea(double radius) => 16 * radius * radius * Math.Sin(Math.PI / 16);

    [Fact]
    public void Fine_pitch_bgas_hang_truncated_spheres_under_a_sawn_body()
    {
        Bga p = Bga.Fbga(4, 4, 0.8, 4, 4);
        ComponentModel m = Checks.AssertClean(p.Build());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("TFBGA-16", m.Part.Name);
        Assert.Equal(16, m.Terminals.Count);

        // A1 at the top left, D4 at the bottom right; the grid centred on the body.
        Checks.AssertPinAt(m, "A1", -1.2, 1.2);
        Checks.AssertPinAt(m, "A4", 1.2, 1.2);
        Checks.AssertPinAt(m, "D4", 1.2, -1.2);

        // Each ball is a sphere of Ø0.45 standing on the plane, cut by its pad at A1 = 0.30 (above its
        // equator, so it keeps its full diameter): a cap of height h on radius R, V = πh²(3R − h)/3.
        const double r = 0.225, h = 0.30;
        Solid a1 = m.Body("ball A1");
        Assert.True(a1.Bounds.Min.ApproximatelyEquals(new Vec3(-1.2 - r, 1.2 - r, 0), 1e-12), $"{a1.Bounds}");
        Assert.True(a1.Bounds.Max.ApproximatelyEquals(new Vec3(-1.2 + r, 1.2 + r, h), 1e-12), $"{a1.Bounds}");
        Assert.Equal(Math.PI * h * h * ((3 * r) - h) / 3, a1.MassProperties.Volume, 12);
        Assert.Equal(ContactArea(r), m.Pin("B2").ContactArea, 12);
        Assert.Equal(Palette.Default.Tin, m.Body("ball A1").Appearance);

        // The substrate sits on the balls; the sawn cap fills it to A.
        Assert.Equal(h, m.Body("substrate").Bounds.Min.Z, 12);
        Assert.Equal(m.Body("substrate").Bounds.Max.Z, m.Body("cap").Bounds.Min.Z, 12);
        Assert.Equal(1.20, m.Body("cap").Bounds.Max.Z, 12);
        Assert.Equal(4, m.Body("cap").Bounds.Size.X, 12);
        Assert.Contains(m.Body("cap").Faces, f => f.Lineage?.Feature == "pin1dot" && f.Appearance == Palette.Default.Marking);
        Assert.Contains(m.Report.Assumptions, d => d.Name == "substrate thickness");
    }

    [Fact]
    public void Balls_cut_below_their_equator_are_as_wide_as_their_pads()
    {
        var p = Bga.Fbga(3, 3, 0.5, 2, 2) with { A1 = 0.12, BallDiameter = 0.30 };
        ComponentModel m = Checks.AssertClean(p.Build());
        double r = 0.15, pad = Math.Sqrt((r * r) - ((r - 0.12) * (r - 0.12)));
        Assert.Equal(2 * pad, m.Body("ball B2").Bounds.Size.X, 12);
        Assert.Equal(ContactArea(pad), m.Pin("B2").ContactArea, 12);
    }

    [Fact]
    public void The_family_follows_the_jesd30_profile_and_pitch()
    {
        Assert.Equal("VFBGA", (Bga.Fbga(4, 4, 0.5, 3, 3) with { A = new Dim(0.82, Max: 1.00) }).Family);
        Assert.Equal("WFBGA", (Bga.Fbga(4, 4, 0.5, 3, 3) with { A = 0.75 }).Family);
        Assert.Equal("LFBGA", (Bga.Fbga(4, 4, 0.8, 4, 4) with { A = Dim.Range(1.2, 1.4, 1.3) }).Family);
        Assert.Equal("LBGA", (Bga.Fbga(4, 4, 1.0, 5, 5) with { A = 1.5 }).Family);
        Assert.Equal("BGA", (Bga.Fbga(4, 4, 1.0, 5, 5) with { A = 2.0 }).Family);
        Assert.Equal("PBGA", Bga.Pbga(10, 10, 15).Family);
        Assert.Equal("FCBGA", Bga.FlipChip(10, 10, 12).Family);
        Assert.Equal("WLCSP", Bga.Wlcsp(3, 3, 0.4, 1.4, 1.4).Family);
        Assert.Equal("CSP", (Bga.Fbga(4, 4, 0.5, 3, 3) with { Kind = "CSP" }).Family);
    }

    [Fact]
    public void Rings_staggers_populated_and_omitted_blocks_thin_the_grid()
    {
        // 10 × 10, two rings (64), the centre 2 × 2 put back (68), then the corner block A1:B2 taken out (64).
        var ringed = Bga.Fbga(10, 10, 0.5, 6, 6) with { Rings = 2, Populate = ["E5:F6"], Omit = ["B2:A1"] };
        ComponentModel m = Checks.AssertClean(ringed.Build(), export: false);
        string[] names = [.. m.Terminals.Select(t => t.Name)];
        Assert.Equal(64, names.Length);
        Assert.Contains("E5", names);
        Assert.Contains("F6", names);
        Assert.DoesNotContain("D4", names);
        Assert.DoesNotContain("A2", names);
        Assert.Contains("A3", names);
        Assert.Equal("TFBGA-64", m.Part.Name);

        // Chequerboard: A1, A3, B2, … — 13 of a 5 × 5 grid.
        ComponentModel staggered = Checks.AssertClean((Bga.Wlcsp(5, 5, 0.4, 2.1, 2.1) with { Staggered = true }).Build(), export: false);
        Assert.Equal(13, staggered.Terminals.Count);
        Assert.Contains(staggered.Terminals, t => t.Name == "B2");
        Assert.DoesNotContain(staggered.Terminals, t => t.Name == "A2");
    }

    [Fact]
    public void Memory_style_arrays_drop_whole_columns_and_take_their_own_row_pitch()
    {
        // A DDR3 ×16 layout: 9 × 16 at 0.8, the middle three columns empty.
        var p = Bga.Fbga(16, 9, 0.8, 13, 7.5) with { Omit = ["A4:T6"], RowPitch = 0.8, D1 = 12.0, E1 = 6.4 };
        ComponentModel m = Checks.AssertClean(p.Build(), export: false);
        Assert.Equal(96, m.Terminals.Count);
        Checks.AssertPinAt(m, "T9", 3.2, -6.0);
        Assert.DoesNotContain(m.Terminals, t => t.Name == "K5");

        ComponentModel wide = Checks.AssertClean((p with { RowPitch = 0.65, D1 = null, D = 11 }).Build(), export: false);
        Checks.AssertPinAt(wide, "T9", 3.2, -7.5 * 0.65);
    }

    [Fact]
    public void Overmoulded_caps_stop_short_of_the_substrate_and_are_drafted()
    {
        Bga p = Bga.Pbga(8, 8, 12, 1.27) with { CornerChamfer = 0.8, Pin1 = Pin1Mark.Dimple };
        ComponentModel m = Checks.AssertClean(p.Build(), export: false);
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("PBGA-64", m.Part.Name);

        // A 9.0 cap (12 − 2 × 1.5) on the 0.56 substrate, narrowing upwards by its 10° draft.
        Solid cap = m.Body("cap");
        Assert.Equal(9.0, cap.Bounds.Size.X, 9);
        Assert.Equal(0.60 + 0.56, cap.Bounds.Min.Z, 12);
        Assert.Equal(2.33, cap.Bounds.Max.Z, 12);
        Assert.Contains(cap.Faces, f => f.Lineage?.Feature == "pin1" && f.Appearance == Palette.Default.Marking);
        Assert.Contains(m.Report.Assumptions, d => d.Name == "cap draft" && d.Used == 10);

        // The A1 corner of the substrate is chamfered: its plan area is short by c²/2.
        double area = (12 * 12) - (0.8 * 0.8 / 2);
        Assert.Equal(area * 0.56, m.Body("substrate").MassProperties.Volume, 9);
    }

    [Fact]
    public void Flip_chip_packages_carry_a_lid_or_a_bare_die()
    {
        ComponentModel lidded = Checks.AssertClean(Bga.FlipChip(6, 6, 8).Build(), export: false);
        Checks.AssertFillsEnvelope(lidded);
        Assert.Equal("FCBGA-36", lidded.Part.Name);
        Solid lid = lidded.Body("lid");
        Assert.Equal(Palette.Default.Lid, lid.Appearance);
        Assert.True(lid.Bounds.Size.X < 8 - 0.5, $"lid {lid.Bounds.Size.X} wide");
        Assert.Equal(0.50 + 1.15, lid.Bounds.Min.Z, 12);
        Assert.Contains(lid.Faces, f => f.Lineage?.Feature == "pin1dot" && f.Appearance == Palette.Default.LidMarking);

        ComponentModel bare = Checks.AssertClean(Bga.FlipChip(6, 6, 8, lid: false).Build(), export: false);
        Solid die = bare.Body("die");
        Assert.Equal(Palette.Default.Silicon, die.Appearance);
        Assert.Equal(3.2, die.Bounds.Size.X, 12);
        Assert.Equal(0.85, die.Bounds.Size.Z, 12);
        Assert.DoesNotContain(die.Faces, f => f.Lineage?.Feature is "pin1dot" or "pin1");
        Assert.Equal(3.2 * 3.2 * 0.85, die.MassProperties.Volume, 9);
    }

    [Fact]
    public void Wafer_level_packages_are_their_die_with_a_backside_coating()
    {
        ComponentModel m = Checks.AssertClean(Bga.Wlcsp(3, 3, 0.4, 1.4, 1.4).Build());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("WLCSP-9", m.Part.Name);
        Assert.Equal(["die", "coating"], m.Part.Bodies.Take(2).Select(b => b.Name));
        Assert.Equal(0.17, m.Body("die").Bounds.Min.Z, 12);
        Assert.Equal(0.50 - 0.025, m.Body("coating").Bounds.Min.Z, 12);
        Assert.Contains(m.Body("coating").Faces, f => f.Lineage?.Feature == "pin1dot");
        Assert.Throws<ArgumentException>(() => (Bga.Wlcsp(3, 3, 0.4, 1.4, 1.4) with { SubstrateThickness = 0.1 }).Build());
    }

    [Fact]
    public void A_grid_can_sit_off_the_body_centre()
    {
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.OffsetGridWlcsp());
        Checks.AssertFillsEnvelope(m);

        // The body stays centred; column 1 is 0.43 in from −X and row A 0.37 down from +Y.
        Box3 die = m.Body("die").Bounds;
        Assert.Equal(-1.0, die.Min.X, 12);
        Assert.Equal(1.0, die.Max.Y, 12);
        Checks.AssertPinAt(m, "A1", -1.0 + 0.43, 1.0 - 0.37, 1e-9);
        Checks.AssertPinAt(m, "D4", -1.0 + 0.43 + 1.2, 1.0 - 0.37 - 1.2, 1e-9);

        // One offset alone moves only its own axis; a centred one matches no offset.
        Bga p = Bga.Wlcsp(4, 4, 0.40, 2.0, 2.0);
        Checks.AssertPinAt(Checks.AssertClean((p with { FirstColumnOffset = 0.43 }).Build(), export: false), "A1", -0.57, 0.6, 1e-9);
        ComponentModel centred = p.Build(), placed = (p with { FirstColumnOffset = 0.4, FirstRowOffset = 0.4 }).Build();
        Assert.All(centred.Terminals, t => Assert.True(t.Position.DistanceTo(placed.Pin(t.Name).Position) < 1e-12));

        // Balls must stay inside the body, and the offsets apply only to a grid.
        Assert.Throws<ArgumentException>(() => (p with { FirstColumnOffset = 0.1 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { FirstRowOffset = 0.75 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Rows = 0, Columns = 0, Balls = [new("1", 0, 0)], FirstRowOffset = 0.4 }).Build());
    }

    [Fact]
    public void Explicit_balls_go_where_they_are_put()
    {
        var p = new Bga
        {
            D = 2, E = 3, A = 0.8, A1 = 0.2, BallDiameter = 0.3,
            Balls = [new("VDD", -1, 0.5), new("GND", 1, -0.5), new("OUT", 0, 0)],
        };
        ComponentModel m = Checks.AssertClean(p.Build());
        Assert.Equal("WBGA-3", m.Part.Name);
        Checks.AssertPinAt(m, "GND", 1, -0.5);
        Assert.Equal("ball OUT", m.Pin("OUT").Body);
        Assert.Throws<ArgumentException>(() => (p with { Balls = [new("1", 1.4, 0)] }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Balls = [new("1", 0, 0), new("2", 0.29, 0)] }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Balls = [new("1", 0, 0), new("1", 0.5, 0)] }).Build());
    }

    [Fact]
    public void Balls_turn_with_the_part()
    {
        ComponentModel plain = Bga.Fbga(4, 4, 0.8, 4, 4).Build(), turned = (Bga.Fbga(4, 4, 0.8, 4, 4) with { Rotation = 90 }).Build();
        Checks.AssertClean(turned, export: false);

        // A quarter turn anticlockwise takes A1 from the top left to the bottom left, its contact with it.
        Checks.AssertPinAt(turned, "A1", -1.2, -1.2, 1e-12);
        Vec3 centre = turned.Body("ball A1").Bounds.Center;
        Checks.AssertPinAt(turned, "A1", centre.X, centre.Y, 1e-12);
        Assert.Equal(plain.Pin("A1").ContactArea, turned.Pin("A1").ContactArea, 12);
    }

    [Fact]
    public void Maximum_material_builds_take_the_largest_balls_and_body()
    {
        ComponentModel m = Checks.AssertClean(Bga.Fbga(4, 4, 0.8, 4, 4).Build(new ComponentBuildOptions(BuildVariant.MaxMaterial)), export: false);
        Assert.Equal(0.50, m.Body("ball A1").Bounds.Size.X, 12);
        Assert.Equal(0.35, m.Body("ball A1").Bounds.Size.Z, 12);
        Assert.Equal(4.1, m.Envelope.Length, 12);
    }

    [Fact]
    public void A_body_given_as_a1_plus_a2_falls_short_of_a_larger_maximum_height_with_a_warning()
    {
        var p = Bga.Fbga(13, 13, 0.4, 6, 6) with { A = new Dim(0.82, Max: 1.00), A1 = new Dim(0.20, Min: 0.11), A2 = 0.62, BallDiameter = 0.26 };
        ComponentModel m = p.Build(new ComponentBuildOptions(BuildVariant.MaxMaterial));
        Assert.Equal(1.00, m.Envelope.Height, 12);
        Assert.Equal(0.82, m.ActualBounds.Max.Z, 12);
        Assert.Contains(m.Report.Warnings, w => w.Contains("in Z, short of the envelope", StringComparison.Ordinal));
    }

    [Fact]
    public void Simplified_builds_leave_off_the_mark_and_rounds()
    {
        ComponentModel m = Bga.Pbga(8, 8, 12).Build(new ComponentBuildOptions(Detail: DetailLevel.Simplified));
        Assert.DoesNotContain(m.Body("cap").Faces, f => f.Lineage?.Feature is "pin1dot" or "top round");
        Assert.DoesNotContain(m.Body("cap").Faces, f => f.Surface is CylinderGeom or TorusGeom);
    }

    [Fact]
    public void Bgas_reject_inconsistent_drawings()
    {
        Bga ok = Bga.Fbga(4, 4, 0.8, 4, 4);
        Assert.Throws<ArgumentException>(() => (ok with { A1 = 0.45 }).Build());                     // ball no taller than its diameter
        Assert.Throws<ArgumentException>(() => (ok with { A2 = 1.0 }).Build());                      // A1 + A2 over A
        Assert.Throws<ArgumentException>(() => (ok with { BallDiameter = 0.9 }).Build());            // overlapping balls (0.85 wide at the pad)
        Assert.Throws<ArgumentException>(() => (ok with { D = 2.5 }).Build());                       // balls off the body
        Assert.Throws<ArgumentException>(() => (ok with { D1 = 2.0 }).Build());                      // D1 is 3 × 0.8
        Assert.Throws<ArgumentException>(() => (ok with { Omit = ["E1"] }).Build());                 // no row E in a 4-row grid
        Assert.Throws<ArgumentException>(() => (ok with { Omit = ["A1:B2:C3"] }).Build());
        Assert.Throws<ArgumentException>(() => (ok with { Omit = ["A1:D4"] }).Build());              // nothing left
        Assert.Throws<ArgumentException>(() => (ok with { CornerChamfer = 1.4 }).Build());           // cuts into A1 (clear up to 1.6 − 0.225√2)
        Assert.Throws<ArgumentException>(() => (ok with { CapD = 4.5 }).Build());                    // cap over the substrate
        Assert.Throws<ArgumentException>(() => (ok with { SubstrateThickness = 0.9 }).Build());      // no room for the cap
        Assert.Throws<ArgumentException>(() => (ok with { CoatingThickness = 0.02 }).Build());       // coatings are for wafer level
        Assert.Throws<ArgumentException>(() => (ok with { Rows = 0 }).Build());
        Assert.Throws<ArgumentOutOfRangeException>(() => Bga.Fbga(4, 4, 0.6, 4, 4));
    }

    [Theory]
    [InlineData("A1", 0, 0)]
    [InlineData("H4", 7, 3)]
    [InlineData("J1", 8, 0)]
    [InlineData("Y2", 19, 1)]
    [InlineData("AA1", 20, 0)]
    [InlineData("bb10", 41, 9)]
    public void Grid_names_read_back_to_their_row_and_column(string name, int row, int column)
    {
        Assert.True(Bga.TryParseBallName(name, out int r, out int c));
        Assert.Equal((row, column), (r, c));
        Assert.Equal(name.ToUpperInvariant(), Bga.BallName(row, column));
    }

    [Theory]
    [InlineData("I1")]
    [InlineData("A0")]
    [InlineData("1A")]
    [InlineData("ABC1")]
    [InlineData("A")]
    [InlineData("A-1")]
    public void Names_jedec_does_not_use_are_not_grid_names(string name) => Assert.False(Bga.TryParseBallName(name, out _, out _));

    [Fact]
    public void The_a1_mark_can_be_placed_anywhere_on_the_top()
    {
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.SideMarkWlcsp());
        Checks.AssertFillsEnvelope(m);
        Checks.AssertPinAt(m, "C1", -0.2, -0.2);
        Assert.True(NoLeadPackageTests.DotCentre(m.Body("die")).ApproximatelyEquals(new Vec2(-0.33, -0.20), 1e-9));

        // Unset, it stays in the A1 corner and the part is unchanged; set, it keeps the corner
        // mark's margin (0.06 + 0.076) from the edges.
        Bga p = new() { Construction = BgaConstruction.WaferLevel, D = 1.55, E = 0.95, A = 0.50, A1 = 0.17, BallDiameter = 0.25, Pitch = 0.40, Rows = 4, Columns = 2, Pin1Diameter = 0.12 };
        Assert.Equal(p.Build().ToStep().ToText(), (p with { Pin1At = null }).Build().ToStep().ToText());
        Assert.True(NoLeadPackageTests.DotCentre(p.Build().Body("die")).ApproximatelyEquals(new Vec2(-0.475 + 0.136, 0.775 - 0.136), 1e-9));
        Assert.True(NoLeadPackageTests.DotCentre((p with { Pin1At = new Vec2(0.339, -0.639) }).Build().Body("die")).ApproximatelyEquals(new Vec2(0.339, -0.639), 1e-9));
        Assert.Throws<ArgumentException>(() => (p with { Pin1At = new Vec2(-0.35, 0) }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Pin1At = new Vec2(0, 0.65) }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Pin1 = Pin1Mark.None, Pin1At = new Vec2(0, 0) }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Pin1 = Pin1Mark.Band, Pin1At = new Vec2(0, 0) }).Build());

        // On a moulded part, it keeps clear of the A1 index chamfer as well as the edges.
        Bga f = Bga.Fbga(4, 4, 0.8, 4, 4) with { CornerChamfer = 0.5, Pin1Diameter = 0.3 };
        Assert.True(NoLeadPackageTests.DotCentre(Checks.AssertClean((f with { Pin1At = new Vec2(-1.5, 0) }).Build(), export: false).Body("cap")).ApproximatelyEquals(new Vec2(-1.5, 0), 1e-9));
        Assert.Throws<ArgumentException>(() => (f with { Pin1At = new Vec2(-1.5, 1.5) }).Build());
    }

    [Fact]
    public void A_window_bga_can_have_an_encapsulant_strip_underneath()
    {
        // The strip: 1.8 wide, from the substrate's underside (A1) down 0.155, between the balls.
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.WindowFbga96());
        Checks.AssertFillsEnvelope(m);
        Box3 strip = m.Body("strip").Bounds;
        Assert.Equal(1.8, strip.Max.X - strip.Min.X, 9);
        Assert.Equal(0.35 - 0.155, strip.Min.Z, 9);
        Assert.Equal(0.35, strip.Max.Z, 9);
        Assert.Equal(11.2, strip.Max.Y - strip.Min.Y, 9);

        // Into the balls, as high as A1, its height alone, or under a wafer-level die: rejected.
        Bga p = new() { D = 13.0, E = 7.5, A = 1.2, A1 = 0.35, BallDiameter = 0.45, Pitch = 0.8, Rows = 16, Columns = 9, Omit = ["A4:T6"] };
        Assert.Throws<ArgumentException>(() => (p with { UndersideStripWidth = 3.0 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { UndersideStripWidth = 1.8, UndersideStripHeight = 0.35 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { UndersideStripHeight = 0.1 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Construction = BgaConstruction.WaferLevel, UndersideStripWidth = 1.8 }).Build());
    }

    [Fact]
    public void A_lid_can_have_a_stepped_flange()
    {
        // Below the step the lid is the 20 x 20 flange; above it, the 15 x 15 top.
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.FlangedLidFcbga());
        Checks.AssertFillsEnvelope(m);
        Solid lid = m.Body("lid");
        double step = lid.Bounds.Min.Z + 0.5;
        Box3 flange = lid.CutPlane(new Vec3(0, 0, step - 0.01), Vec3.UnitZ).Bounds;
        Box3 raised = lid.CutPlane(new Vec3(0, 0, step + 0.01), -Vec3.UnitZ).Bounds;
        Assert.Equal(20.0, flange.Max.X - flange.Min.X, 6);
        Assert.Equal(15.0, raised.Max.X - raised.Min.X, 6);
        Assert.Equal(15.0, raised.Max.Y - raised.Min.Y, 6);

        // A flange on a moulded cap, as thick as the lid, or a top as large as the lid: rejected.
        Bga p = Bga.FlipChip(19, 19, 21) with { CapD = 20.0, CapE = 20.0 };
        Assert.Throws<ArgumentException>(() => (p with { Construction = BgaConstruction.Moulded, LidFlangeThickness = 0.5 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { LidFlangeThickness = 1.25 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { LidFlangeThickness = 0.5, LidTopD = 20.0 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { LidTopD = 15.0 }).Build());
    }
}
