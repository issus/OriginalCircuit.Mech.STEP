using OriginalCircuit.Mech.STEP.Components;
using OriginalCircuit.Mech.STEP.Geometry;
using Xunit;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public sealed class BumpedDieTests
{
    [Fact]
    public void A_die_stands_on_its_flat_bumps_and_bars()
    {
        ComponentModel m = Checks.AssertClean(DocumentationExamples.BumpedDie());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(["G", "S1", "D", "S2"], m.Terminals.Select(t => t.Name));

        // The die from A1 up; every terminal from the board to the die.
        Box3 die = m.Body("die").Bounds;
        Assert.Equal(0.12, die.Min.Z, 12);
        Assert.Equal(0.80, die.Max.Z, 12);
        Assert.All(m.Terminals, t => Assert.Equal(0.12, m.Body(t.Body).Bounds.Max.Z, 12));
        Checks.AssertPinAt(m, "G", -0.75, 0.55);
        Checks.AssertPinAt(m, "S1", 0.20, 0.55);

        // A flat bump's contact is its disc; a bar's, its stadium.
        Assert.Equal(Math.PI * 0.125 * 0.125, m.Pin("G").ContactArea, 3);
        Assert.Equal((0.25 * (1.90 - 0.25)) + (Math.PI * 0.125 * 0.125), m.Pin("D").ContactArea, 3);
    }

    [Fact]
    public void Bumps_can_be_solder_spheres_and_bars_can_turn()
    {
        BumpedDie die = Plain() with
        {
            BumpShape = DieBumpShape.Spherical,
            Terminals = [DieTerminal.Bump("1", -0.4, 0, 0.30), DieTerminal.Bar("2", 0.4, 0, 0.9, 0.25, 90)],
            CoatingThickness = 0.03,
        };
        ComponentModel m = Checks.AssertClean(die.Build());
        Assert.Equal(["die", "coating", "bump 1", "bar 2"], m.Part.Bodies.Select(b => b.Name));

        // The sphere rests on the board, cut by the die at 0.12 (below its equator: as wide as its cut).
        Box3 ball = m.Body("bump 1").Bounds;
        double cut = Math.Sqrt((0.15 * 0.15) - ((0.12 - 0.15) * (0.12 - 0.15)));
        Assert.Equal(0, ball.Min.Z, 12);
        Assert.Equal(cut, ball.Max.X + 0.4, 9);
        Assert.Equal(Math.PI * cut * cut, m.Pin("1").ContactArea, 2);

        // The bar turned upright: 0.9 along Y.
        Box3 bar = m.Body("bar 2").Bounds;
        Assert.Equal(0.9, bar.Size.Y, 9);
        Assert.Equal(0.25, bar.Size.X, 9);

        // And at any angle.
        Checks.AssertClean((die with { Terminals = [DieTerminal.Bar("1", 0, 0, 0.9, 0.25, 30)] }).Build(), export: false);
    }

    [Fact]
    public void What_cannot_be_made_is_refused()
    {
        BumpedDie p = Plain();
        Assert.Throws<ArgumentException>(() => (p with { Terminals = [] }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Terminals = [DieTerminal.Bump("1", 0.6, 0, 0.3)] }).Build());                                 // off the die
        Assert.Throws<ArgumentException>(() => (p with { Terminals = [DieTerminal.Bump("1", 0, 0, 0.3), DieTerminal.Bump("2", 0.25, 0, 0.3)] }).Build());   // overlap
        Assert.Throws<ArgumentException>(() => (p with { Terminals = [DieTerminal.Bump("1", -0.3, 0, 0.2), DieTerminal.Bump("1", 0.3, 0, 0.2)] }).Build()); // same name
        Assert.Throws<ArgumentException>(() => (p with { Terminals = [DieTerminal.Bar("1", 0, 0, 0.2, 0.25)] }).Build());                              // shorter than wide
        Assert.Throws<ArgumentException>(() => (p with { BumpShape = DieBumpShape.Spherical, Terminals = [DieTerminal.Bump("1", 0, 0, 0.1)] }).Build()); // too small to reach
        Assert.Throws<ArgumentException>(() => (p with { CoatingThickness = 0.5 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { CoatingColour = Palette.Default.Epoxy }).Build());
    }

    private static BumpedDie Plain() => new()
    {
        E = 1.2, D = 1.0, DieThickness = 0.4, BumpHeight = 0.12,
        Terminals = [DieTerminal.Bump("1", -0.3, 0, 0.25), DieTerminal.Bump("2", 0.3, 0, 0.25)],
    };
}
