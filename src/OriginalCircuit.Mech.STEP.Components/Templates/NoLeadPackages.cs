using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>How a corner of a no-lead pad or terminal is shaped.</summary>
public enum LandCornerShape
{
    /// <summary>Bevelled: cut straight across, <see cref="LandCorner.Size"/> along each side.</summary>
    Chamfer,

    /// <summary>Rounded, to a radius of <see cref="LandCorner.Size"/>.</summary>
    Round,

    /// <summary>Notched: a quarter circle of radius <see cref="LandCorner.Size"/>, centred on the corner, cut out of it.</summary>
    Notch,
}

/// <summary>A shaped corner of a no-lead pad or terminal, as seen from above.</summary>
/// <param name="Corner">Which corner: <see cref="PackageCorner.TopLeft"/> is the (−X, +Y) one.</param>
/// <param name="Shape">How it is shaped.</param>
/// <param name="Size">The chamfer along each side (along X, with <see cref="SizeY"/>), or the radius.</param>
public sealed record LandCorner(PackageCorner Corner, LandCornerShape Shape, double Size)
{
    /// <summary>A chamfer's leg along Y, where it differs from its leg along X, <see cref="Size"/> (chamfers only; default <see cref="Size"/>).</summary>
    public double? SizeY { get; init; }
}

/// <summary>
/// An exposed pad of a flat no-lead package, as seen from above: a rectangle centred at
/// (<paramref name="X"/>, <paramref name="Y"/>) from the body's centre, <paramref name="Width"/>
/// along X and <paramref name="Length"/> along Y.
/// </summary>
/// <param name="X">The pad centre's X.</param>
/// <param name="Y">The pad centre's Y.</param>
/// <param name="Width">Its size along X.</param>
/// <param name="Length">Its size along Y.</param>
public sealed record FlatNoLeadPad(double X, double Y, double Width, double Length)
{
    /// <summary>Its shaped corners, such as a pin-1 chamfer (default square). Named as the pad lies before it is turned.</summary>
    public IReadOnlyList<LandCorner>? Corners { get; init; }

    /// <summary>
    /// How far the pad is turned about its centre, degrees anticlockwise seen from above (default
    /// 0): 45 makes a square pad a diamond. Width and Length are its sizes before it is turned.
    /// </summary>
    public double Rotation { get; init; }

    /// <summary>
    /// The terminals (by number) that are one piece of lead frame with the pad: it must reach
    /// each of them, and they meet. Their bodies stay separate, so each keeps its own contact.
    /// </summary>
    public IReadOnlyList<int>? Joins { get; init; }

    /// <summary>
    /// Rectangles that are one piece with the pad, such as tie-bar tabs running out to the body's
    /// edge: each must meet the pad or an earlier tab, and they become part of the pad's one body
    /// and contact. Placed from the body's centre, not turned with the pad.
    /// </summary>
    public IReadOnlyList<FlatNoLeadTab>? Tabs { get; init; }
}

/// <summary>
/// A tab of a flat no-lead package's exposed pad, as seen from above: a rectangle centred at
/// (<paramref name="X"/>, <paramref name="Y"/>) from the body's centre, <paramref name="Width"/>
/// along X and <paramref name="Length"/> along Y. A side within 0.001 of the body's edge (less
/// any pull-back) is put exactly on it.
/// </summary>
/// <param name="X">The tab centre's X.</param>
/// <param name="Y">The tab centre's Y.</param>
/// <param name="Width">Its size along X.</param>
/// <param name="Length">Its size along Y.</param>
public sealed record FlatNoLeadTab(double X, double Y, double Width, double Length);

/// <summary>
/// One terminal of a flat no-lead package placed explicitly, as seen from above: a rectangle
/// centred at (<paramref name="X"/>, <paramref name="Y"/>), <paramref name="Width"/> along X and
/// <paramref name="Length"/> along Y, its <paramref name="Exit"/> end at the body's edge.
/// </summary>
/// <param name="Exit">The side it runs out to: its end there is at the body's edge (less any pull-back).</param>
/// <param name="X">The terminal centre's X.</param>
/// <param name="Y">The terminal centre's Y.</param>
/// <param name="Width">Its size along X.</param>
/// <param name="Length">Its size along Y.</param>
public sealed record FlatNoLeadTerminal(PackageSide Exit, double X, double Y, double Width, double Length)
{
    /// <summary>Its shaped corners, such as a pin-1 notch (default square).</summary>
    public IReadOnlyList<LandCorner>? Corners { get; init; }

    /// <summary>
    /// Whether its inner end, opposite its exit, is half round across its width, as
    /// <see cref="FlatNoLead.RoundedTerminals"/> makes every terminal's (default square; not with
    /// <see cref="Corners"/>).
    /// </summary>
    public bool RoundedEnd { get; init; }
}

