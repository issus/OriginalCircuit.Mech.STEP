using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public sealed class MelfTests
{
    private static readonly Melf MiniMelf = new()
    {
        L = Dim.Range(3.30, 3.70, 3.50),
        D = Dim.Range(1.40, 1.60, 1.50),
        T = Dim.Range(0.30, 0.50, 0.40),
        BandWidth = 0.50,
    };

    [Fact]
    public void A_minimelf_is_a_glass_cylinder_between_tin_caps_with_the_band_by_pin_1()
    {
        ComponentModel m = Checks.AssertClean(MiniMelf.Build());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("DIOMELF3515", m.Part.Name);
        Assert.Equal(["body", "band", "pin1", "pin2"], m.Part.Bodies.Select(b => b.Name));
        Assert.Equal("K", m.Pin("1").Function);
        Assert.Equal("A", m.Pin("2").Function);

        // Translucent amber glass, a black band next to the cathode's cap, tin caps.
        Assert.Equal(Palette.Default.Glass, m.Body("body").Appearance);
        Assert.True(m.Body("body").Appearance!.Transparency > 0);
        Assert.Equal(Palette.Default.Epoxy, m.Body("band").Appearance);
        Assert.Equal(Palette.Default.Tin, m.Body("pin1").Appearance);
        Box3 band = m.Body("band").Bounds;
        Assert.Equal(-1.35, band.Min.X, 9);
        Assert.Equal(-0.85, band.Max.X, 9);

        // The axis at D/2: the caps rest on the board along a line, so each terminal's contact is
        // its cap's plan, T × D.
        Assert.Equal(0, m.Body("pin1").Bounds.Min.Z, 9);
        Assert.Equal(1.5, m.Body("pin1").Bounds.Max.Z, 9);
        Assert.Equal(0.4 * 1.5, m.Pin("1").ContactArea, 12);
        Assert.True(m.Pin("1").Position.X < 0 && m.Pin("2").Position.X > 0);
        Assert.Contains(m.Body("pin1").Faces, f => f.Surface is CylinderGeom);
    }

    [Fact]
    public void Square_capped_melf_bodies_fill_the_cylinder()
    {
        ComponentModel m = Checks.AssertClean((MiniMelf with { CapRound = 0 }).Build(), export: false);
        Assert.Equal(Math.PI * 0.75 * 0.75 * 3.5, m.Part.Bodies.Sum(b => b.Solid.MassProperties.Volume), 6);
        Assert.Equal(Math.PI * 0.75 * 0.75 * 0.4, m.Body("pin2").MassProperties.Volume, 6);
    }

    [Fact]
    public void Anode_first_puts_the_band_by_pin_2()
    {
        ComponentModel m = Checks.AssertClean((MiniMelf with { AnodeFirst = true }).Build(), export: false);
        Assert.Equal("A", m.Pin("1").Function);
        Assert.Equal("K", m.Pin("2").Function);
        Assert.True(m.Pin("1").Position.X < 0);
        Assert.Equal(0.85, m.Body("band").Bounds.Min.X, 9);
        Assert.Equal(1.35, m.Body("band").Bounds.Max.X, 9);
    }

    [Fact]
    public void A_melf_resistor_is_plastic_with_no_band_in_its_own_colour()
    {
        Appearance blue = Appearance.FromHex("#3A6EA5", "blue lacquer");
        var p = new Melf { L = 5.9, D = 2.2, T = 0.5, BandWidth = 0, Body = MelfBody.Plastic, BodyColour = blue };
        ComponentModel m = Checks.AssertClean(p.Build(), export: false);
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("RESMELF5922", m.Part.Name);
        Assert.Equal(["body", "pin1", "pin2"], m.Part.Bodies.Select(b => b.Name));
        Assert.Equal(blue, m.Body("body").Appearance);
        Assert.All(m.Terminals, t => Assert.Null(t.Function));
        Assert.Equal(0, m.Body("body").MassProperties.Volume - (Math.PI * 1.1 * 1.1 * 4.9), 6);
    }

    [Fact]
    public void A_melf_body_can_be_slimmer_than_its_caps_and_its_band_recoloured()
    {
        Appearance white = Appearance.FromHex("#F2F2F2", "white band");
        ComponentModel m = Checks.AssertClean((MiniMelf with { BodyDiameter = 1.4, BandColour = white, Body = MelfBody.Plastic }).Build(), export: false);
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(1.4, m.Body("body").Bounds.Size.Y, 9);
        Assert.Equal(0.05, m.Body("body").Bounds.Min.Z, 9);
        Assert.Equal(white, m.Body("band").Appearance);
        Assert.Equal(Palette.Default.Epoxy, m.Body("body").Appearance);
    }

    [Fact]
    public void A_melf_rejects_parts_that_do_not_fit()
    {
        MiniMelf.Build();
        Assert.Throws<ArgumentException>(() => (MiniMelf with { T = 1.74 }).Build());
        Assert.Throws<ArgumentException>(() => (MiniMelf with { BodyDiameter = 1.6 }).Build());
        Assert.Throws<ArgumentException>(() => (MiniMelf with { BodyDiameter = 0 }).Build());
        Assert.Throws<ArgumentException>(() => (MiniMelf with { CapRound = 0.2 }).Build());
        Assert.Throws<ArgumentException>(() => (MiniMelf with { BandWidth = 1.35 }).Build());
        Assert.Throws<ArgumentException>(() => (MiniMelf with { BandWidth = -0.1 }).Build());
        Assert.Throws<ArgumentException>(() => (MiniMelf with { PinFunctions = ["K", "A", "X"] }).Build());
    }
}
