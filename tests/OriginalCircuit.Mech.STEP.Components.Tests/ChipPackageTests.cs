using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public sealed class ChipPackageTests
{
    public static TheoryData<string> Sizes => ["01005", "0201", "0402", "0603", "0805", "1206", "1210", "1812", "2010", "2220", "2512"];

    [Theory]
    [MemberData(nameof(Sizes))]
    public void Chip_resistors_fill_their_envelope_less_the_end_rounds(string eia)
    {
        ChipPassive p = ChipPassive.Resistor(eia);
        ComponentModel m = Checks.AssertClean(p.Build(), export: eia is "0402" or "1206");
        Checks.AssertFillsEnvelope(m);
        Assert.StartsWith("RESC", m.Part.Name, StringComparison.Ordinal);
        Assert.True(m.Pin("1").Position.X < 0 && m.Pin("2").Position.X > 0);

        // The underside contact is the bottom termination length, less the end round, across the
        // full width.
        double l = p.L.Nominal, w = p.W.Nominal, h = p.T.Nominal, bottom = (p.BandBottom ?? p.Band).Nominal;
        double round = m.Report.Dimensions.Single(d => d.Name == "edge round").Used;
        Assert.Equal((bottom - round) * w, m.Pin("2").ContactArea, 1e-9);
        Assert.Equal((l / 2) - round, m.Pin("2").ContactBounds.Max.X, 1e-9);

        // Substrate, overcoat and terminations tile the envelope; only the end rounds are missing.
        double total = m.Part.Bodies.Sum(b => b.Solid.MassProperties.Volume);
        Assert.True(total < l * w * h && total > l * w * h * 0.99, $"{eia}: {total} of {l * w * h}");
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public void Mlccs_and_chip_inductors_are_a_rounded_block_split_at_the_bands(string eia)
    {
        foreach (ChipPassive p in (ChipPassive[])[ChipPassive.Capacitor(eia), ChipPassive.Inductor(eia)])
        {
            ComponentModel m = Checks.AssertClean(p.Build(), export: eia == "0603");
            Checks.AssertFillsEnvelope(m);
            Assert.Equal(p.Band.Nominal, m.Body("pin1").Bounds.Size.X, 9);
            Assert.Equal(p.Kind == ChipKind.Inductor ? Palette.Default.Ferrite : Palette.Default.Ceramic, m.Body("body").Appearance);

            // A block rounded on every edge is its inner box grown by a ball (Steiner's formula).
            double r = m.Report.Dimensions.Single(d => d.Name == "edge round").Used;
            double a = p.L.Nominal - (2 * r), b = p.W.Nominal - (2 * r), c = p.T.Nominal - (2 * r);
            double volume = (a * b * c) + (2 * r * ((a * b) + (b * c) + (a * c))) + (Math.PI * r * r * (a + b + c)) + (4.0 / 3 * Math.PI * r * r * r);
            Assert.Equal(volume, m.Part.Bodies.Sum(x => x.Solid.MassProperties.Volume), 1e-10);
        }
    }

    [Fact]
    public void Chip_names_follow_ipc_7351()
    {
        Assert.Equal("RESC1608X45", ChipPassive.Resistor("0603").Build().Part.Name);
        Assert.Equal("CAPC2012X125", ChipPassive.Capacitor("0805").Build().Part.Name);
        Assert.Equal("INDC1005X50", ChipPassive.Inductor("0402").Build().Part.Name);
    }

    public static TheoryData<string, ChipArrayStyle, bool> Arrays => new()
    {
        { "0402", ChipArrayStyle.Convex, true },
        { "0402", ChipArrayStyle.Concave, true },
        { "0603", ChipArrayStyle.Convex, true },
        { "0603", ChipArrayStyle.Concave, true },
        { "0402", ChipArrayStyle.Convex, false },
        { "0603", ChipArrayStyle.Concave, false },
    };

    [Theory]
    [MemberData(nameof(Arrays))]
    public void Chip_arrays_tile_their_envelope(string size, ChipArrayStyle style, bool quad)
    {
        ChipArray p = quad ? ChipArray.Quad(size, style) : ChipArray.Dual(size, style);
        ComponentModel m = Checks.AssertClean(p.Build(), export: size == "0603" && quad);
        Checks.AssertFillsEnvelope(m);
        int n = 2 * p.PinsPerSide;
        Assert.Equal(n, m.Terminals.Count);

        // Pins run down the left and up the right at the pitch.
        double pitch = p.Pitch.Nominal, top = (p.PinsPerSide - 1) * pitch / 2;
        Checks.AssertPinAt(m, "1", null, top, 1e-6);
        Assert.True(m.Pin("1").Position.X < 0 && m.Pin($"{n}").Position.X > 0);
        Checks.AssertPinAt(m, $"{p.PinsPerSide}", null, -top, 1e-6);
        Checks.AssertPinAt(m, $"{n}", null, top, 1e-6);

        // Substrate, overcoat and terminations fill the E × D × A box (less the notches' cores).
        double e = p.E.Nominal, d = p.D.Nominal, a = p.A.Nominal;
        double notch = style == ChipArrayStyle.Concave ? n * Math.PI * Math.Pow(m.Report.Dimensions.Single(x => x.Name == "notch radius").Used, 2) / 2 * a : 0;
        Assert.Equal((e * d * a) - notch, m.Part.Bodies.Sum(b => b.Solid.MassProperties.Volume), 1e-9);
        if (style == ChipArrayStyle.Concave)
        {
            Assert.Contains(m.Body("pin1").Faces, f => f.Surface is CylinderGeom);
        }
    }
    [Theory]
    [InlineData(ChipArrayStyle.Convex)]
    [InlineData(ChipArrayStyle.Concave)]
    public void A_chip_array_can_have_wider_end_terminations_and_a_shorter_top(ChipArrayStyle style)
    {
        var p = new ChipArray { Style = style, PinsPerSide = 4, D = 2.00, E = 1.00, A = 0.40, Pitch = 0.50, LeadWidth = 0.30, EndLeadWidth = 0.40, L = 0.30, TopLength = 0.20, CoatThickness = 0.03 };
        ComponentModel m = Checks.AssertClean(p.Build(), export: false);
        Checks.AssertFillsEnvelope(m);

        // The end terminations (pins 1, 4, 5, 8) are b1 wide, the inner ones b, all centred on the pitch.
        foreach ((string pin, double width) in new[] { ("1", 0.40), ("2", 0.30), ("3", 0.30), ("4", 0.40), ("5", 0.40), ("8", 0.40) })
        {
            Box3 box = m.Body($"pin{pin}").Bounds;
            Assert.Equal(width, box.Max.Y - box.Min.Y, 1e-9);
        }

        Assert.Equal(0.95, m.Body("pin1").Bounds.Max.Y, 1e-9);

        // Each termination covers 0.30 of the underside and 0.20 of the top.
        double area = (0.30 * 0.03) + (0.20 * 0.03) + ((0.40 - 0.06) * 0.03);
        if (style == ChipArrayStyle.Convex)
        {
            Assert.Equal(area * 0.40, m.Body("pin1").MassProperties.Volume, 1e-9);
            Assert.Equal(area * 0.30, m.Body("pin2").MassProperties.Volume, 1e-9);
        }

        double notch = style == ChipArrayStyle.Concave ? 8 * Math.PI * Math.Pow(0.3 * 0.30, 2) / 2 * 0.40 : 0;
        Assert.Equal((1.00 * 2.00 * 0.40) - notch, m.Part.Bodies.Sum(b => b.Solid.MassProperties.Volume), 1e-9);

        // The overcoat stays clear of the top pads, not the underside ones.
        Assert.Equal(0.5 - 0.20 - 0.02, m.Body("overcoat").Bounds.Max.X, 1e-9);
    }

    [Theory]
    [InlineData(ChipArrayStyle.Convex, 0.40)]
    [InlineData(ChipArrayStyle.Convex, 0.35)]
    [InlineData(ChipArrayStyle.Concave, 0.40)]
    public void A_chip_array_end_termination_past_the_substrate_end_is_cut_off_flush(ChipArrayStyle style, double b)
    {
        // 0.65 pitch on a 1.00 substrate: the terminations reach 0.325 + b/2, past (or onto) the end at 0.50.
        var p = new ChipArray { Style = style, PinsPerSide = 2, D = 1.00, E = 1.00, A = 0.35, Pitch = 0.65, LeadWidth = b, L = 0.25, CoatThickness = 0.03, NotchRadius = 0.08 };
        ComponentModel m = Checks.AssertClean(p.Build(), export: false);
        Checks.AssertFillsEnvelope(m);
        foreach ((string pin, double sign) in new[] { ("1", 1.0), ("2", -1.0), ("3", -1.0), ("4", 1.0) })
        {
            Box3 box = m.Body($"pin{pin}").Bounds;
            double outer = Math.Min(0.325 + (b / 2), 0.5), innerEdge = 0.325 - (b / 2);
            Assert.Equal(sign > 0 ? outer : -innerEdge, box.Max.Y, 1e-9);
            Assert.Equal(sign > 0 ? innerEdge : -outer, box.Min.Y, 1e-9);
        }

        double notch = style == ChipArrayStyle.Concave ? 4 * Math.PI * 0.08 * 0.08 / 2 * 0.35 : 0;
        Assert.Equal((1.00 * 1.00 * 0.35) - notch, m.Part.Bodies.Sum(x => x.Solid.MassProperties.Volume), 1e-9);
    }

    [Fact]
    public void A_chip_array_rejects_terminations_that_do_not_fit()
    {
        var ok = new ChipArray { PinsPerSide = 4, D = 2.00, E = 1.00, A = 0.40, Pitch = 0.50, LeadWidth = 0.30, L = 0.30 };
        ok.Build();
        Assert.Throws<ArgumentException>(() => (ok with { EndLeadWidth = 0.70 }).Build());
        Assert.Throws<ArgumentException>(() => (ok with { PinsPerSide = 2, EndLeadWidth = 0.50 }).Build());
        Assert.Throws<ArgumentException>(() => (ok with { EndLeadWidth = 0.0 }).Build());
        Assert.Throws<ArgumentException>(() => (ok with { TopLength = 0.50 }).Build());
        Assert.Throws<ArgumentException>(() => (ok with { TopLength = 0.02 }).Build());
        Assert.Throws<ArgumentException>(() => (ok with { D = 1.40 }).Build());
        Assert.Throws<ArgumentException>(() => (ok with { Style = ChipArrayStyle.Concave, D = 1.60, NotchRadius = 0.08 }).Build());
    }

    [Fact]
    public void A_chip_array_can_print_a_pin_1_mark_on_its_overcoat()
    {
        // 0603 quad: the overcoat ±0.415 × ±1.565; a 0.3 square 0.05 in from its pin-1 corner.
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.MarkedChipArray());
        Face mark = Assert.Single(m.Body("overcoat").Faces, f => f.Lineage?.Feature == "pin1square" && f.Appearance == Palette.Default.Marking);
        Vec3[] corners = [.. mark.OuterLoop.Coedges.Select(c => c.StartVertex.Point)];
        Assert.Equal(-0.365, corners.Min(p => p.X), 9);
        Assert.Equal(-0.065, corners.Max(p => p.X), 9);
        Assert.Equal(1.215, corners.Min(p => p.Y), 9);
        Assert.Equal(1.515, corners.Max(p => p.Y), 9);
        Assert.All(corners, p => Assert.Equal(0.5, p.Z, 9));

        // A dot in a given colour; no mark by default.
        Appearance black = Appearance.FromHex("#101010", "black ink");
        m = Checks.AssertClean((ChipArray.Quad("0603") with { Pin1 = Pin1Mark.Dot, Pin1Colour = black }).Build(), export: false);
        Assert.Contains(m.Body("overcoat").Faces, f => f.Lineage?.Feature == "pin1dot" && f.Appearance == black);
        m = Checks.AssertClean(ChipArray.Quad("0603").Build(), export: false);
        Assert.DoesNotContain(m.Body("overcoat").Faces, f => f.Lineage?.Feature is "pin1dot" or "pin1square");

        ChipArray p = ChipArray.Quad("0603");
        Assert.Throws<ArgumentException>(() => (p with { Pin1 = Pin1Mark.Dimple }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Pin1 = Pin1Mark.Band }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Pin1Size = 0.3 }).Build());            // no mark
        Assert.Throws<ArgumentException>(() => (p with { Pin1 = Pin1Mark.Square, Pin1Size = 0.8 }).Build());
    }

    private static double TotalVolume(ComponentModel m) => m.Part.Bodies.Sum(b => b.Solid.MassProperties.Volume);

    [Fact]
    public void A_chip_array_can_have_its_edges_rounded()
    {
        // Convex: the substrate, overcoat and terminations together fill the rounded outline,
        // with no gap or overlap where the plating follows the round (0.08 over a 0.03 coat).
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.RoundedChipArray());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(8, m.Terminals.Count);
        double outline = Primitives.Box(new Vec3(-0.625, -1, 0), new Vec3(0.625, 1, 0.6)).Fillet(Edges.All, 0.08).MassProperties.Volume;
        Assert.Equal(outline, TotalVolume(m), 6);

        // Each termination keeps its plating round the edge: a little less than with square edges.
        ChipArray square = new() { PinsPerSide = 4, D = 2.0, E = 1.25, A = 0.6, Pitch = 0.50, LeadWidth = 0.30, L = 0.30 };
        double before = square.Build().Body("pin2").MassProperties.Volume, after = m.Body("pin2").MassProperties.Volume;
        Assert.InRange(after, 0.85 * before, before);

        // A round no more than the coat clips the plating's corner, and a top pad shorter than the
        // underside's limits the plating to it.
        ComponentModel small = Checks.AssertClean((square with { EdgeRound = 0.02, TopLength = 0.2 }).Build());
        Assert.Equal(Primitives.Box(new Vec3(-0.625, -1, 0), new Vec3(0.625, 1, 0.6)).Fillet(Edges.All, 0.02).MassProperties.Volume, TotalVolume(small), 6);

        // Concave: the notched long edges stay square, the corners and ends round. The notches are
        // open, so the part is the square-edged one less what the round takes off the box.
        ChipArray concave = square with { Style = ChipArrayStyle.Concave, EdgeRound = 0.06 };
        ComponentModel c = Checks.AssertClean(concave.Build());
        Solid box = Primitives.Box(new Vec3(-0.625, -1, 0), new Vec3(0.625, 1, 0.6));
        double roundedOff = 1.5 - box.Fillet(Edges.All.Where(x => !(x.Curve is LineGeom line && Math.Abs(line.Direction.Y) > 0.99)), 0.06).MassProperties.Volume;
        Assert.Equal(TotalVolume((concave with { EdgeRound = null }).Build()) - roundedOff, TotalVolume(c), 6);

        // Unset, nothing changes; too large a round is rejected.
        Assert.Equal(square.Build().ToStep().ToText(), (square with { EdgeRound = null }).Build().ToStep().ToText());
        Assert.Throws<ArgumentException>(() => (square with { EdgeRound = 0.3 }).Build());
        Assert.Throws<ArgumentException>(() => (square with { EdgeRound = 0.35, L = 0.5 }).Build());
    }

    [Fact]
    public void A_square_fuse_is_a_ceramic_block_with_plated_ends()
    {
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.BelFuse2410());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("FUSC", ChipPassive.SquareFuse("2410").Family);
        Assert.Equal("FUSC6125X254", (ChipPassive.SquareFuse("2410") with { Name = null }).Build().Part.Name);

        // The plating runs 1.50 back from each end, flush with the 2.54 square ceramic.
        Box3 pin2 = m.Body("pin2").Bounds, body = m.Body("body").Bounds;
        Assert.Equal(1.50, pin2.Max.X - pin2.Min.X, 9);
        Assert.Equal(6.10 - 3.0, body.Max.X - body.Min.X, 9);
        Assert.Equal(2.54, body.Max.Z, 9);
        Assert.Equal(2.54, pin2.Max.Y - pin2.Min.Y, 9);

        _ = Checks.AssertClean(ChipPassive.SquareFuse("3912").Build(), export: false);
        Assert.Throws<ArgumentOutOfRangeException>(() => ChipPassive.SquareFuse("1206"));
    }
}
