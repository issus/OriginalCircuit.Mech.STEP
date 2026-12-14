using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>How a chip LED sits on the board.</summary>
public enum ChipLedMounting
{
    /// <summary>Flat on the board, the lens up: a top-emitting part.</summary>
    Top,

    /// <summary>
    /// Upside down, the lens down through a hole in the board so the light comes out of the
    /// board's far side: a reverse-mount part, soldered by the terminations on the lens face.
    /// </summary>
    Reverse,

    /// <summary>
    /// Standing on one long edge, the lens facing −Y (the front): a right-angle (side-view) part,
    /// the light parallel to the board.
    /// </summary>
    RightAngle,
}

/// <summary>The shape of a chip LED's moulded lens.</summary>
public enum ChipLedLens
{
    /// <summary>A block with drafted ends (and drafted sides where it is narrower than the substrate), its top edges rounded.</summary>
    Block,

    /// <summary>A cylindrical dome: a circular arc along the length, carried across the lens's width.</summary>
    Dome,
}

/// <summary>A polarity mark on a chip LED's underside, between the terminations.</summary>
public enum ChipLedBottomMark
{
    /// <summary>No mark.</summary>
    None,

    /// <summary>A printed bar across the underside, in the middle of the left half of the gap (the cathode's side, with two terminations).</summary>
    Bar,

    /// <summary>A printed triangle in the middle, pointing left (to the cathode, with two terminations), as in the diode symbol.</summary>
    Triangle,

    /// <summary>A square tab of plating on the first termination's underside band, reaching toward the middle. It is part of the terminal.</summary>
    Tab,
}

/// <summary>Where a chip LED termination's castellation is.</summary>
public enum ChipLedCastellation
{
    /// <summary>None: the termination's end is plain.</summary>
    None,

    /// <summary>A half round in the middle of the termination's width.</summary>
    Middle,

    /// <summary>A quarter round at the substrate's corner, for a termination flush with a side.</summary>
    Corner,
}

/// <summary>
/// One termination of a chip LED, as seen from above: on the substrate's left or right end,
/// centred <paramref name="Offset"/> along Y, <paramref name="Width"/> wide.
/// </summary>
/// <param name="End">The end it is on: <see cref="PackageSide.Left"/> or <see cref="PackageSide.Right"/>.</param>
/// <param name="Offset">The centre of its width, along Y.</param>
/// <param name="Width">Its width along Y.</param>
public sealed record ChipLedTerminal(PackageSide End, double Offset, double Width)
{
    /// <summary>Where its castellation is (default in the middle; none where <see cref="ChipLed.NotchDiameter"/> is 0).</summary>
    public ChipLedCastellation Castellation { get; init; } = ChipLedCastellation.Middle;
}

/// <summary>
/// Chip LEDs (EIA 0603, 0805, 1206, multi-colour 1010 and their kind): a laminate substrate with
/// terminations at its ends, wrapped round them and usually plated into castellations, or flat
/// pads on the underside only, under a moulded clear or diffused lens. Mounted flat
/// (top-emitting), upside down through a hole in the board (reverse-mount) or standing on an edge
/// (right-angle).
/// </summary>
/// <remarks>
/// <para>
/// The template builds the part as it is drawn, flat, then mounts it. Built flat, the origin is
/// the body's centre and Z = 0 the substrate's underside. By default there are two terminations
/// as wide as the part: pin 1 the cathode ("K") on the left (−X), pin 2 the anode ("A"). With
/// <see cref="AnodeFirst"/> the part is turned end for end: pin 1 the anode on the left. For
/// multi-colour parts give <see cref="Terminals"/>, in pin order, and their
/// <see cref="PinFunctions"/>.
/// </para>
/// <para>
/// A reverse-mount part is turned over about X: the substrate's lens face rests on the board,
/// the lens below Z = 0. A right-angle part is stood on the substrate's −Y edge with the lens
/// facing −Y, and centred on its overall plan.
/// </para>
/// <para>
/// <see cref="A"/> is the height built flat: the substrate and the lens. A wrap-round
/// termination is plating <see cref="CoatThickness"/> thick, <see cref="TerminalLength"/> along
/// the underside, up the end (and round the castellation) and <see cref="TopTerminalLength"/>
/// along the top, under the lens where the two overlap. Without <see cref="WrapRound"/> each
/// termination is a pad that thick set into the underside.
/// </para>
/// </remarks>
public sealed record ChipLed : PackageTemplate
{
    /// <inheritdoc/>
    public override string Family => "LEDC";

