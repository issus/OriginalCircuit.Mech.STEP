using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>
/// Flat no-lead packages (QFN, DFN, SON; JEDEC MO-220/MO-229): a sawn moulded block with its
/// lead frame's terminals flush in the underside round the edge, and usually an exposed pad in
/// the middle. With <see cref="NE"/> = 0 the terminals are on the left and right only (DFN/SON).
/// Pins are numbered from the top of the left side, down the left, along the bottom, up the
/// right and back along the top; the exposed pad is one past the last.
/// </summary>
/// <remarks>
/// Symbols follow the JEDEC drawings: D (body length) and D2 run along Y, E and E2 along X. Set
/// <see cref="PullBack"/> for terminals that stop short of the body's edge.
/// </remarks>
public sealed record FlatNoLead : PackageTemplate
{
    /// <summary>The family name ("QFN", "DFN", "SON", "VQFN", …).</summary>
    public string Kind { get; init; } = "QFN";

    /// <inheritdoc/>
    public override string Family => Kind;

    /// <summary>D: the body length along Y.</summary>
    public Dim D { get; init; }

    /// <summary>E: the body width along X.</summary>
    public Dim E { get; init; }

    /// <summary>A: the height.</summary>
    public Dim A { get; init; }

    /// <summary>A1: how far the terminals stand proud of the moulding's underside (default 0.02).</summary>
    public Dim? A1 { get; init; }

    /// <summary>A3: the lead frame thickness (default 0.20).</summary>
    public Dim? A3 { get; init; }

    /// <summary>e: the terminal pitch.</summary>
    public Dim Pitch { get; init; }

    /// <summary>b: the terminal width.</summary>
    public Dim LeadWidth { get; init; }

    /// <summary>L: the terminal length, in from its outer end.</summary>
    public Dim L { get; init; }

    /// <summary>Terminals on each of the left and right sides (along D).</summary>
    public int ND { get; init; }

    /// <summary>Terminals on each of the top and bottom sides (along E); 0 for a DFN.</summary>
    public int NE { get; init; }

    /// <summary>D2: the exposed pad's length along Y (with <see cref="E2"/>; none if not given).</summary>
    public Dim? D2 { get; init; }

    /// <summary>E2: the exposed pad's width along X.</summary>
    public Dim? E2 { get; init; }

    /// <summary>The chamfer on the exposed pad's pin-1 corner (default none).</summary>
    public Dim? PadChamfer { get; init; }

    /// <summary>How far the terminals stop short of the body's edge (default 0: flush with the sides).</summary>
    public Dim? PullBack { get; init; }

    /// <summary>Whether the terminals' inner ends are half round (default square).</summary>
    public bool RoundedTerminals { get; init; }

    /// <summary>How pin 1 is marked on the top (default a laser dot).</summary>
    public Pin1Mark? Pin1 { get; init; }

