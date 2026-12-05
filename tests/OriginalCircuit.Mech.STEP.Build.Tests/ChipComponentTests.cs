using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Build.Tests;

/// <summary>
/// Two-terminal chip components from manufacturers' drawings: multilayer ceramic capacitors and
/// thick-film chip resistors (Yageo), and a silicon leadless diode (Nexperia SOD962G). Lengths,
/// widths, heights, band and termination lengths and pad sizes are the drawings' nominal values;
/// what the drawings leave out (MLCC thickness, edge rounds, coating thicknesses) is inferred.
/// Coordinates follow the component convention: origin at the body centre, Z = 0 on the seating
/// plane, +Z up, pin 1 on the left (−X), millimetres.
/// </summary>
public sealed class ChipComponentTests
{
    private static readonly Appearance Tin = ComponentBodyTests.Tin;
    private static readonly Appearance Ceramic = Appearance.FromHex("#B9A47E", "X7R ceramic");
    private static readonly Appearance Alumina = Appearance.FromHex("#F1EFE8", "alumina");
    private static readonly Appearance Overcoat = Appearance.FromHex("#151515", "black overcoat");
    private static readonly Appearance Silicon = Appearance.FromHex("#34343A", "silicon");
    private static readonly Appearance Mark = Appearance.FromHex("#9C9CA4", "laser mark");

    private static Solid Body(Part part, string name) => part.Bodies.Single(b => b.Name == name).Solid;

    // ---- Yageo MLCC (X7R) --------------------------------------------------------------------------

    /// <summary>
    /// A multilayer ceramic capacitor: an L × W × T block with every edge rounded (radius
    /// <paramref name="round"/>), split at <paramref name="band"/> from each end into the ceramic
    /// body and the two wrap-around terminations, so the parts tile the rounded block exactly.
    /// </summary>
    internal static Part Mlcc(string name, double l, double w, double t, double band, double round)
    {
        Solid block = Primitives.Box(new Vec3(-l / 2, -w / 2, 0), new Vec3(l / 2, w / 2, t), name: "block")
            .Fillet(Edges.All, round, "round");
        double a = (l / 2) - band;
        Solid ceramic = block.CutPlane(new Vec3(a, 0, 0), Vec3.UnitX).CutPlane(new Vec3(-a, 0, 0), -Vec3.UnitX);
        Solid left = block.CutPlane(new Vec3(-a, 0, 0), Vec3.UnitX);
        Solid right = block.CutPlane(new Vec3(a, 0, 0), -Vec3.UnitX);
        return new Part(name).Add("body", ceramic, Ceramic).Add("pin1", left, Tin).Add("pin2", right, Tin);
    }

    /// <summary>
    /// Yageo X7R 0603: 1.60 × 0.80 with 0.35 bands. The thickness is in a table the drawing
    /// leaves out; 0.80 (the usual 0603 thickness) is inferred, as is the 0.05 edge round.
    /// </summary>
    internal static Part Mlcc0603() => Mlcc("MLCC-0603", 1.60, 0.80, 0.80, 0.35, 0.05);

    /// <summary>Yageo X7R 0805: 2.00 × 1.25 with 0.50 bands; 1.25 thick (the tallest 0805, inferred) and a 0.08 edge round.</summary>
    internal static Part Mlcc0805() => Mlcc("MLCC-0805", 2.00, 1.25, 1.25, 0.50, 0.08);