    /// <summary>How the part sits on the board (default flat, top-emitting).</summary>
    public ChipLedMounting Mounting { get; init; }

    /// <summary>L: the length over the terminations (X).</summary>
    public Dim L { get; init; }

    /// <summary>W: the width (Y).</summary>
    public Dim W { get; init; }

    /// <summary>A: the height built flat, from the substrate's underside to the top of the lens.</summary>
    public Dim A { get; init; }

    /// <summary>The substrate's thickness (the drawing's "PC board"; default min(0.5, 0.4 A)).</summary>
    public Dim? SubstrateThickness { get; init; }

    /// <summary>The terminations, in pin order, as seen from above (default two as wide as the part, one on each end).</summary>
    public IReadOnlyList<ChipLedTerminal>? Terminals { get; init; }

    /// <summary>Whether the terminations wrap round the ends (default true); otherwise they are pads on the underside only.</summary>
    public bool WrapRound { get; init; } = true;

    /// <summary>How far each termination reaches along the underside from its end.</summary>
    public Dim TerminalLength { get; init; }

    /// <summary>How far each wrap-round termination reaches along the top from its end (default <see cref="TerminalLength"/>).</summary>
    public Dim? TopTerminalLength { get; init; }

    /// <summary>The castellations' diameter, plated through (0 for plain ends; default min(0.3, 0.35 W), less where a termination is too small for it).</summary>
    public Dim? NotchDiameter { get; init; }

    /// <summary>The terminations' plating thickness (default min(0.03, 0.1 × the substrate)).</summary>
    public Dim? CoatThickness { get; init; }

    /// <summary>The lens's shape (default <see cref="ChipLedLens.Block"/>).</summary>
    public ChipLedLens Lens { get; init; }

    /// <summary>The lens's length along X where it meets the substrate (default max(0.6 L, L − 2 × the terminal length)).</summary>
    public Dim? LensLength { get; init; }

    /// <summary>A block lens's length along X at its top (default the base length less 0.2 × the lens's height, a draft of about 6°).</summary>
    public Dim? LensTopLength { get; init; }

    /// <summary>The lens's width along Y (default <see cref="W"/>: moulded in a strip and sawn flush with the substrate).</summary>
    public Dim? LensWidth { get; init; }

    /// <summary>The radius rounding a block lens's top edges (default min(0.05, 0.1 × the lens's height); 0 for sharp).</summary>
    public Dim? LensRound { get; init; }

    /// <summary>What the lens is (default clear; <see cref="LedFill.None"/> is not allowed).</summary>
    public LedFill Fill { get; init; } = LedFill.Clear;

    /// <summary>
    /// The emitters' colours, in the order they sit across the lens (default none: the lens is
    /// coloured by <see cref="Fill"/> alone, as before). The lens takes their colour: one colour,
    /// or several the same, tints it whole; several split it into bands across its longer side
    /// seen from above, −X to +X (or +Y to −Y), each emitter an equal share and neighbours of
    /// one colour one band. A white emitter keeps the phosphor's yellow. See
    /// <see cref="LedLensBands.Split"/>.
    /// </summary>
    public IReadOnlyList<LedColour>? Emitters { get; init; }

    /// <summary>
    /// The axis the <see cref="Emitters"/> sit along, as placed (default the lens's longer side,
    /// X when they are equal): bands from −X to +X, or from +Y to −Y. Ignored without <see cref="Emitters"/>.
    /// </summary>
    public LedEmitterAxis? EmitterAxis { get; init; }

    /// <summary>The mark on the underside (default <see cref="ChipLedBottomMark.Bar"/>).</summary>
    public ChipLedBottomMark BottomMark { get; init; } = ChipLedBottomMark.Bar;

    /// <summary>The bottom bar's width along X, the triangle's length, or the tab's side.</summary>
    public Dim? BottomMarkSize { get; init; }

    /// <summary>
    /// Whether pin 1 is the anode, on the left, with the cathode pin 2 on the right and the marks
    /// at the right-hand end, as some makers number them (default false: pin 1 the cathode). For
    /// the default two terminations only.
    /// </summary>
    public bool AnodeFirst { get; init; }

