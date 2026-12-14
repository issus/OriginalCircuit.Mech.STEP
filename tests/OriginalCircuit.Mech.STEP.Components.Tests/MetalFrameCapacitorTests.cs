using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public sealed class MetalFrameCapacitorTests
{
    /// <summary>TDK CKG45N at nominal: two chips stacked.</summary>
    private static MetalFrameCapacitor Ckg45n => new() { L = 5.0, W = 3.5, T = 5.0, FootLength = 1.1, Stack = 2 };

    [Fact]
    public void Two_chips_stack_between_frames_whose_feet_bend_in_under_them()
    {
        ComponentModel m = Checks.AssertClean(Ckg45n.Build());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("CAPMF5035X500", m.Part.Name);
        Assert.Equal(
            ["chip 1", "chip 1 end 1", "chip 1 end 2", "chip 2", "chip 2 end 1", "chip 2 end 2", "pin1", "pin2"],
            m.Part.Bodies.Select(b => b.Name));

        // Frame 1: a plate 0.1 thick at −X up to T, and a foot 1.1 in from the end on the board.
        Box3 frame = m.Body("pin1").Bounds;
        Assert.Equal(-2.5, frame.Min.X, 9);
        Assert.Equal(-1.4, frame.Max.X, 9);
        Assert.Equal(5.0, frame.Max.Z, 9);
        Assert.Equal((0.1 * 3.5 * 4.9) + (1.1 * 3.5 * 0.1), m.Body("pin1").MassProperties.Volume, 9);
        Assert.Equal(1.1 * 3.5, m.Pin("1").ContactArea, 9);
        Assert.Equal(m.Pin("1").ContactArea, m.Pin("2").ContactArea, 9);

        // The chips: 4.8 long between the frames, standing 0.2 off the board, each
        // (5.0 − 0.2 − 0.1) / 2 = 2.35 high with 0.1 between them.
        Box3 lower = m.Body("chip 1").Bounds.Union(m.Body("chip 1 end 1").Bounds).Union(m.Body("chip 1 end 2").Bounds);
        Assert.Equal(-2.4, lower.Min.X, 9);
        Assert.Equal(2.4, lower.Max.X, 9);
        Assert.Equal(0.2, lower.Min.Z, 9);
        Assert.Equal(2.55, lower.Max.Z, 9);
        Assert.Equal(2.65, m.Body("chip 2").Bounds.Min.Z, 9);
        Assert.Equal(5.0, m.Body("chip 2").Bounds.Max.Z, 9);

        // Each chip's ends are 0.6 long (min(0.6, 0.2 × 4.8)).
        Assert.Equal(-1.8, m.Body("chip 1").Bounds.Min.X, 9);
        Assert.Equal(1.8, m.Body("chip 2").Bounds.Max.X, 9);
        Assert.Equal(Palette.Default.Ceramic, m.Body("chip 1").Appearance);
    }

    [Fact]
    public void A_single_chip_takes_the_height_and_a_narrow_foot_alone_seats()
    {
        // TDK CKG57K: one chip; then with feet narrower than the frames.
        var p = new MetalFrameCapacitor { L = 6.0, W = 5.0, T = 3.35, FootLength = 1.6 };
        ComponentModel m = Checks.AssertClean(p.Build(), export: false);
        Assert.Equal(["chip", "chip end 1", "chip end 2", "pin1", "pin2"], m.Part.Bodies.Select(b => b.Name));
        Assert.Equal(0.2, m.Body("chip").Bounds.Min.Z, 9);
        Assert.Equal(3.35, m.Body("chip").Bounds.Max.Z, 9);
        Assert.Equal(1.6 * 5.0, m.Pin("2").ContactArea, 9);

        m = Checks.AssertClean((p with { FrameWidth = 4.0, FootWidth = 2.0, FrameThickness = 0.15, Standoff = 0.3 }).Build(), export: false);
        Assert.Equal(1.6 * 2.0, m.Pin("1").ContactArea, 9);
        Assert.Equal(4.0, m.Body("pin1").Bounds.Size.Y, 9);
        Assert.Equal((0.15 * 4.0 * (3.35 - 0.15)) + (1.6 * 2.0 * 0.15), m.Body("pin1").MassProperties.Volume, 9);
        Assert.Equal(-2.85, m.Body("chip end 1").Bounds.Min.X, 9);
    }

    [Fact]
    public void A_metal_frame_capacitor_rejects_dimensions_that_do_not_fit()
    {
        Ckg45n.Build();
        Assert.Throws<ArgumentException>(() => (Ckg45n with { FootLength = 2.6 }).Build());       // longer than half L
        Assert.Throws<ArgumentException>(() => (Ckg45n with { FootLength = 0.1 }).Build());       // no foot past the frame
        Assert.Throws<ArgumentException>(() => (Ckg45n with { FrameWidth = 3.6 }).Build());       // wider than W
        Assert.Throws<ArgumentException>(() => (Ckg45n with { FootWidth = 3.6 }).Build());
        Assert.Throws<ArgumentException>(() => (Ckg45n with { Stack = 3 }).Build());
        Assert.Throws<ArgumentException>(() => (Ckg45n with { Stack = 0 }).Build());
        Assert.Throws<ArgumentException>(() => (Ckg45n with { Standoff = 5.0 }).Build());         // to the top
        Assert.Throws<ArgumentException>(() => (Ckg45n with { Standoff = 0.05 }).Build());        // into the feet
        Assert.Throws<ArgumentException>(() => (Ckg45n with { FrameThickness = 2.5 }).Build());   // no room for the chips
        Assert.Throws<ArgumentException>(() => (Ckg45n with { ChipBand = 2.4 }).Build());
        Assert.Throws<ArgumentException>(() => (Ckg45n with { Stack = 1, ChipGap = 0.1 }).Build());
    }
}