    /// <summary>The diameter of the pin-1 mark.</summary>
    public Dim? Pin1Diameter { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        double d = ctx.Positive("D", D), e = ctx.Positive("E", E), a = ctx.Positive("A", A);
        double a1 = ctx.Use("A1", A1, 0.02, "typical terminal standoff");
        double a3 = ctx.Use("A3", A3, Math.Min(0.20, 0.4 * a), "typical lead frame");
        double pitch = ctx.Positive("e", Pitch), b = ctx.Positive("b", LeadWidth), l = ctx.Positive("L", L);
        double pullBack = ctx.Use("pull-back", PullBack, 0, "terminals flush with the sides");
        if (ND < 1 || NE < 0)
        {
            throw new ArgumentException($"{Kind}: give the terminals per side (ND on the left and right, NE on the top and bottom, 0 for a DFN).");
        }

        if (!(a3 > a1) || !(a3 < a) || a1 < 0 || pullBack < 0)
        {
            throw new ArgumentException($"{Kind}: the lead frame (A3 {a3}) must be thicker than the standoff (A1 {a1}) and thinner than the package (A {a}).");
        }

        double hx = e / 2, hy = d / 2, reach = pullBack + l;
        // Each row must fit its own side, and opposite rows' inner ends must not meet. On a quad, a
        // side row (|y| ≤ yL, reaching in to x = −hx + reach) and an end row (|x| ≤ xT, reaching in
        // to y = hy − reach) can only cross at a corner, and only if each runs past the other's
        // inner ends: the corner is clear when either stops short. A small oblong part (3 × 2,
        // 4 × 4 at 0.4) has side rows that run past the end rows' inner ends, but its end rows stop
        // well short of the side rows'.
        double yL = ((ND - 1) * pitch / 2) + (b / 2), xT = ((NE - 1) * pitch / 2) + (b / 2);
        bool fits = yL < hy && reach < hx;
        if (NE > 0)
        {
            fits = fits && xT < hx && reach < hy && (yL < hy - reach || xT < hx - reach);
        }

        if (!fits)
        {
            throw new ArgumentException($"{Kind}: {ND} × {NE} terminals at {pitch} pitch, {l} long, do not fit round the {e} × {d} body.");
        }

        // The sawn block, from the standoff up; the lead frame is set into its underside.
        Solid body = Primitives.Box(new Vec3(-hx, -hy, a1), new Vec3(hx, hy, a), name: "body");

        Solid TerminalFor(double edge) => Shapes.NoLeadTerminal(edge - pullBack, l, b, a3, RoundedTerminals);
        Solid across = TerminalFor(hx), along = d == e ? across : TerminalFor(hy);
        List<(PackageSide Side, double Offset)> places = NE > 0 ? Shapes.QuadPlaces(ND, NE, pitch) : Shapes.DualPlaces(ND, pitch);
        List<Solid> pins = [.. places.Select(p => Shapes.Place(p.Side is PackageSide.Left or PackageSide.Right ? across : along, p.Side, p.Offset))];

        Solid? pad = null;
        if (D2 is Dim padD && E2 is Dim padE)
        {
            double pd = ctx.Positive("D2", padD), pe = ctx.Positive("E2", padE);
            double chamfer = ctx.Use("pad chamfer", PadChamfer, 0, "square pad");
            if (!(pe / 2 < hx - reach) || !(pd / 2 < (NE > 0 ? hy - reach : hy)) || !(chamfer < Math.Min(pd, pe) / 2))
            {
                throw new ArgumentException($"{Kind}: the exposed pad ({pe} × {pd}) must clear the terminals' inner ends.");
            }

            double px = pe / 2, py = pd / 2;
            Profile outline = chamfer > 0
                ? Profile.Polygon([new(-px, -py), new(px, -py), new(px, py), new(-px + chamfer, py), new(-px, py - chamfer)])
                : Profile.Rect(pe, pd);
            pad = Feature.Extrude(outline, Workplane.XY, a3, new ExtrudeOptions(Name: "pad"));
            body = body.Subtract(pad);
        }

        foreach (Solid pin in pins)
        {
            body = body.Subtract(pin);
        }

        Pin1Mark mark = Pin1 ?? Pin1Mark.Dot;
        if (mark != Pin1Mark.None)
        {
            double dia = ctx.Use("pin-1 mark diameter", Pin1Diameter, Math.Min(0.5, 0.15 * Math.Min(e, d)), "proportional to the body");
            double inset = (dia / 2) + Math.Min(0.3, 0.08 * Math.Min(e, d));
            body = Shapes.MarkPin1(ctx, body, mark, a, new Vec2(-hx + inset, hy - inset), dia, Math.Min(0.05, 0.1 * a));
        }

        var terminals = new List<TerminalSpec>();
        string name = Name ?? string.Create(CultureInfo.InvariantCulture, $"{Kind}-{pins.Count}{(pad is null ? "" : "-EP")}");
        Part part = Shapes.AddPins(new Part(name).Add("body", body, ctx.Palette.Epoxy), pins, ctx.Palette.Tin, terminals);
        if (pad is not null)
        {
            part = part.Add("pad", pad, ctx.Palette.Tin);
            terminals.Add(new TerminalSpec((pins.Count + 1).ToString(CultureInfo.InvariantCulture), "pad", "pad"));
        }

        return new PackageBuild(part, new Envelope(new Box3(new Vec3(-hx, -hy, 0), new Vec3(hx, hy, a))), terminals);
    }