    /// <summary>What each pin is, in pin order (default "K", "A" with the default terminations, none otherwise).</summary>
    public IReadOnlyList<string>? PinFunctions { get; init; }

    /// <summary>An exact half turn about Z.</summary>
    internal static readonly Matrix4 HalfTurn = new(
        -1, 0, 0, 0,
        0, -1, 0, 0,
        0, 0, 1, 0,
        0, 0, 0, 1);

    /// <summary>The narrowest gap left between features (mm).</summary>
    internal const double Gap = 0.05;

    /// <summary>How far tools reach past the faces they cut through, so no faces coincide.</summary>
    internal const double Over = 0.01;

    /// <summary>A termination's place, from above: its end, its strip along Y, and where its castellation is.</summary>
    private readonly record struct Place(bool Left, double Y0, double Y1, ChipLedCastellation Notch)
    {
        public double Width => Y1 - Y0;

        public double Centre => (Y0 + Y1) / 2;
    }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        double l = ctx.Positive("L", L), w = ctx.Positive("W", W), a = ctx.Positive("A", A);
        double half = l / 2;
        double t = ctx.Positive("substrate thickness", SubstrateThickness ?? Dim.Assumed(Round2(Math.Min(0.5, 0.4 * a)), "typical chip LED laminate"));
        if (!(t < a))
        {
            throw new ArgumentException($"{Family}: the substrate ({t}) must be thinner than the height ({a}), leaving room for the lens.");
        }

        double h = a - t;
        bool wrap = WrapRound;
        if (!wrap && Mounting == ChipLedMounting.Reverse)
        {
            throw new ArgumentException($"{Family}: a reverse-mount part solders by its lens face, so its terminations must wrap round (WrapRound).");
        }

        double lb = ctx.Positive("terminal length", TerminalLength);
        double lt = wrap ? ctx.Positive("top terminal length", TopTerminalLength ?? Dim.Assumed(lb, "the same as along the underside")) : lb;
        if (!(lb < half - Gap) || !(lt < half - Gap))
        {
            throw new ArgumentException($"{Family}: terminations {lb} long underneath and {lt} on top must leave a gap between them in the length ({l}).");
        }

        double c = ctx.Positive("coat thickness", CoatThickness ?? Dim.Assumed(Round2(Math.Min(0.03, 0.1 * t), 1000), "typical plating"));
        if (!(c < t / 3) || !(c < Math.Min(lb, lt) / 2))
        {
            throw new ArgumentException($"{Family}: plating {c} thick must be under a third of the substrate ({t}) and half the terminations ({Math.Min(lb, lt)}).");
        }

        List<Place> places = Places(w);
        if (PinFunctions is { } functions && functions.Count != places.Count)
        {
            throw new ArgumentException($"{Family}: give one pin function per termination ({places.Count}), not {functions.Count}.");
        }

        // The castellations: each notch and its plated lining must lie inside its termination.
        double rn = 0;
        List<Place> notched = [.. places.Where(p => p.Notch != ChipLedCastellation.None)];
        if (wrap && notched.Count > 0)
        {
            double room = notched.Min(p => Math.Min(Math.Min(lb, lt), p.Notch == ChipLedCastellation.Middle ? p.Width / 2 : p.Width) - c - Gap);
            double notch = NotchDiameter is Dim nd ? ctx.Use("notch diameter", nd)
                : ctx.Use("notch diameter", Dim.Assumed(Math.Max(0, Math.Min(Round2(Math.Min(0.3, 0.35 * w)), Math.Floor(2 * room * 100) / 100)), "typical castellation"));
            rn = notch / 2;
            if (rn < 0 || (rn > 0 && !(rn < room + 1e-9)))
            {
                throw new ArgumentException($"{Family}: a castellation {notch} across does not fit inside its termination ({Math.Min(lb, lt)} long, {c} plating, {notched.Min(p => p.Width):0.###} wide).");
            }
        }
        else if (NotchDiameter is Dim nd && nd.At(ctx.Options.Variant) > 0 && !wrap)
        {
            throw new ArgumentException($"{Family}: castellations are plated through, so they need wrap-round terminations (WrapRound).");
        }

        // The bottom mark; a tab is part of the first termination.
        double inner = half - lb;
        double markSize = BottomMarkSizeFor(ctx, Family, BottomMark, BottomMarkSize, inner, w, places[0].Width);

