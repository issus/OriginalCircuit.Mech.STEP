using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>
/// Four-terminal wire-wound chips: wound baluns and common-mode chokes such as TDK ATB2012 and
/// ACM2012, Murata DLW21 and Bourns SRF. A ferrite drum core, its barrel wound with wire between
/// two end flanges, with an optional ferrite plate across the top. Each flange carries two
/// terminals at the corners of its underside, which may climb its end face. L × W × H; pin 1 at
/// the top left (−X, +Y), 2 below it, 3 at the bottom right and 4 above it.
/// </summary>
/// <remarks>
/// The winding is cosmetic, drawn as <see cref="WireWoundChipInductor"/> draws it: closed rings
/// round the barrel, each leaning a little. The windings' ends are not run out to the terminals.
/// </remarks>
public sealed record FourTerminalChipCoil : PackageTemplate
{
    /// <inheritdoc/>
    public override string Family => "INDC4";

    /// <summary>L: the length over the flanges (X).</summary>
    public Dim L { get; init; }

    /// <summary>W: the width of the flanges (Y).</summary>
    public Dim W { get; init; }

    /// <summary>H: the height, over the top plate where there is one.</summary>
    public Dim H { get; init; }

    /// <summary>F: each flange's length along X, from the end.</summary>
    public Dim F { get; init; }

    /// <summary>b: each terminal's width along Y.</summary>
    public Dim TerminalWidth { get; init; }

    /// <summary>The gap between a flange's two terminals (default: the terminals flush with the sides; or give <see cref="TerminalPitch"/>).</summary>
    public Dim? TerminalGap { get; init; }

    /// <summary>The centre-to-centre pitch of a flange's two terminals, in place of <see cref="TerminalGap"/>.</summary>
    public Dim? TerminalPitch { get; init; }

    /// <summary>Each terminal's length under the flange, from the end (default F).</summary>
    public Dim? TerminalLength { get; init; }

    /// <summary>Each terminal's height up the end face.</summary>
    public Dim? TerminalHeight { get; init; }

    /// <summary>The flanges' underside above the seating plane between and beside the terminals.</summary>
    public Dim? FlangeLift { get; init; }

    /// <summary>The thickness of the ferrite plate across the top (0 for none: the flanges stand to the full height).</summary>
    public Dim? PlateThickness { get; init; }

    /// <summary>W*: the width over the winding (default W: level with the flanges).</summary>
    public Dim? WindingWidth { get; init; }

    /// <summary>The height of the barrel's underside above the seating plane.</summary>
    public Dim? BarrelBottom { get; init; }

    /// <summary>The radius rounding the barrel's long edges, which the wire bends round.</summary>
    public Dim? BarrelRound { get; init; }

    /// <summary>The wire diameter.</summary>
    public Dim? WireDiameter { get; init; }

