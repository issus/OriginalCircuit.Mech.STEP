using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>How an <see cref="RfTransformer"/>'s terminals are made.</summary>
public enum RfTerminalStyle
{
    /// <summary>
    /// Metal strips folded round the base's edge: a land on the top, down the edge and back under
    /// the base, which rests on them (Mini-Circuits "plastic base with leads").
    /// </summary>
    Wrapped,

    /// <summary>
    /// Plated half-holes in the edge of a laminate base, with a land round each on the top and
    /// the underside (MACOM SM-22 and similar).
    /// </summary>
    Castellated,

    /// <summary>
    /// Gull-wing leads out of the sides of a moulded base, each also showing as a land on the
    /// base's top where the wire is soldered.
    /// </summary>
    GullWing,
}

/// <summary>The kind of ferrite core on an <see cref="RfTransformer"/>.</summary>
public enum RfCoreShape
{
    /// <summary>A two-hole (binocular, "balun") core lying on its side, its holes level.</summary>
    Binocular,

    /// <summary>A ring core standing on its edge, its hole level: an oblong toroid.</summary>
    Ring,
}

/// <summary>Which way an <see cref="RfTransformer"/>'s core holes run.</summary>
public enum RfCoreAxis
{
    /// <summary>Across the rows of terminals (along X): each hole's mouths face a row.</summary>
    AcrossRows,

    /// <summary>Along the rows (along Y): the mouths face the ends of the rows.</summary>
    AlongRows,
}

/// <summary>Which surface an <see cref="RfTransformer"/>'s pin-1 mark is on.</summary>
public enum RfPin1Surface
{
    /// <summary>The top hat if the part has one, else the core's top.</summary>
    TopHatOrCore,

    /// <summary>The base's top, beside pin 1, clear of the lands and the glue under the core.</summary>
    BaseTop,

    /// <summary>The base's underside, by pin 1, clear of the lands under it.</summary>
    BaseUnderside,
}

/// <summary>
/// Core-and-wire RF transformers, baluns and power splitters, such as Mini-Circuits TC, TCM and
/// TCP, MACOM MABA, MAPD and ETC: a small ferrite core glued on a base, magnet wire wound through
/// it and run down to lands at the base's edges. The terminals stand in two rows on the left and
/// right sides, as on a dual-row package: places are numbered from 1 at the top of the left side,
/// down the left and up the right, or with <see cref="Clockwise"/> from 1 at the bottom of the
/// left side, up the left and down the right. The body is centred on the origin, Z = 0 on the
/// board, and fills D × E × A: the core is made as tall as A allows.
/// </summary>
/// <remarks>
/// The core, its glue and the windings are cosmetic: the turns are drawn as closed rings round
/// the core's walls, and one wire runs from a mouth of the core down to each wired terminal,
/// ending in a solder joint. Only the outline and the terminals are dimensioned parts of the
/// drawing.
/// </remarks>
public sealed record RfTransformer : PackageTemplate
{
    /// <inheritdoc/>
    public override string Family => "RFXFMR";

    /// <summary>D: the base's length along the rows (Y).</summary>
    public Dim D { get; init; }

    /// <summary>E: the overall width across the rows (X), over the terminals.</summary>
    public Dim E { get; init; }

    /// <summary>
    /// E1: the base's width across the rows (default E for castellated terminals, E less the
    /// strips' thickness each side for wrapped ones, 0.7 of E for gull-wing leads).
    /// </summary>
    public Dim? E1 { get; init; }

    /// <summary>A: the overall height, the drawing's maximum: the core (or its top hat) reaches it.</summary>
    public Dim A { get; init; }

    /// <summary>How the terminals are made (default <see cref="RfTerminalStyle.Wrapped"/>).</summary>
    public RfTerminalStyle TerminalStyle { get; init; }

    /// <summary>Terminal places per side (default 3).</summary>
    public int? PinsPerSide { get; init; }

    /// <summary>e: the terminals' pitch along each row.</summary>
    public Dim Pitch { get; init; }

    /// <summary>Places left empty, numbered as if every place were filled.</summary>
    public IReadOnlyList<int>? Omit { get; init; }

    /// <summary>
    /// Whether the terminals keep their places' numbers when places are <see cref="Omit"/>ted
    /// (default false: the terminals that remain are numbered 1, 2, 3, … in order).
    /// </summary>
    public bool? NumberByPlace { get; init; }

    /// <summary>
    /// Number the places clockwise seen from above: 1 at the bottom of the left side, up the left
    /// and down the right (default false: 1 at the top of the left side, down the left and up the
    /// right). Mini-Circuits and most MACOM drawings, which put the rows at the top and bottom,
    /// number this way: draw them with <c>Clockwise = true</c> and <c>Rotation = -90</c>.
    /// </summary>
    public bool? Clockwise { get; init; }

    /// <summary>b: the terminals' width along the rows.</summary>
    public Dim TerminalWidth { get; init; }

    /// <summary>
    /// L: each terminal's length on the underside, in from the base's edge (castellated and
    /// wrapped; default 0.2 of E1), or a gull-wing lead's foot (default what is left between the
    /// base and the tip after the bends).
    /// </summary>
    public Dim? TerminalLength { get; init; }

    /// <summary>The length of each terminal's land on the base's top, in from its edge (default L; 0.15 of E1 for gull-wing leads).</summary>
    public Dim? TopLength { get; init; }

    /// <summary>
    /// c: the terminals' thickness: the plating of a castellated land (default 0.035), a wrapped
    /// strip (default 0.1) or a gull-wing lead (default 0.15).
    /// </summary>
    public Dim? TerminalThickness { get; init; }

    /// <summary>The diameter of a castellated terminal's half-hole (default 0.6 of b).</summary>
    public Dim? CastellationDiameter { get; init; }

    /// <summary>A1: a gull-wing base's underside above the board (default 0.1).</summary>
    public Dim? StandOff { get; init; }

    /// <summary>The height of a gull-wing lead's centre where it leaves the base (default halfway up the base).</summary>
    public Dim? LeadExitHeight { get; init; }

    /// <summary>The colour of the terminals (default the palette's <c>Gold</c> for castellated lands, <c>Tin</c> for leads).</summary>
    public Appearance? TerminalColour { get; init; }

    /// <summary>The base's thickness (default 0.17 of A; 0.3 of A for a gull-wing base).</summary>
    public Dim? BaseThickness { get; init; }

    /// <summary>The colour of the base (default the palette's <c>PlasticBase</c>).</summary>
    public Appearance? BaseColour { get; init; }

    /// <summary>The kind of core (default <see cref="RfCoreShape.Binocular"/>).</summary>
    public RfCoreShape Core { get; init; }