        // The terminations, each built at the right-hand end and turned to the left where it belongs.
        var pins = new List<Solid>();
        Solid substrate = Primitives.Box(new Vec3(-half, -w / 2, 0), new Vec3(half, w / 2, t), name: "substrate");
        for (int i = 0; i < places.Count; i++)
        {
            Place p = places[i];

            // Seen from the right-hand end: a left-hand termination's strip turned through a half turn.
            double y0 = p.Left ? -p.Y1 : p.Y0, y1 = p.Left ? -p.Y0 : p.Y1;
            double? notchY = rn <= 0 || p.Notch == ChipLedCastellation.None ? null
                : p.Notch == ChipLedCastellation.Middle ? (y0 + y1) / 2
                : y1 >= (w / 2) - 1e-9 ? w / 2 : -w / 2;
            Profile? tab = i == 0 && BottomMark == ChipLedBottomMark.Tab ? Profile.Rect(markSize, markSize, new Vec2(inner - (markSize / 2), (y0 + y1) / 2)) : null;
            Solid pin = Termination(half, t, c, lb, lt, y0, y1, notchY, rn, tab, wrap);
            if (notchY is double ny)
            {
                Solid hole = Slab(Profile.Circle(rn, new Vec2(half, ny)), -Over, t + Over, "castellation");
                substrate = substrate.Subtract(p.Left ? hole.Transformed(HalfTurn) : hole);
            }

            pins.Add(p.Left ? pin.Transformed(HalfTurn) : pin);
        }

        foreach (Solid pin in pins)
        {
            substrate = substrate.Subtract(pin);
        }

        substrate = PaintBottomMark(ctx, substrate, BottomMark, markSize, inner, w);

        // The lens.
        if (Fill == LedFill.None)
        {
            throw new ArgumentException($"{Family}: a chip LED's lens must be clear, diffused or phosphor (Fill), not none.");
        }

        double ll = ctx.Positive("lens length", LensLength ?? Dim.Assumed(Round2(Math.Max(0.6 * l, l - (2 * lb))), "proportional to the body"));
        double lw = ctx.Positive("lens width", LensWidth ?? Dim.Assumed(w, "the full width, sawn flush"));
        if (ll > l + 1e-9 || lw > w + 1e-9)
        {
            throw new ArgumentException($"{Family}: a lens {ll} × {lw} must fit on the {l} × {w} substrate.");
        }

        bool fullWidth = lw >= w - 1e-9;
        Solid lens;
        if (Lens == ChipLedLens.Dome)
        {
            if (h > (ll / 2) + 1e-9)
            {
                throw new ArgumentException($"{Family}: a domed lens {h:0.###} high can be at most half its length ({ll}) high.");
            }

            Profile arc = Profile.Begin(new Vec2(ll / 2, t)).ArcThrough(new Vec2(0, a), new Vec2(-ll / 2, t), "dome").Close("base");
            lens = Feature.Extrude(arc, Workplane.XZ, lw, new ExtrudeOptions(Name: "lens")).Translated(new Vec3(0, lw / 2, 0));
        }
        else
        {
            double topLength = ctx.Positive("lens top length", LensTopLength ?? Dim.Assumed(Round2(ll - (0.2 * h)), "a draft of about 6°"));
            double inset = (ll - topLength) / 2;
            if (inset < -1e-9 || !(topLength > 2 * Gap))
            {
                throw new ArgumentException($"{Family}: the lens's top length ({topLength}) must be positive and no more than its base length ({ll}).");
            }

            double topWidth = fullWidth ? lw : lw - (2 * inset);
            if (!(topWidth > 2 * Gap))
            {
                throw new ArgumentException($"{Family}: a lens {lw} wide drafted {inset:0.###} each side has no top left.");
            }

            double round = ctx.Use("lens round", LensRound, Round2(Math.Min(0.05, 0.1 * h)), "typical moulding");
            if (round < 0 || !(round < Math.Min(h, Math.Min(topLength, topWidth)) / 3))
            {
                throw new ArgumentException($"{Family}: the lens round ({round}) must be under a third of the lens's height and top ({Math.Min(h, Math.Min(topLength, topWidth)):0.###}).");
            }

            if (fullWidth)
            {
                Profile section = Profile.Polygon([new(-ll / 2, t), new(ll / 2, t), new(topLength / 2, a), new(-topLength / 2, a)]);
                lens = Feature.Extrude(section, Workplane.XZ, lw, new ExtrudeOptions(Name: "lens")).Translated(new Vec3(0, lw / 2, 0));
            }
            else
            {
                double draft = Math.Atan2(inset, h) * 180 / Math.PI;
                lens = Feature.Extrude(Profile.Rect(ll, lw), Workplane.XY.Offset(t), h, new ExtrudeOptions(Draft: Angle.Deg(draft), Name: "lens"));
            }

            lens = Shapes.Round(ctx, lens, Edges.Of(Faces.Of("lens").Normal(Vec3.UnitZ)), round, "lens round");
        }

