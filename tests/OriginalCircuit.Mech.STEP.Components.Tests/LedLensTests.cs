using OriginalCircuit.Mech.STEP.Components;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;
using Xunit;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public sealed class LedLensTests
{
    private static readonly Palette P = Palette.Default;

    [Fact]
    public void A_lens_takes_its_emitters_colour_by_fill()
    {
        Appearance clear = P.LedLens(LedColour.Red, LedFill.Clear);
        Assert.Equal((P.LedRed.Red, P.LedRed.Green, P.LedRed.Blue), (clear.Red, clear.Green, clear.Blue));
        Assert.Equal(P.LedClearTransparency, clear.Transparency);

        // Diffused: mixed toward white and more opaque.
        Appearance diffused = P.LedLens(LedColour.Blue, LedFill.Diffused);
        Assert.Equal(P.LedBlue.Red + ((1 - P.LedBlue.Red) * P.LedDiffusedWhitening), diffused.Red, 12);
        Assert.Equal(P.LedDiffusedTransparency, diffused.Transparency);
        Assert.True(diffused.Transparency < clear.Transparency);

        // White emitters and phosphor fills keep the phosphor; ultraviolet looks violet; no fill, no lens.
        Assert.Same(P.Phosphor, P.LedLens(LedColour.White, LedFill.Clear));
        Assert.Same(P.Phosphor, P.LedLens(LedColour.Green, LedFill.Phosphor));
        Assert.Equal(P.LedLens(LedColour.Violet, LedFill.Clear), P.LedLens(LedColour.Ultraviolet, LedFill.Clear));
        Assert.True(P.LedLens(LedColour.Infrared, LedFill.Clear).Red < 0.2);
        Assert.Throws<ArgumentException>(() => P.LedLens(LedColour.Red, LedFill.None));

        // The table is overridable, down to an opaque tint.
        Palette opaque = P with { LedClearTransparency = 0, LedRed = Appearance.FromHex("#FF0000", "red") };
        Assert.Equal(new Appearance(1, 0, 0, "clear red lens"), opaque.LedLens(LedColour.Red, LedFill.Clear));
    }

    [Fact]
    public void A_bicolour_chip_led_lens_is_striped_across_its_length()
    {
        ChipLed led = BicolourLed() with { Emitters = [LedColour.Red, LedColour.Green] };
        ComponentModel m = Checks.AssertClean(led.Build());
        Assert.DoesNotContain(m.Part.Bodies, b => b.Name == "lens");

        // The 2.0 × 3.0 lens is longer along Y, so two equal bands run from +Y: red above, green below.
        Box3 red = m.Body("lens1").Bounds, green = m.Body("lens2").Bounds;
        Assert.Equal(1.5, red.Max.Y, 9);
        Assert.Equal(0, red.Min.Y, 9);
        Assert.Equal(0, green.Max.Y, 9);
        Assert.Equal(-1.5, green.Min.Y, 9);
        Assert.Equal(-1.0, red.Min.X, 9);
        Assert.Equal(P.LedLens(LedColour.Red, LedFill.Clear), Look(m, "lens1"));
        Assert.Equal(P.LedLens(LedColour.Green, LedFill.Clear), Look(m, "lens2"));

        // The dice in a row along X instead: red on the left, the order along each axis unchanged.
        ComponentModel across = Checks.AssertClean((led with { EmitterAxis = LedEmitterAxis.X }).Build(), export: false);
        Assert.Equal(-1.0, across.Body("lens1").Bounds.Min.X, 9);
        Assert.Equal(0, across.Body("lens1").Bounds.Max.X, 9);
        Assert.Equal(1.5, across.Body("lens1").Bounds.Max.Y, 9);
        PlccLed square = PlccLed.Standard("5050") with { Fill = LedFill.Clear, Emitters = [LedColour.Red, LedColour.Blue], EmitterAxis = LedEmitterAxis.Y };
        ComponentModel col = Checks.AssertClean(square.Build(), export: false);
        Assert.Equal(0, col.Body("lens1").Bounds.Min.Y, 6);
        Assert.Equal(P.LedLens(LedColour.Red, LedFill.Clear), Look(col, "lens1"));
        Assert.Equal(0, LedLensBands.Split(m.Body("lens1"), [LedColour.Red, LedColour.Green], LedFill.Clear, axis: LedEmitterAxis.X)[0].Solid.Bounds.Min.X + 1, 9);

        // Unequal runs: green, green, red gives the green band two thirds of the lens.
        ComponentModel ggr = Checks.AssertClean((led with { Emitters = [LedColour.Green, LedColour.Green, LedColour.Red] }).Build(), export: false);
        Assert.Equal(1.5 - 2.0, ggr.Body("lens1").Bounds.Min.Y, 9);
        Assert.Equal(2, ggr.Part.Bodies.Count(b => b.Name.StartsWith("lens", StringComparison.Ordinal)));

        // One colour, or several the same, keeps one lens body, tinted.
        ComponentModel dual = Checks.AssertClean((led with { Emitters = [LedColour.Green, LedColour.Green] }).Build(), export: false);
        Assert.Equal(P.LedLens(LedColour.Green, LedFill.Clear), Look(dual, "lens"));

        // A white band keeps the phosphor's yellow; a phosphor fill makes the lens one piece.
        ComponentModel rw = Checks.AssertClean((led with { Emitters = [LedColour.Red, LedColour.White] }).Build(), export: false);
        Assert.Same(P.Phosphor, Look(rw, "lens2"));
        ComponentModel ph = Checks.AssertClean((led with { Fill = LedFill.Phosphor, Emitters = [LedColour.Red, LedColour.Green] }).Build(), export: false);
        Assert.Same(P.Phosphor, Look(ph, "lens"));

        // Without emitters the lens is as it always was.
        Assert.Same(P.ClearLens, Look(Checks.AssertClean(BicolourLed().Build(), export: false), "lens"));
        Assert.Throws<ArgumentException>(() => (led with { Emitters = [] }).Build());
    }

    [Theory]
    [InlineData(ChipLedMounting.Reverse)]
    [InlineData(ChipLedMounting.RightAngle)]
    public void Reverse_and_right_angle_chip_leds_are_striped_too(ChipLedMounting mounting)
    {
        ChipLed led = ChipLed.Standard("1206") with { Mounting = mounting, Fill = LedFill.Diffused, Emitters = [LedColour.Red, LedColour.Green, LedColour.Blue] };
        ComponentModel m = Checks.AssertClean(led.Build());
        Assert.Equal(P.LedLens(LedColour.Blue, LedFill.Diffused), Look(m, "lens3"));
        Assert.True(m.Body("lens1").Bounds.Max.X < m.Body("lens3").Bounds.Min.X);
    }

    [Fact]
    public void An_rgb_plcc_lens_is_striped_and_a_round_cavity_splits_cleanly()
    {
        PlccLed rgb = PlccLed.Standard("5050") with { Fill = LedFill.Diffused, Emitters = [LedColour.Red, LedColour.Green, LedColour.Blue] };
        ComponentModel m = Checks.AssertClean(rgb.Build());
        Assert.Equal(-0.7, m.Body("lens1").Bounds.Max.X, 6);   // the cavity's 4.2 across the top, in thirds
        Assert.Equal(0.7, m.Body("lens3").Bounds.Min.X, 6);

        // Longer along Y: bands run from +Y down.
        PlccLed tall = PlccLed.Standard("2835") with { Fill = LedFill.Clear, Emitters = [LedColour.Amber, LedColour.Blue] };
        PlccLed turned = tall with { L = tall.W, W = tall.L, Pads = [.. tall.Pads!.Select(p => LedPad.FromCorners(p.Y - (p.Width / 2), p.X - (p.Length / 2), p.Y + (p.Width / 2), p.X + (p.Length / 2)))], CavityLength = tall.CavityWidth, CavityWidth = tall.CavityLength };
        ComponentModel t = Checks.AssertClean(turned.Build(), export: false);
        Assert.True(t.Body("lens1").Bounds.Min.Y > -1e-9);
        Assert.Equal(P.LedLens(LedColour.Amber, LedFill.Clear), Look(t, "lens1"));

        Assert.Throws<ArgumentException>(() => (rgb with { Fill = LedFill.None }).Build());
    }

    [Fact]
    public void Any_lens_solid_can_be_split_for_a_hand_built_body()
    {
        Solid dome = Primitives.Box(new Vec3(-1, -0.5, 0), new Vec3(1, 0.5, 0.8), name: "lens");
        IReadOnlyList<LensBand> bands = LedLensBands.Split(dome, [LedColour.Red, LedColour.Ultraviolet, LedColour.Violet], LedFill.Clear, name: "dome");
        Assert.Equal(["dome1", "dome2"], bands.Select(b => b.Name));
        Assert.Equal(-1.0 / 3, bands[0].Solid.Bounds.Max.X, 9);
        Assert.Equal(LedColour.Ultraviolet, bands[1].Colour);
        Assert.Equal(P.LedLens(LedColour.Violet, LedFill.Clear), bands[1].Appearance);
    }

    [Fact]
    public void The_documented_lens_examples_build()
    {
        Checks.AssertClean(DocumentationSnippets.RgbPlccLens(), export: false);
        ComponentModel amber = Checks.AssertClean(DocumentationSnippets.AmberChipLed(), export: false);
        Assert.Equal(P.LedLens(LedColour.Amber, LedFill.Clear), Look(amber, "lens"));
        Part dome = DocumentationSnippets.HandBuiltLens();
        Assert.Equal(["body", "lens1", "lens2"], dome.Bodies.Select(b => b.Name));
        Checks.AssertExports(dome);
    }

    private static Appearance Look(ComponentModel m, string body) => m.Part.Bodies.Single(b => b.Name == body).Solid.Appearance!;

    private static ChipLed BicolourLed() => new()
    {
        L = 3.0, W = 3.0, A = 1.0, SubstrateThickness = 0.40,
        Terminals = [new(PackageSide.Right, 0.95, 1.10), new(PackageSide.Right, -0.95, 1.10), new(PackageSide.Left, 0, 1.10)],
        WrapRound = true, TerminalLength = 0.50, TopTerminalLength = 0.50, NotchDiameter = 0.60, CoatThickness = 0.03,
        Lens = ChipLedLens.Block, LensLength = 2.00, LensTopLength = 2.00, LensWidth = 3.00, LensRound = 0.05,
        PinFunctions = ["R+", "G+", "K"],
    };
}
