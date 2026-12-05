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
}