        // Mount it: exact quarter and half turns about X, then onto the board.
        (Matrix4 turn, Vec3 shift, Envelope envelope, string suffix) = Mounting switch
        {
            ChipLedMounting.Reverse => (new Matrix4(
                    1, 0, 0, 0,
                    0, -1, 0, 0,
                    0, 0, -1, 0,
                    0, 0, 0, 1),
                new Vec3(0, 0, t),
                new Envelope(new Box3(new Vec3(-half, -w / 2, t - a), new Vec3(half, w / 2, t))),
                "-RV"),
            ChipLedMounting.RightAngle => (new Matrix4(
                    1, 0, 0, 0,
                    0, 0, -1, 0,
                    0, 1, 0, 0,
                    0, 0, 0, 1),
                new Vec3(0, a / 2, w / 2),
                Envelope.Centred(l, a, w),
                "-RA"),
            _ => (Matrix4.Identity, Vec3.Zero, Envelope.Centred(l, w, a), ""),
        };
        Solid Mount(Solid s)
        {
            s = AnodeFirst ? s.Transformed(HalfTurn) : s;
            return Mounting == ChipLedMounting.Top ? s : s.Transformed(turn).Translated(shift);
        }

        string count = places.Count == 2 ? "" : string.Create(CultureInfo.InvariantCulture, $"-{places.Count}");
        string name = Name ?? string.Create(CultureInfo.InvariantCulture, $"{Family}{Code(l)}{Code(w)}X{Math.Round(a * 100):0}{count}{suffix}");
        var part = new Part(name).Add("substrate", Mount(substrate), ctx.Palette.LedSubstrate);
        part = LedLensBands.AddLens(part, Mount(lens), Emitters, Fill, ctx.Palette, Fill switch
        {
            LedFill.Phosphor => ctx.Palette.Phosphor,
            LedFill.Diffused => ctx.Palette.DiffusedLens,
            _ => ctx.Palette.ClearLens,
        }, EmitterAxis);

