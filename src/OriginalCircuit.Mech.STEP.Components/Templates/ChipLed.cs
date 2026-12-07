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

/// <summary>A polarity mark printed on the top of a chip LED's lens, at the cathode end.</summary>
public enum ChipLedTopMark
{
    /// <summary>No mark.</summary>
    None,

    /// <summary>A dot in the lens top's cathode corner, toward +Y.</summary>
    Dot,

    /// <summary>A band across the lens top at the cathode end.</summary>
    Band,
}

/// <summary>A polarity mark on a chip LED's underside, between the terminations.</summary>
public enum ChipLedBottomMark
{
    /// <summary>No mark.</summary>
    None,

    /// <summary>A printed bar across the underside, on the cathode side of the middle.</summary>
    Bar,

    /// <summary>A printed triangle in the middle, pointing to the cathode, as in the diode symbol.</summary>
    Triangle,

    /// <summary>A square tab of plating on the cathode's underside termination, reaching toward the middle. It is part of the terminal.</summary>
    Tab,
}

/// <summary>
/// Chip LEDs (EIA 0603, 0805, 1206 and their kind): a laminate substrate with wrap-round
/// terminations at its ends, usually plated into half-round castellations, under a moulded
/// clear or diffused lens. Mounted flat (top-emitting), upside down through a hole in the board
/// (reverse-mount) or standing on an edge (right-angle).
/// </summary>
/// <remarks>
/// <para>
/// The template builds the part as it is drawn, flat, then mounts it. Built flat, the origin is
/// the body's centre and Z = 0 the substrate's underside. Pin 1 is the cathode ("K"), on the left
/// (−X); pin 2 the anode ("A"). A reverse-mount part is turned over about X: the substrate's lens
/// face rests on the board, the lens below Z = 0. A right-angle part is stood on the substrate's
/// −Y edge with the lens facing −Y, and centred on its overall plan. With <see cref="AnodeFirst"/>
/// the part is turned end for end: pin 1 the anode on the left.
/// </para>
/// <para>
/// <see cref="A"/> is the height built flat: the substrate and the lens. Each termination is
/// plating <see cref="CoatThickness"/> thick, <see cref="TerminalLength"/> along the underside,
/// up the end (and round the castellation) and <see cref="TopTerminalLength"/> along the top,
/// under the lens where the two overlap.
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

    /// <summary>How far each termination reaches along the underside from its end.</summary>
    public Dim TerminalLength { get; init; }

    /// <summary>How far each termination reaches along the top from its end (default <see cref="TerminalLength"/>).</summary>
    public Dim? TopTerminalLength { get; init; }

    /// <summary>The diameter of the half-round castellation in each end, plated through (0 for plain ends; default min(0.3, 0.35 W), less where the terminations are short).</summary>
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

    /// <summary>The mark on the lens top (default none). A domed lens takes none.</summary>
    public ChipLedTopMark TopMark { get; init; }

    /// <summary>The top dot's diameter, or the top band's width along X.</summary>
    public Dim? TopMarkSize { get; init; }

    /// <summary>The mark on the underside (default <see cref="ChipLedBottomMark.Bar"/>).</summary>
    public ChipLedBottomMark BottomMark { get; init; } = ChipLedBottomMark.Bar;

    /// <summary>The bottom bar's width along X, the triangle's length, or the tab's side.</summary>
    public Dim? BottomMarkSize { get; init; }

    /// <summary>
    /// Whether pin 1 is the anode, on the left, with the cathode pin 2 on the right and the marks
    /// at the right-hand end, as some makers number them (default false: pin 1 the cathode).
    /// </summary>
    public bool AnodeFirst { get; init; }

    /// <summary>An exact half turn about Z.</summary>
    private static readonly Matrix4 HalfTurn = new(
        -1, 0, 0, 0,
        0, -1, 0, 0,
        0, 0, 1, 0,
        0, 0, 0, 1);

    /// <summary>The narrowest gap left between features (mm).</summary>
    private const double Gap = 0.05;

    /// <summary>How far tools reach past the faces they cut through, so no faces coincide.</summary>
    private const double Over = 0.01;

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
        double lb = ctx.Positive("terminal length", TerminalLength);
        double lt = ctx.Positive("top terminal length", TopTerminalLength ?? Dim.Assumed(lb, "the same as along the underside"));
        if (!(lb < half - Gap) || !(lt < half - Gap))
        {
            throw new ArgumentException($"{Family}: terminations {lb} long underneath and {lt} on top must leave a gap between them in the length ({l}).");
        }

        double c = ctx.Positive("coat thickness", CoatThickness ?? Dim.Assumed(Round2(Math.Min(0.03, 0.1 * t), 1000), "typical plating"));
        if (!(c < t / 3) || !(c < Math.Min(lb, lt) / 2))
        {
            throw new ArgumentException($"{Family}: plating {c} thick must be under a third of the substrate ({t}) and half the terminations ({Math.Min(lb, lt)}).");
        }

        // The castellations: the notch and its plated lining must lie inside both bands and the width.
        double notchRoom = Math.Min(Math.Min(lb, lt) - c - Gap, (w / 2) - c - Gap);
        double notch = NotchDiameter is Dim nd ? ctx.Use("notch diameter", nd)
            : ctx.Use("notch diameter", Dim.Assumed(Math.Max(0, Math.Min(Round2(Math.Min(0.3, 0.35 * w)), Math.Floor(2 * notchRoom * 100) / 100)), "typical castellation"));
        double rn = notch / 2;
        if (rn < 0 || (rn > 0 && !(rn < notchRoom + 1e-9)))
        {
            throw new ArgumentException($"{Family}: a castellation {notch} across does not fit inside the terminations ({Math.Min(lb, lt)} long, {c} plating) and the width ({w}).");
        }

        // The bottom mark, which a tab makes part of the cathode's termination.
        double inner = half - lb;
        double markSize = 0;
        if (BottomMark != ChipLedBottomMark.None)
        {
            double fallback = BottomMark switch
            {
                ChipLedBottomMark.Bar => Round2(Math.Min(0.15, 0.25 * inner)),
                ChipLedBottomMark.Triangle => Round2(Math.Min(0.6, Math.Min(inner, 0.6 * w))),
                _ => Round2(Math.Min(0.3, Math.Min(0.4 * w, 0.5 * inner))),
            };
            markSize = ctx.Positive("bottom mark size", BottomMarkSize ?? Dim.Assumed(fallback, "proportional to the gap between the terminations"));
            (bool fits, string room) = BottomMark switch
            {
                ChipLedBottomMark.Bar => (markSize < inner - Gap, $"the cathode half of the gap ({inner:0.###})"),
                ChipLedBottomMark.Triangle => (markSize < (2 * inner) - (2 * Gap) && markSize < w - (2 * Gap), $"the gap ({2 * inner:0.###}) and the width ({w})"),
                _ => (markSize < (2 * inner) - Gap && markSize < w - (2 * Gap), $"the gap ({2 * inner:0.###}) and the width ({w})"),
            };
            if (!fits)
            {
                throw new ArgumentException($"{Family}: a bottom {BottomMark.ToString().ToLowerInvariant()} of {markSize} does not fit {room}.");
            }
        }

        Profile? tab = BottomMark == ChipLedBottomMark.Tab ? Profile.Rect(markSize, markSize, new Vec2(inner - (markSize / 2), 0)) : null;

        // The terminations, built at the right-hand end; the cathode's turned to the left.
        Solid anode = Termination(half, w, t, c, lb, lt, rn, null);
        Solid cathode = Termination(half, w, t, c, lb, lt, rn, tab).Transformed(HalfTurn);
        Solid substrate = Primitives.Box(new Vec3(-half, -w / 2, 0), new Vec3(half, w / 2, t), name: "substrate");
        if (rn > 0)
        {
            foreach (double x in new[] { -half, half })
            {
                substrate = substrate.Subtract(Slab(Profile.Circle(rn, new Vec2(x, 0)), -Over, t + Over, "castellation"));
            }
        }

        substrate = substrate.Subtract(cathode).Subtract(anode);

        if (BottomMark is ChipLedBottomMark.Bar or ChipLedBottomMark.Triangle)
        {
            double margin = Math.Min(0.1, 0.1 * w);
            Profile mark = BottomMark == ChipLedBottomMark.Bar
                ? Profile.Rect(markSize, w - (2 * margin), new Vec2(-inner / 2, 0))
                : Profile.Polygon([new(-markSize / 2, 0), new(markSize / 2, -0.4 * markSize), new(markSize / 2, 0.4 * markSize)]);
            substrate = ctx.Cosmetic("bottom mark", substrate, s => s.Imprint(mark, Workplane.XY, "mark")
                .Paint(Faces.Of("mark").Role(FaceRole.Imprint), ctx.Palette.CathodeMark));
        }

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
        double topLength = 0, topWidth = 0, round = 0;
        if (Lens == ChipLedLens.Dome)
        {
            if (h > (ll / 2) + 1e-9)
            {
                throw new ArgumentException($"{Family}: a domed lens {h:0.###} high can be at most half its length ({ll}) high.");
            }

            if (TopMark != ChipLedTopMark.None)
            {
                throw new ArgumentException($"{Family}: a domed lens has no flat top to carry a top mark.");
            }

            Profile arc = Profile.Begin(new Vec2(ll / 2, t)).ArcThrough(new Vec2(0, a), new Vec2(-ll / 2, t), "dome").Close("base");
            lens = Feature.Extrude(arc, Workplane.XZ, lw, new ExtrudeOptions(Name: "lens")).Translated(new Vec3(0, lw / 2, 0));
        }
        else
        {
            topLength = ctx.Positive("lens top length", LensTopLength ?? Dim.Assumed(Round2(ll - (0.2 * h)), "a draft of about 6°"));
            double inset = (ll - topLength) / 2;
            if (inset < -1e-9 || !(topLength > 2 * Gap))
            {
                throw new ArgumentException($"{Family}: the lens's top length ({topLength}) must be positive and no more than its base length ({ll}).");
            }

            topWidth = fullWidth ? lw : lw - (2 * inset);
            if (!(topWidth > 2 * Gap))
            {
                throw new ArgumentException($"{Family}: a lens {lw} wide drafted {inset:0.###} each side has no top left.");
            }

            round = ctx.Use("lens round", LensRound, Round2(Math.Min(0.05, 0.1 * h)), "typical moulding");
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

        // The top mark, inside the lens top's flat.
        if (TopMark != ChipLedTopMark.None)
        {
            double margin = round + 0.03;
            double fx = (topLength / 2) - margin, fy = (topWidth / 2) - margin;
            double fallback = TopMark == ChipLedTopMark.Dot ? Round2(Math.Min(0.3, 0.3 * Math.Min(topLength, topWidth))) : Round2(Math.Max(0.1, 0.12 * topLength));
            double size = ctx.Positive("top mark size", TopMarkSize ?? Dim.Assumed(fallback, "proportional to the lens top"));
            if (!(size < fx) || (TopMark == ChipLedTopMark.Dot && !(size < 2 * fy)))
            {
                throw new ArgumentException($"{Family}: a top {TopMark.ToString().ToLowerInvariant()} of {size} does not fit the lens top ({topLength:0.###} × {topWidth:0.###}, inside its round).");
            }

            Profile mark = TopMark == ChipLedTopMark.Dot
                ? Profile.Circle(size / 2, new Vec2(-fx + (size / 2), fy - (size / 2)))
                : Profile.Rect(size, 2 * fy, new Vec2(-fx + (size / 2), 0));
            lens = ctx.Cosmetic("top mark", lens, s => s.Imprint(mark, Workplane.XY.Offset(a), "mark")
                .Paint(Faces.Of("mark").Role(FaceRole.Imprint), ctx.Palette.CathodeMark));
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


        string name = Name ?? string.Create(CultureInfo.InvariantCulture, $"{Family}{Code(l)}{Code(w)}X{Math.Round(a * 100):0}{suffix}");
        var part = new Part(name).Add("substrate", Mount(substrate), ctx.Palette.LedSubstrate)
            .Add("lens", Mount(lens), Fill switch
            {
                LedFill.Phosphor => ctx.Palette.Phosphor,
                LedFill.Diffused => ctx.Palette.DiffusedLens,
                _ => ctx.Palette.ClearLens,
            });
        var terminals = new List<TerminalSpec>();
        part = AnodeFirst
            ? Shapes.AddPins(part, [Mount(anode), Mount(cathode)], ctx.Palette.Gold, terminals, i => i == 1 ? "A" : "K")
            : Shapes.AddPins(part, [Mount(cathode), Mount(anode)], ctx.Palette.Gold, terminals, i => i == 1 ? "K" : "A");
        return new PackageBuild(part, envelope, terminals);
    }

    /// <summary>
    /// The right-hand termination: plating <paramref name="c"/> thick round the substrate's end,
    /// <paramref name="lb"/> along the underside (with <paramref name="tab"/> added to it) and
    /// <paramref name="lt"/> along the top, lining a castellation of radius <paramref name="rn"/>.
    /// Cut from a slab the full height: the core between the layers, then whatever of the bottom
    /// and top layers lies beyond each band, then the castellation.
    /// </summary>
    private static Solid Termination(double half, double w, double t, double c, double lb, double lt, double rn, Profile? tab)
    {
        double reach = Math.Max(lb, lt);
        Profile band = Profile.Rect(reach, w, new Vec2(half - (reach / 2), 0));
        Profile bottom = Profile.Rect(lb, w, new Vec2(half - (lb / 2), 0));
        if (tab is not null)
        {
            band = band.Union(tab);
            bottom = bottom.Union(tab);
        }

        double extent = half - band.Bounds.Min.X, far = extent + Over, wide = w + (2 * Over);
        Profile Beyond(double from) => Profile.Rect(far - from, wide, new Vec2(half - ((far + from) / 2), 0));

        Solid s = Slab(band, 0, t, "termination");
        Profile core = Beyond(c);
        if (rn > 0)
        {
            core = core.Subtract(Profile.Circle(rn + c, new Vec2(half, 0)));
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

        return rn > 0 ? s.Subtract(Slab(Profile.Circle(rn, new Vec2(half, 0)), -Over, t + Over, "termination")) : s;
    }

    private static Solid Slab(Profile p, double z0, double z1, string feature) =>
        Feature.Extrude(p, Workplane.XY.Offset(z0), z1 - z0, new ExtrudeOptions(Name: feature));

    private static string Code(double v) => Math.Round(v * 10).ToString("00", CultureInfo.InvariantCulture);

    private static double Round2(double x, double scale = 100) => Math.Round(x * scale) / scale;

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
