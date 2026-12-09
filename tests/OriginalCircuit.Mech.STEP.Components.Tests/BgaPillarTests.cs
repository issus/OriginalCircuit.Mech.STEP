using OriginalCircuit.Mech.STEP.Geometry;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

/// <summary>Copper-pillar terminals on ball grid arrays.</summary>
public sealed class BgaPillarTests
{
    [Fact]
    public void Pillars_are_rounded_squares_standing_a1_high()
    {
        ComponentModel m = Checks.AssertClean(DocumentationExamples.PillarWlcsp());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(["die", "pillar A1", "pillar A2", "pillar B1", "pillar B2"], m.Part.Bodies.Select(b => b.Name));
        Checks.AssertPinAt(m, "A1", -0.175, 0.175);
        Checks.AssertPinAt(m, "B2", 0.175, -0.175);

        // The contact is the pillar's own underside: the square less its rounded corners.
        double area = (0.165 * 0.165) - ((4 - Math.PI) * 0.025 * 0.025);
        Assert.All(m.Terminals, t => Assert.Equal(area, t.ContactArea, 0.001 * area)); // the corners are polygonised
        Box3 a1 = m.Body("pillar A1").Bounds;
        Assert.Equal(0, a1.Min.Z, 12);
        Assert.Equal(0.085, a1.Max.Z, 12);
        Assert.Equal(0.165, a1.Size.X, 12);
        Assert.Equal(0.085, m.Body("die").Bounds.Min.Z, 12);
        Assert.Equal(Palette.Default.Copper, m.Body("pillar A1").Appearance);

        Checks.AssertClean(Wlcsp().Build(new ComponentBuildOptions(Variant: BuildVariant.MaxMaterial)), export: false);
    }

    [Fact]
    public void Pillars_may_be_square_and_must_keep_apart()
    {
        Bga p = Wlcsp();
        ComponentModel square = Checks.AssertClean((p with { PillarCornerRadius = 0 }).Build());
        Assert.Equal(0.165 * 0.165, square.Pin("A1").ContactArea, 9);

        // Default corners: 0.15 b, assumed.
        ComponentModel rounded = (p with { PillarCornerRadius = null }).Build();
        Assert.Contains(rounded.Report.Assumptions, x => x.Name == "pillar corner radius");

        Assert.Throws<ArgumentException>(() => (p with { PillarCornerRadius = 0.1 }).Build());       // over half the side
        Assert.Throws<ArgumentException>(() => (p with { D = 1.0, E = 1.0, BallDiameter = 0.36 }).Build()); // pillars overlap
        Assert.Throws<ArgumentException>(() => (p with { TerminalShape = BgaTerminalShape.Ball }).Build()); // a corner radius on balls

        // Squares need more room in the A1 corner chamfer than balls of the same width.
        Assert.Throws<ArgumentException>(() => (p with { PillarCornerRadius = null, CornerChamfer = 0.20 }).Build());
        Checks.AssertClean((p with { TerminalShape = BgaTerminalShape.Ball, PillarCornerRadius = null, A1 = 0.12, BallDiameter = 0.165, CornerChamfer = 0.20 }).Build());
    }

    private static Bga Wlcsp() => Bga.Wlcsp(2, 2, 0.35, 0.70, 0.70) with
    {
        TerminalShape = BgaTerminalShape.Pillar,
        BallDiameter = Dim.Range(0.155, 0.175, 0.165),
        A1 = Dim.Range(0.07, 0.10, 0.085),
        PillarCornerRadius = 0.025,
        Pin1 = Pin1Mark.None,
    };
}