    /// <summary>
    /// A square QFN (JEDEC MO-220, 0.90 thick) with <paramref name="pins"/> terminals (a multiple
    /// of four) on a <paramref name="body"/> square at <paramref name="pitch"/> (0.40, 0.50 or
    /// 0.65): L 0.40, and an exposed pad <paramref name="pad"/> square (default body − 2L − 0.60)
    /// with a 0.30 pin-1 chamfer.
    /// </summary>
    public static FlatNoLead Qfn(int pins, double body, double pitch, double? pad = null)
    {
        if (pins < 4 || pins % 4 != 0)
        {
            throw new ArgumentOutOfRangeException(nameof(pins), pins, "QFN: the terminal count must be a multiple of four.");
        }

        double p = pad ?? Math.Round((body - 0.80 - 0.60) * 100) / 100;
        return new FlatNoLead
        {
            Kind = "QFN",
            ND = pins / 4, NE = pins / 4,
            D = Dim.Range(body - 0.10, body + 0.10, body), E = Dim.Range(body - 0.10, body + 0.10, body), A = Dim.Range(0.80, 1.00, 0.90),
            A1 = Dim.Range(0.00, 0.05, 0.02), A3 = 0.20, Pitch = pitch, LeadWidth = Width(pitch), L = Dim.Range(0.30, 0.50, 0.40),
            D2 = Dim.Range(p - 0.15, p + 0.15, p), E2 = Dim.Range(p - 0.15, p + 0.15, p), PadChamfer = Dim.Assumed(0.30, "typical pin-1 index on the pad"),
        };
    }

    /// <summary>
    /// A DFN/SON (JEDEC MO-229, 0.75 thick) with <paramref name="pins"/> terminals on the left and
    /// right of an <paramref name="e"/> × <paramref name="d"/> body at <paramref name="pitch"/>
    /// (0.40, 0.50 or 0.65): L 0.40, and an exposed pad E − 2L − 0.60 wide and D − 0.60 long.
    /// </summary>
    public static FlatNoLead Dfn(int pins, double d, double e, double pitch)
    {
        if (pins < 2 || pins % 2 != 0)
        {
            throw new ArgumentOutOfRangeException(nameof(pins), pins, "DFN: the terminal count must be even.");
        }

        double pe = Math.Round((e - 0.80 - 0.60) * 100) / 100, pd = Math.Round((d - 0.60) * 100) / 100;
        return new FlatNoLead
        {
            Kind = "DFN",
            ND = pins / 2,
            D = Dim.Range(d - 0.10, d + 0.10, d), E = Dim.Range(e - 0.10, e + 0.10, e), A = Dim.Range(0.70, 0.80, 0.75),
            A1 = Dim.Range(0.00, 0.05, 0.02), A3 = 0.20, Pitch = pitch, LeadWidth = Width(pitch), L = Dim.Range(0.30, 0.50, 0.40),
            D2 = Dim.Range(pd - 0.15, pd + 0.15, pd), E2 = Dim.Range(pe - 0.15, pe + 0.15, pe), PadChamfer = Dim.Assumed(0.20, "typical pin-1 index on the pad"),
        };
    }

    private static Dim Width(double pitch) => pitch switch
    {
        0.40 => Dim.Range(0.15, 0.25, 0.20),
        0.50 => Dim.Range(0.18, 0.30, 0.25),
        0.65 => Dim.Range(0.25, 0.35, 0.30),
        0.80 => Dim.Range(0.28, 0.38, 0.33),
        0.95 => Dim.Range(0.30, 0.45, 0.38),
        _ => throw new ArgumentOutOfRangeException(nameof(pitch), pitch, "Standard no-lead pitches are 0.40, 0.50, 0.65, 0.80 and 0.95."),
    };
}

