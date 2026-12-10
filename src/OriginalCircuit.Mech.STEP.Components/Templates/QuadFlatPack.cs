using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>
/// Quad flat packs (QFP, LQFP, TQFP; JEDEC MS-026/MS-022): gull-wing leads on all four sides of a
/// square or rectangular moulded body, optionally with an exposed pad on the underside. Pins are
/// numbered from the top of the left side, down the left, along the bottom, up the right and back
/// along the top (IPC-7351 zero orientation).
/// </summary>
/// <remarks>
/// Symbols follow the JEDEC drawings: D and D1 (overall and body) run along Y, E and E1 along X;
/// <see cref="ND"/> leads on each of the left and right sides, <see cref="NE"/> on the top and bottom.
/// </remarks>
public sealed record QuadFlatPack : PackageTemplate
{
    /// <summary>The family name ("QFP", "LQFP", "TQFP").</summary>
    public string Kind { get; init; } = "QFP";

    /// <inheritdoc/>
    public override string Family => Kind;

    /// <summary>D: the overall length over the leads along Y.</summary>
    public Dim D { get; init; }

    /// <summary>D1: the body length along Y.</summary>
    public Dim D1 { get; init; }

    /// <summary>E: the overall width over the leads along X.</summary>
    public Dim E { get; init; }

    /// <summary>E1: the body width along X.</summary>
    public Dim E1 { get; init; }

    /// <summary>A: the seated height.</summary>
    public Dim A { get; init; }

    /// <summary>A1: the standoff, from the seating plane to the body's underside.</summary>
    public Dim? A1 { get; init; }

    /// <summary>e: the lead pitch.</summary>
    public Dim Pitch { get; init; }

    /// <summary>b: the lead width.</summary>
    public Dim LeadWidth { get; init; }

    /// <summary>c: the lead thickness.</summary>
    public Dim LeadThickness { get; init; }

    /// <summary>JEDEC L: the foot, from the tip to where the lead's underside crosses the 0.25 gauge plane, so it includes the foot of the lower bend.</summary>
    public Dim L { get; init; }

    /// <summary>Leads on each of the left and right sides (along D).</summary>
    public int ND { get; init; }

    /// <summary>Leads on each of the top and bottom sides (along E).</summary>
    public int NE { get; init; }

    /// <summary>D2: the exposed pad's length along Y (with <see cref="E2"/>; none if not given).</summary>
    public Dim? D2 { get; init; }

    /// <summary>E2: the exposed pad's width along X.</summary>
    public Dim? E2 { get; init; }

    /// <summary>The size of the chamfer on the body's pin-1 corner (default none).</summary>
    public Dim? IndexChamfer { get; init; }

    /// <summary>The height of the leads' centre line where they leave the body (the parting line).</summary>
    public Dim? ExitHeight { get; init; }

    /// <summary>The bend radius of the leads (to their centre line).</summary>
    public Dim? BendRadius { get; init; }

    /// <summary>The draft of the body's sides, degrees, both ways from the parting line.</summary>
    public Dim? Draft { get; init; }

    /// <summary>The radius rounding the body's top perimeter.</summary>
    public Dim? TopRound { get; init; }

    /// <summary>How pin 1 is marked (default a dimple).</summary>
    public Pin1Mark? Pin1 { get; init; }