    /// <summary>Which way the core's holes run (default <see cref="RfCoreAxis.AcrossRows"/>).</summary>
    public RfCoreAxis CoreAxis { get; init; }

    /// <summary>The core's length along its holes (default as long as leaves the wires room to reach the lands, at most 0.55 of E1; 0.85 of D along the rows).</summary>
    public Dim? CoreLength { get; init; }

    /// <summary>The core's width across its holes, level (default 0.85 of D; across the rows, as wide as leaves room for the lands, at most 0.55 of E1).</summary>
    public Dim? CoreWidth { get; init; }

    /// <summary>The radius rounding the core's long edges, seen down its holes (default a quarter of its smaller side; 0.4 for a ring).</summary>
    public Dim? CoreRound { get; init; }

    /// <summary>A binocular core's hole diameter (default 0.26 of the core's width, at most 0.6 of its height).</summary>
    public Dim? HoleDiameter { get; init; }

    /// <summary>A binocular core's hole spacing, centre to centre (default half the core's width).</summary>
    public Dim? HoleSpacing { get; init; }

    /// <summary>A ring core's wall thickness (default 0.28 of the core's smaller side).</summary>
    public Dim? RingWall { get; init; }

    /// <summary>The thickness of the glue between the base and the core (default 0.05; 0 for none).</summary>
    public Dim? GlueThickness { get; init; }

    /// <summary>How far the glue spreads out past the core (default 0.12, less where the lands are nearer).</summary>
    public Dim? GlueSpread { get; init; }

    /// <summary>The colour of the glue (default the palette's <c>CoreAdhesive</c>).</summary>
    public Appearance? GlueColour { get; init; }

    /// <summary>The magnet wire's diameter (default 2.5 % of the smaller of D and E, from 0.06 to 0.12).</summary>
    public Dim? WireDiameter { get; init; }

    /// <summary>
    /// The number of turns drawn on each wall a binocular core's holes leave (each side), or on a
    /// ring's top limb (default as many as fit, at most 6 and 7); 0 for none.
    /// </summary>
    public int? Turns { get; init; }

    /// <summary>
    /// The colours the wires are drawn in, turn by turn and wire by wire (default the palette's
    /// <c>MagnetWire</c>, <c>EnamelRed</c> and <c>EnamelGreen</c>).
    /// </summary>
    public IReadOnlyList<Appearance>? WireColours { get; init; }

    /// <summary>Terminals no wire runs to, by name (default none: every terminal is wired).</summary>
    public IReadOnlyList<string>? Unwired { get; init; }

    /// <summary>The thickness of a flat pick-and-place cap ("top hat") on the core (default none).</summary>
    public Dim? TopHatThickness { get; init; }

    /// <summary>The top hat's size across the rows (X; default over the core and its windings, within E1).</summary>
    public Dim? TopHatLength { get; init; }

    /// <summary>The top hat's size along the rows (Y; default over the core and its windings, within D).</summary>
    public Dim? TopHatWidth { get; init; }

    /// <summary>The colour of the top hat (default the palette's <c>TopHat</c>).</summary>
    public Appearance? TopHatColour { get; init; }

    /// <summary>The pin-1 mark, on the surface <see cref="Pin1Surface"/> names (default <see cref="Pin1Mark.None"/>).</summary>
    public Pin1Mark? Pin1 { get; init; }

    /// <summary>
    /// The surface the pin-1 mark is on (default <see cref="RfPin1Surface.TopHatOrCore"/>: the top
    /// hat, or else the core's top).
    /// </summary>
    public RfPin1Surface Pin1Surface { get; init; }

    /// <summary>
    /// The pin-1 mark's diameter (default on the top hat or core 0.15 of the top's smaller side, at
    /// most 0.5; on the base half the terminal width, at most 0.3).
    /// </summary>
    public Dim? Pin1Diameter { get; init; }