/// <summary>One land of a land grid array placed explicitly.</summary>
/// <param name="Name">The terminal name.</param>
/// <param name="X">The land centre's X.</param>
/// <param name="Y">The land centre's Y.</param>
/// <param name="Width">Its size along X (its diameter, if round).</param>
/// <param name="Length">Its size along Y (ignored if round).</param>
/// <param name="Round">Whether it is round.</param>
public sealed record LgaLand(string Name, double X, double Y, double Width, double Length, bool Round = false);

/// <summary>
/// Land grid arrays: flat lands on the underside of a sawn block, with no balls or leads. The
/// lands are a full or ringed grid with BGA names (<see cref="Rows"/> × <see cref="Columns"/>; A1
/// at the top left), a perimeter row numbered like a QFN but inset from the edge
/// (<see cref="ND"/>, <see cref="NE"/>), or an explicit list (<see cref="Lands"/>). The body is a
/// single moulded block, or a laminate substrate under a moulded cap when
/// <see cref="SubstrateThickness"/> is given.
/// </summary>
public sealed record Lga : PackageTemplate
{
    /// <inheritdoc/>
    public override string Family => "LGA";

    /// <summary>D: the body length along Y.</summary>
    public Dim D { get; init; }

    /// <summary>E: the body width along X.</summary>
    public Dim E { get; init; }

    /// <summary>A: the height.</summary>
    public Dim A { get; init; }

    /// <summary>A1: how far the lands stand proud of the underside (default 0.02).</summary>
    public Dim? A1 { get; init; }

    /// <summary>The laminate substrate's thickness, for a substrate-and-cap body (default: a single moulded block).</summary>
    public Dim? SubstrateThickness { get; init; }

    /// <summary>e: the land pitch.</summary>
    public Dim Pitch { get; init; }

    /// <summary>Grid rows (lettered from the top, A, B, … skipping I, O, Q, S, X, Z).</summary>
    public int Rows { get; init; }

    /// <summary>Grid columns (numbered from the left).</summary>
    public int Columns { get; init; }

    /// <summary>For a grid, how many outer rings are populated (default all).</summary>
    public int? Rings { get; init; }

    /// <summary>Grid lands left out, by name ("A1", "C3", …).</summary>
    public IReadOnlyList<string>? Omit { get; init; }

    /// <summary>The grid land size: diameter if round, else side.</summary>
    public Dim? LandSize { get; init; }

    /// <summary>Whether the grid lands are round (default true).</summary>
    public bool RoundLands { get; init; } = true;

    /// <summary>Perimeter lands on each of the left and right sides.</summary>
    public int ND { get; init; }

    /// <summary>Perimeter lands on each of the top and bottom sides.</summary>
    public int NE { get; init; }

    /// <summary>b: the perimeter land width.</summary>
    public Dim? LeadWidth { get; init; }

    /// <summary>L: the perimeter land length.</summary>
    public Dim? L { get; init; }

    /// <summary>How far the perimeter lands stop short of the body's edge (default 0.10).</summary>
    public Dim? EdgeInset { get; init; }

    /// <summary>D2: a central pad's length along Y, for perimeter lands (with <see cref="E2"/>).</summary>
    public Dim? D2 { get; init; }

    /// <summary>E2: a central pad's width along X.</summary>
    public Dim? E2 { get; init; }

    /// <summary>Every land, placed explicitly; overrides the grid and perimeter.</summary>
    public IReadOnlyList<LgaLand>? Lands { get; init; }

    /// <summary>How pin 1 is marked on the top (default a laser dot).</summary>
    public Pin1Mark? Pin1 { get; init; }

