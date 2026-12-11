using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

/// <summary>Exposed pads on dual-row packages, and pads and terminals placed one by one on flat no-lead packages.</summary>
public sealed class ExposedPadTests
{
    [Fact]
    public void A_small_outline_pad_is_set_flush_into_the_underside()
    {
        ComponentModel m = Checks.AssertClean(DocumentationExamples.Soic8ExposedPad());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(9, m.Terminals.Count);
        Terminal pad = m.Pin("9");
        Assert.Equal("pad", pad.Function);
        Assert.Equal(0, pad.Position.X, 12);
        Assert.Equal(0, pad.Position.Y, 12);

        // Flush with the moulding's underside, A1 up, and 0.1 into it (under the leads' exit).
        Box3 box = m.Body("pad").Bounds;
        Assert.Equal(0.075, box.Min.Z, 12);
        Assert.Equal(0.175, box.Max.Z, 12);
        Assert.Equal(2.30 * 2.80 * 0.1, m.Body("pad").MassProperties.Volume, 9);
        Assert.Equal(0.075, m.Body("body").Bounds.Min.Z, 12);
    }

    [Fact]
    public void A_proud_pad_stands_down_to_the_seating_plane()
    {
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.ProudPadSop());
        Assert.Equal("HTSSOP-20-EP", m.Part.Name);
        Assert.Equal(0, m.Body("pad").Bounds.Min.Z, 12);
        Assert.Equal(4.2 * 3.0, m.Pin("21").ContactArea, 9);
        Assert.Equal(0.10 + 0.10, m.Body("pad").Bounds.Max.Z, 12); // A1 0.10, and 0.10 into the moulding
    }

    [Fact]
    public void Small_outline_pads_must_fit_under_the_body()
    {
        Soic ok = Soic.Narrow(8) with { D2 = 3.0, E2 = 2.4 };
        Assert.Equal("SOIC-8-EP", Checks.AssertClean(ok.Build()).Part.Name);
        Assert.Throws<ArgumentException>(() => (ok with { E2 = 3.9 }).Build());
        Assert.Throws<ArgumentException>(() => (ok with { D2 = 5.0 }).Build());
        Assert.Throws<ArgumentException>(() => (ok with { PadStandoff = 0.3 }).Build());

        // Flat leads run in under the body, so the pad must clear their inner ends.
        Assert.Throws<ArgumentException>(() => (SotFlatLead.Sot563() with { D2 = 0.6, E2 = 0.9 }).Build());
        Checks.AssertClean((SotFlatLead.Sot563() with { D2 = 0.6, E2 = 0.5 }).Build());
    }

    [Fact]
    public void Pads_go_where_they_are_placed_with_their_corners_shaped()
    {
        ComponentModel m = Checks.AssertClean(DocumentationExamples.PowerDfnPads());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(["body", "pin1", "pin2", "pin3", "pin4", "pin5", "pin6", "pad1", "pad2"], m.Part.Bodies.Select(b => b.Name));
        Assert.Equal(["pad", "pad"], m.Terminals.Skip(6).Select(t => t.Function));
        Assert.Equal((1.20 * 1.00) - (0.15 * 0.15 / 2), m.Pin("7").ContactArea, 9);
        Assert.Equal(0.785 * 0.23, m.Pin("8").ContactArea, 9);
        Assert.Equal(0.78, m.Body("pad1").Bounds.Max.Y, 12);
        Assert.Equal(-0.85, m.Body("pad2").Bounds.Min.Y, 12);
    }

    [Fact]
    public void A_pad_joined_to_terminals_meets_them_and_each_keeps_its_contact()
    {
        ComponentModel m = Checks.AssertClean(DocumentationExamples.JoinedPadDfn());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(8, m.Terminals.Count);
        Assert.Equal(1.50 * 0.95, m.Pin("7").ContactArea, 9);
        Assert.Equal(0.25 * 0.30, m.Pin("1").ContactArea, 9);
        Assert.Equal(0.30 * 0.30, m.Pin("3").ContactArea, 9);

        // The moulding is the block less everything of the lead frame above A1.
        double frame = (4 * 0.25 * 0.30) + (2 * 0.30 * 0.30) + (1.50 * 0.95) + (0.87 * 0.235);
        Assert.Equal((2.0 * 2.0 * (0.60 - 0.03)) - (frame * (0.15 - 0.03)), m.Body("body").MassProperties.Volume, 9);

        // A pad drawn over the terminals it joins is cut back to them.
        FlatNoLead over = TypeE() with { Pads = [new FlatNoLeadPad(0, 0.325, 2.0, 0.95) { Joins = [1, 2, 5, 6] }] };
        ComponentModel o = Checks.AssertClean(over.Build());
        Assert.Equal((2.0 * 0.95) - (4 * 0.25 * 0.30), o.Pin("7").ContactArea, 9);
        Assert.Equal("pad", o.Part.Bodies.Last().Name);
    }

    [Fact]
    public void Pads_must_clear_the_terminals_they_do_not_join()
    {
        FlatNoLead p = TypeE();
        FlatNoLeadPad band = p.Pads![0], strip = p.Pads[1];
        Assert.Throws<ArgumentException>(() => (p with { Pads = [band with { Joins = [1, 2, 5] }, strip] }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Pads = [band with { Joins = [1, 2, 5, 6, 9] }, strip] }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Pads = [band with { Joins = [1, 2, 3, 5, 6] }, strip] }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Pads = [band, strip with { Width = 1.5, X = 0 }] }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Pads = [band, band with { Joins = null, Y = -0.5 }] }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Pads = [band with { X = 0.6 }, strip] }).Build());
        Assert.Throws<ArgumentException>(() => (p with { D2 = 1.0, E2 = 1.0 }).Build());
    }

    [Fact]
    public void Terminals_placed_one_by_one_run_out_to_their_edge()
    {
        ComponentModel m = Checks.AssertClean(DocumentationExamples.PlacedTerminalsDfn());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("V-DFN3020-13", m.Part.Name);
        Assert.Equal(9, m.Terminals.Count);
        Assert.All(m.Terminals, t => Assert.Null(t.Function));

        double notched = (0.60 * 1.375) - (Math.PI * 0.15 * 0.15 / 4);
        Assert.Equal(notched, m.Pin("1").ContactArea, 0.01 * notched); // the notch is polygonised
        Assert.Equal(0.60 * 1.375, m.Pin("8").ContactArea, 9);
        Assert.Equal(0.20 * 1.525, m.Pin("9").ContactArea, 9);
        Assert.Equal(1.5, m.Body("pin9").Bounds.Max.Y, 12);
        Checks.AssertPinAt(m, "4", -0.80, -1.275, 1e-9);
        Checks.AssertPinAt(m, "5", 0.80, -1.275, 1e-9);
    }

    [Fact]
    public void Placed_terminals_must_reach_their_edge_and_keep_apart()
    {
        FlatNoLead p = Buck();
        List<FlatNoLeadTerminal> t = [.. p.Terminals!];
        FlatNoLead With(int i, FlatNoLeadTerminal x) => p with { Terminals = [.. t.Select((y, j) => j == i ? x : y)] };

        Assert.Throws<ArgumentException>(() => With(1, t[1] with { X = -0.70 }).Build());             // short of the edge
        Assert.Throws<ArgumentException>(() => With(1, t[1] with { Exit = PackageSide.Bottom }).Build()); // wrong exit
        Assert.Throws<ArgumentException>(() => With(2, t[2] with { Y = -0.45 }).Build());              // touches 2
        Assert.Throws<ArgumentException>(() => With(8, t[8] with { Width = 0.85 }).Build());           // overlaps 1 and 8
        Assert.Throws<ArgumentException>(() => (p with { ND = 4 }).Build());
        Assert.Throws<ArgumentException>(() => With(0, t[0] with { Corners = [new(PackageCorner.TopRight, LandCornerShape.Round, 0.4)] }).Build());

        // Within a thousandth of the edge, a terminal is put on it.
        ComponentModel m = Checks.AssertClean(With(1, t[1] with { X = -0.8004 }).Build());
        Assert.Equal(-1.0, m.Body("pin2").Bounds.Min.X, 12);

        // Rounded and chamfered corners.
        ComponentModel r = Checks.AssertClean(With(7, t[7] with { Corners = [new(PackageCorner.TopLeft, LandCornerShape.Chamfer, 0.2), new(PackageCorner.BottomLeft, LandCornerShape.Round, 0.1)] }).Build());
        double area = (0.60 * 1.375) - (0.2 * 0.2 / 2) - (0.01 * (1 - (Math.PI / 4)));
        Assert.Equal(area, r.Pin("8").ContactArea, 0.002 * area);
    }

    [Fact]
    public void A_pad_turned_45_degrees_is_a_diamond_cleared_by_its_outline()
    {
        ComponentModel m = Checks.AssertClean(DocumentationExamples.TurnedPadSon());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(5, m.Terminals.Count);
        Assert.Equal(0.48 * 0.48, m.Pin("5").ContactArea, 9);
        double half = 0.48 / Math.Sqrt(2);
        Box3 pad = m.Body("pad").Bounds;
        Assert.Equal(-half, pad.Min.X, 9);
        Assert.Equal(half, pad.Max.Y, 9);
        Assert.Equal((0.27 * 0.25) - (0.2 * 0.2 / 2), m.Pin("1").ContactArea, 9);

        // The clearance follows the turned outline, not its bounds: a 0.62 diamond (0.438 to its
        // tips) passes the bevelled terminals, but not square ones, whose inner corners are 0.43 out.
        FlatNoLead son = Son();
        FlatNoLeadPad big = son.Pads![0] with { Width = 0.62, Length = 0.62 };
        Checks.AssertClean((son with { Pads = [big] }).Build());
        FlatNoLead square = son with { Terminals = [.. son.Terminals!.Select(t => t with { Corners = null })] };
        Checks.AssertClean(square.Build());
        Assert.Throws<ArgumentException>(() => (square with { Pads = [big] }).Build());

        // Turned, it must still lie inside the body.
        FlatNoLeadPad high = son.Pads[0] with { Y = 0.30, Width = 0.30, Length = 0.30 };
        Assert.Throws<ArgumentException>(() => (son with { Pads = [high] }).Build());
        Checks.AssertClean((son with { Pads = [high with { Rotation = 0 }] }).Build());
    }

    [Fact]
    public void Pad_tabs_are_one_piece_with_the_pad_out_to_the_edge()
    {
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.TabbedPadDfn());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(15, m.Terminals.Count);

        // One pad body and one contact: the square, the solid tabs and the prongs.
        Assert.Single(m.Part.Bodies, b => b.Name.StartsWith("pad", StringComparison.Ordinal));
        double area = (2.05 * 2.05) + (2 * ((0.75 * 0.325) + (2 * 0.20 * 0.40)));
        Assert.Equal(area, m.Pin("15").ContactArea, 9);
        Assert.Single(m.Pin("15").SeatingContact);
        Box3 pad = m.Body("pad").Bounds;
        Assert.Equal(1.75, pad.Max.Y, 12);
        Assert.Equal(-1.75, pad.Min.Y, 12);
        Assert.Equal(1.025, pad.Max.X, 12);

        FlatNoLead dfn = Tabbed();
        FlatNoLeadPad p = dfn.Pads![0];

        // A prong a hair short of the edge is put on it; one past it, or one past the pulled-back edge, is refused.
        FlatNoLeadTab[] hair = [p.Tabs![0], p.Tabs[1] with { Length = 0.3995, Y = 1.54975 }];
        Assert.Equal(1.75, Checks.AssertClean((dfn with { Pads = [p with { Tabs = hair }] }).Build(), export: false).Body("pad").Bounds.Max.Y, 12);
        Assert.Throws<ArgumentException>(() => (dfn with { Pads = [p with { Tabs = [p.Tabs[0], p.Tabs[1] with { Length = 0.42, Y = 1.56 }] }] }).Build());
        Assert.Throws<ArgumentException>(() => (dfn with { PullBack = 0.05 }).Build());

        // A tab must meet the pad or an earlier tab, and keep clear of the terminals.
        Assert.Throws<ArgumentException>(() => (dfn with { Pads = [p with { Tabs = [p.Tabs[1]] }] }).Build());
        Assert.Throws<ArgumentException>(() => (dfn with { Pads = [p with { Tabs = [new FlatNoLeadTab(1.2, 0, 0.4, 0.3)] }] }).Build());
    }

    private static FlatNoLead Tabbed() => new()
    {
        Kind = "DFN", D = 3.50, E = 3.50, A = 0.75,
        ND = 7, Pitch = 0.50, LeadWidth = 0.25, L = 0.40,
        Pads =
        [
            new FlatNoLeadPad(0, 0, 2.05, 2.05)
            {
                Tabs = [new FlatNoLeadTab(0, 1.1875, 0.75, 0.325), new FlatNoLeadTab(-0.275, 1.55, 0.20, 0.40)],
            },
        ],
    };

    [Fact]
    public void A_chamfer_can_take_a_different_leg_along_y()
    {
        // Toshiba's DFN4D: each terminal's inner corner cut 0.14 along X by 0.08 along Y. Here the
        // X2SON's four terminals, each cut at a different corner, to check every orientation.
        FlatNoLead son = Son();
        PackageCorner[] at = [PackageCorner.BottomRight, PackageCorner.TopRight, PackageCorner.TopLeft, PackageCorner.BottomLeft];
        FlatNoLead cut = son with
        {
            Terminals = [.. son.Terminals!.Select((t, i) => t with { Corners = [new(at[i], LandCornerShape.Chamfer, 0.14) { SizeY = 0.08 }] })],
        };
        ComponentModel m = Checks.AssertClean(cut.Build());
        for (int i = 0; i < 4; i++)
        {
            FlatNoLeadTerminal t = cut.Terminals![i];
            Terminal pin = m.Pin($"{i + 1}");
            Assert.Equal((0.27 * 0.25) - (0.14 * 0.08 / 2), pin.ContactArea, 9);

            // The cut corner's two ends: 0.14 in from it along X, 0.08 along Y.
            double sx = at[i] is PackageCorner.TopRight or PackageCorner.BottomRight ? 1 : -1, sy = at[i] is PackageCorner.TopLeft or PackageCorner.TopRight ? 1 : -1;
            var corner = new Vec2(t.X + (sx * t.Width / 2), t.Y + (sy * t.Length / 2));
            IReadOnlyList<Vec2> outline = Assert.Single(pin.SeatingContact);
            Assert.Contains(outline, v => v.DistanceTo(new Vec2(corner.X - (sx * 0.14), corner.Y)) < 1e-9);
            Assert.Contains(outline, v => v.DistanceTo(new Vec2(corner.X, corner.Y - (sy * 0.08))) < 1e-9);
        }

        // Only a chamfer takes a second leg, and each leg must be under its side.
        LandCorner round = new(PackageCorner.TopLeft, LandCornerShape.Round, 0.05) { SizeY = 0.04 };
        Assert.Throws<ArgumentException>(() => (son with { Terminals = [son.Terminals![0] with { Corners = [round] }, .. son.Terminals.Skip(1)] }).Build());
        LandCorner deep = new(PackageCorner.TopLeft, LandCornerShape.Chamfer, 0.14) { SizeY = 0.25 };
        Assert.Throws<ArgumentException>(() => (son with { Terminals = [son.Terminals![0] with { Corners = [deep] }, .. son.Terminals.Skip(1)] }).Build());
    }

    [Fact]
    public void A_tab_whose_corner_lies_on_a_turned_pad_edge_builds()
    {
        // Toshiba's DFN5B: a 0.63 pad turned 45° (its edges on |x| + |y| = 0.4455) and a tab whose
        // inner corners (0.3455, ±0.1) sit on those edges, as the drawing gives them. The union
        // leaves a 2e-5 sliver there, which is closed up onto the tab's corner.
        var dfn = new FlatNoLead
        {
            Kind = "DFN", D = 1.2, E = 1.2, A = 0.4, A1 = 0.02, A3 = 0.1,
            Terminals =
            [
                new(PackageSide.Left, -0.5, 0.35, 0.2, 0.2), new(PackageSide.Left, -0.5, -0.35, 0.2, 0.2),
                new(PackageSide.Right, 0.5, -0.35, 0.2, 0.2), new(PackageSide.Right, 0.5, 0.35, 0.2, 0.2),
            ],
            Pads = [new FlatNoLeadPad(0, 0, 0.63, 0.63) { Rotation = 45, Tabs = [new FlatNoLeadTab(0.4355, 0, 0.18, 0.20)] }],
        };
        ComponentModel m = Checks.AssertClean(dfn.Build());
        IReadOnlyList<Vec2> outline = Assert.Single(m.Pin("5").SeatingContact);

        // No two corners closer than the clearance, and the tab's bottom and top edges stay level.
        for (int i = 0; i < outline.Count; i++)
        {
            Assert.True(outline[i].DistanceTo(outline[(i + 1) % outline.Count]) > 1e-4);
        }

        Assert.Equal(2, outline.Count(v => Math.Abs(v.Y + 0.1) < 1e-12));
        Assert.Equal(2, outline.Count(v => Math.Abs(v.Y - 0.1) < 1e-12));
        double area = (0.63 * 0.63) + (0.18 * 0.20) - (0.2 * 0.1 / 2);   // the diamond and the tab, less the triangle they share
        Assert.Equal(area, m.Pin("5").ContactArea, 3);
    }

    /// <summary>The X2SON-4 of the documentation, at its nominal sizes.</summary>
    private static FlatNoLead Son() => new()
    {
        Kind = "X2SON",
        D = 1.00,
        E = 1.00,
        A = 0.36,
        A1 = 0.02,
        A3 = 0.10,
        Terminals =
        [
            new(PackageSide.Left, -0.365, 0.325, 0.27, 0.25) { Corners = [new(PackageCorner.BottomRight, LandCornerShape.Chamfer, 0.20)] },
            new(PackageSide.Left, -0.365, -0.325, 0.27, 0.25) { Corners = [new(PackageCorner.TopRight, LandCornerShape.Chamfer, 0.20)] },
            new(PackageSide.Right, 0.365, -0.325, 0.27, 0.25) { Corners = [new(PackageCorner.TopLeft, LandCornerShape.Chamfer, 0.20)] },
            new(PackageSide.Right, 0.365, 0.325, 0.27, 0.25) { Corners = [new(PackageCorner.BottomLeft, LandCornerShape.Chamfer, 0.20)] },
        ],
        Pads = [new(0, 0, 0.48, 0.48) { Rotation = 45 }],
    };

    /// <summary>The U-DFN2020-6 Type E of the documentation, at its nominal sizes.</summary>
    private static FlatNoLead TypeE() => new()
    {
            Name = "U-DFN2020-6-E",
            Kind = "DFN",
            D = 2.00,
            E = 2.00,
            A = 0.60,
            A1 = 0.03,
            A3 = 0.15,
            Terminals =
            [
                new(PackageSide.Left, -0.875, 0.65, 0.25, 0.30),
                new(PackageSide.Left, -0.875, 0, 0.25, 0.30),
                new(PackageSide.Left, -0.85, -0.65, 0.30, 0.30),
                new(PackageSide.Right, 0.85, -0.65, 0.30, 0.30),
                new(PackageSide.Right, 0.875, 0, 0.25, 0.30),
                new(PackageSide.Right, 0.875, 0.65, 0.25, 0.30),
            ],
            Pads = [new(0, 0.325, 1.50, 0.95) { Joins = [1, 2, 5, 6] }, new(0.04, -0.65, 0.87, 0.235)],
    };

    /// <summary>The V-DFN3020-13 of the documentation, at its nominal sizes.</summary>
    private static FlatNoLead Buck() => new()
    {
            Kind = "DFN",
            D = 3.00,
            E = 2.00,
            A = 0.85,
            A1 = 0.02,
            A3 = 0.203,
            Terminals =
            [
                new(PackageSide.Left, -0.70, 0.6625, 0.60, 1.375) { Corners = [new(PackageCorner.TopRight, LandCornerShape.Notch, 0.15)] },
                new(PackageSide.Left, -0.80, -0.375, 0.40, 0.20),
                new(PackageSide.Left, -0.80, -0.825, 0.40, 0.20),
                new(PackageSide.Left, -0.80, -1.275, 0.40, 0.20),
                new(PackageSide.Right, 0.80, -1.275, 0.40, 0.20),
                new(PackageSide.Right, 0.80, -0.825, 0.40, 0.20),
                new(PackageSide.Right, 0.80, -0.375, 0.40, 0.20),
                new(PackageSide.Right, 0.70, 0.6625, 0.60, 1.375),
                new(PackageSide.Top, 0, 0.7375, 0.20, 1.525),
            ],
    };
}
