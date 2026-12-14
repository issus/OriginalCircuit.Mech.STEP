using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>
/// Lead-less chip diodes (Schottky and switching diodes in 0201 to 1206 chip outlines): an opaque
/// black body L × W × A, coated laminate or moulding, with a termination at each end, wrapped
/// round it (and plated into castellations) or flat pads on the underside only, and a cathode
/// band on the top.
/// </summary>
/// <remarks>
/// The origin is the body's centre and Z = 0 its underside. Pin 1 is the cathode ("K") on the
/// left (−X) and pin 2 the anode ("A"); with <see cref="AnodeFirst"/> the part is turned end for
/// end, so pin 1 is the anode on the left and the band is at the right-hand end. A wrap-round
/// termination is plating <see cref="CoatThickness"/> thick, <see cref="TerminalLength"/> along
/// the underside, up the end (and round the castellation) and <see cref="TopTerminalLength"/>
/// along the top. Without <see cref="WrapRound"/> each termination is a pad that thick set into
/// the underside.
/// </remarks>
public sealed record ChipDiode : PackageTemplate
{
    /// <inheritdoc/>
    public override string Family => "DIOC";

    /// <summary>L: the length over the terminations (X).</summary>
    public Dim L { get; init; }

    /// <summary>W: the width (Y).</summary>
    public Dim W { get; init; }

    /// <summary>A: the height.</summary>
    public Dim A { get; init; }

    /// <summary>Whether the terminations wrap round the ends (default true); otherwise they are pads on the underside only.</summary>
    public bool WrapRound { get; init; } = true;

    /// <summary>How far each termination reaches along the underside from its end.</summary>
    public Dim TerminalLength { get; init; }

    /// <summary>How far each wrap-round termination reaches along the top from its end (default <see cref="TerminalLength"/>).</summary>
    public Dim? TopTerminalLength { get; init; }

    /// <summary>
    /// The terminations' extent across the width (Y), centred on the body's X axis, on the
    /// underside, the end and the top alike (default <see cref="W"/>: the full width).
    /// </summary>
    public Dim? TerminalWidth { get; init; }

    /// <summary>The castellations' diameter, half rounds plated through the middle of each end (default 0: plain ends).</summary>
    public Dim? NotchDiameter { get; init; }

    /// <summary>The terminations' plating thickness (default min(0.03, 0.1 A)).</summary>
    public Dim? CoatThickness { get; init; }

    /// <summary>
    /// The width along X of the cathode band printed on the top, starting just inside the
    /// cathode's top termination (default 15 % of L; 0 for none).
    /// </summary>
    public Dim? BandWidth { get; init; }

    /// <summary>
    /// The gap from the cathode's end of the body to the band's near edge (default 0.05 more than
    /// the top termination's length, or 0.05 without wrap-round terminations).
    /// </summary>
    public Dim? BandOffset { get; init; }

    /// <summary>The mark on the underside (default <see cref="ChipLedBottomMark.None"/>).</summary>
    public ChipLedBottomMark BottomMark { get; init; }

    /// <summary>The bottom bar's width along X, the triangle's length, or the tab's side.</summary>
    public Dim? BottomMarkSize { get; init; }

    /// <summary>Whether pin 1 is the anode (default false: pin 1 the cathode on the left).</summary>
    public bool AnodeFirst { get; init; }