    /// <summary>The diameter of the pin-1 mark.</summary>
    public Dim? Pin1Diameter { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        double d = ctx.Positive("D", D), e = ctx.Positive("E", E), a = ctx.Positive("A", A);
        double a1 = ctx.Use("A1", A1, 0.02, "lands stand proud of the solder mask");
        double t = a1 + Math.Min(0.02, 0.05 * a), hx = e / 2, hy = d / 2;

        List<(string Name, Solid Land, string? Function)> lands = Lands is { Count: > 0 } given ? Explicit(given, t)
            : Rows > 0 || Columns > 0 ? Grid(ctx, t)
            : ND > 0 || NE > 0 ? Perimeter(ctx, t, hx, hy)
            : throw new ArgumentException("LGA: give the grid (Rows, Columns), the perimeter lands (ND, NE) or the Lands.");

        foreach ((string name, Solid land, _) in lands)
        {
            Box3 box = land.Bounds;
            if (box.Min.X < -hx - 1e-9 || box.Max.X > hx + 1e-9 || box.Min.Y < -hy - 1e-9 || box.Max.Y > hy + 1e-9)
            {
                throw new ArgumentException($"LGA: land {name} lies outside the {e} × {d} body.");
            }
        }

        if (lands.Select(x => x.Name).Distinct(StringComparer.Ordinal).Count() != lands.Count)
        {
            throw new ArgumentException("LGA: land names must be unique.");
        }

        // The body: one moulded block, or a substrate under a cap; the lands are set into its underside.
        double? sub = SubstrateThickness is Dim s ? ctx.Positive("substrate thickness", s) : null;
        if (sub is double st && !(a1 + st < a))
        {
            throw new ArgumentException($"LGA: the substrate ({st}) leaves no room for the cap under the height A ({a}).");
        }

        Solid bottom = Primitives.Box(new Vec3(-hx, -hy, a1), new Vec3(hx, hy, sub is double s1 ? a1 + s1 : a), name: sub is null ? "body" : "substrate");
        foreach ((_, Solid land, _) in lands)
        {
            bottom = bottom.Subtract(land);
        }

        Solid top = sub is double s2 ? Primitives.Box(new Vec3(-hx, -hy, a1 + s2), new Vec3(hx, hy, a), name: "cap") : bottom;
        Pin1Mark mark = Pin1 ?? Pin1Mark.Dot;
        if (mark != Pin1Mark.None)
        {
            double dia = ctx.Use("pin-1 mark diameter", Pin1Diameter, Math.Min(0.6, 0.12 * Math.Min(e, d)), "proportional to the body");
            double inset = (dia / 2) + Math.Min(0.4, 0.08 * Math.Min(e, d));
            top = Shapes.MarkPin1(ctx, top, mark, a, new Vec2(-hx + inset, hy - inset), dia, Math.Min(0.05, 0.1 * a));
        }

        string partName = Name ?? string.Create(CultureInfo.InvariantCulture, $"LGA-{lands.Count(x => x.Function is null)}");
        Part part = sub is null
            ? new Part(partName).Add("body", top, ctx.Palette.Epoxy)
            : new Part(partName).Add("substrate", bottom, ctx.Palette.Substrate).Add("cap", top, ctx.Palette.Epoxy);
        var terminals = new List<TerminalSpec>();
        foreach ((string name, Solid land, string? function) in lands)
        {
            part = part.Add($"land {name}", land, ctx.Palette.Gold);
            terminals.Add(new TerminalSpec(name, $"land {name}", function));
        }

        return new PackageBuild(part, new Envelope(new Box3(new Vec3(-hx, -hy, 0), new Vec3(hx, hy, a))), terminals);
    }

    private static List<(string, Solid, string?)> Explicit(IReadOnlyList<LgaLand> lands, double t) =>
        [.. lands.Select(x => (x.Name, Land(x.X, x.Y, x.Width, x.Length, x.Round, t), (string?)null))];

    private List<(string, Solid, string?)> Grid(BuildContext ctx, double t)
    {
        if (Rows < 1 || Columns < 1)
        {
            throw new ArgumentException("LGA: a grid needs both Rows and Columns.");
        }

        double pitch = ctx.Positive("e", Pitch);
        double size = ctx.Positive("land size", LandSize ?? Dim.Assumed(0.5 * pitch, "half the pitch"));
        if (!(size < pitch))
        {
            throw new ArgumentException($"LGA: lands {size} across overlap at {pitch} pitch.");
        }

        HashSet<string> omit = [.. Omit ?? []];
        var lands = new List<(string, Solid, string?)>();
        for (int i = 0; i < Rows; i++)
        {
            for (int j = 0; j < Columns; j++)
            {
                string name = GridName(i, j);
                int ring = Math.Min(Math.Min(i, j), Math.Min(Rows - 1 - i, Columns - 1 - j));
                if (omit.Contains(name) || (Rings is int rings && ring >= rings))
                {
                    continue;
                }

                double x = (j - ((Columns - 1) / 2.0)) * pitch, y = (((Rows - 1) / 2.0) - i) * pitch;
                lands.Add((name, Land(x, y, size, size, RoundLands, t), null));
            }
        }

        return lands;
    }

