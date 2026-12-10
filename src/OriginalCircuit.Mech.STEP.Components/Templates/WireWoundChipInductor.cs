using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>
/// Wire-wound chip inductors (RF chip coils such as Murata LQW and JELF, Coilcraft CS): a ceramic
/// former shaped like a dumbbell, with a flange at each end standing on its terminal and a barrel
/// between them carrying the winding. A resin coat across the top (optional) gives the pick-up
/// face. L × W × H, pin 1 on the left; the default name is the IPC-7351 one (INDC1005X50).
/// </summary>
/// <remarks>
/// The winding is cosmetic: <see cref="Turns"/> loops of wire round the barrel, each a closed
/// ring leaning a little so it crosses the underside on the slant, as a helix does. The wire's
/// ends are not run out to the terminals.
/// </remarks>
public sealed record WireWoundChipInductor : PackageTemplate
{
    /// <inheritdoc/>
    public override string Family => "INDC";

    /// <summary>L: the length over the terminals (X).</summary>
    public Dim L { get; init; }

    /// <summary>W: the width of the former and terminals (Y).</summary>
    public Dim W { get; init; }

    /// <summary>H: the height.</summary>
    public Dim H { get; init; }

    /// <summary>e: the terminal length, from each end.</summary>
    public Dim TerminalLength { get; init; }

    /// <summary>The terminal thickness under the flange.</summary>
    public Dim? TerminalThickness { get; init; }

    /// <summary>W*: the width over the winding, which may stand out beyond the flanges (default W: level with them).</summary>
    public Dim? WindingWidth { get; init; }

    /// <summary>The flange length along X (default the terminal length).</summary>
    public Dim? FlangeLength { get; init; }

    /// <summary>The height of the barrel's underside above the seating plane.</summary>
    public Dim? BarrelBottom { get; init; }

    /// <summary>The radius rounding the barrel's long edges, which the wire bends round.</summary>
    public Dim? BarrelRound { get; init; }

    /// <summary>The thickness of the resin coat across the top (0 for none: the flanges stand to the full height).</summary>
    public Dim? CoatThickness { get; init; }

    /// <summary>The wire diameter.</summary>
    public Dim? WireDiameter { get; init; }

