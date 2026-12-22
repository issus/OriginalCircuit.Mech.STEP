using OriginalCircuit.Mech.STEP.Geometry;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public sealed class RotationTests
{
    [Theory]
    [InlineData(90, -1.0)]
    [InlineData(-270, -1.0)]
    [InlineData(180, 1.0)]
    [InlineData(270, 1.0)]
    public void Every_template_turns_in_quarter_turns_with_its_envelope_and_terminals(int degrees, double pin1X)
    {
        ComponentModel plain = Soic.Narrow(8).Build(), turned = (Soic.Narrow(8) with { Rotation = degrees }).Build();
        Checks.AssertClean(turned, export: false);
        Checks.AssertFillsEnvelope(turned);
        bool quarter = degrees % 180 != 0;
        Assert.Equal(quarter ? plain.Envelope.Width : plain.Envelope.Length, turned.Envelope.Length, 12);
        Assert.Equal(plain.Envelope.Height, turned.Envelope.Height, 12);
        Assert.Equal(plain.Pin("1").ContactArea, turned.Pin("1").ContactArea, 12);

        // SOIC pin 1 is at the top of the left side: a quarter turn anticlockwise takes it to the
        // bottom left, a half turn to the bottom right, three quarters to the top right.
        Vec3 p = turned.Pin("1").Position;
        Assert.Equal(pin1X, Math.Sign(p.X));
        Assert.Equal(degrees is 90 or -270 or 180 ? -1 : 1, Math.Sign(p.Y));
    }

    [Fact]
    public void A_whole_turn_or_none_changes_nothing()
    {
        ComponentModel plain = Soic.Narrow(8).Build(), whole = (Soic.Narrow(8) with { Rotation = 360 }).Build();
        Assert.Equal(plain.Pin("1").Position, whole.Pin("1").Position);
        Assert.Equal(plain.ActualBounds, whole.ActualBounds);
    }

    [Fact]
    public void Only_quarter_turns_are_allowed()
    {
        Assert.Throws<ArgumentException>(() => (Soic.Narrow(8) with { Rotation = 45 }).Build());
    }

    [Fact]
    public void An_offset_moves_the_part_its_envelope_and_terminals_after_turning()
    {
        ComponentModel plain = Soic.Narrow(8).Build(), moved = (Soic.Narrow(8) with { Offset = new Vec2(1.0, -2.0) }).Build();
        Checks.AssertClean(moved, export: false);
        Checks.AssertFillsEnvelope(moved);
        Assert.True(moved.Pin("1").Position.ApproximatelyEquals(plain.Pin("1").Position + new Vec3(1.0, -2.0, 0), 1e-12));
        Assert.Equal(plain.Envelope.Bounds.Min + new Vec3(1.0, -2.0, 0), moved.Envelope.Bounds.Min);
        Assert.Equal(plain.ActualBounds.Max.X + 1.0, moved.ActualBounds.Max.X, 12);

        // A TO-220 turned so its tab faces +X and moved so its body's plan centre is the origin:
        // the body spans 2.54 − 4.57 to 2.54 from the lead line, turned onto X, then moved back
        // by its middle, 2.54 − 4.57 / 2. Its given contacts move too.
        double centre = 2.54 - (4.57 / 2);
        ComponentModel to220 = Checks.AssertClean((To220.Standard() with { Rotation = 270, Offset = new Vec2(-centre, 0) }).Build(), export: false);
        Checks.AssertFillsEnvelope(to220);
        Box3 body = to220.Body("tab").Bounds.Union(to220.Body("body").Bounds);
        Assert.Equal(0, (body.Min.X + body.Max.X) / 2, 9);
        Assert.Equal(4.57 / 2, body.Max.X, 9);
        Checks.AssertPinAt(to220, "1", -centre, 2.54);
        Checks.AssertPinAt(to220, "3", -centre, -2.54);
    }

    [Fact]
    public void Quarter_turns_are_exact()
    {
        // No sin/cos rounding: the turned part's bounds are the plain part's, swapped, to the bit.
        ComponentModel plain = ChipPassive.Resistor("0603").Build(), turned = (ChipPassive.Resistor("0603") with { Rotation = 90 }).Build();
        Assert.Equal(plain.ActualBounds.Max.X, turned.ActualBounds.Max.Y);
        Assert.Equal(plain.ActualBounds.Max.Y, -turned.ActualBounds.Min.X);
    }
}