/// <summary>
/// Flat no-lead packages (QFN, DFN, SON; JEDEC MO-220/MO-229): a sawn moulded block with its
/// lead frame's terminals flush in the underside round the edge, and usually an exposed pad in
/// the middle. With <see cref="NE"/> = 0 the terminals are on the left and right only (DFN/SON).
/// Pins are numbered from the top of the left side, down the left, along the bottom, up the
/// right and back along the top; the exposed pads are numbered on from the last.
/// </summary>
/// <remarks>
/// Symbols follow the JEDEC drawings: D (body length) and D2 run along Y, E and E2 along X. Set
/// <see cref="PullBack"/> for terminals that stop short of the body's edge. For irregular parts,
/// such as power MOSFETs and synchronous bucks, give the <see cref="Terminals"/> and the
/// <see cref="Pads"/> one by one instead.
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

    /// <summary>e: the terminal pitch (not with <see cref="Terminals"/>).</summary>
    public Dim Pitch { get; init; }

    /// <summary>b: the terminal width (not with <see cref="Terminals"/>).</summary>
    public Dim LeadWidth { get; init; }

    /// <summary>L: the terminal length, in from its outer end (not with <see cref="Terminals"/>).</summary>
    public Dim L { get; init; }

    /// <summary>Terminals on each of the left and right sides (along D).</summary>
    public int ND { get; init; }

    /// <summary>Terminals on each of the top and bottom sides (along E); 0 for a DFN.</summary>
    public int NE { get; init; }

    /// <summary>
    /// Every terminal placed explicitly, in pin order; in place of <see cref="ND"/>, <see cref="NE"/>,
    /// the pitch, b and L. An empty list means no edge terminals at all: the exposed pads are then
    /// the only pins, numbered from 1.
    /// </summary>
    public IReadOnlyList<FlatNoLeadTerminal>? Terminals { get; init; }

    /// <summary>D2: the exposed pad's length along Y (with <see cref="E2"/>; none if not given).</summary>
    public Dim? D2 { get; init; }

    /// <summary>E2: the exposed pad's width along X.</summary>
    public Dim? E2 { get; init; }

    /// <summary>The chamfer on the centred exposed pad's pin-1 corner (default none).</summary>
    public Dim? PadChamfer { get; init; }

    /// <summary>Exposed pads placed explicitly, numbered after the terminals in list order; in place of <see cref="D2"/> and <see cref="E2"/>.</summary>
    public IReadOnlyList<FlatNoLeadPad>? Pads { get; init; }

    /// <summary>How far the terminals stop short of the body's edge (default 0: flush with the sides).</summary>
    public Dim? PullBack { get; init; }

    /// <summary>Whether the terminals' inner ends are half round (default square; not with <see cref="Terminals"/>, whose corners are given one by one).</summary>
    public bool RoundedTerminals { get; init; }

    /// <summary>
    /// A 45° chamfer, this far along each side, on the inner-end corner of the first and last
    /// terminal of each row that faces the package's corner (default none; square inner ends
    /// only, not with <see cref="Terminals"/>, whose corners are given one by one).
    /// </summary>
    public Dim? CornerChamfer { get; init; }

    /// <summary>
    /// A 45° chamfer, this far along each side, on each of the body's four corners in plan, as
    /// on punched (not sawn) packages (default none). The terminals, pads and any lid must stay
    /// inside it.
    /// </summary>
    public Dim? BodyChamfer { get; init; }

    /// <summary>
    /// A wettable flank: how far in from the body's edge each terminal's step-cut reaches
    /// (default none). Terminals and placed terminals alike; the exposed pads are left alone.
    /// </summary>
    public Dim? WettableFlankDepth { get; init; }

    /// <summary>How high the wettable flank's step-cut reaches, up from the terminal's underside (default half of A3).</summary>
    public Dim? WettableFlankHeight { get; init; }

    /// <summary>How pin 1 is marked on the top (default a laser dot).</summary>
    public Pin1Mark? Pin1 { get; init; }

    /// <summary>The diameter of the pin-1 mark.</summary>
    public Dim? Pin1Diameter { get; init; }

    /// <summary>
    /// The centre of a dot, dimple or square pin-1 mark on the top, from the body's centre in the
    /// top view (default in the corner over pin 1). It must keep as far in from the top's edges as
    /// the corner mark does.
    /// </summary>
    public Vec2? Pin1At { get; init; }

    /// <summary>
    /// The width of a <see cref="Pin1Mark.Band"/> across the axis of pin 1's side (default 15 % of
    /// the body's length along it).
    /// </summary>
    public Dim? Pin1BandWidth { get; init; }

    /// <summary>
    /// The gap from pin 1's end of the body to a <see cref="Pin1Mark.Band"/>'s near edge (default
    /// min(0.1, 0.05 × the body's length that way); 0 puts the band at the end).
    /// </summary>
    public Dim? Pin1BandOffset { get; init; }

    /// <summary>
    /// How far each terminal's metal climbs its outer end face from the underside, as plating up a
    /// laminate's end (default none: the terminals are the lead frame, A3 thick). It must be more
    /// than A3 and less than A, and the terminals must reach the body's edge.
    /// </summary>
    public Dim? TerminalRise { get; init; }

    /// <summary>The thickness of the plating a <see cref="TerminalRise"/> climbs the end face with (default 0.03).</summary>
    public Dim? TerminalRiseThickness { get; init; }

    /// <summary>
    /// The width of a <see cref="TerminalRise"/>'s strip across the terminal, centred on it (default
    /// the terminal's own width). With a <see cref="PullBack"/>, a strip this wide and A3 thick
    /// joins the terminal to the body's edge across the pull-back.
    /// </summary>
    public Dim? TerminalRiseWidth { get; init; }

    /// <summary>
    /// Exposed metal on the top, such as a top-cooled part's drain clip (default none). Each is
    /// set into the moulding, flush with its top or standing <see cref="TopPadProtrusion"/> proud,
    /// in the terminals' finish. They are not terminals.
    /// </summary>
    public IReadOnlyList<TopPad>? TopPads { get; init; }

    /// <summary>How deep the top pads are set into the moulding (default min(0.1, A/4)).</summary>
    public Dim? TopPadThickness { get; init; }

    /// <summary>How far the top pads stand above the moulding's top (default 0: flush). The envelope grows by it.</summary>
    public Dim? TopPadProtrusion { get; init; }

    /// <summary>
    /// A stepped (lidded) body: the base block's top above the seating plane. The base is the full
    /// D × E; a drafted lid of top size <see cref="LidD"/> × <see cref="LidE"/> stands on it up to A.
    /// Give it with both lid sizes. It may be as low as the lead frame's top (A3), the lid then
    /// standing on the frame's moulding flush with the terminals' tops.
    /// </summary>
    public Dim? BaseHeight { get; init; }

    /// <summary>
    /// The lid's top length along Y. If its drafted foot would overhang the base by up to 0.01 a
    /// side, it is taken in to fit.
    /// </summary>
    public Dim? LidD { get; init; }

    /// <summary>The lid's top width along X, taken in to fit as <see cref="LidD"/> is.</summary>
    public Dim? LidE { get; init; }

    /// <summary>The lid's side draft in degrees, from its top outward down to the base (default 10).</summary>
    public Dim? LidDraft { get; init; }

    /// <summary>
    /// A radius rounding the moulding's top perimeter (default none: square edges). On a lidded
    /// body it rounds the base's top perimeter; <see cref="LidRound"/> rounds the lid's.
    /// </summary>
    public Dim? TopRound { get; init; }

    /// <summary>A radius rounding the lid's top perimeter, on a lidded body (default none: square edges).</summary>
    public Dim? LidRound { get; init; }

    /// <summary>
    /// A 45° chamfer on the lid's four corners in plan, this far along each side at its foot (the
    /// draft shortens it toward the top). Default: with a <see cref="BodyChamfer"/>, the base's
    /// chamfer offset in by the lid's inset from the base's sides, so the lid's foot keeps the same
    /// margin round the corner as along the sides; without one, none.
    /// </summary>
    public Dim? LidChamfer { get; init; }

    /// <summary>How far apart two separate pieces of lead frame must be, to count as apart.</summary>
    internal const double Apart = 1e-4;

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        double d = ctx.Positive("D", D), e = ctx.Positive("E", E), a = ctx.Positive("A", A);
        double a1 = ctx.Use("A1", A1, 0.02, "typical terminal standoff");
        double a3 = ctx.Use("A3", A3, Math.Min(0.20, 0.4 * a), "typical lead frame");
        double pullBack = ctx.Use("pull-back", PullBack, 0, "terminals flush with the sides");
        if (!(a3 > a1) || !(a3 < a) || a1 < 0 || pullBack < 0)
        {
            throw new ArgumentException($"{Kind}: the lead frame (A3 {a3}) must be thicker than the standoff (A1 {a1}) and thinner than the package (A {a}).");
        }

        double hx = e / 2, hy = d / 2;
        double bodyChamfer = BodyChamfer is Dim givenChamfer ? ctx.Positive("body chamfer", givenChamfer) : 0;
        if (!(bodyChamfer < Math.Min(hx, hy)))
        {
            throw new ArgumentException($"{Kind}: the body's corner chamfer ({bodyChamfer}) must be under half its smaller side ({2 * Math.Min(hx, hy)}).");
        }

        // A point is clear of a chamfered corner when (hx − |x|) + (hy − |y|), √2 × its distance
        // in from the corner's diagonal, is at least the chamfer's: the rectangle min…max is inside
        // the chamfered outline when its corners are.
        bool InsideChamfers(Vec2 min, Vec2 max, double clear = 0) =>
            bodyChamfer <= 0 || new[] { min, max, new Vec2(min.X, max.Y), new Vec2(max.X, min.Y) }
                .All(p => (hx - Math.Abs(p.X)) + (hy - Math.Abs(p.Y)) >= bodyChamfer + clear - 1e-9);

        // A lidded body: the base's top, and the lid's top half-sizes (the body's own without a lid).
        double baseTop = a, lx = hx, ly = hy, lidDraft = 0;
        if (BaseHeight is not null || LidD is not null || LidE is not null || LidDraft is not null)
        {
            if (BaseHeight is null || LidD is null || LidE is null)
            {
                throw new ArgumentException($"{Kind}: a lidded body needs the base height and the lid's top size (LidD and LidE).");
            }

            baseTop = ctx.Positive("base height", BaseHeight.Value);
            double ld = ctx.Positive("lid D", LidD.Value), le = ctx.Positive("lid E", LidE.Value);
            lidDraft = ctx.Use("lid draft", LidDraft, 10, "a moulded lid's draft", DimensionUnit.Degree);
            double grow = (a - baseTop) * Math.Tan(lidDraft * Math.PI / 180);

            // A lid drawn at its typical size can overhang the base by a hair once its draft is
            // added; up to 0.01 a side, its top is taken in so its foot sits on the base's edge.
            const double Fit = 0.01;
            double overD = ld + (2 * grow) - d, overE = le + (2 * grow) - e;
            if (overD > 1e-9 && overD <= (2 * Fit) + 1e-9)
            {
                ld = ctx.Derive("lid D (fitted)", d - (2 * grow), string.Create(CultureInfo.InvariantCulture, $"the lid's {ld} less the {overD:0.####} its draft would overhang the base"));
            }

            if (overE > 1e-9 && overE <= (2 * Fit) + 1e-9)
            {
                le = ctx.Derive("lid E (fitted)", e - (2 * grow), string.Create(CultureInfo.InvariantCulture, $"the lid's {le} less the {overE:0.####} its draft would overhang the base"));
            }

            if (!(baseTop >= a3 - 1e-9) || !(baseTop < a) || lidDraft < 0 || !(lidDraft < 45) || !(ld + (2 * grow) <= d + 1e-9) || !(le + (2 * grow) <= e + 1e-9))
            {
                throw new ArgumentException($"{Kind}: the lid ({le} × {ld} at the top, {lidDraft}° draft) must stand on the base ({e} × {d}, {baseTop} up, no lower than the lead frame's top and below A {a}) within its edges.");
            }

            (lx, ly) = (le / 2, ld / 2);
        }

        // Rounds on the moulding's top perimeter (the base's, on a lidded body) and the lid's.
        double topRound = TopRound is null ? 0 : ctx.Use("top round", TopRound, 0, "square edges");
        double lidRound = LidRound is null ? 0 : ctx.Use("lid round", LidRound, 0, "square edges");
        double lidGrow = (a - baseTop) * Math.Tan(lidDraft * Math.PI / 180);

        // The lid's corner chamfer at its foot, and what the draft leaves of it at the top: an
        // inward offset δ shortens a 45° chamfer's legs by δ(2 − √2).
        double lidChamfer = 0, lidTopChamfer = 0;
        if (baseTop < a)
        {
            double footX = lx + lidGrow, footY = ly + lidGrow, inset = Math.Min(hx - footX, hy - footY);
            lidChamfer = LidChamfer is Dim givenLidChamfer ? ctx.Use("lid chamfer", givenLidChamfer)
                : bodyChamfer > 0 ? ctx.Derive("lid chamfer", Math.Max(0, bodyChamfer - (inset * (2 - Math.Sqrt(2)))), "the body's chamfer offset in by the lid's inset") : 0;
            lidTopChamfer = lidChamfer - (lidGrow * (2 - Math.Sqrt(2)));
            if (lidChamfer < 0 || !(lidChamfer < Math.Min(footX, footY)) || (lidChamfer > 0 && !(lidTopChamfer > 1e-4)))
            {
                throw new ArgumentException($"{Kind}: the lid's corner chamfer ({lidChamfer}) must be under half its foot and outlast its draft to the top ({lidTopChamfer:0.####} left).");
            }
        }
        else if (LidChamfer is not null)
        {
            throw new ArgumentException($"{Kind}: a lid chamfer needs a lidded body (BaseHeight, LidD, LidE).");
        }
        if (topRound < 0 || !(topRound < Math.Min(hx, hy)) || (topRound > 0 && !(topRound < baseTop - a3))
            || (baseTop < a && !(lx + lidGrow <= hx - topRound + 1e-9 && ly + lidGrow <= hy - topRound + 1e-9)))
        {
            throw new ArgumentException($"{Kind}: the top round ({topRound}) must be under half the body ({e} × {d}), clear the lead frame (A3 {a3}) below the top ({baseTop}), and leave the lid's foot on the flat.");
        }

        if (lidRound < 0 || (lidRound > 0 && !(baseTop < a)) || !(lidRound < Math.Min(lx, ly)) || (baseTop < a && !(lidRound < a - baseTop)))
        {
            throw new ArgumentException($"{Kind}: a lid round ({lidRound}) needs a lid, and must be under half its top ({2 * lx} × {2 * ly}) and its height ({a - baseTop:0.###}).");
        }

        // The flat of the top that marks and top pads go on: the lid's, or the body's, less its round.
        (double mx, double my) = baseTop < a ? (lx - lidRound, ly - lidRound) : (hx - topRound, hy - topRound);

        // The terminals, their outlines from above and the sides they run out to, in pin order.
        List<Solid> pins;
        List<Profile> outlines;
        List<PackageSide> exits;
        double reach = 0;
        if (Terminals is { } listed)
        {
            if (ND != 0 || NE != 0 || RoundedTerminals || CornerChamfer is not null)
            {
                throw new ArgumentException($"{Kind}: give the Terminals one by one, or ND and NE (with RoundedTerminals or CornerChamfer), not both.");
            }

            exits = [.. listed.Select(t => t.Exit)];
            outlines = [.. listed.Select((t, i) => Listed(t, i + 1, hx, hy, pullBack))];
            pins = [.. outlines.Select(o => Feature.Extrude(o, Workplane.XY, a3, new ExtrudeOptions(Name: "terminal")))];
            for (int i = 0; i < outlines.Count; i++)
            {
                for (int j = 0; j < i; j++)
                {
                    if (Touch(outlines[i], outlines[j]))
                    {
                        throw new ArgumentException($"{Kind}: terminals {j + 1} and {i + 1} overlap or touch.");
                    }
                }
            }
        }
        else
        {
            double pitch = ctx.Positive("e", Pitch), b = ctx.Positive("b", LeadWidth), l = ctx.Positive("L", L);
            if (ND < 1 || NE < 0)
            {
                throw new ArgumentException($"{Kind}: give the terminals per side (ND on the left and right, NE on the top and bottom, 0 for a DFN), or the Terminals one by one.");
            }

            reach = pullBack + l;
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

            Solid TerminalFor(double edge) => Shapes.NoLeadTerminal(edge - pullBack, l, b, a3, RoundedTerminals);
            Profile OutlineFor(double edge) => Shapes.NoLeadOutline(edge - pullBack, l, b, RoundedTerminals);
            Solid across = TerminalFor(hx), along = d == e ? across : TerminalFor(hy);
            Profile acrossOutline = OutlineFor(hx), alongOutline = d == e ? acrossOutline : OutlineFor(hy);
            List<(PackageSide Side, double Offset)> places = NE > 0 ? Shapes.QuadPlaces(ND, NE, pitch) : Shapes.DualPlaces(ND, pitch);
            pins = [.. places.Select(p => Shapes.Place(p.Side is PackageSide.Left or PackageSide.Right ? across : along, p.Side, p.Offset))];
            outlines = [.. places.Select(p => Shapes.Place(p.Side is PackageSide.Left or PackageSide.Right ? acrossOutline : alongOutline, p.Side, p.Offset))];
            exits = [.. places.Select(p => p.Side)];
            if (CornerChamfer is Dim cornerChamfer)
            {
                ChamferRowEnds(ctx.Positive("corner chamfer", cornerChamfer), places, pins, outlines, a3);
            }
        }

        // The exposed pads: each pad's own outline, and the lead frame it is one piece with.
        var pads = new List<(Profile Pad, Profile Frame)>();
        var joined = new HashSet<int>();
        if (Pads is { Count: > 0 } given)
        {
            if (D2 is not null || E2 is not null || PadChamfer is not null)
            {
                throw new ArgumentException($"{Kind}: give the Pads one by one, or one centred pad (D2, E2, PadChamfer), not both.");
            }

            for (int k = 0; k < given.Count; k++)
            {
                pads.Add(PadOutline(given[k], k + 1, outlines, joined, hx, hy, pullBack));
            }

            for (int k = 0; k < pads.Count; k++)
            {
                for (int m = 0; m < k; m++)
                {
                    if (Touch(pads[k].Frame, pads[m].Frame))
                    {
                        throw new ArgumentException($"{Kind}: pads {m + 1} and {k + 1} overlap or touch.");
                    }
                }
            }
        }
        else if (D2 is Dim padD && E2 is Dim padE)
        {
            double pd = ctx.Positive("D2", padD), pe = ctx.Positive("E2", padE);
            double chamfer = ctx.Use("pad chamfer", PadChamfer, 0, "square pad");
            bool clear = Terminals is not null
                ? pe / 2 < hx && pd / 2 < hy && !outlines.Any(o => Touch(o, Profile.Rect(pe, pd)))
                : pe / 2 < hx - reach && pd / 2 < (NE > 0 ? hy - reach : hy);
            if (!clear || !(chamfer < Math.Min(pd, pe) / 2))
            {
                throw new ArgumentException($"{Kind}: the exposed pad ({pe} × {pd}) must clear the terminals' inner ends.");
            }

            double px = pe / 2, py = pd / 2;
            Profile outline = chamfer > 0
                ? Profile.Polygon([new(-px, -py), new(px, -py), new(px, py), new(-px + chamfer, py), new(-px, py - chamfer)])
                : Profile.Rect(pe, pd);
            pads.Add((outline, outline));
        }

        for (int i = 0; i < outlines.Count; i++)
        {
            if (!InsideChamfers(outlines[i].Bounds.Min, outlines[i].Bounds.Max))
            {
                throw new ArgumentException($"{Kind}: terminal {i + 1} runs into the body's {bodyChamfer} corner chamfer.");
            }
        }

        for (int k = 0; k < pads.Count; k++)
        {
            if (!InsideChamfers(pads[k].Frame.Bounds.Min, pads[k].Frame.Bounds.Max))
            {
                throw new ArgumentException($"{Kind}: pad {k + 1} runs into the body's {bodyChamfer} corner chamfer.");
            }
        }

        // The lid's foot, its own corners chamfered, must stand inside the base's chamfers.
        double lidNeeds = (lx + lidGrow) + (ly + lidGrow) - (hx + hy) + bodyChamfer;
        if (baseTop < a && bodyChamfer > 0 && !(lidChamfer >= lidNeeds - 1e-9))
        {
            throw new ArgumentException($"{Kind}: the lid's foot runs over the body's {bodyChamfer} corner chamfer: chamfer the lid at least {lidNeeds:0.####} (LidChamfer {lidChamfer:0.####}).");
        }

        if (TopPads is { } chamferedTop && chamferedTop.FirstOrDefault(t => !InsideChamfers(new Vec2(t.X - (t.Width / 2), t.Y - (t.Length / 2)), new Vec2(t.X + (t.Width / 2), t.Y + (t.Length / 2)), topRound)) is TopPad overChamfer)
        {
            throw new ArgumentException($"{Kind}: the top pad at ({overChamfer.X}, {overChamfer.Y}) runs into the body's {bodyChamfer} corner chamfer.");
        }

        if (pins.Count == 0 && (pads.Count == 0 || TerminalRise is not null || WettableFlankHeight is not null || WettableFlankDepth is not null))
        {
            throw new ArgumentException($"{Kind}: with no edge terminals there must be exposed pads, and no terminal rise or wettable flanks, which go by the terminals.");
        }

        // Plating up the end faces: each terminal's footprint within the plating's thickness of its
        // exit edge, carried up to the rise and made one with the terminal.
        var rises = new Solid?[pins.Count];
        if (TerminalRise is Dim terminalRise)
        {
            double rise = ctx.Positive("terminal rise", terminalRise);
            double th = ctx.Use("terminal rise thickness", TerminalRiseThickness, 0.03, "typical plating");
            if (!(rise > a3) || !(rise < baseTop - topRound) || WettableFlankDepth is not null)
            {
                throw new ArgumentException($"{Kind}: a terminal rise ({rise}) must be above the lead frame (A3 {a3}) and below the top (A {a}), without wettable flanks.");
            }

            double? riseWidth = TerminalRiseWidth is Dim rw ? ctx.Use("terminal rise width", rw) : null;

            for (int i = 0; i < pins.Count; i++)
            {
                (Vec2 c, double sx, double sy) = exits[i] switch
                {
                    PackageSide.Left => (new Vec2(-hx + (th / 2), 0), th, 2 * hy),
                    PackageSide.Right => (new Vec2(hx - (th / 2), 0), th, 2 * hy),
                    PackageSide.Bottom => (new Vec2(0, -hy + (th / 2)), 2 * hx, th),
                    _ => (new Vec2(0, hy - (th / 2)), 2 * hx, th),
                };
                var extent = outlines[i].Bounds;
                double deep = exits[i] is PackageSide.Left or PackageSide.Right ? extent.Max.X - extent.Min.X : extent.Max.Y - extent.Min.Y;
                if (!(th > 0) || !(th < deep))
                {
                    throw new ArgumentException($"{Kind}: the terminal rise's plating ({th}) must be thinner than terminal {i + 1} is long ({deep:0.###}).");
                }

                // Across the terminal: its own width, or the strip's, centred on it.
                bool alongY = exits[i] is PackageSide.Left or PackageSide.Right;
                double across = alongY ? extent.Max.Y - extent.Min.Y : extent.Max.X - extent.Min.X;
                double centre = alongY ? (extent.Min.Y + extent.Max.Y) / 2 : (extent.Min.X + extent.Max.X) / 2;
                double width = riseWidth ?? across;
                if (!(width > 0) || width > across + 1e-9)
                {
                    throw new ArgumentException($"{Kind}: the terminal rise's strip ({width} wide) must be no wider than terminal {i + 1} ({across:0.###}).");
                }

                Profile Strip(double depth) => exits[i] switch
                {
                    PackageSide.Left => Profile.Rect(depth, width, new Vec2(-hx + (depth / 2), centre)),
                    PackageSide.Right => Profile.Rect(depth, width, new Vec2(hx - (depth / 2), centre)),
                    PackageSide.Bottom => Profile.Rect(width, depth, new Vec2(centre, -hy + (depth / 2))),
                    _ => Profile.Rect(width, depth, new Vec2(centre, hy - (depth / 2))),
                };
                Solid up;
                if (pullBack > 0)
                {
                    // A lead-frame strip across the pull-back, reaching a little into the terminal, and
                    // the plating up the end face, as wide as the strip.
                    Solid bridge = Feature.Extrude(Strip(pullBack + Math.Min(0.05, deep / 2)), Workplane.XY, a3, new ExtrudeOptions(Name: "terminal strip"));
                    up = bridge.Union(Feature.Extrude(Strip(th), Workplane.XY, rise, new ExtrudeOptions(Name: "terminal rise")));
                }
                else
                {
                    Profile foot = riseWidth is null ? outlines[i].Intersect(Profile.Rect(sx, sy, c)) : outlines[i].Intersect(Strip(th));
                    up = Feature.Extrude(foot, Workplane.XY, rise, new ExtrudeOptions(Name: "terminal rise"));
                }

                rises[i] = up;
                pins[i] = pins[i].Union(up);
            }
        }
        else if (TerminalRiseThickness is not null || TerminalRiseWidth is not null)
        {
            throw new ArgumentException($"{Kind}: a terminal rise thickness or width is given, but no terminal rise.");
        }

        // The sawn block, from the standoff up; the lead frame is set into its underside. A pad and
        // the terminals it joins are cut out together, so no faces of the cuts coincide.
        Solid body = bodyChamfer > 0
            ? Feature.Extrude(Profile.Rect(e, d, CornerSpec.All(EdgeTreatment.Chamfer(bodyChamfer))), Workplane.XY.Offset(a1), baseTop - a1, new ExtrudeOptions(Name: "body"))
            : Primitives.Box(new Vec3(-hx, -hy, a1), new Vec3(hx, hy, baseTop), name: "body");
        body = Shapes.Round(ctx, body, Edges.Of(Faces.Of("body").Normal(Vec3.UnitZ)), topRound, "top round");
        if (baseTop < a)
        {
            Profile foot = lidChamfer > 0
                ? Profile.Rect(2 * (lx + lidGrow), 2 * (ly + lidGrow), CornerSpec.All(EdgeTreatment.Chamfer(lidChamfer)))
                : Profile.Rect(2 * (lx + lidGrow), 2 * (ly + lidGrow));
            Solid lid = Feature.Extrude(foot, Workplane.XY.Offset(baseTop), a - baseTop,
                new ExtrudeOptions(Draft: Angle.Deg(lidDraft), Name: "lid"));
            body = body.Union(Shapes.Round(ctx, lid, Edges.Of(Faces.Of("lid").Role(FaceRole.EndCap)), lidRound, "lid round"));
        }

        List<Solid> padSolids = [];
        foreach ((Profile pad, Profile frame) in pads)
        {
            padSolids.Add(Feature.Extrude(pad, Workplane.XY, a3, new ExtrudeOptions(Name: "pad")));
            body = body.Subtract(Feature.Extrude(frame, Workplane.XY, a3, new ExtrudeOptions(Name: "pad")));
        }

        for (int i = 0; i < pins.Count; i++)
        {
            if (!joined.Contains(i + 1))
            {
                body = body.Subtract(pins[i]);
            }
            else if (rises[i] is Solid up)
            {
                body = body.Subtract(up);
            }
        }

        // A wettable flank: each terminal's outer end is step-cut from underneath after sawing, so
        // the flank at the edge stands back into an open step for the solder fillet to climb.
        if (WettableFlankDepth is Dim flankDepth)
        {
            double depth = ctx.Positive("wettable flank depth", flankDepth);
            double height = ctx.Use("wettable flank height", WettableFlankHeight, a3 / 2, "half-etched lead frame");
            if (pullBack > 0 || !(height > 0) || !(height < a3))
            {
                throw new ArgumentException($"{Kind}: a wettable flank needs terminals flush with the sides, and its step ({height}) must be under the lead frame (A3 {a3}).");
            }

            for (int i = 0; i < pins.Count; i++)
            {
                pins[i] = pins[i].Subtract(FlankStep(outlines[i], exits[i], depth, height, hx, hy, i + 1));
            }
        }
        else if (WettableFlankHeight is not null)
        {
            throw new ArgumentException($"{Kind}: give the wettable flank's depth with its height.");
        }

        Pin1Mark mark = Pin1 ?? Pin1Mark.Dot;
        if (mark == Pin1Mark.Band && ((bodyChamfer > 0 && baseTop >= a) || lidChamfer > 0))
        {
            throw new ArgumentException($"{Kind}: a pin-1 band runs across the whole top, into its corner chamfers; mark pin 1 with a dot, dimple or square.");
        }

        if (mark == Pin1Mark.Band)
        {
            // Across the whole top (the lid's, on a lidded body) at the end over pin 1's terminal.
            // With no edge terminals, at the end nearest pad 1 (the one farther off centre for
            // its half-size), or the −X end for a centred pad.
            PackageSide bandSide = exits.Count > 0 ? exits[0] : PadBandSide(Pads is { Count: > 0 } placed ? placed[0] : null, mx, my);
            double length = bandSide is PackageSide.Left or PackageSide.Right ? 2 * mx : 2 * my;
            double width = ctx.Use("pin-1 band width", Pin1BandWidth, Math.Round(0.15 * length * 100) / 100, "15 % of the body's length");
            double offset = ctx.Use("pin-1 band offset", Pin1BandOffset, Math.Min(0.1, 0.05 * length), "just in from the end");
            (Vec2 min, Vec2 max) = Shapes.Pin1BandRect(Kind, bandSide, mx, my, width, offset);
            TopMetal.CheckClearOf(Kind, TopPads, min, max);
            body = Shapes.Band(ctx, body, a, min, max, ctx.Palette.Marking, "pin-1 band");
        }
        else if (Pin1BandWidth is not null || Pin1BandOffset is not null)
        {
            throw new ArgumentException($"{Kind}: a pin-1 band width or offset is given, but pin 1 is not marked with a band.");
        }

        if (mark is Pin1Mark.None or Pin1Mark.Band)
        {
            _ = Shapes.Pin1Centre(Kind, mark, Pin1At, default, default);
        }
        else if (mark != Pin1Mark.None)
        {
            double top = 2 * Math.Min(lx, ly);
            double edge = baseTop < a ? lidRound : topRound;
            double dia = ctx.Use("pin-1 mark diameter", Pin1Diameter, Math.Min(0.5, 0.15 * top), "proportional to the body");
            double inset = (dia / 2) + Math.Min(0.3, 0.08 * top), fx = lx - edge - inset, fy = ly - edge - inset;
            Vec2 at = Shapes.Pin1Centre(Kind, mark, Pin1At, new Vec2(-fx, -fy), new Vec2(fx, fy));

            // On a chamfered top, the corner mark moves in along the diagonal to keep its margin
            // from the chamfer as from the sides; a placed mark must keep it.
            // The top's chamfer: the body's, or on a lidded body what the draft leaves of the lid's.
            double chamferClear = Math.Sqrt(2) * ((dia / 2) + edge + Math.Min(0.3, 0.08 * top));
            (double tx, double ty, double topChamfer) = baseTop < a ? (lx, ly, lidChamfer > 0 ? lidTopChamfer : 0) : (hx, hy, bodyChamfer);
            if (topChamfer > 0 && (tx - Math.Abs(at.X)) + (ty - Math.Abs(at.Y)) < topChamfer + chamferClear - 1e-9)
            {
                if (Pin1At is not null)
                {
                    throw new ArgumentException($"{Kind}: the pin-1 mark at ({at.X}, {at.Y}) runs into the top's {topChamfer:0.####} corner chamfer, or comes nearer it than the sides.");
                }

                double shortBy = topChamfer + chamferClear - ((tx - Math.Abs(at.X)) + (ty - Math.Abs(at.Y)));
                at = new Vec2(at.X + (Math.Sign(-at.X) * shortBy / 2), at.Y + (Math.Sign(-at.Y) * shortBy / 2));
            }
            if (Pin1At is not null)
            {
                TopMetal.CheckClearOf(Kind, TopPads, at - new Vec2(dia / 2, dia / 2), at + new Vec2(dia / 2, dia / 2));
            }

            body = Shapes.MarkPin1(ctx, body, mark, a, at, dia, Math.Min(0.05, 0.1 * (baseTop < a ? a - baseTop : a)));
        }

        (List<Solid> topPads, double proud) = (new List<Solid>(), 0.0);
        if (TopPads is { Count: > 0 } givenTop)
        {
            double depth = ctx.Use("top pad thickness", TopPadThickness, Math.Min(0.1, a / 4), "set a little into the moulding");
            proud = TopPadProtrusion is null ? 0 : ctx.Use("top pad protrusion", TopPadProtrusion, 0, "flush with the top");
            double moulding = baseTop < a ? a - baseTop : a - a1;
            if (!(depth > 0) || !(depth < moulding / 2) || proud < 0)
            {
                throw new ArgumentException($"{Kind}: the top pads must be set into the moulding by more than 0 and under half its thickness ({moulding / 2:0.###}), and stand no lower than its top.");
            }

            (body, topPads) = TopMetal.Apply(Kind, body, givenTop, a, depth, proud, mx, my);
        }
        else if (TopPadThickness is not null || TopPadProtrusion is not null)
        {
            throw new ArgumentException($"{Kind}: a top pad thickness or protrusion is given, but no top pads.");
        }

        var terminals = new List<TerminalSpec>();
        string name = Name ?? (pins.Count == 0
            ? string.Create(CultureInfo.InvariantCulture, $"{Kind}-{pads.Count}")
            : string.Create(CultureInfo.InvariantCulture, $"{Kind}-{pins.Count}{(pads.Count == 0 ? "" : "-EP")}"));
        Part part = Shapes.AddPins(new Part(name).Add("body", body, ctx.Palette.Epoxy), pins, ctx.Palette.Tin, terminals);
        part = TopMetal.Add(part, topPads, ctx.Palette.Tin);
        for (int k = 0; k < padSolids.Count; k++)
        {
            string padBody = padSolids.Count == 1 ? "pad" : string.Create(CultureInfo.InvariantCulture, $"pad{k + 1}");
            part = part.Add(padBody, padSolids[k], ctx.Palette.Tin);
            terminals.Add(new TerminalSpec((pins.Count + k + 1).ToString(CultureInfo.InvariantCulture), padBody, "pad"));
        }

        return new PackageBuild(part, new Envelope(new Box3(new Vec3(-hx, -hy, 0), new Vec3(hx, hy, a + proud))), terminals);
    }

    /// <summary>
    /// Chamfers the inner-end corner of each row's first and last terminal that faces the
    /// package's corner, where it comes closest to the next row round; a row of one has both.
    /// </summary>
    /// <summary>The end of the top nearest an exposed pad, for a pin-1 band on a body with no edge terminals.</summary>
    private static PackageSide PadBandSide(FlatNoLeadPad? pad, double halfX, double halfY)
    {
        if (pad is null || (Math.Abs(pad.X) < 1e-9 && Math.Abs(pad.Y) < 1e-9))
        {
            return PackageSide.Left;
        }

        return Math.Abs(pad.X) / halfX >= Math.Abs(pad.Y) / halfY
            ? pad.X < 0 ? PackageSide.Left : PackageSide.Right
            : pad.Y > 0 ? PackageSide.Top : PackageSide.Bottom;
    }

    private void ChamferRowEnds(double size, List<(PackageSide Side, double Offset)> places, List<Solid> pins, List<Profile> outlines, double a3)
    {
        if (RoundedTerminals)
        {
            throw new ArgumentException($"{Kind}: a corner chamfer needs square inner ends, not RoundedTerminals.");
        }

        for (int i = 0; i < places.Count; i++)
        {
            (PackageSide side, double offset) = places[i];
            bool first = i == 0 || places[i - 1].Side != side, last = i == places.Count - 1 || places[i + 1].Side != side;
            if (!first && !last)
            {
                continue;
            }

            // Toward +X or +Y along the row (as its offset says), or both for a row of one; at the inner end.
            var corners = new List<LandCorner>();
            foreach (int along in first && last ? new[] { -1, 1 } : new[] { Math.Sign(offset) })
            {
                PackageCorner corner = (side, along > 0) switch
                {
                    (PackageSide.Left, true) => PackageCorner.TopRight,
                    (PackageSide.Left, false) => PackageCorner.BottomRight,
                    (PackageSide.Right, true) => PackageCorner.TopLeft,
                    (PackageSide.Right, false) => PackageCorner.BottomLeft,
                    (PackageSide.Bottom, true) => PackageCorner.TopRight,
                    (PackageSide.Bottom, false) => PackageCorner.TopLeft,
                    (_, true) => PackageCorner.BottomRight,
                    _ => PackageCorner.BottomLeft,
                };
                corners.Add(new LandCorner(corner, LandCornerShape.Chamfer, size));
            }

            (Vec2 min, Vec2 max) = outlines[i].Bounds;
            outlines[i] = Shaped(min.X, min.Y, max.X, max.Y, corners, $"terminal {i + 1}");
            pins[i] = Feature.Extrude(outlines[i], Workplane.XY, a3, new ExtrudeOptions(Name: "terminal"));
        }
    }

    /// <summary>The step cut out of a terminal's outer end for a wettable flank: <paramref name="depth"/> in from the edge, <paramref name="height"/> up from the underside.</summary>
    private Solid FlankStep(Profile outline, PackageSide exit, double depth, double height, double hx, double hy, int pin)
    {
        (Vec2 min, Vec2 max) = outline.Bounds;
        double run = exit is PackageSide.Left or PackageSide.Right ? max.X - min.X : max.Y - min.Y;
        if (!(depth < run))
        {
            throw new ArgumentException($"{Kind}: the wettable flank ({depth} deep) must stop short of terminal {pin}'s inner end ({run:0.####} in).");
        }

        // Overrun the edge, the sides and the underside, so no face of the cut lies on the terminal's.
        const double Over = 0.01;
        return exit switch
        {
            PackageSide.Left => Primitives.Box(new Vec3(-hx - Over, min.Y - Over, -Over), new Vec3(-hx + depth, max.Y + Over, height), name: "flank"),
            PackageSide.Right => Primitives.Box(new Vec3(hx - depth, min.Y - Over, -Over), new Vec3(hx + Over, max.Y + Over, height), name: "flank"),
            PackageSide.Bottom => Primitives.Box(new Vec3(min.X - Over, -hy - Over, -Over), new Vec3(max.X + Over, -hy + depth, height), name: "flank"),
            _ => Primitives.Box(new Vec3(min.X - Over, hy - depth, -Over), new Vec3(max.X + Over, hy + Over, height), name: "flank"),
        };
    }

    /// <summary>A listed terminal's outline, checked: inside the body, its exit end at the edge (less the pull-back).</summary>
    private Profile Listed(FlatNoLeadTerminal t, int pin, double hx, double hy, double pullBack)
    {
        double x0 = t.X - (t.Width / 2), x1 = t.X + (t.Width / 2), y0 = t.Y - (t.Length / 2), y1 = t.Y + (t.Length / 2);

        // The exit end must reach the edge; within a thousandth it is put exactly on it.
        (double end, double edge) = t.Exit switch
        {
            PackageSide.Left => (x0, -hx + pullBack),
            PackageSide.Right => (x1, hx - pullBack),
            PackageSide.Top => (y1, hy - pullBack),
            _ => (y0, -hy + pullBack),
        };
        if (Math.Abs(end - edge) > 1e-3)
        {
            throw new ArgumentException($"{Kind}: terminal {pin} exits {t.Exit.ToString().ToLowerInvariant()}, so its end there ({end:0.####}) must be at the body's edge ({edge:0.####}).");
        }

        switch (t.Exit)
        {
            case PackageSide.Left: x0 = edge; break;
            case PackageSide.Right: x1 = edge; break;
            case PackageSide.Top: y1 = edge; break;
            default: y0 = edge; break;
        }

        if (!(t.Width > 0) || !(t.Length > 0) || !(x1 > x0) || !(y1 > y0) || x0 < -hx - 1e-9 || x1 > hx + 1e-9 || y0 < -hy - 1e-9 || y1 > hy + 1e-9)
        {
            throw new ArgumentException($"{Kind}: terminal {pin} ({t.Width} × {t.Length} at {t.X}, {t.Y}) must have a size and lie inside the {2 * hx} × {2 * hy} body.");
        }

        if (t.RoundedEnd)
        {
            // The rounded outline built on the right at y = 0, turned to its exit and moved along it.
            bool alongX = t.Exit is PackageSide.Left or PackageSide.Right;
            double run = alongX ? x1 - x0 : y1 - y0, across = alongX ? y1 - y0 : x1 - x0;
            if (t.Corners is { Count: > 0 } || !(run > across / 2))
            {
                throw new ArgumentException($"{Kind}: terminal {pin}'s rounded end needs it longer ({run:0.####}) than half its width ({across:0.####}), and no Corners as well.");
            }

            (double outer, double offset) = t.Exit switch
            {
                PackageSide.Right => (x1, (y0 + y1) / 2),
                PackageSide.Left => (-x0, (y0 + y1) / 2),
                PackageSide.Top => (y1, (x0 + x1) / 2),
                _ => (-y0, (x0 + x1) / 2),
            };
            return Shapes.Place(Shapes.NoLeadOutline(outer, run, across, rounded: true), t.Exit, offset);
        }

        return Shaped(x0, y0, x1, y1, t.Corners, $"terminal {pin}");
    }

    /// <summary>
    /// A listed pad's outline, checked: inside the body, clear of every terminal but those it joins,
    /// which it must reach. Returns the pad (less the terminals it joins) and the lead frame it is
    /// one piece with (the pad and those terminals).
    /// </summary>
    private (Profile Pad, Profile Frame) PadOutline(FlatNoLeadPad p, int index, List<Profile> terminals, HashSet<int> joined, double hx, double hy, double pullBack)
    {
        if (!(p.Width > 0) || !(p.Length > 0) || !double.IsFinite(p.Rotation))
        {
            throw new ArgumentException($"{Kind}: pad {index} must have a size ({p.Width} × {p.Length}) and a finite rotation.");
        }

        // Shaped about the origin, turned, then moved to its centre.
        Profile pad = Shaped(-p.Width / 2, -p.Length / 2, p.Width / 2, p.Length / 2, p.Corners, $"pad {index}");
        if (p.Rotation % 360 != 0)
        {
            pad = pad.Rotated(Angle.Deg(p.Rotation));
        }

        pad = pad.Translated(new Vec2(p.X, p.Y));
        for (int k = 0; k < (p.Tabs?.Count ?? 0); k++)
        {
            pad = WithTab(pad, p.Tabs![k], index, k + 1, hx - pullBack, hy - pullBack);
        }

        (Vec2 min, Vec2 max) = pad.Bounds;
        if (min.X < -hx - 1e-9 || max.X > hx + 1e-9 || min.Y < -hy - 1e-9 || max.Y > hy + 1e-9)
        {
            throw new ArgumentException($"{Kind}: pad {index} ({p.Width} × {p.Length} at {p.X}, {p.Y}{(p.Rotation % 360 != 0 ? $", turned {p.Rotation}°" : "")}) must lie inside the {2 * hx} × {2 * hy} body.");
        }

        Profile frame = pad;
        HashSet<int> joins = [.. p.Joins ?? []];
        foreach (int j in joins)
        {
            if (j < 1 || j > terminals.Count)
            {
                throw new ArgumentException($"{Kind}: pad {index} joins terminal {j}, but the terminals are numbered 1 to {terminals.Count}.");
            }

            if (!joined.Add(j))
            {
                throw new ArgumentException($"{Kind}: terminal {j} is joined to more than one pad.");
            }

            if (!Touch(pad, terminals[j - 1]))
            {
                throw new ArgumentException($"{Kind}: pad {index} joins terminal {j} but does not reach it.");
            }

            IReadOnlyList<Profile> rest = Profile.Boolean(pad, terminals[j - 1], ProfileBooleanOp.Subtract);
            IReadOnlyList<Profile> whole = Profile.Boolean(frame, terminals[j - 1], ProfileBooleanOp.Union);
            if (rest.Count != 1 || whole.Count != 1)
            {
                throw new ArgumentException($"{Kind}: terminal {j} splits pad {index} in two.");
            }

            (pad, frame) = (WithoutSlivers(rest[0]), WithoutSlivers(whole[0]));
        }

        for (int i = 0; i < terminals.Count; i++)
        {
            if (!joins.Contains(i + 1) && Touch(frame, terminals[i]))
            {
                throw new ArgumentException($"{Kind}: pad {index} overlaps or touches terminal {i + 1}; list it in the pad's Joins if they are one piece.");
            }
        }

        return (pad, frame);
    }

    /// <summary>
    /// The pad with a tab added: inside the body less the pull-back (a side within a thousandth
    /// of that edge is put on it), and meeting what there is of the pad so far.
    /// </summary>
    private Profile WithTab(Profile pad, FlatNoLeadTab t, int index, int tab, double ex, double ey)
    {
        static double Snap(double v, double edge) => Math.Abs(Math.Abs(v) - edge) <= 1e-3 ? Math.CopySign(edge, v) : v;
        double x0 = Snap(t.X - (t.Width / 2), ex), x1 = Snap(t.X + (t.Width / 2), ex), y0 = Snap(t.Y - (t.Length / 2), ey), y1 = Snap(t.Y + (t.Length / 2), ey);
        if (!(t.Width > 0) || !(t.Length > 0) || x0 < -ex - 1e-9 || x1 > ex + 1e-9 || y0 < -ey - 1e-9 || y1 > ey + 1e-9)
        {
            throw new ArgumentException($"{Kind}: pad {index}'s tab {tab} ({t.Width} × {t.Length} at {t.X}, {t.Y}) must have a size and reach no further than the body's edge, less any pull-back.");
        }

        Profile rect = Profile.Rect(x1 - x0, y1 - y0, new Vec2((x0 + x1) / 2, (y0 + y1) / 2));
        IReadOnlyList<Profile> whole = Touch(pad, rect) ? Profile.Boolean(pad, rect, ProfileBooleanOp.Union) : [];
        if (whole.Count != 1)
        {
            throw new ArgumentException($"{Kind}: pad {index}'s tab {tab} ({t.Width} × {t.Length} at {t.X}, {t.Y}) must meet the pad or an earlier tab.");
        }

        return WithoutSlivers(whole[0]);
    }

    /// <summary>The rectangle <paramref name="x0"/>…<paramref name="x1"/> × <paramref name="y0"/>…<paramref name="y1"/> with its corners shaped.</summary>
    private Profile Shaped(double x0, double y0, double x1, double y1, IReadOnlyList<LandCorner>? corners, string what)
    {
        double w = x1 - x0, l = y1 - y0;
        var centre = new Vec2((x0 + x1) / 2, (y0 + y1) / 2);
        if (corners is not { Count: > 0 })
        {
            return Profile.Rect(w, l, centre);
        }

        if (corners.Select(c => c.Corner).Distinct().Count() != corners.Count)
        {
            throw new ArgumentException($"{Kind}: {what} shapes one corner twice.");
        }

        foreach (LandCorner c in corners)
        {
            if (c.SizeY is double sy)
            {
                // Legs of their own: X along the width, Y along the length.
                if (c.Shape != LandCornerShape.Chamfer)
                {
                    throw new ArgumentException($"{Kind}: {what}'s {c.Shape.ToString().ToLowerInvariant()} has one size; only a chamfer takes a second leg (SizeY).");
                }

                if (!(c.Size > 0) || !(c.Size < w) || !(sy > 0) || !(sy < l))
                {
                    throw new ArgumentException($"{Kind}: {what}'s chamfer ({c.Size} × {sy}) must be positive and under its width ({w:0.###}) along X and its length ({l:0.###}) along Y.");
                }

                continue;
            }

            double limit = c.Shape == LandCornerShape.Round ? Math.Min(w, l) / 2 : Math.Min(w, l);
            if (!(c.Size > 0) || !(c.Size < limit))
            {
                throw new ArgumentException($"{Kind}: {what}'s {c.Shape.ToString().ToLowerInvariant()} ({c.Size}) must be positive and under {limit:0.###}.");
            }
        }

        // A rectangle's corners are traced anticlockwise from the bottom left, and a chamfer's first
        // leg is along the side coming into its corner: along Y at the bottom-left and top-right
        // corners, along X at the bottom-right and top-left.
        EdgeTreatment? Treat(PackageCorner corner) => corners.FirstOrDefault(c => c.Corner == corner) switch
        {
            { Shape: LandCornerShape.Round } c => EdgeTreatment.Fillet(c.Size),
            { Shape: LandCornerShape.Chamfer, SizeY: double sy } c => corner is PackageCorner.BottomLeft or PackageCorner.TopRight
                ? EdgeTreatment.Chamfer(sy, c.Size) : EdgeTreatment.Chamfer(c.Size, sy),
            { Shape: LandCornerShape.Chamfer } c => EdgeTreatment.Chamfer(c.Size),
            _ => null,
        };
        Profile outline = Profile.Rect(w, l, new CornerSpec(Treat(PackageCorner.BottomLeft), Treat(PackageCorner.BottomRight), Treat(PackageCorner.TopRight), Treat(PackageCorner.TopLeft)), centre);
        foreach (LandCorner c in corners.Where(c => c.Shape == LandCornerShape.Notch))
        {
            Vec2 at = c.Corner switch
            {
                PackageCorner.TopLeft => new(x0, y1),
                PackageCorner.BottomLeft => new(x0, y0),
                PackageCorner.BottomRight => new(x1, y0),
                _ => new(x1, y1),
            };
            outline = outline.Subtract(Profile.Circle(c.Size, at));
        }

        return outline;
    }

    /// <summary>
    /// The outline with the slivers closed up that a union or a cut leaves where a corner of one
    /// outline lies on (or within a hair of) an edge of the other: each straight side shorter than
    /// <see cref="Apart"/> is taken out and its neighbours extended to meet, so they keep their
    /// lines. Outlines with arcs or holes are left as they are.
    /// </summary>
    internal static Profile WithoutSlivers(Profile p)
    {
        if (p.Holes.Count > 0 || p.Outer.Segments.Any(s => s is not LineSegment))
        {
            return p;
        }

        List<Vec2> pts = [.. p.Outer.Segments.Select(s => s.Start)];
        bool changed = false;
        while (pts.Count > 3)
        {
            int n = pts.Count, k = Enumerable.Range(0, n).FirstOrDefault(i => pts[i].DistanceTo(pts[(i + 1) % n]) <= Apart, -1);
            if (k < 0)
            {
                break;
            }

            // The sliver runs pts[k] → pts[k + 1]; extend the sides before and after it to meet.
            Vec2 a0 = pts[(k + n - 1) % n], a1 = pts[k], b0 = pts[(k + 1) % n], b1 = pts[(k + 2) % n];
            Vec2 da = a1 - a0, db = b1 - b0;
            double cross = (da.X * db.Y) - (da.Y * db.X);
            Vec2 meet = Vec2.Lerp(a1, b0, 0.5);
            if (Math.Abs(cross) > 1e-9 * da.Length * db.Length)
            {
                Vec2 w = b0 - a0;
                Vec2 at = a0 + (da * (((w.X * db.Y) - (w.Y * db.X)) / cross));
                if (at.DistanceTo(a1) <= 10 * Apart)
                {
                    meet = at;
                }
            }

            pts[k] = meet;
            pts.RemoveAt((k + 1) % n);
            changed = true;
        }

        return changed ? Profile.Polygon(pts) : p;
    }

    /// <summary>Whether two outlines overlap or come within <see cref="Apart"/> of each other.</summary>
    internal static bool Touch(Profile p, Profile q)
    {
        (Vec2 pMin, Vec2 pMax) = p.Bounds;
        (Vec2 qMin, Vec2 qMax) = q.Bounds;
        if (pMin.X > qMax.X + Apart || qMin.X > pMax.X + Apart || pMin.Y > qMax.Y + Apart || qMin.Y > pMax.Y + Apart)
        {
            return false;
        }

        return Profile.Boolean(p.Offset(Apart), q, ProfileBooleanOp.Intersect).Count > 0;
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

    /// <summary>
    /// The centre of a dot, dimple or square pin-1 mark on the top, from the body's centre in the
    /// top view (default in the corner over pin 1). It must keep as far in from the top's edges as
    /// the corner mark does.
    /// </summary>
    public Vec2? Pin1At { get; init; }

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
            Vec2 at = Shapes.Pin1Centre("LGA", mark, Pin1At, new Vec2(-hx + inset, -hy + inset), new Vec2(hx - inset, hy - inset));
            top = Shapes.MarkPin1(ctx, top, mark, a, at, dia, Math.Min(0.05, 0.1 * a));
        }
        else
        {
            _ = Shapes.Pin1Centre("LGA", mark, Pin1At, default, default);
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
            // Clear the side rows across X and the end rows along Y; a side with no row only bounds the pad.
            if (!(pe / 2 < (ND > 0 ? hx - reach : hx)) || !(pd / 2 < (NE > 0 ? hy - reach : hy)))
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