    /// <summary>The number of turns drawn (default as many as fit with a little more than a wire's width between them).</summary>
    public int? Turns { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        double l = ctx.Positive("L", L), w = ctx.Positive("W", W), h = ctx.Positive("H", H), f = ctx.Positive("F", F);
        double b = ctx.Positive("b", TerminalWidth);
        if (TerminalGap is not null && TerminalPitch is not null)
        {
            throw new ArgumentException($"{Family}: give the terminals' gap or their pitch, not both.");
        }

        double pitch = TerminalPitch is Dim p ? ctx.Positive("terminal pitch", p)
            : ctx.Use("terminal gap", TerminalGap, w - (2 * b), "the terminals flush with the sides") + b;
        double e = ctx.Use("terminal length", TerminalLength, f, "the flange length");
        double th = ctx.Use("terminal height", TerminalHeight, 0.25 * h, "a quarter of the height");
        double lift = ctx.Use("flange lift", FlangeLift, Math.Min(0.03, 0.5 * th), "the flanges just off the board");
        double plate = ctx.Use("plate thickness", PlateThickness, 0, "no top plate");
        double top = h - plate;
        if (!(f < l / 2) || !(e > 0) || !(e <= f + 1e-9) || !(pitch > b) || !((pitch + b) / 2 <= (w / 2) + 1e-9)
            || !(plate >= 0) || !(lift >= 0) || !(lift < th) || !(th <= top + 1e-9))
        {
            throw new ArgumentException($"{Family}: the terminals ({b} wide at {pitch} pitch, {e} long, {th} high) must fit the flanges ({f} × {w}, {top} high) apart, with the flanges' underside ({lift}) below their tops.");
        }

        double wStar = ctx.Use("winding width", WindingWidth, w, "the winding level with the flanges");
        double d = ctx.Use("wire diameter", WireDiameter, 0.06 * w, "6 % of the width");
        double zb = ctx.Use("barrel bottom", BarrelBottom, Math.Max(lift, 0.1 * h) + d, "the wire's underside a tenth of the height up");
        double bw = wStar - (2 * d), zt = plate > 0 ? top - d : top - (1.5 * d), hb = zt - zb;
        if (!(d > 0) || !(bw > 0) || !(bw <= w + 1e-9) || !(zb - d > 0) || !(hb > 0))
        {
            throw new ArgumentException($"{Family}: the barrel ({bw} wide, from {zb} to {zt}) must be no wider than the flanges and lift the wire ({d}) off the seating plane, with room for it under the top.");
        }

        double rb = ctx.Use("barrel round", BarrelRound, Math.Min(d, 0.2 * Math.Min(bw, hb)), "the wire diameter, at most a fifth of the barrel");
        if (!(rb > 0) || !(rb < Math.Min(bw, hb) / 2))
        {
            throw new ArgumentException($"{Family}: the barrel round ({rb}) must be positive and less than half the barrel ({bw} × {hb}).");
        }

        double lb = l - (2 * f), room = lb - (1.5 * d);
        int turns = (int)ctx.Use("turns", Turns is int n ? n : null, Math.Max(1, Math.Floor((room / (1.8 * d)) + 0.5)), "as many as fit 1.8 wire diameters apart", DimensionUnit.Count);
        double turnPitch = Math.Min(2.5 * d, turns > 1 ? room / (turns - 0.5) : 2 * room);
        if (turns < 1 || !(room > 0) || !(turnPitch >= 1.1 * d))
        {
            throw new ArgumentException($"{Family}: {turns} turns of {d} wire do not fit the barrel ({lb} long).");
        }

        string name = Name ?? string.Create(CultureInfo.InvariantCulture, $"{Family}-{Code(l)}{Code(w)}X{Math.Round(h * 100):0}");

        // The core: a flange at each end from the lift to the top, the rounded barrel between.
        double x0 = (l / 2) - f;
        Solid core = Feature.Extrude(Profile.RoundedRect(bw, hb, rb, new Vec2(0, (zb + zt) / 2)), Workplane.YZ.Offset(-x0 - (f / 2)), lb + f, new ExtrudeOptions(Name: "barrel"));
        foreach (double s in (double[])[-1, 1])
        {
            double inner = s * x0, outer = s * l / 2;
            core = core.Union(Primitives.Box(new Vec3(Math.Min(inner, outer), -w / 2, lift), new Vec3(Math.Max(inner, outer), w / 2, top), "flange"));
        }

        // The terminals: a block at each corner of a flange's underside, flush with its end, set
        // into it and standing up the end face.
        Solid Terminal(double sx, double sy)
        {
            double xa = sx * l / 2, xb = sx * ((l / 2) - e);
            return Primitives.Box(new Vec3(Math.Min(xa, xb), (sy * pitch / 2) - (b / 2), 0), new Vec3(Math.Max(xa, xb), (sy * pitch / 2) + (b / 2), th), "terminal");
        }

        Solid[] pins = [Terminal(-1, 1), Terminal(-1, -1), Terminal(1, -1), Terminal(1, 1)];
        core = pins.Aggregate(core, (c, pin) => c.Subtract(pin));
        Part part = new Part(name).Add("core", core, ctx.Palette.Ferrite);
        if (plate > 0)
        {
            part = part.Add("plate", Primitives.Box(new Vec3(-l / 2, -w / 2, top), new Vec3(l / 2, w / 2, h), "plate"), ctx.Palette.Ferrite);
        }

        double lean = Math.Atan(turnPitch / 2 / (bw + d)), half = ((bw + d) / 2) / Math.Cos(lean), rc = rb + (d / 2), rise = hb + d;
        for (int k = 0; k < turns; k++)
        {
            double xc = (k - ((turns - 1) / 2.0)) * turnPitch;
            Workplane plane = Workplane.YZ.Rotated(Vec3.UnitZ, Angle.Rad(lean)).Translated(new Vec3(xc, 0, 0));
            PlanarPath loop = PlanarPath.Begin(plane, new Vec2(0, zb - (d / 2)), Vec2.UnitX)
                .Line(half - rc).Arc(rc, Angle.Deg(90)).Line(rise - (2 * rc)).Arc(rc, Angle.Deg(90)).Line((2 * half) - (2 * rc))
                .Arc(rc, Angle.Deg(90)).Line(rise - (2 * rc)).Arc(rc, Angle.Deg(90)).Line(half - rc);
            part = part.Add(string.Create(CultureInfo.InvariantCulture, $"turn {k + 1}"), Feature.Sweep(Profile.Circle(d / 2), loop, "turn"), ctx.Palette.MagnetWire);
        }

        for (int i = 0; i < 4; i++)
        {
            part = part.Add(string.Create(CultureInfo.InvariantCulture, $"pin{i + 1}"), pins[i], ctx.Palette.Tin);
        }

        return new PackageBuild(part, Envelope.Centred(l, Math.Max(w, wStar), h),
            [new("1", "pin1"), new("2", "pin2"), new("3", "pin3"), new("4", "pin4")]);
    }

    private static string Code(double v) => Math.Round(v * 10).ToString("00", CultureInfo.InvariantCulture);
}