    /// <summary>What each pin is, in pin order (default "K", "A", or "A", "K" with <see cref="AnodeFirst"/>).</summary>
    public IReadOnlyList<string>? PinFunctions { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        const double gap = ChipLed.Gap, over = ChipLed.Over;
        double l = ctx.Positive("L", L), w = ctx.Positive("W", W), a = ctx.Positive("A", A);
        double half = l / 2;
        bool wrap = WrapRound;
        double lb = ctx.Positive("terminal length", TerminalLength);
        double lt = wrap ? ctx.Positive("top terminal length", TopTerminalLength ?? Dim.Assumed(lb, "the same as along the underside")) : lb;
        if (!(lb < half - gap) || !(lt < half - gap))
        {
            throw new ArgumentException($"{Family}: terminations {lb} long underneath and {lt} on top must leave a gap between them in the length ({l}).");
        }

        double c = ctx.Positive("coat thickness", CoatThickness ?? Dim.Assumed(ChipLed.Round2(Math.Min(0.03, 0.1 * a), 1000), "typical plating"));
        if (!(c < a / 3) || !(c < Math.Min(lb, lt) / 2))
        {
            throw new ArgumentException($"{Family}: plating {c} thick must be under a third of the height ({a}) and half the terminations ({Math.Min(lb, lt)}).");
        }

        double tw = ctx.Use("terminal width", TerminalWidth, w, "the full width");
        if (!(tw > 0) || tw > w + 1e-9)
        {
            throw new ArgumentException($"{Family}: the terminations' width ({tw}) must be positive and no more than W ({w}).");
        }

        if (PinFunctions is { } functions && functions.Count != 2)
        {
            throw new ArgumentException($"{Family}: give one pin function per termination (2), not {functions.Count}.");
        }

        // The castellations: each notch and its plated lining must lie inside its termination.
        double rn = ctx.Use("notch diameter", NotchDiameter, 0, "plain ends") / 2;
        if (rn < 0)
        {
            throw new ArgumentException($"{Family}: the notch diameter ({2 * rn}) cannot be negative.");
        }

        if (rn > 0)
        {
            double room = Math.Min(Math.Min(lb, lt), tw / 2) - c - gap;
            if (!wrap)
            {
                throw new ArgumentException($"{Family}: castellations are plated through, so they need wrap-round terminations (WrapRound).");
            }

            if (!(rn < room + 1e-9))
            {
                throw new ArgumentException($"{Family}: a castellation {2 * rn} across does not fit inside its termination ({Math.Min(lb, lt)} long, {c} plating, {tw} wide).");
            }
        }

        double inner = half - lb;
        double markSize = ChipLed.BottomMarkSizeFor(ctx, Family, BottomMark, BottomMarkSize, inner, w, tw);

        // The cathode band on the top, by default from just inside the cathode's top termination.
        // It must stay clear of that termination and in the cathode's half of the top.
        double topLength = wrap ? lt : 0;
        double band = ctx.Use("band width", BandWidth, ChipLed.Round2(0.15 * l), "15 % of the length");
        double offset = band > 0 ? ctx.Use("band offset", BandOffset, topLength + gap, "just inside the cathode's top termination") : 0;
        double band0 = -half + offset;
        if (band < 0 || (band > 0 && (offset < topLength - 1e-9 || offset < 0 || !(band0 + band <= 1e-9))))
        {
            throw new ArgumentException($"{Family}: a cathode band {band} wide, {offset} from the cathode's end, must lie between the cathode's top termination ({topLength}) and the middle of the top ({half}).");
        }

        // The terminations, each built at the right-hand end and turned to the left where it belongs.
        Solid body = Primitives.Box(new Vec3(-half, -w / 2, 0), new Vec3(half, w / 2, a), name: "body");
        var pins = new List<Solid>();
        foreach (bool left in new[] { true, false })
        {
            double? notchY = rn > 0 ? 0 : null;
            Profile? tab = left && BottomMark == ChipLedBottomMark.Tab ? Profile.Rect(markSize, markSize, new Vec2(inner - (markSize / 2), 0)) : null;
            Solid pin = ChipLed.Termination(half, a, c, lb, lt, -tw / 2, tw / 2, notchY, rn, tab, wrap);
            if (rn > 0)
            {
                Solid hole = Feature.Extrude(Profile.Circle(rn, new Vec2(half, 0)), Workplane.XY.Offset(-over), a + (2 * over), new ExtrudeOptions(Name: "castellation"));
                body = body.Subtract(left ? hole.Transformed(ChipLed.HalfTurn) : hole);
            }

            pins.Add(left ? pin.Transformed(ChipLed.HalfTurn) : pin);
        }

        foreach (Solid pin in pins)
        {
            body = body.Subtract(pin);
        }

        body = ChipLed.PaintBottomMark(ctx, body, BottomMark, markSize, inner, w);
        if (band > 0)
        {
            body = Shapes.Band(ctx, body, a, new Vec2(band0, -w / 2), new Vec2(band0 + band, w / 2), ctx.Palette.Band, "cathode band");
        }

        Solid Turn(Solid s) => AnodeFirst ? s.Transformed(ChipLed.HalfTurn) : s;
        string name = Name ?? string.Create(CultureInfo.InvariantCulture, $"{Family}{ChipLed.Code(l)}{ChipLed.Code(w)}X{Math.Round(a * 100):0}");
        var part = new Part(name).Add("body", Turn(body), ctx.Palette.Epoxy);

        // With AnodeFirst the part is turned end for end, so the anode (built second) is pin 1.
        List<Solid> ordered = [.. (AnodeFirst ? Enumerable.Reverse(pins) : pins).Select(Turn)];
        IReadOnlyList<string> names = PinFunctions ?? (AnodeFirst ? ["A", "K"] : ["K", "A"]);
        var terminals = new List<TerminalSpec>();
        part = Shapes.AddPins(part, ordered, ctx.Palette.Tin, terminals, i => names[i - 1]);
        return new PackageBuild(part, Envelope.Centred(l, w, a), terminals);
    }
}