    /// <summary>The diameter of the pin-1 mark.</summary>
    public Dim? Pin1Diameter { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        double d = ctx.Positive("D", D), d1 = ctx.Positive("D1", D1), e = ctx.Positive("E", E), e1 = ctx.Positive("E1", E1), a = ctx.Positive("A", A);
        double a1 = ctx.Use("A1", A1, 0.1, "typical standoff");
        double pitch = ctx.Positive("e", Pitch), b = ctx.Positive("b", LeadWidth), c = ctx.Positive("c", LeadThickness), l = ctx.Positive("L", L);
        if (ND < 1 || NE < 1)
        {
            throw new ArgumentException($"{Kind}: give the leads per side (ND on the left and right, NE on the top and bottom).");
        }

        if (!(d > d1) || !(e > e1))
        {
            throw new ArgumentException($"{Kind}: the overall size over the leads (D {d}, E {e}) must exceed the body (D1 {d1}, E1 {e1}).");
        }

        double inset = Math.Min(0.1, Math.Min(e1, d1) / 10);
        if (!(((ND - 1) * pitch / 2) + (b / 2) < (d1 / 2) - inset) || !(((NE - 1) * pitch / 2) + (b / 2) < (e1 / 2) - inset))
        {
            throw new ArgumentException($"{Kind}: {ND} × {NE} leads at {pitch} pitch do not fit along the {e1} × {d1} body's sides.");
        }

        double draft = ctx.Use("draft", Draft, 12, "typical mould draft for a thin quad pack", DimensionUnit.Degree);
        double exit = ctx.Use("exit height", ExitHeight, a1 + (0.4 * (a - a1)), "parting line 40 % up the body");
        double topRound = ctx.Use("top round", TopRound, Math.Min(0.1, 0.05 * Math.Min(Math.Min(e1, d1), 2 * (a - a1))), "proportional to the body");
        double bend = ctx.Use("bend radius", BendRadius, Math.Max(c, 0.1), "about the lead thickness");
        double chamfer = ctx.Use("index chamfer", IndexChamfer, 0, "square pin-1 corner");

        double hx = e1 / 2, hy = d1 / 2;
        Profile outline = chamfer > 0
            ? Profile.Polygon([new(-hx, -hy), new(hx, -hy), new(hx, hy), new(-hx + chamfer, hy), new(-hx, hy - chamfer)])
            : Profile.Rect(e1, d1);
        Solid body = Shapes.Moulded(ctx, outline, a1, a, exit, draft, topRound, topRound / 2);

        // The exposed pad, flush with the body's underside.
        Solid? pad = null;
        if (D2 is Dim padD && E2 is Dim padE)
        {
            double pd = ctx.Positive("D2", padD), pe = ctx.Positive("E2", padE);
            if (!(pd < d1) || !(pe < e1))
            {
                throw new ArgumentException($"{Kind}: the exposed pad ({pe} × {pd}) must be smaller than the body.");
            }

            double t = Math.Min(0.1, 0.5 * (exit - (c / 2) - a1));
            pad = Primitives.Box(new Vec3(-pe / 2, -pd / 2, a1), new Vec3(pe / 2, pd / 2, a1 + t), name: "pad");
            body = body.Subtract(pad);
        }

        Pin1Mark mark = Pin1 ?? Pin1Mark.Dimple;
        if (mark != Pin1Mark.None)
        {
            double dia = ctx.Use("pin-1 mark diameter", Pin1Diameter, Math.Min(1.0, 0.1 * Math.Min(e1, d1)), "proportional to the body");
            double rim = (dia / 2) + Math.Max(topRound, 0.1 * dia) + (Math.Max(0, a - exit) * Math.Tan(draft * Math.PI / 180)) + (0.6 * chamfer) + 0.2;
            body = Shapes.MarkPin1(ctx, body, mark, a, new Vec2(-hx + rim, hy - rim), dia, Math.Min(0.05, 0.25 * (a - exit)));
        }

        // One lead for the left and right sides and one for the top and bottom, placed round the body.
        Solid across = Shapes.GullWingLead(ctx, hx - inset, hx, exit, e / 2, c, b, bend, l);
        Solid along = e == d && e1 == d1 ? across : Shapes.GullWingLead(ctx, hy - inset, hy, exit, d / 2, c, b, bend, l);
        List<Solid> pins = [.. Shapes.QuadPlaces(ND, NE, pitch).Select(p => Shapes.Place(p.Side is PackageSide.Left or PackageSide.Right ? across : along, p.Side, p.Offset))];

        var terminals = new List<TerminalSpec>();
        string name = Name ?? string.Create(CultureInfo.InvariantCulture, $"{Kind}-{pins.Count}{(pad is null ? "" : "-EP")}");
        Part part = Shapes.AddPins(new Part(name).Add("body", body, ctx.Palette.Epoxy), pins, ctx.Palette.Tin, terminals);
        if (pad is not null)
        {
            string padPin = (pins.Count + 1).ToString(CultureInfo.InvariantCulture);
            part = part.Add("pad", pad, ctx.Palette.Tin);
            terminals.Add(new TerminalSpec(padPin, "pad", "pad", Seated: a1 <= 1e-9));
        }

        return new PackageBuild(part, new Envelope(new Box3(new Vec3(-e / 2, -d / 2, 0), new Vec3(e / 2, d / 2, a))), terminals);
    }

    /// <summary>
    /// LQFP (JEDEC MS-026, 1.40 body thickness, 1.60 maximum height) with <paramref name="pins"/>
    /// leads on a square <paramref name="body"/> (7, 10, 12, 14, 20, 24 or 28) at
    /// <paramref name="pitch"/> (0.40, 0.50, 0.65 or 0.80); the leads span 2.00 more than the body.
    /// </summary>
    public static QuadFlatPack Lqfp(int pins, double body, double pitch) => Ms026("LQFP", pins, body, pitch, Dim.Range(1.40, 1.60, 1.50));

    /// <summary>TQFP (JEDEC MS-026, 1.00 body thickness, 1.20 maximum height); as <see cref="Lqfp"/>.</summary>
    public static QuadFlatPack Tqfp(int pins, double body, double pitch) => Ms026("TQFP", pins, body, pitch, Dim.Range(1.00, 1.20, 1.10));

    private static QuadFlatPack Ms026(string kind, int pins, double body, double pitch, Dim height)
    {
        if (pins < 4 || pins % 4 != 0)
        {
            throw new ArgumentOutOfRangeException(nameof(pins), pins, $"{kind}: the lead count must be a multiple of four.");
        }

        Dim b = pitch switch
        {
            0.40 => Dim.Range(0.13, 0.23, 0.18),
            0.50 => Dim.Range(0.17, 0.27, 0.22),
            0.65 => Dim.Range(0.22, 0.38, 0.32),
            0.80 => Dim.Range(0.30, 0.45, 0.37),
            _ => throw new ArgumentOutOfRangeException(nameof(pitch), pitch, $"{kind}: MS-026 pitches are 0.40, 0.50, 0.65 and 0.80."),
        };
        return new QuadFlatPack
        {
            Kind = kind,
            ND = pins / 4, NE = pins / 4,
            D = Dim.Range(body + 1.80, body + 2.20, body + 2.00), E = Dim.Range(body + 1.80, body + 2.20, body + 2.00),
            D1 = Dim.Range(body - 0.10, body + 0.10, body), E1 = Dim.Range(body - 0.10, body + 0.10, body),
            A = height, A1 = Dim.Range(0.05, 0.15, 0.10), Pitch = pitch, LeadWidth = b,
            LeadThickness = Dim.Range(0.09, 0.20, 0.15), L = Dim.Range(0.45, 0.75, 0.60),
        };
    }
}
