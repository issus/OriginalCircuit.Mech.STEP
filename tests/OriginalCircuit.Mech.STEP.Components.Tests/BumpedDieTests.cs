using OriginalCircuit.Mech.STEP.Components;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;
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

    /// <summary>The centre and radius of the dot imprinted on <paramref name="body"/>.</summary>
    private static (Vec3 Centre, double Radius) Dot(ComponentModel m, string body)
    {
        Face dot = Assert.Single(m.Body(body).Faces, f => f.Lineage?.Feature == "pin1dot");
        Assert.Equal(Palette.Default.Marking, dot.Appearance);
        CircleGeom c = Assert.IsType<CircleGeom>(dot.OuterLoop.Coedges[0].Edge.Curve);
        return (c.Frame.Origin, c.Radius);
    }

    [Fact]
    public void A_die_can_carry_a_laser_dot_over_a_chosen_terminal()
    {
        // No mark unless asked for.
        Assert.DoesNotContain(Checks.AssertClean(Plain().Build(), export: false).Body("die").Faces, f => f.Lineage?.Feature == "pin1dot");

        // By default at the top-left corner: 0.1 across (10 % of D), inset 0.05 + 0.08 from each edge.
        ComponentModel m = Checks.AssertClean((Plain() with { Pin1 = Pin1Mark.Dot }).Build(), export: false);
        (Vec3 at, double r) = Dot(m, "die");
        Assert.Equal(0.05, r, 9);
        Assert.Equal(-0.6 + 0.13, at.X, 9);
        Assert.Equal(0.5 - 0.13, at.Y, 9);
        Assert.Equal(0.52, at.Z, 9);

        // Over terminal 2 (right of centre, on the X axis): the top-right corner. On a coated die, on the coating.
        var over = Plain() with
        {
            Pin1 = Pin1Mark.Dot, Pin1Diameter = 0.2, Pin1Terminal = "2",
            Terminals = [DieTerminal.Bump("1", -0.3, 0.2, 0.25), DieTerminal.Bump("2", 0.3, -0.2, 0.25)],
            CoatingThickness = 0.03,
        };
        m = Checks.AssertClean(over.Build(), export: false);
        (at, r) = Dot(m, "coating");
        Assert.Equal(0.1, r, 9);
        Assert.Equal(0.6 - 0.18, at.X, 9);
        Assert.Equal(-0.5 + 0.18, at.Y, 9);

        Checks.AssertClean((over with { Pin1 = Pin1Mark.Dimple }).Build(), export: false);
        Checks.AssertClean((Plain() with { Pin1 = Pin1Mark.Dimple }).Build(), export: false);
        Assert.Throws<ArgumentException>(() => (over with { Pin1Terminal = "3" }).Build());              // no such terminal
        Assert.Throws<ArgumentException>(() => (over with { Pin1Diameter = 0.8 }).Build());              // too big for the top
        Assert.Throws<ArgumentException>(() => (over with { Pin1 = Pin1Mark.Band }).Build());
        Assert.Throws<ArgumentException>(() => (Plain() with { Pin1Terminal = "1" }).Build());           // no mark
        Assert.Throws<ArgumentException>(() => (Plain() with { Pin1Diameter = 0.1 }).Build());
    }

    private static BumpedDie Plain() => new()
    {
        E = 1.2, D = 1.0, DieThickness = 0.4, BumpHeight = 0.12,
        Terminals = [DieTerminal.Bump("1", -0.3, 0, 0.25), DieTerminal.Bump("2", 0.3, 0, 0.25)],
    };
}