    /// <summary>
    /// The pin-1 mark's centre, in the top view from the body's centre, also when it is on the
    /// base's underside (default in the top's corner over pin 1; on the base, the clear place
    /// nearest pin 1's land).
    /// </summary>
    public Vec2? Pin1At { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        double len = ctx.Positive("D", D), e = ctx.Positive("E", E), a = ctx.Positive("A", A);
        double b = ctx.Positive("b", TerminalWidth);
        RfTerminalStyle style = TerminalStyle;
        double c = ctx.Use("c", TerminalThickness, style switch
        {
            RfTerminalStyle.Castellated => 0.035,
            RfTerminalStyle.Wrapped => 0.1,
            _ => 0.15,
        }, style switch
        {
            RfTerminalStyle.Castellated => "typical land plating",
            RfTerminalStyle.Wrapped => "typical folded strip",
            _ => "typical lead",
        });
        if (!(c > 0))
        {
            throw new ArgumentException($"{Family}: the terminals' thickness c ({c}) must be positive.");
        }

        double e1 = style switch
        {
            RfTerminalStyle.Castellated => E1 is Dim given ? ctx.Positive("E1", given) : e,
            RfTerminalStyle.Wrapped => ctx.Use("E1", E1, e - (2 * c), "E less the strips folded round the base's edges"),
            _ => ctx.Use("E1", E1, 0.7 * e, "0.7 of E"),
        };
        if (style == RfTerminalStyle.Castellated && Math.Abs(e1 - e) > 1e-9)
        {
            throw new ArgumentException($"{Family}: a castellated base is the whole width: E1 ({e1}) must equal E ({e}).");
        }

        if (style == RfTerminalStyle.Wrapped && Math.Abs(e1 + (2 * c) - e) > 1e-9)
        {
            throw new ArgumentException($"{Family}: wrapped strips {c} thick round a base E1 = {e1} wide make E = {e1 + (2 * c)}, not {e}: give E and the thickness, or E1 to match.");
        }

        if (!(e1 > 0) || !(e1 <= e + 1e-9) || (style == RfTerminalStyle.GullWing && !(e1 < e)))
        {
            throw new ArgumentException($"{Family}: the base ({e1} wide) must be narrower than E ({e}) for gull-wing leads, and no wider for others.");
        }

        // The places, the terminals' names and the half-holes or leads at them.
        int perSide = PinsPerSide ?? 3;
        if (perSide < 1)
        {
            throw new ArgumentException($"{Family}: PinsPerSide must be at least 1.");
        }

        double pitch = perSide > 1 ? ctx.Positive("e", Pitch) : 0;
        if (!((((perSide - 1) * pitch) + b) <= len + 1e-9))
        {
            throw new ArgumentException($"{Family}: {perSide} terminals {b} wide at {pitch} pitch do not fit the base's length D = {len}.");
        }

        List<(PackageSide Side, double Offset)> raw = Shapes.DualPlaces(perSide, pitch);
        if (Clockwise == true)
        {
            raw = [.. raw.Take(perSide).Reverse(), .. raw.Skip(perSide).Reverse()];
        }

        HashSet<int> omit = [.. Omit ?? []];
        if (omit.Any(p => p < 1 || p > 2 * perSide))
        {
            throw new ArgumentException($"{Family}: omitted places must be from 1 to {2 * perSide}.");
        }

        var places = new List<(double Sign, double Y, string Name)>();
        int number = 0;
        for (int i = 0; i < raw.Count; i++)
        {
            if (omit.Contains(i + 1))
            {
                continue;
            }

            number = NumberByPlace == true ? i + 1 : number + 1;
            places.Add((raw[i].Side == PackageSide.Left ? -1 : 1, raw[i].Offset, number.ToString(CultureInfo.InvariantCulture)));
        }

        if (places.Count == 0)
        {
            throw new ArgumentException($"{Family}: every place is omitted.");
        }

        HashSet<string> unwired = [.. Unwired ?? []];
        if (unwired.FirstOrDefault(n => places.All(p => p.Name != n)) is string stray)
        {
            throw new ArgumentException($"{Family}: Unwired names a terminal {stray} that the part does not have.");
        }

        // The base and the terminals' land on its top.
        double l = style == RfTerminalStyle.GullWing ? 0 : ctx.Use("L", TerminalLength, 0.2 * e1, "0.2 of E1");
        double topLen = ctx.Use("top land length", TopLength, style == RfTerminalStyle.GullWing ? 0.15 * e1 : l,
            style == RfTerminalStyle.GullWing ? "0.15 of E1" : "L");
        double t = ctx.Use("base thickness", BaseThickness, (style == RfTerminalStyle.GullWing ? 0.3 : 0.17) * a,
            style == RfTerminalStyle.GullWing ? "0.3 of A" : "0.17 of A");
        double a1 = style == RfTerminalStyle.GullWing ? ctx.Use("A1", StandOff, 0.1, "the base just off the board") : 0;
        double baseBottom = style == RfTerminalStyle.GullWing ? a1 : c, baseTop = baseBottom + t, landTop = baseTop + c;
        double landInner = (e1 / 2) - topLen;
        if (!(t > 0) || !(a1 >= 0) || !(topLen > 0) || !(landInner > 0) || (style != RfTerminalStyle.GullWing && !(l > 0 && l < e1 / 2)))
        {
            throw new ArgumentException($"{Family}: the base ({t} thick) and the lands ({topLen} on the top, {l} under it) must be positive and leave the middle of the base ({e1} wide) clear.");
        }

        double castR = 0;
        Solid TerminalAt(double sign, double y, Solid right) => Shapes.Place(right, sign < 0 ? PackageSide.Left : PackageSide.Right, y);
        Solid rightTerminal;
        double landFrom, landTo;
        switch (style)
        {
            case RfTerminalStyle.Castellated:
            {
                castR = ctx.Use("castellation diameter", CastellationDiameter, 0.6 * b, "0.6 of b") / 2;
                double open = castR - c, edge = e1 / 2;
                if (!(open > 0) || !(castR < b / 2) || !(open < l) || !(open < topLen) || !(c < t))
                {
                    throw new ArgumentException($"{Family}: the half-holes ({2 * castR} across, plated {c}) must be narrower than the lands ({b}) and shorter than them ({l} under, {topLen} on top).");
                }

                Profile Land(double length) => Profile.Rect(length, b, new Vec2(edge - (length / 2), 0)).Subtract(Profile.Circle(open, new Vec2(edge, 0)));
                Profile barrel = Profile.Circle(castR, new Vec2(edge, 0)).Subtract(Profile.Circle(open, new Vec2(edge, 0)))
                    .Intersect(Profile.Rect(2 * castR, 2 * b, new Vec2(edge - castR, 0)));
                rightTerminal = Feature.Extrude(Land(l), Workplane.XY, c, new ExtrudeOptions(Name: "land"))
                    .Union(Feature.Extrude(barrel, Workplane.XY.Offset(c), t, new ExtrudeOptions(Name: "barrel")))
                    .Union(Feature.Extrude(Land(topLen), Workplane.XY.Offset(baseTop), c, new ExtrudeOptions(Name: "land")));
                (landFrom, landTo) = (landInner, edge - open);
                break;
            }

            case RfTerminalStyle.Wrapped:
            {
                // A strip c thick folded over the edge: along the top, down the edge, back under.
                double r = c, xv = (e1 / 2) + (c / 2), zTop = baseTop + (c / 2);
                if (!(xv - r - landInner > 1e-6) || !(l + (c / 2) - r > 1e-6))
                {
                    throw new ArgumentException($"{Family}: the wrapped strips ({c} thick) need lands longer than their bends ({topLen} on top, {l} under).");
                }

                PlanarPath path = PlanarPath.Begin(Workplane.XZ, new Vec2(landInner, zTop), Vec2.UnitX)
                    .Line(xv - r - landInner).Arc(r, Angle.Deg(-90)).Line(zTop - r - ((c / 2) + r))
                    .Arc(r, Angle.Deg(-90)).Line(l + (c / 2) - r);
                rightTerminal = Feature.Sweep(Profile.Rect(c, b), path, "lead");
                (landFrom, landTo) = (landInner, xv - r);
                break;
            }

            default:
            {
                // Gull-wing: a land on the top, down inside the base to where the lead leaves its
                // side, then out, down to the board and out to the tip at E / 2.
                double r = c, clearance = Math.Max(c / 2, 0.05), xr = (e1 / 2) - c, zTop = baseTop + (c / 2);
                double zExit = ctx.Use("lead exit height", LeadExitHeight, baseBottom + (t / 2), "halfway up the base");
                double xs = (e1 / 2) + clearance, footRoom = (e / 2) - xs - (2 * r);
                double foot = ctx.Use("L", TerminalLength, footRoom, "the rest of the lead past the bends");
                xs = (e / 2) - foot - (2 * r);
                double drop = zExit - r - ((c / 2) + r), down = zTop - r - (zExit + r);
                if (!(foot > 0) || !(xs >= (e1 / 2) + (c / 2) - 1e-9) || !(drop > 1e-6) || !(down > 1e-6) || !(xr - r - landInner > 1e-6) || !(zExit < baseTop))
                {
                    throw new ArgumentException($"{Family}: the gull-wing leads ({c} thick, leaving the base at {zExit}) need room to bend down to the board and out to E / 2 = {e / 2} with a foot of {foot}, and a land on the top longer than {c + r}.");
                }

                PlanarPath path = PlanarPath.Begin(Workplane.XZ, new Vec2(landInner, zTop), Vec2.UnitX)
                    .Line(xr - r - landInner).Arc(r, Angle.Deg(-90)).Line(down).Arc(r, Angle.Deg(90))
                    .Line(xs - (xr + r)).Arc(r, Angle.Deg(-90)).Line(drop).Arc(r, Angle.Deg(90)).Line(foot);
                rightTerminal = Feature.Sweep(Profile.Rect(c, b), path, "lead");
                (landFrom, landTo) = (landInner, xr - r);
                break;
            }
        }

        // The core: its local frame has u along the holes, w across them (level) and z up; along
        // the rows u is world +Y and w world −X.
        bool along = CoreAxis == RfCoreAxis.AlongRows;
        bool ring = Core == RfCoreShape.Ring;
        double d = ctx.Use("wire diameter", WireDiameter, Math.Clamp(0.025 * Math.Min(len, e), 0.06, 0.12), "2.5 % of the body, 0.06 to 0.12");
        double glue = ctx.Use("glue thickness", GlueThickness, 0.05, "a thin bead");
        if (!(d > 0) || !(glue >= 0))
        {
            throw new ArgumentException($"{Family}: the wire diameter ({d}) must be positive and the glue ({glue}) not negative.");
        }

        double gap = 0.55 * d, wrap = gap + (d / 2);           // a wire's centre off the core, and its far side
        double lead0 = (2.5 * d) - (0.5 * d);                  // a lead's straight run out of the mouth, from inside it
        double landMid = (landFrom + landTo) / 2;
        double coreBottom = baseTop + glue;
        double hat = TopHatThickness is Dim th ? ctx.Positive("top hat thickness", th) : 0;

        // Across the rows the core sits between the lands and leaves the leads room to turn down
        // onto them; along the rows it is as wide.
        // Along the rows the mouths face the rows' ends: by default the core stops short of the
        // outermost wired lands, so their wires come out of its ends; the rest come off its sides.
        double betweenLands = 2 * (landInner - wrap);
        double roomAcross = Math.Min(Math.Min(0.55 * e1, 2 * (landMid - lead0 - (1.2 * d))), betweenLands - 0.24);
        double outermost = places.Where(p => !unwired.Contains(p.Name)).Select(p => Math.Abs(p.Y)).DefaultIfEmpty(0).Max();
        double roomAlong = outermost - wrap > 0.15 * len ? Math.Min(0.85 * len, 2 * (outermost - wrap)) : 0.85 * len;
        double lc = ctx.Use("core length", CoreLength, along ? roomAlong : roomAcross,
            along ? "0.85 of D, its ends short of the outermost wired lands" : "room for the wires to reach the lands, at most 0.55 of E1");
        double wc = ctx.Use("core width", CoreWidth, along ? Math.Min(0.55 * e1, betweenLands - (ring ? 0 : 2 * wrap)) : 0.85 * len,
            along ? "between the lands, at most 0.55 of E1" : "0.85 of D");
        if (!(lc > 0) || !(wc > 0))
        {
            throw new ArgumentException($"{Family}: the core ({lc} × {wc}) must have a positive size; the lands leave it no room.");
        }

        int colourCount = (WireColours ?? []).Count;
        IReadOnlyList<Appearance> wireColours = colourCount > 0 ? WireColours! : [ctx.Palette.MagnetWire, ctx.Palette.EnamelRed, ctx.Palette.EnamelGreen];

        // Over a ring's top limb the turns stand a wire above the core; the top hat sits on them.
        int? turnsGiven = Turns;
        if (turnsGiven < 0)
        {
            throw new ArgumentException($"{Family}: Turns must not be negative.");
        }

        double overTop = ring && turnsGiven != 0 ? wrap : 0;
        double hc = a - hat - overTop - coreBottom;
        double minSide = Math.Min(wc, hc);
        if (!(hc > 0.2 * a) || !(hc > 4 * d))
        {
            throw new ArgumentException($"{Family}: A = {a} leaves the core only {hc:0.###} above the base ({baseTop:0.###}), glue ({glue}) and top hat ({hat}).");
        }

        double ro = ctx.Use("core round", CoreRound, ring ? 0.4 * minSide : 0.3 * minSide, ring ? "0.4 of the core's smaller side" : "0.3 of the core's smaller side");
        if (!(ro >= 0) || !(ro < minSide / 2))
        {
            throw new ArgumentException($"{Family}: the core round ({ro}) must be less than half the core's smaller side ({minSide:0.###}).");
        }

        double zc = coreBottom + (hc / 2), coreTop = coreBottom + hc;
        double HalfWidthAt(double z) => (wc / 2) - ro + Math.Sqrt(Math.Max(0, (ro * ro) - Math.Pow(Math.Max(0, Math.Abs(z - zc) - ((hc / 2) - ro)), 2)));
        double OuterTopAt(double w) => zc + (hc / 2) - ro + Math.Sqrt(Math.Max(0, (ro * ro) - Math.Pow(Math.Max(0, Math.Abs(w) - ((wc / 2) - ro)), 2)));

        Profile outline = ro > 0 ? Profile.RoundedRect(wc, hc, ro, new Vec2(0, zc)) : Profile.Rect(wc, hc, new Vec2(0, zc));
        double rh = 0, spacing = 0, holeW = 0, holeH = 0, holeEnd = 0, holeFlat = 0;
        Profile coreSection;
        if (ring)
        {
            double wall = ctx.Use("ring wall", RingWall, 0.28 * minSide, "0.28 of the core's smaller side");
            (holeW, holeH) = (wc - (2 * wall), hc - (2 * wall));
            if (!(wall > 0) || !(holeW > 3 * d) || !(holeH > 6 * d))
            {
                throw new ArgumentException($"{Family}: a ring wall of {wall} leaves no room for wire in the core's hole ({holeW:0.###} × {holeH:0.###}).");
            }

            holeEnd = Math.Min(holeW, holeH) / 2;
            holeFlat = Math.Max(0, (holeW - holeH) / 2);
            coreSection = outline.Subtract(Profile.Obround(holeW, holeH, new Vec2(0, zc)));
        }
        else
        {
            if (RingWall is not null)
            {
                throw new ArgumentException($"{Family}: RingWall is for a ring core; a binocular core's holes are set by HoleDiameter and HoleSpacing.");
            }

            spacing = ctx.Use("hole spacing", HoleSpacing, 0.5 * wc, "half the core's width");
            rh = ctx.Use("hole diameter", HoleDiameter, Math.Min(0.26 * wc, 0.6 * hc), "0.26 of the core's width") / 2;
            if (!(rh > 2 * d) || !(spacing / 2 > rh + (0.05 * wc)) || !((spacing / 2) + rh < HalfWidthAt(zc) - (0.05 * wc)) || !(rh < (hc / 2) - (0.05 * hc)))
            {
                throw new ArgumentException($"{Family}: binocular holes {2 * rh} across at {spacing} pitch must leave walls round them in the core ({wc} × {hc:0.###}), and pass at least two wires.");
            }

            coreSection = outline.Subtract(Profile.Circle(rh, new Vec2(-spacing / 2, zc))).Subtract(Profile.Circle(rh, new Vec2(spacing / 2, zc)));
        }

        // The core and everything wound on it is built in its own frame, then turned into place.
        var turn = new Matrix4(0, -1, 0, 0, 1, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1);
        Solid Place(Solid s) => along ? s.Transformed(turn) : s;
        Vec3 World(double u, double w, double z) => along ? new Vec3(-w, u, z) : new Vec3(u, w, z);
        (double U, double W) Local(Vec3 p) => along ? (p.Y, -p.X) : (p.X, p.Y);

        // How far the core and its turns reach, in its frame, for the checks and the top hat.
        double reachU = (lc / 2) + (Turns == 0 ? 0 : wrap);
        double reachW = (wc / 2) + (ring || Turns == 0 ? 0 : wrap);
        double reachX = along ? reachW : reachU, reachY = along ? reachU : reachW;
        if (!(reachX <= landInner + 1e-9) || !(reachY <= (len / 2) + 1e-9))
        {
            throw new ArgumentException(string.Create(CultureInfo.InvariantCulture,
                $"{Family}: the core and its turns ({2 * reachX:0.###} across the rows, {2 * reachY:0.###} along them) must stand between the lands ({2 * landInner:0.###} apart) and within D = {len}."));
        }

        Solid core = Place(Feature.Extrude(coreSection, Workplane.YZ.Offset(-lc / 2), lc, new ExtrudeOptions(Name: "core")));

        // The turns: closed rings of wire through the holes. On a binocular core they lie level,
        // through a hole and round the outside of the wall beyond it; on a ring they stand round
        // its top limb.
        var turns = new List<Solid>();
        double turnPitch = 1.25 * d;
        double ringSpan = ring ? Math.Min(holeFlat + (0.5 * holeEnd), (wc / 2) - ro) - (0.6 * d) : 0;
        double holeReach = rh - gap;
        int fit = ring ? (ringSpan >= 0 ? (int)Math.Floor((2 * ringSpan / (1.3 * d)) + 1e-9) + 1 : 0) : (int)Math.Floor((1.6 * holeReach / turnPitch) + 1e-9) + 1;
        if (ring && fit == 0 && turnsGiven is null)
        {
            throw new ArgumentException($"{Family}: the ring's hole leaves no room for a turn over its top limb; set Turns = 0, or widen the hole.");
        }

        int turnCount = (int)ctx.Use("turns", Turns is int n ? n : null, Math.Min(fit, ring ? 7 : 6), "as many as fit", DimensionUnit.Count);
        if (turnCount > fit)
        {
            throw new ArgumentException($"{Family}: {turnCount} turns of {d} wire do not fit the core's {(ring ? "hole" : "holes")}; at most {fit} do.");
        }

        double au = (lc / 2) + gap;                             // the turns' runs across the core's ends
        PlanarPath Loop(Workplane plane, double inner, double outer, double sign)
        {
            // A rounded rectangle from the middle of its inner run: out along +u to the end, across
            // to the outer run, back along it, and home. Its corners are round the core's edges.
            double side = Math.Abs(outer - inner) - (2 * gap);
            Angle q = Angle.Deg(90 * sign);
            return PlanarPath.Begin(plane, new Vec2(0, inner), Vec2.UnitX)
                .Line(au - gap).Arc(gap, q).Line(side).Arc(gap, q).Line((2 * au) - (2 * gap)).Arc(gap, q).Line(side).Arc(gap, q).Line(au - gap);
        }

        double ringTurnTop = 0;
        if (ring)
        {
            for (int k = 0; k < turnCount; k++)
            {
                double w = turnCount == 1 ? 0 : -ringSpan + (2 * ringSpan * k / (turnCount - 1));
                double holeTop = zc + (holeH / 2) - holeEnd + Math.Sqrt((holeEnd * holeEnd) - Math.Pow(Math.Max(0, Math.Abs(w) - holeFlat), 2));
                double inner = holeTop - gap, outer = OuterTopAt(w) + gap;
                ringTurnTop = Math.Max(ringTurnTop, outer + (d / 2));
                var plane = new Workplane(new Frame(new Vec3(0, w, 0), Vec3.UnitX, Vec3.UnitZ, -Vec3.UnitY));
                turns.Add(Place(Feature.Sweep(Profile.Circle(d / 2), Loop(plane, inner, outer, 1), "turn")));
            }
        }
        else
        {
            foreach (double hole in (double[])[-1, 1])
            {
                double wh = hole * spacing / 2;
                for (int k = 0; k < turnCount; k++)
                {
                    double dz = (k - ((turnCount - 1) / 2.0)) * turnPitch;
                    double inner = wh + (hole * Math.Sqrt((holeReach * holeReach) - (dz * dz)));
                    double outer = hole * (HalfWidthAt(zc + dz) + gap);
                    turns.Add(Place(Feature.Sweep(Profile.Circle(d / 2), Loop(Workplane.XY.Offset(zc + dz), inner, outer, hole), "turn")));
                }
            }
        }

        // The top: the hat, else the core (or the turns over a ring).
        double top = turnCount > 0 && ring ? ringTurnTop : coreTop;
        if (Math.Abs(top + hat - a) > 1e-6)
        {
            throw new InvalidOperationException($"{Family}: the core's top ({top + hat}) misses A ({a}).");
        }

        // The base and its glue.
        Solid baseBody = Primitives.Box(new Vec3(-e1 / 2, -len / 2, baseBottom), new Vec3(e1 / 2, len / 2, baseTop), "base");
        if (style == RfTerminalStyle.Castellated)
        {
            foreach ((double sign, double y, string _) in places)
            {
                baseBody = baseBody.Subtract(Feature.Extrude(Profile.Circle(castR, new Vec2(sign * e1 / 2, y)), Workplane.XY.Offset(baseBottom - 0.1), t + 0.2, new ExtrudeOptions(Name: "castellation")));
            }
        }

        double spread = ctx.Use("glue spread", GlueSpread, Math.Max(0, Math.Min(0.12, Math.Min(landInner - reachX, (len / 2) - reachY) - 0.02)), "a little past the core, clear of the lands");
        double coreX = along ? wc / 2 : lc / 2, coreY = along ? lc / 2 : wc / 2;
        if (!(spread >= 0) || !(coreX + spread <= landInner + 1e-9) || !(coreY + spread <= (len / 2) + 1e-9))
        {
            throw new ArgumentException($"{Family}: glue spreading {spread} past the core would reach the lands or the base's ends.");
        }

        Pin1Mark mark = Pin1 ?? Pin1Mark.None;
        (double Sign, double Y, string Name) pin1 = places.FirstOrDefault(p => p.Name == "1", places[0]);
        Appearance baseColour = BaseColour ?? ctx.Palette.PlasticBase;
        if (mark == Pin1Mark.None && Pin1Surface != RfPin1Surface.TopHatOrCore)
        {
            throw new ArgumentException($"{Family}: a pin-1 surface is given, but no mark (set Pin1).");
        }

        if (mark != Pin1Mark.None && Pin1Surface != RfPin1Surface.TopHatOrCore)
        {
            // On the base: clear of what covers it there, and as far in from its edges as from
            // those. On the top, the top lands and the glue (or the core); underneath, the lands
            // under the base (a gull-wing base has none).
            bool under = Pin1Surface == RfPin1Surface.BaseUnderside;
            double dia = ctx.Use("pin-1 mark diameter", Pin1Diameter, Math.Min(0.3, 0.5 * b), "half the terminal width, at most 0.3");
            double margin = 0.1 * dia, keep = (dia / 2) + margin;
            var covered = new List<(double X0, double Y0, double X1, double Y1)>();
            double landIn = under ? (style == RfTerminalStyle.GullWing ? double.NaN : (e1 / 2) - l) : landInner;
            if (!double.IsNaN(landIn))
            {
                foreach ((double sign, double y, _) in places)
                {
                    covered.Add(sign > 0 ? (landIn, y - (b / 2), e1 / 2, y + (b / 2)) : (-e1 / 2, y - (b / 2), -landIn, y + (b / 2)));
                }
            }

            if (!under)
            {
                double gx = coreX + (glue > 0 ? spread : 0), gy = coreY + (glue > 0 ? spread : 0);
                covered.Add((-gx, -gy, gx, gy));
            }

            double fx = (e1 / 2) - keep, fy = (len / 2) - keep;
            bool Clear(Vec2 p) => covered.All(r =>
            {
                double dx = Math.Max(0, Math.Max(r.X0 - p.X, p.X - r.X1)), dy = Math.Max(0, Math.Max(r.Y0 - p.Y, p.Y - r.Y1));
                return (dx * dx) + (dy * dy) >= (keep * keep) - 1e-12;
            });

            Vec2 at;
            string where = under ? "the base's underside" : "the base's top";
            if (Pin1At is Vec2 given)
            {
                at = Shapes.Pin1Centre(Family, mark, given, new Vec2(-fx, -fy), new Vec2(fx, fy));
                if (!Clear(at))
                {
                    throw new ArgumentException(string.Create(CultureInfo.InvariantCulture,
                        $"{Family}: the pin-1 mark at ({at.X}, {at.Y}) on {where} must keep {margin:0.###} clear of the {(under ? "lands" : "lands and the glue")}."));
                }
            }
            else
            {
                // The clear place nearest the inner end of pin 1's land, on a fine grid.
                var target = new Vec2(pin1.Sign * (double.IsNaN(landIn) ? e1 / 2 : landIn), pin1.Y);
                double step = dia / 8;
                Vec2? best = null;
                double bestD = double.MaxValue;
                for (double x = -fx; x <= fx + 1e-9; x += step)
                {
                    for (double y = -fy; y <= fy + 1e-9; y += step)
                    {
                        var p = new Vec2(x, y);
                        double dd = ((p.X - target.X) * (p.X - target.X)) + ((p.Y - target.Y) * (p.Y - target.Y));
                        if (dd < bestD - 1e-12 && Clear(p))
                        {
                            (best, bestD) = (p, dd);
                        }
                    }
                }

                at = best ?? throw new ArgumentException($"{Family}: there is no room for a pin-1 mark {dia} across on {where}; make it smaller, or place it with Pin1At.");
            }

            // Dark on a light base, light on a dark one.
            double luminance = (0.2126 * baseColour.Red) + (0.7152 * baseColour.Green) + (0.0722 * baseColour.Blue);
            Appearance ink = luminance > 0.5 ? ctx.Palette.LidMarking : ctx.Palette.Marking;
            double depth = Math.Min(0.05, 0.2 * t);
            if (under)
            {
                // The underside faces down: mark it on a workplane whose normal points down, out of the base.
                var plane = new Workplane(new Frame(new Vec3(at.X, at.Y, baseBottom), new Vec3(1, 0, 0), new Vec3(0, -1, 0), new Vec3(0, 0, -1)));
                Solid Dot(Solid s) => s.Imprint(Profile.Circle(dia / 2), plane, "pin1dot").Paint(Faces.Of("pin1dot").Role(FaceRole.Imprint), ink);
                baseBody = mark switch
                {
                    Pin1Mark.Dimple => ctx.Cosmetic("pin-1 dimple", baseBody, s => s.Dimple(plane, dia, depth, "pin1").Paint(Faces.Of("pin1"), ink), Dot),
                    Pin1Mark.Dot => ctx.Cosmetic("pin-1 dot", baseBody, Dot),
                    Pin1Mark.Square => ctx.Cosmetic("pin-1 square", baseBody,
                        s => s.Imprint(Profile.Rect(dia, dia), plane, "pin1square").Paint(Faces.Of("pin1square").Role(FaceRole.Imprint), ink)),
                    _ => throw new ArgumentException($"{Family}: a pin-1 band is not drawn on this part; mark it with a dot, dimple or square."),
                };
            }
            else
            {
                baseBody = Shapes.MarkPin1(ctx, baseBody, mark, baseTop, at, dia, depth, ink);
            }
        }

        var partName = Name ?? string.Create(CultureInfo.InvariantCulture, $"{Family}-{Math.Round(e * 100):0}X{Math.Round(len * 100):0}X{Math.Round(a * 100):0}");
        Part part = new Part(partName).Add("base", baseBody, baseColour);
        if (glue > 0)
        {
            double beadRound = Math.Min(spread + Math.Min(ro, 0.1), 0.99 * Math.Min(coreX, coreY) + spread);
            Profile bead = beadRound > 1e-6
                ? Profile.RoundedRect((2 * coreX) + (2 * spread), (2 * coreY) + (2 * spread), beadRound)
                : Profile.Rect(2 * coreX, 2 * coreY);
            part = part.Add("glue", Feature.Extrude(bead, Workplane.XY.Offset(baseTop), glue, new ExtrudeOptions(Name: "glue")), GlueColour ?? ctx.Palette.CoreAdhesive);
        }
        else if (GlueColour is not null || GlueSpread is not null)
        {
            throw new ArgumentException($"{Family}: a glue colour or spread is given, but no glue.");
        }

        // Pin 1's mark goes on the top hat, else on the core's top, unless it is on the base.
        double hatX = 0, hatY = 0;
        Solid? hatBody = null;
        if (hat > 0)
        {
            hatX = ctx.Use("top hat length", TopHatLength, Math.Min(e1, (2 * reachX) + 0.2), "over the core and its turns");
            hatY = ctx.Use("top hat width", TopHatWidth, Math.Min(len, (2 * reachY) + 0.2), "over the core and its turns");
            if (!(hatX > 0) || !(hatY > 0) || !(hatX <= e + 1e-9) || !(hatY <= len + 1e-9))
            {
                throw new ArgumentException($"{Family}: the top hat ({hatX} × {hatY}) must lie within the body ({e} × {len}).");
            }

            hatBody = Feature.Extrude(Profile.RoundedRect(hatX, hatY, Math.Min(0.15, 0.2 * Math.Min(hatX, hatY))), Workplane.XY.Offset(a - hat), hat, new ExtrudeOptions(Name: "top hat"));
        }
        else if (TopHatLength is not null || TopHatWidth is not null || TopHatColour is not null)
        {
            throw new ArgumentException($"{Family}: a top hat size or colour is given, but no TopHatThickness.");
        }

        if (mark != Pin1Mark.None && Pin1Surface == RfPin1Surface.TopHatOrCore)
        {
            // The region the mark's centre may take on the top, in world X and Y.
            double side = hatBody is not null ? Math.Min(hatX, hatY) : Math.Min(along ? wc - (2 * ro) : lc, along ? lc : wc - (2 * ro));
            double dia = ctx.Use("pin-1 mark diameter", Pin1Diameter, Math.Min(0.5, 0.15 * side), "0.15 of the top");
            double inset = 0.6 * dia;
            double fx, fy;
            double wLow = 0;
            if (hatBody is not null)
            {
                (fx, fy) = ((hatX / 2) - inset, (hatY / 2) - inset);
            }
            else
            {
                double fu = (lc / 2) - inset, fw = (wc / 2) - ro - inset;
                if (ring && turnCount > 0)
                {
                    wLow = ringSpan + wrap + (dia / 2) + (0.1 * d);
                }

                (fx, fy) = along ? (fw, fu) : (fu, fw);
                if (!(fu > 0) || !(fw >= wLow))
                {
                    throw new ArgumentException($"{Family}: there is no room for a pin-1 mark {dia} across on the core's top beside its turns; give it a top hat, or no mark.");
                }
            }

            // By default in the corner over pin 1 (on a ring's top, that is beside its turns).
            Vec2 at = Pin1At is null
                ? new Vec2(pin1.Sign * fx, (pin1.Y >= 0 ? 1 : -1) * fy)
                : Shapes.Pin1Centre(Family, mark, Pin1At, new Vec2(-fx, -fy), new Vec2(fx, fy));
            if (hatBody is null && ring && turnCount > 0)
            {
                (double _, double atW) = Local(new Vec3(at.X, at.Y, 0));
                if (!(Math.Abs(atW) >= wLow - 1e-9))
                {
                    throw new ArgumentException($"{Family}: the pin-1 mark at ({at.X}, {at.Y}) would lie under the turns over the ring's top.");
                }
            }

            if (hatBody is not null)
            {
                hatBody = Shapes.MarkPin1(ctx, hatBody, mark, a, at, dia, 0.05);
            }
            else
            {
                core = Shapes.MarkPin1(ctx, core, mark, coreTop, at, dia, 0.05);
            }
        }
        else if (mark == Pin1Mark.None && (Pin1Diameter is not null || Pin1At is not null))
        {
            throw new ArgumentException($"{Family}: a pin-1 mark size or position is given, but no mark (set Pin1).");
        }

        part = part.Add("core", core, ctx.Palette.Ferrite);
        if (hatBody is not null)
        {
            part = part.Add("top hat", hatBody, TopHatColour ?? ctx.Palette.TopHat);
        }

        for (int k = 0; k < turns.Count; k++)
        {
            part = part.Add(string.Create(CultureInfo.InvariantCulture, $"turn {k + 1}"), turns[k], wireColours[k % wireColours.Count]);
        }

        // One wire from the core down to each wired terminal's land, ending in a solder joint. A
        // terminal's wire leaves the mouth on its side of the core (along the rows, the nearer
        // end), from the hole on its side (a binocular core). Along the rows, a land beside the
        // core rather than past its end takes its wire off the core's side instead: from the
        // lowest turn round a binocular core's wall, the outermost turn over a ring's top, or
        // (with no turns) out of the core's side.
        var wired = places.Where(p => !unwired.Contains(p.Name)).Select(p => (p.Name, Land: new Vec3(p.Sign * landMid, p.Y, landTop + (d / 2)))).ToList();
        var starts = new Dictionary<string, (Vec3 Start, Vec3 Out, double Straight)>();
        bool Beside((string Name, Vec3 Land) p) => along && Math.Abs(Local(p.Land).U) < (lc / 2) + wrap - 1e-9;
        foreach ((string name, Vec3 land) in wired.Where(Beside))
        {
            (double lu, double lw) = Local(land);
            double side = lw >= 0 ? 1 : -1, u = Math.Clamp(lu, -(lc / 2) + (1.5 * d), (lc / 2) - (1.5 * d)), z, w;
            if (!ring && turnCount > 0)
            {
                z = zc - ((turnCount - 1) / 2.0 * turnPitch);
                w = side * (HalfWidthAt(z) + gap);
            }
            else if (ring && turnCount > 0)
            {
                // Off the outermost turn over the ring's top, on the land's side.
                w = turnCount == 1 ? 0 : side * ringSpan;
                z = OuterTopAt(w) + gap;
            }
            else
            {
                z = zc;
                w = side * (HalfWidthAt(z) - (0.5 * d));
            }

            Vec3 sideways = World(0, side, 0);
            double reach = (sideways.Dot(land) - sideways.Dot(World(u, w, z))) - (0.6 * d);
            starts[name] = (World(u, w, z), sideways, Math.Clamp(reach, 0, d));
        }

        var groups = wired.Where(p => !Beside(p)).GroupBy(p =>
        {
            (double u, double w) = Local(p.Land);
            return (Mouth: u >= -1e-9 ? 1 : -1, Hole: ring ? 0 : (w >= -1e-9 ? 1 : -1));
        });
        foreach (var g in groups)
        {
            var members = g.OrderBy(p => Local(p.Land).W).ToList();
            int m = members.Count;
            for (int i = 0; i < m; i++)
            {
                double u = g.Key.Mouth * ((lc / 2) - (0.5 * d)), w, z;
                if (ring)
                {
                    // Spread across the hole, under the turns, in the order of their lands.
                    double span = Math.Max(0, holeFlat + (0.5 * holeEnd) - (0.6 * d));
                    w = m == 1 ? Math.Clamp(Local(members[i].Land).W, -span, span) : -span + (2 * span * i / (m - 1));
                    double holeTop = zc + (holeH / 2) - holeEnd + Math.Sqrt((holeEnd * holeEnd) - Math.Pow(Math.Max(0, Math.Abs(w) - holeFlat), 2));
                    z = holeTop - (turnCount > 0 ? 1.9 * d : 0.6 * d);
                    if (!(z - (0.6 * d) > (2 * zc) - holeTop))
                    {
                        throw new ArgumentException($"{Family}: the ring's hole is too low for the wires under its turns.");
                    }
                }
                else
                {
                    // Up the hole's side nearer the web, clear of the turns round its far side.
                    double wh = g.Key.Hole * spacing / 2, dz = (i - ((m - 1) / 2.0)) * turnPitch;
                    w = wh - (g.Key.Hole * 0.35 * rh);
                    z = zc + dz;
                    if (!(Math.Sqrt((0.35 * rh * 0.35 * rh) + (dz * dz)) <= holeReach))
                    {
                        throw new ArgumentException($"{Family}: {m} wires do not fit out of one hole {2 * rh} across.");
                    }
                }

                Vec3 outward = along ? new Vec3(0, g.Key.Mouth, 0) : new Vec3(g.Key.Mouth, 0, 0);
                starts[members[i].Name] = (World(u, w, z), outward, lead0 + (0.5 * d));
            }
        }

        var terminals = new List<TerminalSpec>();
        int wire = 0;
        foreach ((double sign, double y, string name) in places)
        {
            if (starts.TryGetValue(name, out var start))
            {
                Vec3 land = wired.First(p => p.Name == name).Land;
                part = part.Add($"wire {name}", Lead(start.Start, start.Out, land, d, start.Straight), wireColours[(turns.Count + wire++) % wireColours.Count]);
                double rb = Math.Min(1.3 * d, Math.Min((landTo - landFrom) / 2, b / 2));
                if (rb >= 0.8 * d)
                {
                    part = part.Add($"solder {name}", Joint(rb, 1.1 * d).Translated(new Vec3(land.X, land.Y, landTop)), ctx.Palette.Tin);
                }
            }

            part = part.Add($"pin{name}", TerminalAt(sign, y, rightTerminal), TerminalColour ?? (style == RfTerminalStyle.Castellated ? ctx.Palette.Gold : ctx.Palette.Tin));
            terminals.Add(new TerminalSpec(name, $"pin{name}"));
        }

        return new PackageBuild(part, Envelope.Centred(e, len, a), terminals);
    }