    [Fact]
    public void Mlcc_parts_tile_a_block_rounded_on_every_edge()
    {
        foreach ((Part part, double l, double w, double t, double band, double r) in
            (ReadOnlySpan<(Part, double, double, double, double, double)>)[(Mlcc0603(), 1.60, 0.80, 0.80, 0.35, 0.05), (Mlcc0805(), 2.00, 1.25, 1.25, 0.50, 0.08)])
        {
            Assert.Equal(3, part.Bodies.Count);
            ComponentBodyTests.AssertBounds(part, new Vec3(-l / 2, -w / 2, 0), new Vec3(l / 2, w / 2, t));

            // The rounded block is the inner box grown by a ball of radius r (Steiner's formula).
            double a = l - (2 * r), b = w - (2 * r), c = t - (2 * r);
            double volume = (a * b * c) + (2 * r * ((a * b) + (b * c) + (a * c))) + (Math.PI * r * r * (a + b + c)) + (4.0 / 3 * Math.PI * r * r * r);
            Assert.Equal(volume, part.Bodies.Sum(x => x.Solid.MassProperties.Volume), 1e-12);

            // Each termination covers its band of the length, sphere-cornered at the ends.
            Box3 pin1 = Body(part, "pin1").Bounds, pin2 = Body(part, "pin2").Bounds;
            Assert.Equal(band, pin1.Size.X, 12);
            Assert.Equal(-l / 2, pin1.Min.X, 12);
            Assert.Equal(l / 2, pin2.Max.X, 12);
            Assert.Equal(4, Body(part, "pin2").Faces.Count(f => f.Surface is SphereGeom));
            Assert.Equal(Ceramic, Body(part, "body").Appearance);
            ComponentBodyTests.AssertExportsCleanly(part);
        }
    }

    // ---- Yageo RC chip resistors -------------------------------------------------------------------

    /// <summary>
    /// A thick-film chip resistor: an alumina substrate, the black overcoat over the resistive
    /// layer on top, and terminations wrapping each end, reaching <paramref name="top"/> along
    /// the top (I1) and <paramref name="bottom"/> along the underside (I2). Each termination is
    /// a C-shaped section <paramref name="coat"/> thick round the substrate's end, its outer end
    /// edges rounded; with the overcoat, which is as thick as the termination layer, the parts
    /// fill the L × W × H envelope (less the rounds). The round must be less than the coating
    /// thickness, or its spring on the side walls would run off the wall into the hollow.
    /// </summary>
    internal static Part ChipResistor(string name, double l, double w, double h, double top, double bottom, double coat, double round)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(round, coat);
        double half = l / 2, a1 = half - top, a2 = half - bottom, ac = half - coat;
        Solid Across(Profile section, string feature) =>
            Feature.Extrude(section, Workplane.XZ, w, new ExtrudeOptions(Name: feature)).Translated(new Vec3(0, w / 2, 0));

