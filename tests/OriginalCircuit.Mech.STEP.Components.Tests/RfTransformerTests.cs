using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public sealed class RfTransformerTests
{
    [Fact]
    public void A_wrapped_lead_transformer_numbers_clockwise_and_wires_its_connected_pins()
    {
        // TC1-1-13MG2+: place 5 empty, pin 2 not connected, numbered clockwise from the bottom left.
        ComponentModel m = Checks.AssertClean(DocumentationExamples.MiniCircuitsTransformer());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("TC1-1-13MG2+", m.Part.Name);
        Assert.Equal(["1", "2", "3", "4", "6"], m.Terminals.Select(t => t.Name));

        // Each folded strip lies flat under the base from 0.76 in from the base's edge (1.805) to
        // where it bends up round it: a strip c = 0.1 thick bent on its centre line at radius c.
        double inner = 1.805 - 0.76, bend = 1.805 + 0.05 - 0.1;
        Checks.AssertPinAt(m, "1", -(inner + bend) / 2, -1.27);
        Checks.AssertPinAt(m, "3", -(inner + bend) / 2, 1.27);
        Checks.AssertPinAt(m, "4", (inner + bend) / 2, 1.27);
        Checks.AssertPinAt(m, "6", (inner + bend) / 2, -1.27);
        Assert.Equal(0.64 * (bend - inner), m.Pin("1").ContactArea, 9);
        Assert.Equal(1.905, m.Body("pin4").Bounds.Max.X, 9);

        // The base rests on the strips; the glue and the core stand on it, the core to A.
        Box3 baseBox = m.Body("base").Bounds, core = m.Body("core").Bounds, glue = m.Body("glue").Bounds;
        Assert.Equal(0.10, baseBox.Min.Z, 9);
        Assert.Equal(0.74, baseBox.Max.Z, 9);
        Assert.Equal(3.61, baseBox.Size.X, 9);
        Assert.Equal(0.74, glue.Min.Z, 9);
        Assert.Equal(0.79, glue.Max.Z, 9);
        Assert.Equal(1.80 + 0.20, glue.Size.X, 9);
        Assert.Equal(0.79, core.Min.Z, 9);
        Assert.Equal(3.81, core.Max.Z, 9);
        Assert.Equal(1.80, core.Size.X, 9);
        Assert.Equal(3.20, core.Size.Y, 9);

        // Five turns round each outer wall; a wire and a joint for every pin but 2.
        Assert.Equal(10, m.Part.Bodies.Count(b => b.Name.StartsWith("turn ", StringComparison.Ordinal)));
        Assert.Equal(["wire 1", "wire 3", "wire 4", "wire 6"], m.Part.Bodies.Where(b => b.Name.StartsWith("wire ", StringComparison.Ordinal)).Select(b => b.Name));
        Assert.Equal(4, m.Part.Bodies.Count(b => b.Name.StartsWith("solder ", StringComparison.Ordinal)));

        // The turns stay within the part; the wires end on their lands.
        foreach (PartBody body in m.Part.Bodies.Where(b => b.Name.StartsWith("turn ", StringComparison.Ordinal) || b.Name.StartsWith("wire ", StringComparison.Ordinal)))
        {
            Assert.True(body.Solid.Bounds.Max.Z < 3.81 && body.Solid.Bounds.Min.Z > 0.84 - 1e-9, $"{body.Name}: {body.Solid.Bounds}");
        }

        // A wire's end sits half its diameter over the land's top (0.84), tilted a little toward it.
        Assert.InRange(m.Body("wire 1").Bounds.Min.Z, 0.84, 0.84 + 0.045);
    }

    [Fact]
    public void A_castellated_ring_divider_has_plated_half_holes_and_turns_over_its_top()
    {
        ComponentModel m = Checks.AssertClean(DocumentationExamples.MacomPowerDivider());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(["1", "2", "3", "4", "5", "6"], m.Terminals.Select(t => t.Name));

        // A land 0.76 wide and 0.9 long, less the half-hole's open half (radius 0.25 − 0.035).
        double open = 0.25 - 0.035;
        Assert.Equal((0.76 * 0.90) - (Math.PI * open * open / 2), m.Pin("1").ContactArea, 2);       // the contact follows the hole's faceted edge
        Assert.True(m.Pin("1").Position.X < 0 && Math.Abs(m.Pin("1").Position.Y + 1.27) < 1e-9, $"{m.Pin("1").Position}");
        Assert.True(m.Pin("4").Position.X > 0 && Math.Abs(m.Pin("4").Position.Y - 1.27) < 1e-9, $"{m.Pin("4").Position}");
        Assert.Equal(-2.105, m.Body("pin1").Bounds.Min.X, 9);
        Assert.Equal(0.035 + 0.50 + 0.035, m.Body("pin1").Bounds.Max.Z, 9);

        // The base is cut by six half-holes 0.5 across, through its thickness.
        double half = Math.PI * 0.25 * 0.25 / 2;
        Assert.Equal(((4.21 * 4.35) - (6 * half)) * 0.50, m.Body("base").MassProperties.Volume, 6);

        // The ring's turns stand a wire's width over its top, reaching A.
        Assert.Equal(2.95 - (1.05 * 0.10), m.Body("core").Bounds.Max.Z, 9);
        Assert.Equal(5, m.Part.Bodies.Count(b => b.Name.StartsWith("turn ", StringComparison.Ordinal)));
        Assert.Equal(2.95, m.Body("turn 1").Bounds.Max.Z, 9);
        Assert.Equal(6, m.Part.Bodies.Count(b => b.Name.StartsWith("wire ", StringComparison.Ordinal)));
    }

    [Fact]
    public void An_outline_is_enough()
    {
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.RfTransformerOutline());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("RFXFMR-381X381X381", m.Part.Name);
        Assert.Equal(["1", "2", "3", "4", "5", "6"], m.Terminals.Select(t => t.Name));

        // Numbered down the left from the top, up the right.
        Assert.True(m.Pin("1").Position.X < 0 && m.Pin("1").Position.Y > 1);
        Assert.True(m.Pin("4").Position.X > 0 && m.Pin("4").Position.Y < -1);
        Assert.Equal(3.81, m.Body("core").Bounds.Max.Z, 9);
        Assert.Equal(6, m.Part.Bodies.Count(b => b.Name.StartsWith("wire ", StringComparison.Ordinal)));
        Assert.All(m.Part.Bodies, b => Assert.True(b.Solid.Bounds.Max.X <= 1.905 + 1e-9 && b.Solid.Bounds.Max.Y <= 1.905 + 1e-9, b.Name));
    }

    [Fact]
    public void A_top_hat_caps_the_core_and_carries_the_pin_1_dot()
    {
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.TopHatTransformer());
        Checks.AssertFillsEnvelope(m);
        Box3 hat = m.Body("top hat").Bounds;
        Assert.Equal(4.06, hat.Max.Z, 9);
        Assert.Equal(4.06 - 0.33, hat.Min.Z, 9);
        Assert.Equal(3.2, hat.Size.X, 9);
        Assert.Equal(3.4, hat.Size.Y, 9);
        Assert.Equal(4.06 - 0.33, m.Body("core").Bounds.Max.Z, 9);

        // The dot is imprinted in the hat's top, in the corner over pin 1 (bottom left, clockwise).
        RfTransformer plain = new() { D = 3.81, E = 3.81, A = 4.06, Pitch = 1.27, TerminalWidth = 0.64, TopHatThickness = 0.33 };
        Assert.Equal(plain.Build().Body("top hat").Faces.Count + 1, m.Body("top hat").Faces.Count);
        Assert.True(m.Pin("1").Position.X < 0 && m.Pin("1").Position.Y < 0);
    }

    [Fact]
    public void A_core_along_the_rows_wires_the_lands_past_its_ends()
    {
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.AlongRowsBalun());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(["1", "2", "3", "4", "5"], m.Terminals.Select(t => t.Name));

        // Turned half a turn: pins 1–3 down the right side, 4 at the bottom left and 5 at the top left.
        Checks.AssertPinAt(m, "2", null, 0, 1e-9);
        Assert.True(m.Pin("1").Position.X > 0 && m.Pin("1").Position.Y > 1);
        Assert.True(m.Pin("3").Position.X > 0 && m.Pin("3").Position.Y < -1);
        Assert.True(m.Pin("4").Position.X < 0 && m.Pin("4").Position.Y < -1);
        Assert.True(m.Pin("5").Position.X < 0 && m.Pin("5").Position.Y > 1);
        Assert.Equal(["wire 1", "wire 3", "wire 4", "wire 5"], m.Part.Bodies.Where(b => b.Name.StartsWith("wire ", StringComparison.Ordinal)).Select(b => b.Name));

        // The core's mouths stop a turn short of the corner lands' centres (1.27 out).
        Box3 core = m.Body("core").Bounds;
        Assert.True(core.Size.Y > core.Size.X, $"{core}");
        double d = 0.025 * 3.81;
        Assert.Equal(2 * (1.27 - (1.05 * d)), core.Size.Y, 9);

        // The middle lands lie beside the core, not past its ends: their wires come off its sides,
        // from the lowest turn round each wall, out over the land.
        RfTransformer p = new()
        {
            D = 3.81, E = 3.81, A = 2.79, Pitch = 1.27, TerminalWidth = 0.76, TerminalStyle = RfTerminalStyle.Castellated,
            CoreAxis = RfCoreAxis.AlongRows,
        };
        ComponentModel all = Checks.AssertClean(p.Build());
        Checks.AssertFillsEnvelope(all);
        Assert.Equal(6, all.Part.Bodies.Count(b => b.Name.StartsWith("wire ", StringComparison.Ordinal)));
        Box3 side = all.Body("wire 2").Bounds, body = all.Body("core").Bounds;
        Assert.True(side.Max.X < body.Min.X && side.Min.X < all.Pin("2").Position.X + 0.1, $"{side}");
        Assert.True(Math.Abs(side.Center.Y) < 0.1, $"{side}");

        // On a ring they come off its outermost turn and over its shoulder.
        ComponentModel ring = Checks.AssertClean((p with { Core = RfCoreShape.Ring, A = 3.2 }).Build());
        Assert.True(ring.Body("wire 5").Bounds.Max.Z > ring.Body("core").Bounds.Max.Z, $"{ring.Body("wire 5").Bounds}");
        Assert.True(ring.Body("wire 5").Bounds.Max.X <= 1.905, $"{ring.Body("wire 5").Bounds}");
    }

    [Fact]
    public void Gull_wing_leads_leave_a_raised_base_and_show_a_land_on_its_top()
    {
        ComponentModel m = Checks.AssertClean(DocumentationSnippets.GullWingBalun());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(["1", "3", "4", "5", "6"], m.Terminals.Select(t => t.Name));

        // The foot, 0.5 long, out to the tip at E / 2.
        Checks.AssertPinAt(m, "1", -(2.695 - 0.25), 1.5);
        Checks.AssertPinAt(m, "5", 2.695 - 0.25, 0);
        Assert.Equal(0.5 * 0.5, m.Pin("1").ContactArea, 6);
        Assert.Equal(-2.695, m.Body("pin1").Bounds.Min.X, 9);

        // The base stands 0.1 off the board, 0.3 A thick; each lead's land shows on its top.
        Box3 baseBox = m.Body("base").Bounds;
        Assert.Equal(0.1, baseBox.Min.Z, 9);
        Assert.Equal(0.1 + (0.3 * 3.63), baseBox.Max.Z, 9);
        Assert.Equal(baseBox.Max.Z + 0.15, m.Body("pin1").Bounds.Max.Z, 9);
        Assert.Equal(-1.8 + (0.15 * 3.6), m.Body("pin1").Bounds.Max.X, 9);
    }

    [Fact]
    public void Numbering_runs_anticlockwise_by_default_and_clockwise_on_request()
    {
        RfTransformer p = new() { D = 3.81, E = 3.81, A = 3.81, Pitch = 1.27, TerminalWidth = 0.64, Turns = 0, GlueThickness = 0 };
        ComponentModel ccw = Checks.AssertClean(p.Build(), export: false), cw = Checks.AssertClean((p with { Clockwise = true }).Build(), export: false);
        double[] ys = [1.27, 0, -1.27, -1.27, 0, 1.27];
        for (int i = 0; i < 6; i++)
        {
            string pin = (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
            Assert.Equal(ys[i], ccw.Pin(pin).Position.Y, 9);
            Assert.Equal(-ys[i], cw.Pin(pin).Position.Y, 9);
            Assert.Equal(i < 3 ? -1 : 1, Math.Sign(cw.Pin(pin).Position.X));
        }

        // No turns and no glue: no such bodies, and the core stands on the base.
        Assert.DoesNotContain(ccw.Part.Bodies, b => b.Name.StartsWith("turn ", StringComparison.Ordinal) || b.Name == "glue");
        Assert.Equal(ccw.Body("base").Bounds.Max.Z, ccw.Body("core").Bounds.Min.Z, 12);
    }

    [Fact]
    public void A_ring_with_no_turns_reaches_A_with_its_core()
    {
        RfTransformer p = new() { D = 3.81, E = 3.81, A = 3.0, Pitch = 1.27, TerminalWidth = 0.64, Core = RfCoreShape.Ring, Turns = 0 };
        ComponentModel m = Checks.AssertClean(p.Build(), export: false);
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(3.0, m.Body("core").Bounds.Max.Z, 9);
    }

    [Fact]
    public void Parts_that_do_not_fit_are_refused()
    {
        RfTransformer p = new() { D = 3.81, E = 3.81, A = 3.81, Pitch = 1.27, TerminalWidth = 0.64 };
        Assert.Throws<ArgumentException>(() => (p with { E1 = 3.5 }).Build());                                         // wrapped: E ≠ E1 + 2c
        Assert.Throws<ArgumentException>(() => (p with { TerminalStyle = RfTerminalStyle.Castellated, E1 = 3.6 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { TerminalStyle = RfTerminalStyle.GullWing, E1 = 3.81 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Omit = [7] }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Omit = [1, 2, 3, 4, 5, 6] }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Unwired = ["9"] }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Pitch = 1.6 }).Build());                                      // rows longer than D
        Assert.Throws<ArgumentException>(() => (p with { Turns = 20 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Turns = -1 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { CoreLength = 3.0 }).Build());                                 // over the lands
        Assert.Throws<ArgumentException>(() => (p with { CoreWidth = 3.81 }).Build());                                 // turns past D
        Assert.Throws<ArgumentException>(() => (p with { HoleDiameter = 1.5 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { RingWall = 0.5 }).Build());                                   // a binocular core
        Assert.Throws<ArgumentException>(() => (p with { A = 0.6 }).Build());                                          // no room for a core
        Assert.Throws<ArgumentException>(() => (p with { TopHatColour = Appearance.FromHex("#000000", "black") }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Pin1Diameter = 0.3 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { GlueThickness = 0, GlueSpread = 0.1 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { Core = RfCoreShape.Ring, Pin1 = Pin1Mark.Dot }).Build());      // under the turns
        Assert.Throws<ArgumentException>(() => (p with { Pin1 = Pin1Mark.Band }).Build());

        // A ring's mark fits on a top hat.
        Checks.AssertClean((p with { Core = RfCoreShape.Ring, Pin1 = Pin1Mark.Dot, TopHatThickness = 0.3 }).Build(), export: false);
    }
}