    private List<(string, Solid, string?)> Perimeter(BuildContext ctx, double t, double hx, double hy)
    {
        double pitch = ctx.Positive("e", Pitch);
        double b = ctx.Positive("b", LeadWidth ?? throw new ArgumentException("LGA: perimeter lands need their width (LeadWidth).")),
            l = ctx.Positive("L", L ?? throw new ArgumentException("LGA: perimeter lands need their length (L)."));
        double inset = ctx.Use("edge inset", EdgeInset, 0.10, "lands stop short of the sawn edge");
        double reach = inset + l;
        // As on a QFN: each row fits its own side inside the inset, opposite rows' inner ends do not
        // meet, and a side row and an end row clear each other at the corners if either stops short
        // of the other's inner ends.
        double yL = ((ND - 1) * pitch / 2) + (b / 2), xT = ((NE - 1) * pitch / 2) + (b / 2);
        if (ND < 0 || NE < 0 || (ND > 0 && !(yL < hy - inset && reach < hx)) || (NE > 0 && !(xT < hx - inset && reach < hy))
            || (ND > 0 && NE > 0 && !(yL < hy - reach || xT < hx - reach)))
        {
            throw new ArgumentException($"LGA: {ND} × {NE} perimeter lands at {pitch} pitch do not fit the body.");
        }

        Solid across = Shapes.NoLeadTerminal(hx - inset, l, b, t, false), along = Shapes.NoLeadTerminal(hy - inset, l, b, t, false);
        List<(PackageSide Side, double Offset)> places = [.. ND > 0 ? Shapes.Offsets(PackageSide.Left, ND, pitch).Select(o => (PackageSide.Left, o)) : [],
            .. NE > 0 ? Shapes.Offsets(PackageSide.Bottom, NE, pitch).Select(o => (PackageSide.Bottom, o)) : [],
            .. ND > 0 ? Shapes.Offsets(PackageSide.Right, ND, pitch).Select(o => (PackageSide.Right, o)) : [],
            .. NE > 0 ? Shapes.Offsets(PackageSide.Top, NE, pitch).Select(o => (PackageSide.Top, o)) : []];
        var lands = places.Select((p, i) => ((i + 1).ToString(CultureInfo.InvariantCulture),
            Shapes.Place(p.Side is PackageSide.Left or PackageSide.Right ? across : along, p.Side, p.Offset), (string?)null)).ToList();

        if (D2 is Dim padD && E2 is Dim padE)
        {
            double pd = ctx.Positive("D2", padD), pe = ctx.Positive("E2", padE);
            if (!(pe / 2 < hx - reach) || !(pd / 2 < hy - reach))
            {
                throw new ArgumentException($"LGA: the central pad ({pe} × {pd}) must clear the perimeter lands.");
            }

            lands.Add(((lands.Count + 1).ToString(CultureInfo.InvariantCulture), Land(0, 0, pe, pd, false, t), "pad"));
        }

        return lands;
    }

    private static Solid Land(double x, double y, double width, double length, bool round, double t) =>
        Feature.Extrude(round ? Profile.Circle(width / 2, new Vec2(x, y)) : Profile.Rect(width, length, new Vec2(x, y)), Workplane.XY, t, new ExtrudeOptions(Name: "land"));

    /// <summary>The JEDEC name of the land in grid row <paramref name="row"/> and column <paramref name="column"/> (both from 0): A1, B1, …, Y1, AA1, ….</summary>
    public static string GridName(int row, int column) => Shapes.GridName(row, column);
}