    /// <summary>
    /// A wire from <paramref name="start"/>, setting out along <paramref name="outward"/>, to
    /// <paramref name="end"/>, in the plane holding the three. It runs straight out, then bends
    /// through a quarter turn onto the land: if the land lies further out than down it runs
    /// straight further first (radius = the drop); else it bends sooner on a radius of what is
    /// left of the run out and drops straight. A land level with the mouth (a core along the rows)
    /// is reached by a tight bend of more than a quarter turn and a straight run to it,
    /// along the tangent from the land to the bend: with the bend's centre c = (s, r), the tangent
    /// point at turn θ satisfies (P − c) = t(cos θ, sin θ) + r(sin θ, −cos θ), so
    /// θ = atan2(Pᵥ − r, Pᵤ − s) + atan2(r, t) with t = √(|P − c|² − r²).
    /// </summary>
    private static Solid Lead(Vec3 start, Vec3 outward, Vec3 end, double d, double straight)
    {
        Vec3 q = end - start;
        double pu = q.Dot(outward);
        Vec3 across = q - (outward * pu);
        double pv = across.Length, minR = 0.6 * d;
        Profile section = Profile.Circle(d / 2);
        if (pv < minR)
        {
            // Nearly level: straight to the land.
            Vec3 dir = q / q.Length, side = (Math.Abs(dir.Z) < 0.9 ? Vec3.UnitZ : Vec3.UnitX).Cross(dir).Normalized();
            return Feature.Sweep(section, PlanarPath.Begin(new Workplane(new Frame(start, dir, side, dir.Cross(side))), Vec2.Zero, Vec2.UnitX).Line(q.Length), "wire");
        }

        Vec3 v = across / pv;
        var plane = new Workplane(new Frame(start, outward, v, outward.Cross(v)));
        PlanarPath path = PlanarPath.Begin(plane, Vec2.Zero, Vec2.UnitX);
        if (pu - straight >= pv)
        {
            path = path.Line(pu - pv).Arc(pv, Angle.Deg(90));
        }
        else if (pu - straight >= minR)
        {
            double r = pu - straight;
            path = (straight > 1e-9 ? path.Line(straight) : path).Arc(r, Angle.Deg(90)).Line(pv - r);
        }
        else
        {
            double r = Math.Max(1.5 * d, minR), qx = pu - straight, qy = pv - r;
            double t = Math.Sqrt(Math.Max(0, (qx * qx) + (qy * qy) - (r * r)));
            double theta = Math.Atan2(qy, qx) + Math.Atan2(r, t);
            path = (straight > 1e-9 ? path.Line(straight) : path).Arc(r, Angle.Rad(theta));
            if (t > 1e-6)
            {
                path = path.Line(t);
            }
        }

        return Feature.Sweep(section, path, "wire");
    }

    /// <summary>
    /// A solder joint: a spherical cap <paramref name="radius"/> across its foot and
    /// <paramref name="height"/> high, its foot on the XY plane. The sphere's radius is
    /// ρ = (r² + h²) / 2h, its centre h − ρ above the foot.
    /// </summary>
    private static Solid Joint(double radius, double height)
    {
        double rho = ((radius * radius) + (height * height)) / (2 * height);
        Profile meridian = Profile.Begin(Vec2.Zero).LineTo(new Vec2(radius, 0), "foot").ArcTo(new Vec2(0, height), new Vec2(0, height - rho), name: "joint").Close("axis");
        return Feature.Revolve(meridian, Workplane.XZ, Vec2.Zero, Vec2.UnitY, name: "solder");
    }
}
