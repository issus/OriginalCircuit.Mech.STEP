using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public sealed class PlccLedTests
{
    private static double Used(ComponentModel m, string name) => m.Report.Dimensions.Single(d => d.Name == name).Used;

    [Fact]
    public void Emc_leds_sit_on_flush_pads_with_a_filled_reflector()
    {
        ComponentModel m = Checks.AssertClean(PlccLed.Standard("2835").Build());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("LED350X280X70-2", m.Part.Name);
        Assert.Equal(["housing", "lens", "pin1", "pin2"], m.Part.Bodies.Select(b => b.Name));

        // Pin 1 is the cathode, the larger pad, on the left; each contact is its whole pad.
        Checks.AssertPinAt(m, "1", -0.74, 0, 1e-9);
        Checks.AssertPinAt(m, "2", 1.27, 0, 1e-9);
        Assert.Equal("K", m.Pin("1").Function);
        Assert.Equal("A", m.Pin("2").Function);
        Assert.Equal(2.02 * 1.90, m.Pin("1").ContactArea, 9);
        Assert.Equal(0.96 * 1.90, m.Pin("2").ContactArea, 9);
        Assert.Equal(0, m.Body("pin1").Bounds.Min.Z, 12);
        Assert.Equal(0.20, m.Body("pin1").Bounds.Max.Z, 12);

        // The fill reaches from the cavity floor to the top, flush; the housing is white and the
        // phosphor yellow.
        Assert.Equal(0.30, m.Body("lens").Bounds.Min.Z, 9);
        Assert.Equal(0.70, m.Body("lens").Bounds.Max.Z, 9);
        Assert.Equal(Palette.Default.LedHousing, m.Body("housing").Appearance);
        Assert.Equal(Palette.Default.Phosphor, m.Body("lens").Appearance);

        // The cathode corner is marked by a 0.2 step in the rim at the top left.
        Assert.Contains(m.Body("housing").Faces, f => f.Lineage?.Feature == "mark");
        Assert.Equal(0.2, Used(m, "mark depth"), 12);
    }

    [Fact]
    public void A_round_cavity_is_filled_by_a_cone_frustum()
    {
        ComponentModel m = Checks.AssertClean(PlccLed.Standard("3030").Build(), export: false);
        Checks.AssertFillsEnvelope(m);

        // R 1.30 at the top, drafted 20° over 0.35: V = πh/3 (R² + Rr + r²).
        const double h = 0.35, big = 1.30;
        double r = big - (h * Math.Tan(20 * Math.PI / 180));
        Assert.Equal(Math.PI * h / 3 * ((big * big) + (big * r) + (r * r)), m.Body("lens").MassProperties.Volume, 9);
        Assert.Equal(2.60, m.Body("lens").Bounds.Size.X, 9);
    }

    [Fact]
    public void Plcc2_leds_fold_their_j_leads_under_the_ends()
    {
        ComponentModel m = Checks.AssertClean(PlccLed.Standard("3528").Build());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("LED350X280X190-2", m.Part.Name);

        // Each lead runs down a slot flush with the end and folds under: its contact is the flat of
        // the foot past the bend, 0.70 less the bend (r = t) and half the thickness, so from 1.5t to
        // 0.70 in from the end.
        Solid lead = m.Body("pin2");
        Assert.Equal(1.75, lead.Bounds.Max.X, 9);
        Assert.Equal(0, lead.Bounds.Min.Z, 9);
        Assert.Equal(2.20, lead.Bounds.Size.Y, 9);
        Assert.Equal(2.20 * (0.70 - 0.15), m.Pin("2").ContactArea, 9);
        Checks.AssertPinAt(m, "1", -1.75 + 0.15 + (0.55 / 2), 0, 1e-9);
        Assert.Equal("K", m.Pin("1").Function);

        // The corner cut runs down to just above the lead slots (0.57 + 0.05 up), not into them.
        Assert.Equal(1.22, Used(m, "mark depth"), 12);
        Assert.Contains(m.Body("housing").Faces, f => f.Lineage?.Feature == "mark");
    }

    [Fact]
    public void Plcc6_leds_number_their_leads_down_the_left_and_up_the_right()
    {
        ComponentModel m = Checks.AssertClean(PlccLed.Standard("5050").Build(), export: false);
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(8, m.Part.Bodies.Count);
        double x = 2.5 - 0.15 - (0.65 / 2);
        double[] ys = [1.6, 0, -1.6, -1.6, 0, 1.6];
        for (int i = 0; i < 6; i++)
        {
            Checks.AssertPinAt(m, $"{i + 1}", i < 3 ? -x : x, ys[i], 1e-9);
            Assert.Null(m.Pin($"{i + 1}").Function);
        }
    }

    [Fact]
    public void A_corner_clear_of_the_leads_is_cut_through_the_full_height()
    {
        PlccLed p = PlccLed.Standard("3528") with { MarkSize = 0.25 };
        ComponentModel cut = Checks.AssertClean(p.Build(), export: false);
        ComponentModel plain = (p with { Mark = LedMark.None }).Build();
        Assert.Equal(1.9, Used(cut, "mark depth"), 12);
        Assert.DoesNotContain(cut.Body("housing").Faces, f => f.Lineage?.Feature == "mark");

        // The housing loses a 0.25 × 0.25 corner the full 1.9 high.
        double lost = plain.Body("housing").MassProperties.Volume - cut.Body("housing").MassProperties.Volume;
        Assert.Equal(0.25 * 0.25 / 2 * 1.9, lost, 3);
    }

    [Fact]
    public void Dots_housings_and_fills_take_their_colours_from_the_palette()
    {
        PlccLed p = PlccLed.Standard("5050") with { Mark = LedMark.Dot, Housing = LedHousing.Black, Fill = LedFill.Diffused, FillRecess = 0.1 };
        ComponentModel m = Checks.AssertClean(p.Build(), export: false);
        Assert.Equal(Palette.Default.Epoxy, m.Body("housing").Appearance);
        Assert.Equal(Palette.Default.DiffusedLens, m.Body("lens").Appearance);
        Assert.Contains(m.Body("housing").Faces, f => f.Lineage?.Feature == "mark" && f.Appearance == Palette.Default.CathodeMark);
        Assert.Equal(1.5, m.Body("lens").Bounds.Max.Z, 9);

        ComponentModel open = Checks.AssertClean((p with { Fill = LedFill.None }).Build(), export: false);
        Assert.DoesNotContain(open.Part.Bodies, b => b.Name == "lens");
    }

    [Fact]
    public void Pads_can_be_any_polygon_and_name_their_own_functions()
    {
        // A three-pad part: a notched cathode, a thermal pad and an anode.
        var p = new PlccLed
        {
            L = 5.6, W = 3.0, A = 0.9,
            Pads =
            [
                new LedPad(0, 0, 0, 0) { Outline = [new(-2.8, -1.2), new(-1.6, -1.2), new(-1.6, 1.2), new(-2.4, 1.2), new(-2.8, 0.8)] },
                LedPad.FromCorners(-1.2, -1.2, 1.2, 1.2),
                LedPad.FromCorners(1.6, -1.2, 2.8, 1.2),
            ],
            PinFunctions = ["K", "thermal", "A"],
            Cavity = LedCavity.RoundedRect, CavityLength = 4.8, CavityWidth = 2.4, CavityCorner = 0.4, CavityDepth = 0.5,
        };
        ComponentModel m = Checks.AssertClean(p.Build(), export: false);
        Checks.AssertFillsEnvelope(m);
        Assert.Equal((1.2 * 2.4) - (0.4 * 0.4 / 2), m.Pin("1").ContactArea, 9);
        Assert.Equal("thermal", m.Pin("2").Function);
        Assert.Equal(20, Used(m, "cavity draft"), 12);
    }

    [Fact]
    public void Turned_and_maximum_material_builds()
    {
        ComponentModel turned = Checks.AssertClean((PlccLed.Standard("3528") with { Rotation = 90 }).Build(), export: false);
        Checks.AssertPinAt(turned, "1", 0, -1.75 + 0.15 + (0.55 / 2), 1e-9);

        ComponentModel big = Checks.AssertClean(PlccLed.Standard("2835").Build(new ComponentBuildOptions(BuildVariant.MaxMaterial)), export: false);
        Assert.Equal(3.6, big.Envelope.Length, 12);
        Assert.Equal(0.8, big.Envelope.Height, 12);
        Checks.AssertPinAt(big, "1", -0.74, 0, 1e-9);
    }

    [Fact]
    public void Leds_reject_parts_that_do_not_fit_together()
    {
        PlccLed emc = PlccLed.Standard("2835"), plcc = PlccLed.Standard("3528");
        Assert.Throws<ArgumentException>(() => (emc with { Pads = null }).Build());
        Assert.Throws<ArgumentException>(() => (emc with { Pads = [LedPad.FromCorners(-1.9, -0.95, 0.27, 0.95)] }).Build());                   // outside the body
        Assert.Throws<ArgumentException>(() => (emc with { Pads = [.. emc.Pads!, LedPad.FromCorners(0, -0.5, 1.0, 0.5)] }).Build());          // overlapping
        Assert.Throws<ArgumentException>(() => (emc with { CavityLength = 3.4 }).Build());                                                     // no wall
        Assert.Throws<ArgumentException>(() => (emc with { CavityDepth = 0.55 }).Build());                                                     // floor into the pads
        Assert.Throws<ArgumentException>(() => (emc with { Cavity = LedCavity.RoundedRect, CavityCorner = 0.1 }).Build());                     // corners close up
        Assert.Throws<ArgumentException>(() => (emc with { MarkSize = 1.2 }).Build());                                                         // mark into the cavity
        Assert.Throws<ArgumentException>(() => (emc with { PinFunctions = ["K"] }).Build());
        Assert.Throws<ArgumentException>(() => (plcc with { LeadWidth = 3.0 }).Build());                                                       // wider than the end
        Assert.Throws<ArgumentException>(() => (plcc with { FootLength = 1.7 }).Build());                                                      // feet meet
        Assert.Throws<ArgumentException>(() => (plcc with { MarkDepth = 1.9 }).Build());                                                       // cut into the lead slot
        Assert.Throws<ArgumentException>(() => (plcc with { LeadsPerSide = 2 }).Build());                                                      // no pitch
        Assert.Throws<ArgumentOutOfRangeException>(() => PlccLed.Standard("1234"));
    }
}
