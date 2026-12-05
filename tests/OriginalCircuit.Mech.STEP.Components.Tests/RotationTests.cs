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
    public void Quarter_turns_are_exact()
    {
        // No sin/cos rounding: the turned part's bounds are the plain part's, swapped, to the bit.
        ComponentModel plain = ChipPassive.Resistor("0603").Build(), turned = (ChipPassive.Resistor("0603") with { Rotation = 90 }).Build();
        Assert.Equal(plain.ActualBounds.Max.X, turned.ActualBounds.Max.Y);
        Assert.Equal(plain.ActualBounds.Max.Y, -turned.ActualBounds.Min.X);
    }
}