        Solid substrate = Across(Profile.Polygon([new(-a2, 0), new(a2, 0), new(a2, coat), new(ac, coat), new(ac, h - coat), new(-ac, h - coat), new(-ac, coat), new(-a2, coat)]), "substrate");
        Solid overcoat = Primitives.Box(new Vec3(-a1, -w / 2, h - coat), new Vec3(a1, w / 2, h), name: "overcoat");
        Solid right = Across(Profile.Polygon([new(a2, 0), new(half, 0), new(half, h), new(a1, h), new(a1, h - coat), new(ac, h - coat), new(ac, coat), new(a2, coat)]), "termination");
        right = right.Fillet(Edges.Of(Faces.Of("termination").Normal(Vec3.UnitX)), round, "end round");
        Solid left = right.Rotated(Vec3.Zero, Vec3.UnitZ, Angle.Deg(180));
        return new Part(name).Add("substrate", substrate, Alumina).Add("overcoat", overcoat, Overcoat).Add("pin1", left, Tin).Add("pin2", right, Tin);
    }

    /// <summary>
    /// Yageo RC0603: 1.60 × 0.80 × 0.45 with terminations 0.25 along the top and 0.25 along the
    /// underside. The 0.03 coating thickness and the 0.02 end rounds are inferred.
    /// </summary>
    internal static Part Rc0603() => ChipResistor("RC0603", 1.60, 0.80, 0.45, 0.25, 0.25, 0.03, 0.02);

    /// <summary>Yageo RC0402: 1.00 × 0.50 × 0.35, terminations 0.20 on top and 0.25 underneath (inferred coating and rounds as for 0603).</summary>
    internal static Part Rc0402() => ChipResistor("RC0402", 1.00, 0.50, 0.35, 0.20, 0.25, 0.03, 0.02);

    [Fact]
    public void Chip_resistors_wrap_their_terminations_round_an_alumina_substrate()
    {
        foreach ((Part part, double l, double w, double h, double top, double bottom) in
            (ReadOnlySpan<(Part, double, double, double, double, double)>)[(Rc0603(), 1.60, 0.80, 0.45, 0.25, 0.25), (Rc0402(), 1.00, 0.50, 0.35, 0.20, 0.25)])
        {
            Assert.Equal(4, part.Bodies.Count);
            ComponentBodyTests.AssertBounds(part, new Vec3(-l / 2, -w / 2, 0), new Vec3(l / 2, w / 2, h));

            // The envelope less the termination's eight end rounds (each a fillet waste (1 − π/4)r²
            // along its edge, the mitred corners as the extruder would make them).
            Solid end = Feature.Extrude(Profile.Rect(w, h), Workplane.YZ, 0.05, new ExtrudeOptions(EndEdges: EdgeTreatment.Fillet(0.02)));
            double rounds = 2 * ((w * h * 0.05) - end.MassProperties.Volume);
            Assert.Equal((l * w * h) - rounds, part.Bodies.Sum(x => x.Solid.MassProperties.Volume), 1e-12);

            // The terminations reach I1 along the top and I2 along the underside.
            Solid pin2 = Body(part, "pin2");
            Assert.Equal((l / 2) - top, pin2.Vertices.Where(v => Math.Abs(v.Point.Z - h) < 1e-12).Min(v => v.Point.X), 12);
            Assert.Equal((l / 2) - bottom, pin2.Vertices.Where(v => Math.Abs(v.Point.Z) < 1e-12).Min(v => v.Point.X), 12);
            Assert.Equal(-(l / 2) + top, Body(part, "overcoat").Bounds.Min.X, 12);
            Assert.True(Body(part, "pin1").Bounds.Center.X < 0);
            ComponentBodyTests.AssertExportsCleanly(part);
        }
    }

    // ---- Nexperia SOD962G (DSN0603-2) ---------------------------------------------------------------

    /// <summary>
    /// Nexperia SOD962G: a silicon die 0.60 × 0.30, 0.18 seated, with two 0.155 × 0.215 pads at
    /// 0.36 pitch on its underside and the cathode marking bar across the pin-1 end of the top.
    /// The pads stand 0.02 proud of the silicon (A1 is 0 to 0.03); the bar's extent is read off
    /// the drawing (about a third of the length) and kept clear of the edges.
    /// </summary>
    internal static Part Sod962g()
    {
        const double a = 0.18, a1 = 0.02;
        Solid die = Primitives.Box(new Vec3(-0.30, -0.15, a1), new Vec3(0.30, 0.15, a), name: "die")
            .Imprint(Profile.Rect(0.16, 0.26, new Vec2(-0.20, 0)), Workplane.XY.Offset(a), "cathode bar");
        die = die.Paint(Faces.Of("cathode bar").Role(FaceRole.Imprint).Single(), Mark);
        Solid Pad(double x) => Primitives.Box(new Vec3(x - 0.0775, -0.1075, 0), new Vec3(x + 0.0775, 0.1075, a1), name: "pad");
        return new Part("SOD962G").Add("body", die, Silicon).Add("pin1", Pad(-0.18), Tin).Add("pin2", Pad(0.18), Tin);
    }

    [Fact]
    public void Sod962g_is_a_silicon_die_on_two_pads_with_a_cathode_bar()
    {
        Part d = Sod962g();
        ComponentBodyTests.AssertBounds(d, new Vec3(-0.30, -0.15, 0), new Vec3(0.30, 0.15, 0.18));
        Assert.Equal(-0.18, Body(d, "pin1").Bounds.Center.X, 12);
        Assert.Equal(0.18, Body(d, "pin2").Bounds.Center.X, 12);
        Assert.Equal(0.155 * 0.215 * 0.02, Body(d, "pin2").MassProperties.Volume, 1e-15);
        Assert.Equal(0.60 * 0.30 * 0.16, Body(d, "body").MassProperties.Volume, 1e-15);
        Modeling.Face bar = Faces.Of("cathode bar").Role(FaceRole.Imprint).Single().Select(Body(d, "body"))[0];
        Assert.Equal(Mark, bar.Appearance);
        Assert.True(bar.Loops[0].Coedges.Max(c => c.Edge.Start.Point.X) < 0);
        ComponentBodyTests.AssertExportsCleanly(d);
    }
}