    /// <summary>The number of turns drawn (default as many as fit with a little more than a wire's width between them).</summary>
    public int? Turns { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        double l = ctx.Positive("L", L), w = ctx.Positive("W", W), h = ctx.Positive("H", H), e = ctx.Positive("terminal length", TerminalLength);
        double t = ctx.Use("terminal thickness", TerminalThickness, 0.2 * h, "a fifth of the height");
        double wStar = ctx.Use("winding width", WindingWidth, w, "the winding level with the flanges");
        double d = ctx.Use("wire diameter", WireDiameter, 0.1 * w, "a tenth of the width");
        double f = ctx.Use("flange length", FlangeLength, e, "the terminal length");
        double coat = ctx.Use("coat thickness", CoatThickness, 0.25 * h, "a quarter of the height");
        double zb = ctx.Use("barrel bottom", BarrelBottom, t + d, "the wire's underside level with the terminals' tops");
        if (!(e < l / 2) || !(f < l / 2) || !(t > 0) || !(d > 0) || !(coat >= 0) || !(t + coat < h))
        {
            throw new ArgumentException($"{Family}: the terminals ({e} long, {t} thick), flanges ({f}) and coat ({coat}) do not fit {l} × {h}.");
        }

        // The barrel: its top leaves room for the wire under the coat (or below the flange tops).
        double bw = wStar - (2 * d), zt = coat > 0 ? h - coat - d : h - (1.5 * d), hb = zt - zb;
        if (!(bw > 0) || !(bw <= w + 1e-9) || !(zb - d > 0) || !(zb > t) || !(hb > 0))
        {
            throw new ArgumentException($"{Family}: the barrel ({bw} wide, from {zb} to {zt}) must be no wider than the flanges, lift the wire off the seating plane and stand above the terminals, with the wire ({d}) round it.");
        }

        double rb = ctx.Use("barrel round", BarrelRound, Math.Min(d, 0.2 * Math.Min(bw, hb)), "the wire diameter, at most a fifth of the barrel");
        if (!(rb > 0) || !(rb < Math.Min(bw, hb) / 2))
        {
            throw new ArgumentException($"{Family}: the barrel round ({rb}) must be positive and less than half the barrel ({bw} × {hb}).");
        }

        // The turns: spread along the barrel, a little more than a wire apart, each leaning so its
        // underside run crosses half a pitch (the side runs stay upright).
        double lb = l - (2 * f), room = lb - (1.5 * d);
        int turns = (int)ctx.Use("turns", Turns is int n ? n : null, Math.Max(1, Math.Floor((room / (1.8 * d)) + 0.5)), "as many as fit 1.8 wire diameters apart", DimensionUnit.Count);

        double pitch = Math.Min(2.5 * d, turns > 1 ? room / (turns - 0.5) : 2 * room);
        if (turns < 1 || !(room > 0) || !(pitch >= 1.1 * d))
        {
            throw new ArgumentException($"{Family}: {turns} turns of {d} wire do not fit the barrel ({lb} long).");
        }

        string name = Name ?? string.Create(CultureInfo.InvariantCulture, $"{Family}{Code(l)}{Code(w)}X{Math.Round(h * 100):0}");

        // The former: a flange on each terminal, the rounded barrel between them.
        double x0 = (l / 2) - f, top = h - coat;
        Solid core = Feature.Extrude(Profile.RoundedRect(bw, hb, rb, new Vec2(0, (zb + zt) / 2)), Workplane.YZ.Offset(-x0 - (f / 2)), lb + f, new ExtrudeOptions(Name: "barrel"));
        foreach (double s in (double[])[-1, 1])
        {
            double inner = s * x0, outer = s * l / 2;
            core = core.Union(Primitives.Box(new Vec3(Math.Min(inner, outer), -w / 2, t), new Vec3(Math.Max(inner, outer), w / 2, top), "flange"));
        }

        Solid pin2 = Primitives.Box(new Vec3((l / 2) - e, -w / 2, 0), new Vec3(l / 2, w / 2, t), "terminal");
        Solid pin1 = Shapes.Place(pin2, PackageSide.Left, 0);
        Part part = new Part(name).Add("core", core, ctx.Palette.CoilCore);
        if (coat > 0)
        {
            part = part.Add("coat", Primitives.Box(new Vec3(-l / 2, -w / 2, top), new Vec3(l / 2, w / 2, h), "coat"), ctx.Palette.CoilCoat);
        }

        // Each turn: a closed ring in a plane across the barrel, turned about Z so it leans. Its
        // centreline lies half a wire out from the barrel's faces and bends round the rounded
        // edges concentric with them.
        double lean = Math.Atan(pitch / 2 / (bw + d)), half = ((bw + d) / 2) / Math.Cos(lean), rc = rb + (d / 2), rise = hb + d;
        for (int k = 0; k < turns; k++)
        {
            double xc = (k - ((turns - 1) / 2.0)) * pitch;
            Workplane plane = Workplane.YZ.Rotated(Vec3.UnitZ, Angle.Rad(lean)).Translated(new Vec3(xc, 0, 0));
            PlanarPath loop = PlanarPath.Begin(plane, new Vec2(0, zb - (d / 2)), Vec2.UnitX)
                .Line(half - rc).Arc(rc, Angle.Deg(90)).Line(rise - (2 * rc)).Arc(rc, Angle.Deg(90)).Line((2 * half) - (2 * rc))
                .Arc(rc, Angle.Deg(90)).Line(rise - (2 * rc)).Arc(rc, Angle.Deg(90)).Line(half - rc);
            part = part.Add(string.Create(CultureInfo.InvariantCulture, $"turn {k + 1}"), Feature.Sweep(Profile.Circle(d / 2), loop, "turn"), ctx.Palette.MagnetWire);
        }

        part = part.Add("pin1", pin1, ctx.Palette.Tin).Add("pin2", pin2, ctx.Palette.Tin);
        return new PackageBuild(part, Envelope.Centred(l, Math.Max(w, wStar), h), [new("1", "pin1"), new("2", "pin2")]);
    }

    private static string Code(double v) => Math.Round(v * 10).ToString("00", CultureInfo.InvariantCulture);
}
