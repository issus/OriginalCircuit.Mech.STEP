using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public sealed class LeadframelessCapacitorTests
{
    private static void AssertBox(Box3 expected, Box3 actual)
    {
        Assert.Equal(expected.Min.X, actual.Min.X, 9);
        Assert.Equal(expected.Min.Y, actual.Min.Y, 9);
        Assert.Equal(expected.Min.Z, actual.Min.Z, 9);
        Assert.Equal(expected.Max.X, actual.Max.X, 9);
        Assert.Equal(expected.Max.Y, actual.Max.Y, 9);
        Assert.Equal(expected.Max.Z, actual.Max.Z, 9);
    }

    private static bool HasBand(Solid s) => s.Faces.Any(f => f.Lineage?.Feature == "polarity band" && f.Appearance == Palette.Default.Band);

    [Fact]
    public void A_plated_cap_capacitor_is_a_moulding_between_two_caps()
    {
        // Vishay EE 7343-43: caps 1.3 long over the full section, the moulding inset 0.05 between them.
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.PlatedCapCapacitor());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("+", m.Pin("1").Function);
        Box3 cap = m.Body("pin1").Bounds;
        AssertBox(new Box3(new Vec3(-3.65, -2.15, 0), new Vec3(-2.35, 2.15, 4.3)), cap);
        Assert.Equal(1.3 * 4.3, m.Pin("1").ContactArea, 9);
        Assert.Equal(1.3 * 4.3, m.Pin("2").ContactArea, 9);

        Box3 body = m.Body("body").Bounds;
        Assert.Equal(-2.35, body.Min.X, 9);
        Assert.Equal(2.10, body.Max.Y, 9);
        Assert.Equal(0.05, body.Min.Z, 9);
        Assert.Equal(4.25, body.Max.Z, 9);
        Assert.True(HasBand(m.Body("body")));

        var p = new MouldedCapacitor { Terminations = CapacitorTerminations.PlatedCap, L = 7.3, W = 4.3, H = 4.3, S = 1.3 };
        (p with { F = 4.3 }).Build();
        Assert.Throws<ArgumentException>(() => (p with { F = 2.4 }).Build());                   // caps are the full width
        Assert.Throws<ArgumentException>(() => (p with { S = 3.7 }).Build());                   // caps meet
        Assert.Throws<ArgumentException>(() => (p with { NotchWidth = 1.0, NotchDepth = 0.3 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Standoff = 0.05 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { CentreTerminalLength = 1.0 }).Build());
    }

    [Fact]
    public void An_l_shaped_capacitor_has_plates_up_its_ends_and_flush_under_it()
    {
        // Vishay EL 7343-43: plates 2.4 wide, 0.10 thick, 1.3 under each end, notched 1.10 × 0.35.
        ComponentModel m = Checks.AssertClean(DocumentationExamples.LShapeCapacitor());
        Checks.AssertFillsEnvelope(m);
        Box3 plate = m.Body("pin1").Bounds;
        Assert.Equal(-3.65, plate.Min.X, 9);
        Assert.Equal(-2.35, plate.Max.X, 9);
        Assert.Equal(2.4, plate.Size.Y, 9);
        Assert.Equal(4.25, plate.Max.Z, 9);
        Assert.Equal((2.4 * 1.3) - (1.10 * 0.35), m.Pin("1").ContactArea, 9);

        // The block runs between the end plates from the board up, the plates set into its underside.
        Box3 body = m.Body("body").Bounds;
        Assert.Equal(-3.55, body.Min.X, 9);
        Assert.Equal(0, body.Min.Z, 9);
        Assert.Equal(4.3, body.Max.Z, 9);
        Assert.True(HasBand(m.Body("body")));

        // Without a notch the contact is the whole plate.
        // Vishay M1 7360-20, unnotched.
        var m1 = new MouldedCapacitor
        {
            Terminations = CapacitorTerminations.LShape, Dielectric = CapacitorDielectric.Polymer, L = 7.3, W = 6.0, H = 2.0, F = 4.5, S = 1.9,
        };
        m = Checks.AssertClean(m1.Build(), export: false);
        Assert.Equal(4.5 * 1.9, m.Pin("2").ContactArea, 9);

        var p = new MouldedCapacitor { Terminations = CapacitorTerminations.LShape, L = 7.3, W = 4.3, H = 4.3, F = 2.4, S = 1.3 };
        Assert.Throws<ArgumentException>(() => (p with { NotchWidth = 1.0 }).Build());          // width without depth
        Assert.Throws<ArgumentException>(() => (p with { NotchWidth = 2.4, NotchDepth = 0.3 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { NotchWidth = 1.0, NotchDepth = 1.3 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { F = 4.4 }).Build());                   // wider than the body
        Assert.Throws<ArgumentException>(() => (p with { TerminationThickness = 1.3 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Terminations = CapacitorTerminations.Wraparound, NotchWidth = 1.0, NotchDepth = 0.3 }).Build());
    }

    [Fact]
    public void A_stack_holds_its_chips_between_folded_frames()
    {
        // Vishay E6 8089-133: 3 × 2 EE chips, each 7.3 long, (13.3 − 0.3 − 0.2) / 3 high and (8.9 − 0.2) / 2 across.
        ComponentModel m = Checks.AssertClean(DocumentationExamples.StackedE6());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(6 + 12 + 2, m.Part.Bodies.Count);
        Assert.Equal(["1", "2"], m.Terminals.Select(t => t.Name));

        // Each frame: the end plate, folds 1.9 long under and over, 7.4 wide; it seats on its bottom fold.
        Box3 frame = m.Body("pin1").Bounds;
        AssertBox(new Box3(new Vec3(-4.0, -3.7, 0), new Vec3(-2.1, 3.7, 13.3)), frame);
        Assert.Equal(1.9 * 7.4, m.Pin("1").ContactArea, 9);

        // A dimple over each chip: pressed in from the outside, proud inside.
        Assert.Equal(6, m.Body("pin1").Faces.Count(f => f.Lineage?.Feature == "dimple" && f.Surface is PlaneGeom pl && Math.Abs(pl.Frame.Origin.X + 3.95) < 1e-9));
        Assert.Equal(6, m.Body("pin1").Faces.Count(f => f.Lineage?.Feature == "dimple" && f.Surface is PlaneGeom pl && Math.Abs(pl.Frame.Origin.X + 3.80) < 1e-9));

        double bh = (13.3 - 0.3 - 0.2) / 3, bw = (8.9 - 0.2) / 2;
        Box3 first = m.Body("chip 1 cap 1").Bounds;
        AssertBox(new Box3(new Vec3(-3.65, -4.45, 0.15), new Vec3(-2.35, -4.45 + bw, 0.15 + bh)), first);
        Assert.Equal(13.3 - 0.15, m.Body("chip 6 cap 2").Bounds.Max.Z, 9);

        // The anode band on each top chip, just clear of the top fold.
        Assert.True(HasBand(m.Body("chip 5")));
        Assert.True(HasBand(m.Body("chip 6")));
        Assert.False(HasBand(m.Body("chip 1")));
        Face band = Assert.Single(m.Body("chip 5").Faces, f => f.Lineage?.Feature == "polarity band");
        Assert.Equal(-2.05, band.OuterLoop.Coedges.Min(c => c.StartVertex.Point.X), 9);
    }

    [Fact]
    public void A_stack_of_plain_chips_shows_no_caps()
    {
        // Vishay M2 8060-45: two plain M1 chips.
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.StackedM2());
        Assert.Equal(["chip 1", "chip 2", "pin1", "pin2"], m.Part.Bodies.Select(b => b.Name));
        AssertBox(new Box3(new Vec3(-3.65, -3.0, 0.15), new Vec3(3.65, 3.0, 2.2)), m.Body("chip 1").Bounds);
        Assert.Equal(2.3, m.Body("chip 2").Bounds.Min.Z, 9);
        Assert.True(HasBand(m.Body("chip 2")));
        Assert.Equal(2.2 * 4.5, m.Pin("2").ContactArea, 9);

        var p = new StackedCapacitor { L = 8.0, W = 6.0, H = 4.5, F = 4.5, S = 2.2, Rows = 2, Chips = StackedChip.Plain };
        Assert.Throws<ArgumentException>(() => (p with { Rows = 0 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { F = 6.5 }).Build());                   // wider than the stack
        Assert.Throws<ArgumentException>(() => (p with { S = 0.1 }).Build());                   // folds shorter than the frame is thick
        Assert.Throws<ArgumentException>(() => (p with { ChipCapLength = 1.3 }).Build());       // plain chips have no caps
        Assert.Throws<ArgumentException>(() => (p with { Rows = 1, RowGap = 0.1 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { DimpleDepth = 0.2 }).Build());         // through the frame
        Assert.Throws<ArgumentException>(() => (p with { EndGap = 3.9 }).Build());              // no room for the chips
    }
}