        // With AnodeFirst the part is turned end for end, so the anode (built second) is pin 1.
        List<Solid> ordered = [.. (AnodeFirst ? Enumerable.Reverse(pins) : pins).Select(Mount)];
        string[]? fallbackFunctions = Terminals is null ? (AnodeFirst ? ["A", "K"] : ["K", "A"]) : null;
        IReadOnlyList<string>? names = PinFunctions ?? fallbackFunctions;
        var terminals = new List<TerminalSpec>();
        part = Shapes.AddPins(part, ordered, ctx.Palette.Gold, terminals, names is null ? null : i => names[i - 1]);
        return new PackageBuild(part, envelope, terminals);
    }

    /// <summary>The terminations' places: the given ones, checked, or two as wide as the part.</summary>
    private List<Place> Places(double w)
    {
        if (Terminals is null)
        {
            return [new(true, -w / 2, w / 2, ChipLedCastellation.Middle), new(false, -w / 2, w / 2, ChipLedCastellation.Middle)];
        }

        if (AnodeFirst)
        {
            throw new ArgumentException($"{Family}: AnodeFirst is for the default two terminations; with Terminals, list them in pin order and give their PinFunctions.");
        }

        if (Terminals.Count < 1)
        {
            throw new ArgumentException($"{Family}: give at least one termination.");
        }

        var places = new List<Place>();
        for (int i = 0; i < Terminals.Count; i++)
        {
            ChipLedTerminal term = Terminals[i];
            if (term.End is not (PackageSide.Left or PackageSide.Right))
            {
                throw new ArgumentException($"{Family}: termination {i + 1} must be on the left or right end, not {term.End}.");
            }

            double y0 = term.Offset - (term.Width / 2), y1 = term.Offset + (term.Width / 2);
            if (!(term.Width > 0) || y0 < (-w / 2) - 1e-9 || y1 > (w / 2) + 1e-9)
            {
                throw new ArgumentException($"{Family}: termination {i + 1} ({term.Width} wide at {term.Offset}) must have a width and lie within the {w} width.");
            }

            if (term.Castellation == ChipLedCastellation.Corner && !(y0 <= (-w / 2) + 1e-9 || y1 >= (w / 2) - 1e-9))
            {
                throw new ArgumentException($"{Family}: termination {i + 1} has a corner castellation, so it must reach a side.");
            }

            var place = new Place(term.End == PackageSide.Left, Math.Max(y0, -w / 2), Math.Min(y1, w / 2), term.Castellation);
            foreach ((Place other, int j) in places.Select((p, j) => (p, j)))
            {
                if (other.Left == place.Left && place.Y0 < other.Y1 + Gap && other.Y0 < place.Y1 + Gap)
                {
                    throw new ArgumentException($"{Family}: terminations {j + 1} and {i + 1} overlap or leave less than {Gap} between them.");
                }
            }

            places.Add(place);
        }

        return places;
    }

    /// <summary>
    /// The right-hand termination over the strip <paramref name="y0"/> to <paramref name="y1"/>:
    /// with <paramref name="wrap"/>, plating <paramref name="c"/> thick round the substrate's end,
    /// <paramref name="lb"/> along the underside (with <paramref name="tab"/> added to it) and
    /// <paramref name="lt"/> along the top, lining a castellation of radius <paramref name="rn"/>
    /// centred on the end at <paramref name="notchY"/>; otherwise a pad on the underside. A
    /// wrap-round termination is cut from a slab the full height: the core between the layers,
    /// then whatever of the bottom and top layers lies beyond each band, then the castellation.
    /// </summary>
    internal static Solid Termination(double half, double t, double c, double lb, double lt, double y0, double y1, double? notchY, double rn, Profile? tab, bool wrap)
    {
        double b = y1 - y0, yc = (y0 + y1) / 2;
        Profile bottom = Profile.Rect(lb, b, new Vec2(half - (lb / 2), yc));
        if (tab is not null)
        {
            bottom = bottom.Union(tab);
        }

        if (!wrap)
        {
            return Slab(bottom, 0, c, "termination");
        }

        double reach = Math.Max(lb, lt);
        Profile band = Profile.Rect(reach, b, new Vec2(half - (reach / 2), yc));
        if (tab is not null)
        {
            band = band.Union(tab);
        }

        double extent = half - band.Bounds.Min.X, far = extent + Over, wide = b + (2 * Over);
        Profile Beyond(double from) => Profile.Rect(far - from, wide, new Vec2(half - ((far + from) / 2), yc));

        Solid s = Slab(band, 0, t, "termination");
        Profile core = Beyond(c);
        if (notchY is double ny)
        {
            core = core.Subtract(Profile.Circle(rn + c, new Vec2(half, ny)));
        }

        s = s.Subtract(Slab(core, c, t - c, "termination"));
        if (lb < extent - 1e-9)
        {
            foreach (Profile p in Profile.Boolean(Beyond(lb), bottom, ProfileBooleanOp.Subtract))
            {
                s = s.Subtract(Slab(p, -Over, c + Over, "termination"));
            }
        }

        if (lt < extent - 1e-9)
        {
            s = s.Subtract(Slab(Beyond(lt), t - c - Over, t + Over, "termination"));
        }

        return notchY is double y ? s.Subtract(Slab(Profile.Circle(rn, new Vec2(half, y)), -Over, t + Over, "termination")) : s;
    }

    /// <summary>
    /// The size of a bottom <paramref name="mark"/> (0 for none) between terminations reaching
    /// <paramref name="inner"/> from the middle on a part <paramref name="w"/> wide, checked to fit.
    /// </summary>
    internal static double BottomMarkSizeFor(BuildContext ctx, string family, ChipLedBottomMark mark, Dim? size, double inner, double w, double firstWidth)
    {
        if (mark == ChipLedBottomMark.None)
        {
            return 0;
        }

        double fallback = mark switch
        {
            ChipLedBottomMark.Bar => Round2(Math.Min(0.15, 0.25 * inner)),
            ChipLedBottomMark.Triangle => Round2(Math.Min(0.6, Math.Min(inner, 0.6 * w))),
            _ => Round2(Math.Min(0.3, Math.Min(0.4 * firstWidth, 0.5 * inner))),
        };
        double markSize = ctx.Positive("bottom mark size", size ?? Dim.Assumed(fallback, "proportional to the gap between the terminations"));
        (bool fits, string room) = mark switch
        {
            ChipLedBottomMark.Bar => (markSize < inner - Gap, $"the left half of the gap ({inner:0.###})"),
            ChipLedBottomMark.Triangle => (markSize < (2 * inner) - (2 * Gap) && markSize < w - (2 * Gap), $"the gap ({2 * inner:0.###}) and the width ({w})"),
            _ => (markSize < (2 * inner) - Gap && markSize <= firstWidth + 1e-9, $"the gap ({2 * inner:0.###}) and the termination's width ({firstWidth:0.###})"),
        };
        if (!fits)
        {
            throw new ArgumentException($"{family}: a bottom {mark.ToString().ToLowerInvariant()} of {markSize} does not fit {room}.");
        }

        return markSize;
    }

    /// <summary>A printed bottom bar or triangle on <paramref name="body"/>'s underside, as a cosmetic feature (a tab is part of the termination).</summary>
    internal static Solid PaintBottomMark(BuildContext ctx, Solid body, ChipLedBottomMark mark, double markSize, double inner, double w)
    {
        if (mark is not (ChipLedBottomMark.Bar or ChipLedBottomMark.Triangle))
        {
            return body;
        }

        double margin = Math.Min(0.1, 0.1 * w);
        Profile shape = mark == ChipLedBottomMark.Bar
            ? Profile.Rect(markSize, w - (2 * margin), new Vec2(-inner / 2, 0))
            : Profile.Polygon([new(-markSize / 2, 0), new(markSize / 2, -0.4 * markSize), new(markSize / 2, 0.4 * markSize)]);
        return ctx.Cosmetic("bottom mark", body, s => s.Imprint(shape, Workplane.XY, "mark")
            .Paint(Faces.Of("mark").Role(FaceRole.Imprint), ctx.Palette.CathodeMark));
    }

    private static Solid Slab(Profile p, double z0, double z1, string feature) =>
        Feature.Extrude(p, Workplane.XY.Offset(z0), z1 - z0, new ExtrudeOptions(Name: feature));

    internal static string Code(double v) => Math.Round(v * 10).ToString("00", CultureInfo.InvariantCulture);

    internal static double Round2(double x, double scale = 100) => Math.Round(x * scale) / scale;

    /// <summary>
    /// A top-emitting chip LED of EIA size <paramref name="eia"/> ("0603", "0805" or "1206"),
    /// <paramref name="height"/> tall (default 0.8, 0.8 and 1.1; thinner parts get a thinner
    /// substrate), with a block lens, castellated ends and a bottom bar. Representative values
    /// from the makers' drawings, not a standard: for a library enter the maker's own.
    /// </summary>
    public static ChipLed Standard(string eia, double? height = null)
    {
        (double l, double w, double a, double t, Dim lb, double lens, double notch) = eia switch
        {
            "0603" => (1.6, 0.8, 0.8, 0.3, Dim.Range(0.25, 0.45, 0.35), 1.1, 0.3),
            "0805" => (2.0, 1.25, 0.8, 0.3, Dim.Range(0.25, 0.55, 0.40), 1.5, 0.3),
            "1206" => (3.2, 1.6, 1.1, 0.5, Dim.Range(0.30, 0.70, 0.50), 2.2, 0.4),
            _ => throw new ArgumentOutOfRangeException(nameof(eia), eia, "Chip LED presets come in 0603, 0805 and 1206."),
        };
        double total = height ?? a;
        if (!(total > 0.2))
        {
            throw new ArgumentOutOfRangeException(nameof(height), height, "A chip LED must be more than 0.2 tall.");
        }

        double board = height is null ? t : Math.Min(t, Round2(0.4 * total));
        return new ChipLed
        {
            L = Dim.Range(l - 0.1, l + 0.1, l),
            W = Dim.Range(w - 0.1, w + 0.1, w),
            A = Dim.Range(total - 0.1, total + 0.1, total),
            SubstrateThickness = board,
            TerminalLength = lb,
            LensLength = lens,
            LensTopLength = Round2(lens - (0.2 * (total - board))),
            NotchDiameter = notch,
        };
    }
}
