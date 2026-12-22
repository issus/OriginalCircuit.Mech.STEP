using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public sealed class PinHeaderTests
{
    [Fact]
    public void A_vertical_header_has_its_posts_through_the_insulator_and_board()
    {
        // Würth 61300621121: 2 × 3 at 2.54, posts 0.64 square, 6.0 above a 2.54 insulator, 3.0 below the board.
        ComponentModel m = Checks.AssertClean(DocumentationExamples.PinHeaderDual());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(["1", "2", "3", "4", "5", "6"], m.Terminals.Select(t => t.Name));

        // Numbered across the rows: 1 top-left, 2 below it, 3 to the right of 1.
        Checks.AssertPinAt(m, "1", -2.54, 1.27);
        Checks.AssertPinAt(m, "2", -2.54, -1.27);
        Checks.AssertPinAt(m, "3", 0, 1.27);
        Checks.AssertPinAt(m, "6", 2.54, -1.27);
        Assert.Equal(0.64 * 0.64, m.Pin("1").ContactArea, 9);

        Box3 body = m.Body("body").Bounds;
        Assert.Equal(7.62, body.Size.X, 9);
        Assert.Equal(5.08, body.Size.Y, 9);
        Assert.Equal(0, body.Min.Z, 9);
        Assert.Equal(2.54, body.Max.Z, 9);

        Box3 pin = m.Body("pin1").Bounds;
        Assert.Equal(-3.0, pin.Min.Z, 9);
        Assert.Equal(8.54, pin.Max.Z, 9);
        Assert.Equal(Palette.Default.Gold, m.Body("pin1").Appearance);

        // The insulator is a block less the posts' holes and two notches on each long side.
        double notches = 2 * 2 * 0.25 * 0.25;
        Assert.Equal(((7.62 * 5.08) - (6 * 0.64 * 0.64) - notches) * 2.54, m.Body("body").MassProperties.Volume, 6);

        // Numbered along the rows instead: 1 to 3 along the top, 4 to 6 along the bottom.
        m = Checks.AssertClean(new PinHeader { Rows = 2, PinsPerRow = 3, Numbering = HeaderNumbering.AlongRows }.Build(), export: false);
        Checks.AssertPinAt(m, "2", 0, 1.27);
        Checks.AssertPinAt(m, "4", -2.54, -1.27);
    }

    [Fact]
    public void A_single_row_of_defaults_takes_the_usual_dimensions()
    {
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.PinHeaderSingle(), export: false);
        Assert.Equal("HDR1X10P254V", m.Part.Name);
        Assert.Equal(10, m.Terminals.Count);
        Checks.AssertPinAt(m, "1", -11.43, 0);
        Checks.AssertPinAt(m, "10", 11.43, 0);
        Assert.Equal(new Box3(new Vec3(-12.7, -1.27, -3.0), new Vec3(12.7, 1.27, 8.54)), m.Envelope.Bounds);
    }

    [Fact]
    public void A_right_angle_header_lies_behind_its_holes_with_its_tails_bent_down()
    {
        // Würth 61300821021: 2 × 4. The first row's pins at 1.27, their tails 1.5 behind the
        // insulator; the second row's at 3.81, 2.54 further back.
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.PinHeaderRightAngle());
        Checks.AssertFillsEnvelope(m);
        Checks.AssertPinAt(m, "1", -3.81, 1.27);
        Checks.AssertPinAt(m, "2", -3.81, -1.27);
        Assert.Equal(0.64 * 0.64, m.Pin("2").ContactArea, 9);

        Box3 body = m.Body("body").Bounds;
        Assert.Equal(1.27 + 1.5, body.Min.Y, 9);
        Assert.Equal(1.27 + 1.5 + 2.54, body.Max.Y, 9);
        Assert.Equal(0, body.Min.Z, 9);
        Assert.Equal(5.08, body.Max.Z, 9);

        // Pin 1: level at 1.27 out to 6.0 past the front, down to 3.0 below the board.
        Box3 pin1 = m.Body("pin1").Bounds;
        Assert.Equal(1.27 + 0.32, pin1.Max.Z, 9);
        Assert.Equal(-3.0, pin1.Min.Z, 9);
        Assert.Equal(5.31 + 6.0, pin1.Max.Y, 9);
        Assert.Equal(1.27 - 0.32, pin1.Min.Y, 9);
        Assert.Equal(3.81 + 0.32, m.Body("pin2").Bounds.Max.Z, 9);
        Assert.Equal(-1.27 - 0.32, m.Body("pin2").Bounds.Min.Y, 9);
        Assert.Contains(m.Body("pin1").Faces, f => f.Surface is not PlaneGeom);
    }

    [Fact]
    public void A_surface_mount_header_stands_on_feet_that_alternate_or_run_outward()
    {
        // One row: pin 1's foot toward +Y, pin 2's toward −Y, 2.27 from the post's centre.
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.PinHeaderSmd());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("HDR1X08P254V-SMD", m.Part.Name);
        (Vec2 min, Vec2 max) = m.Pin("1").ContactBounds;
        Assert.Equal(-0.32, min.Y, 9);
        Assert.Equal(2.27, max.Y, 9);
        Assert.Equal(-2.27, m.Pin("2").ContactBounds.Min.Y, 9);
        Assert.Equal(0.64 * (2.27 + 0.32), m.Pin("1").ContactArea, 9);
        Assert.Equal(0.64, m.Body("body").Bounds.Min.Z, 9);
        Assert.Equal(0, m.Body("pin1").Bounds.Min.Z, 9);

        // Two rows: each row's feet outward.
        m = Checks.AssertClean(DocumentationSnippets.PinHeaderSmdDual(), export: false);
        Assert.Equal(1.27 + 2.27, m.Pin("1").ContactBounds.Max.Y, 9);
        Assert.Equal(-1.27 - 2.27, m.Pin("2").ContactBounds.Min.Y, 9);
        Assert.Equal(-1.27 - 2.27, m.Pin("4").ContactBounds.Min.Y, 9);
    }

    [Fact]
    public void A_pin_header_rejects_what_it_cannot_make()
    {
        var p = new PinHeader { Rows = 2, PinsPerRow = 4 };
        p.Build();
        Assert.Throws<ArgumentException>(() => (p with { PinsPerRow = 0 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Rows = 0 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { PinSize = 2.6 }).Build());                     // wider than the pitch
        Assert.Throws<ArgumentException>(() => (p with { TipChamfer = 0.32 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { BodyLength = 7.0 }).Build());                  // shorter than the posts' span
        Assert.Throws<ArgumentException>(() => (p with { BodyWidth = 2.0 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { NotchDepth = 1.0 }).Build());                  // into the posts
        Assert.Throws<ArgumentException>(() => (p with { TailLength = 0.1 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { FootLength = 2.0 }).Build());                  // feet on a through-hole header
        Assert.Throws<ArgumentException>(() => (p with { TailOffset = 1.5 }).Build());                  // only for right angle
        Assert.Throws<ArgumentException>(() => (p with { Style = HeaderStyle.RightAngle, BendRadius = 2.0 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Style = HeaderStyle.RightAngle, BendRadius = 0.3 }).Build());

        var smd = p with { Mount = HeaderMount.SurfaceMount };
        smd.Build();
        Assert.Throws<ArgumentException>(() => (smd with { Style = HeaderStyle.RightAngle, BendRadius = 0.7 }).Build()); // onto the foot
        Assert.Throws<ArgumentException>(() => (smd with { Style = HeaderStyle.RightAngle, FootLength = 1.5 }).Build()); // into the body
        Assert.Throws<ArgumentException>(() => (smd with { RowMounts = [HeaderMount.SurfaceMount] }).Build());
        Assert.Throws<ArgumentException>(() => (smd with { Rows = 3, RowMounts = [HeaderMount.ThroughHole, HeaderMount.SurfaceMount, HeaderMount.ThroughHole] }).Build());
        Assert.Throws<ArgumentException>(() => (p with { CapLength = 6.0, CapWidth = 5.08 }).Build());           // no height
        Assert.Throws<ArgumentException>(() => (p with { CapLength = 6.0, CapWidth = 5.08, CapHeight = 5.0 }).Build()); // below the tips
        Assert.Throws<ArgumentException>(() => (p with { CapLength = 6.0, CapWidth = 5.08, CapHeight = 8.0, CapThickness = 1.0 }).Build()); // floating
        Assert.Throws<ArgumentException>(() => (p with { Style = HeaderStyle.RightAngle, CapLength = 6.0, CapWidth = 5.08, CapHeight = 8.0 }).Build());
        Assert.Throws<ArgumentException>(() => (smd with { Rows = 3 }).Build());
        Assert.Throws<ArgumentException>(() => (smd with { TailLength = 3.0 }).Build());
        Assert.Throws<ArgumentException>(() => (smd with { BodyStandoff = 0.3 }).Build());              // down on the feet
        Assert.Throws<ArgumentException>(() => (smd with { FootLength = 1.0 }).Build());                // under the insulator
    }

    [Fact]
    public void A_surface_mount_right_angle_header_bends_its_legs_down_onto_feet()
    {
        // 2 × 5 on the board, the bend fitted so the first row's leg (1.27 up) lands on its foot.
        // The first row's feet run toward the body, the second row's away.
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.PinHeaderSmdRightAngle());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("HDR2X05P254R-SMD", m.Part.Name);
        Assert.Equal(0, m.Body("body").Bounds.Min.Z, 9);
        Assert.Equal(0, m.Body("pin1").Bounds.Min.Z, 9);
        (Vec2 min, Vec2 max) = m.Pin("1").ContactBounds;
        Assert.Equal(1.27 - 0.32, min.Y, 9);
        Assert.Equal(1.27 + 1.0, max.Y, 9);
        Assert.Equal(-1.27 - 1.0, m.Pin("2").ContactBounds.Min.Y, 9);
        Assert.Equal(-1.27 + 0.32, m.Pin("2").ContactBounds.Max.Y, 9);
        Assert.Equal(0.64 * 1.32, m.Pin("2").ContactArea, 9);

        // One row: every foot away from the body.
        m = Checks.AssertClean(new PinHeader { Mount = HeaderMount.SurfaceMount, Style = HeaderStyle.RightAngle, PinsPerRow = 4 }.Build(), export: false);
        Assert.All(m.Terminals, t => Assert.Equal(-1.0, t.ContactBounds.Min.Y, 9));
    }

    [Fact]
    public void A_mixed_header_has_feet_on_some_rows_and_tails_on_others()
    {
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.PinHeaderMixed());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("HDR3X05P254V-MIX", m.Part.Name);
        Assert.Equal(0.64, m.Body("body").Bounds.Min.Z, 9);                    // on the outer rows' feet
        Assert.Equal(0, m.Body("pin1").Bounds.Min.Z, 9);
        Assert.Equal(-3.0, m.Body("pin2").Bounds.Min.Z, 9);
        Assert.Equal(0.64 * 0.64, m.Pin("2").ContactArea, 9);
        Assert.Equal(2.54 + 2.27, m.Pin("1").ContactBounds.Max.Y, 9);       // outward, 1.0 past the insulator
        Assert.Equal(-2.54 - 2.27, m.Pin("3").ContactBounds.Min.Y, 9);
    }

    [Fact]
    public void A_pick_and_place_cap_stands_over_the_posts()
    {
        // Harwin M20-877: the cap's top 6.90 above the insulator (4.13 up), the posts' tips 0.1 into its plate.
        ComponentModel m = Checks.AssertClean(DocumentationExamples.PinHeaderCapped());
        Checks.AssertFillsEnvelope(m);
        Box3 cap = m.Body("cap").Bounds;
        Assert.Equal(10.0, cap.Size.X, 9);
        Assert.Equal(5.08, cap.Size.Y, 9);
        Assert.Equal(4.13, cap.Min.Z, 9);
        Assert.Equal(11.03, cap.Max.Z, 9);
        Assert.Equal(11.03, m.Envelope.Bounds.Max.Z, 9);

        // The stem and plate are holed for the four posts under them, up to the posts' tips.
        double solid = (10.0 * 5.08 * 1.2) + (10.0 * 2.1 * (6.90 - 1.2));
        double holes = 4 * 0.64 * 0.64 * 5.80;
        Assert.Equal(solid - holes, m.Body("cap").MassProperties.Volume, 6);

        // Without a stem the plate rests on the tips.
        var plain = new PinHeader { PinsPerRow = 4, CapLength = 6.0, CapWidth = 5.08, CapHeight = 7.0 };
        m = Checks.AssertClean(plain.Build(), export: false);
        Assert.Equal(2.54 + 6.0, m.Body("cap").Bounds.Min.Z, 9);
        Assert.Equal(6.0 * 5.08 * 1.0, m.Body("cap").MassProperties.Volume, 6);
    }

    [Fact]
    public void A_header_can_be_gold_where_it_mates_and_tin_on_its_tails()
    {
        static IEnumerable<Vec3> Corners(Face f) => f.Loops.SelectMany(l => l.Coedges).Select(c => c.Edge.Start.Point);

        // Vertical: tin below the insulator's underside (0), gold above it (the hidden part inside
        // the insulator keeps PinColour, gold by default).
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.PinHeaderTwoFinish());
        Checks.AssertFillsEnvelope(m);
        IReadOnlyList<Face> faces = m.Body("pin1").Faces;
        Face[] gold = [.. faces.Where(f => f.Appearance == Palette.Default.Gold)], tin = [.. faces.Where(f => f.Appearance == Palette.Default.Tin)];
        Assert.NotEmpty(gold);
        Assert.NotEmpty(tin);
        Assert.All(gold.SelectMany(Corners), p => Assert.True(p.Z >= -1e-9));
        Assert.Contains(gold, f => Corners(f).All(p => p.Z >= 8.54 - 1e-9));
        Assert.All(tin.SelectMany(Corners), p => Assert.True(p.Z <= 1e-9));
        Assert.Equal(-3.0, m.Body("pin1").Bounds.Min.Z, 9);

        // Right angle: gold out of the front, tin from the rear (bend and tail).
        m = Checks.AssertClean(new PinHeader { Style = HeaderStyle.RightAngle, Rows = 2, PinsPerRow = 3, MatingColour = Palette.Default.Gold, TailColour = Palette.Default.Tin }.Build(), export: false);
        faces = m.Body("pin2").Faces;
        Assert.All(faces.Where(f => f.Appearance == Palette.Default.Gold).SelectMany(Corners), p => Assert.True(p.Y >= 1.27 + 1.5 - 1e-9));
        Assert.Contains(faces, f => f.Appearance == Palette.Default.Tin && f.Surface is not PlaneGeom);

        // Surface mount: the feet are tin; only the tail colour given, the mating part keeps PinColour.
        m = Checks.AssertClean(new PinHeader { Mount = HeaderMount.SurfaceMount, PinsPerRow = 4, TailColour = Palette.Default.Tin }.Build(), export: false);
        faces = m.Body("pin1").Faces;
        Assert.Contains(faces, f => f.Appearance == Palette.Default.Tin && Corners(f).All(p => p.Z <= 1e-9));
        Assert.Contains(faces, f => f.Appearance == Palette.Default.Gold && Corners(f).All(p => p.Z >= 3.18 - 1e-9));
    }

    [Fact]
    public void A_surface_mount_rows_feet_can_be_turned_either_way()
    {
        // Two right-angle rows 2.00 apart, both feet running 1.0 to −Y from legs at 1.0 and −1.0.
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.PinHeaderFeetAway());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(0, m.Pin("1").ContactBounds.Min.Y, 9);
        Assert.Equal(1.25, m.Pin("1").ContactBounds.Max.Y, 9);
        Assert.Equal(-2.0, m.Pin("2").ContactBounds.Min.Y, 9);
        Assert.Equal(-2.0, m.Envelope.Bounds.Min.Y, 9);

        // One vertical row, every foot to −Y.
        m = Checks.AssertClean(DocumentationSnippets.PinHeaderOneSidedFeet());
        Checks.AssertFillsEnvelope(m);
        Assert.All(m.Terminals, t => Assert.Equal(-2.27, t.ContactBounds.Min.Y, 9));
        Assert.All(m.Terminals, t => Assert.Equal(0.32, t.ContactBounds.Max.Y, 9));
        Assert.Equal(1.27, m.Envelope.Bounds.Max.Y, 9);

        // One right-angle row: the feet run away from the insulator.
        m = Checks.AssertClean(DocumentationSnippets.PinHeaderSmdRightAngleSingle());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(-1.0, m.Pin("1").ContactBounds.Min.Y, 9);
        Assert.Equal(0, m.Body("pin1").Bounds.Min.Z, 9);

        // Feet that meet the next row, a direction missing, or directions on a through-hole header.
        var p = new PinHeader { Mount = HeaderMount.SurfaceMount, Style = HeaderStyle.RightAngle, Rows = 2, PinsPerRow = 5, Pitch = 2.0, PinSize = 0.5, FootDirections = [HeaderFootDirection.NegativeY, HeaderFootDirection.NegativeY] };
        Assert.Throws<ArgumentException>(() => (p with { FootLength = 1.9 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { FootDirections = [HeaderFootDirection.NegativeY] }).Build());
        Assert.Throws<ArgumentException>(() => new PinHeader { PinsPerRow = 4, FootDirections = [HeaderFootDirection.PositiveY] }.Build());
        Assert.Throws<ArgumentException>(() => new PinHeader { Mount = HeaderMount.SurfaceMount, Rows = 2, PinsPerRow = 4, FootDirections = [HeaderFootDirection.Alternating, HeaderFootDirection.Alternating] }.Build());
    }

    [Fact]
    public void A_header_can_stand_on_locating_pegs()
    {
        // Two ø1.0 pegs 1.5 below the insulator, which stands on 0.5 feet: down to −1.0.
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.PinHeaderPegs());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(-1.0, m.Body("body").Bounds.Min.Z, 9);
        Assert.Equal(-1.0, m.Envelope.Bounds.Min.Z, 9);
        Assert.Contains(m.Body("body").Faces, f => f.Lineage?.Feature == "peg" && f.Surface is CylinderGeom);
        Assert.All(m.Terminals, t => Assert.True(t.ContactArea > 0));

        // Without the pegs the body is lighter by two cylinders less their chamfers.
        var plain = new PinHeader { Mount = HeaderMount.SurfaceMount, Rows = 2, PinsPerRow = 6, Pitch = 2.0, PinSize = 0.5 };
        ComponentModel bare = plain.Build();
        double cone = Math.PI * 0.2 / 3 * ((0.5 * 0.5) + (0.3 * 0.3) + (0.5 * 0.3));
        double pegs = 2 * ((Math.PI * 0.25 * 1.3) + cone);
        Assert.Equal(bare.Body("body").MassProperties.Volume + pegs, m.Body("body").MassProperties.Volume, 3);

        // A right-angle header's pegs go under its insulator, behind the tails.
        m = Checks.AssertClean(new PinHeader { Style = HeaderStyle.RightAngle, PinsPerRow = 4, Pegs = [new HeaderPeg(-3.81, 2.77, 1.0, 1.2)] }.Build(), export: false);
        Assert.Equal(-1.2, m.Body("body").Bounds.Min.Z, 9);

        // Pegs outside the insulator, into a post or foot, or chamfered past their radius.
        Assert.Throws<ArgumentException>(() => (plain with { Pegs = [new HeaderPeg(5.8, 0, 1.0, 1.5)] }).Build());
        Assert.Throws<ArgumentException>(() => (plain with { Pegs = [new HeaderPeg(-5.0, 0, 1.6, 1.5)] }).Build());
        Assert.Throws<ArgumentException>(() => (plain with { Pegs = [new HeaderPeg(-4.0, 0, 1.0, 1.5, 0.5)] }).Build());
    }

    [Fact]
    public void A_surface_mount_post_can_bend_round_into_its_foot()
    {
        // The post's centre line comes down to 0.32 + 0.6 and turns; the insulator stands at 0.92.
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.PinHeaderBentFeet());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(0.92, m.Body("body").Bounds.Min.Z, 9);
        Assert.Equal(0, m.Body("pin1").Bounds.Min.Z, 9);
        Assert.Contains(m.Body("pin1").Faces, f => f.Surface is not PlaneGeom);

        // The contact is the foot's flat underside, from the end of the bend to its tip.
        Assert.Equal(0.6, m.Pin("1").ContactBounds.Min.Y, 9);
        Assert.Equal(2.27, m.Pin("1").ContactBounds.Max.Y, 9);
        Assert.Equal(-2.27, m.Pin("2").ContactBounds.Min.Y, 9);

        // A right-angle leg bends into its foot the same way.
        m = Checks.AssertClean(new PinHeader
        {
            Mount = HeaderMount.SurfaceMount, Style = HeaderStyle.RightAngle, Rows = 2, PinsPerRow = 4, FootBendRadius = 0.4, FootLength = 1.2,
            FootDirections = [HeaderFootDirection.NegativeY, HeaderFootDirection.NegativeY],
        }.Build(), export: false);
        Assert.Equal(1.27 - 1.2, m.Pin("1").ContactBounds.Min.Y, 9);
        Assert.Equal(1.27 - 0.4, m.Pin("1").ContactBounds.Max.Y, 9);

        // Bends no wider than half the post, past the foot's end, into the insulator, or on tails.
        var p = new PinHeader { Mount = HeaderMount.SurfaceMount, PinsPerRow = 6 };
        Assert.Throws<ArgumentException>(() => (p with { FootBendRadius = 0.3 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { FootBendRadius = 2.5 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { FootBendRadius = 0.6, BodyStandoff = 0.64 }).Build());
        Assert.Throws<ArgumentException>(() => new PinHeader { PinsPerRow = 6, FootBendRadius = 0.6 }.Build());
    }
}
