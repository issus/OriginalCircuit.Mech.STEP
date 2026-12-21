using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>How a ball grid array's body is built.</summary>
public enum BgaConstruction
{
    /// <summary>
    /// A laminate substrate under a moulded cap: sawn flush with the substrate (MAP-moulded FBGA,
    /// CABGA, CSP) or smaller than it and drafted (overmoulded PBGA).
    /// </summary>
    Moulded,

    /// <summary>Flip chip under a lid: a laminate substrate with a metal heat spreader on top (FCBGA).</summary>
    Lidded,

    /// <summary>Flip chip with the die exposed: a laminate substrate with the bare silicon die on top (FCBGA).</summary>
    BareDie,

    /// <summary>A wafer-level chip-scale package (WLCSP): the balls sit on the die itself, which may carry a backside coating.</summary>
    WaferLevel,
}

/// <summary>The shape of a ball grid array's terminals.</summary>
public enum BgaTerminalShape
{
    /// <summary>Solder balls: spheres of diameter b, truncated at their pads.</summary>
    Ball,

    /// <summary>
    /// Copper pillars (bumps) on wafer-level and flip-chip parts: square prisms b on a side, their
    /// corners rounded by <see cref="Bga.PillarCornerRadius"/>, standing A1 from the seating plane
    /// to the body's underside.
    /// </summary>
    Pillar,
}

/// <summary>One ball of a ball grid array placed explicitly.</summary>
/// <param name="Name">The terminal name.</param>
/// <param name="X">The ball centre's X.</param>
/// <param name="Y">The ball centre's Y.</param>
public sealed record BgaBall(string Name, double X, double Y);

/// <summary>
/// Ball grid arrays: solder balls on the underside of a laminate substrate under a moulded cap,
/// a metal lid or a bare flip-chip die, or on a wafer-level die itself (see
/// <see cref="BgaConstruction"/>). The balls are a grid named the JEDEC way (<see cref="Rows"/> ×
/// <see cref="Columns"/>, A1 at the top left), thinned by rings, a stagger and omitted balls or
/// blocks, or an explicit list (<see cref="Balls"/>).
/// </summary>
/// <remarks>
/// <para>
/// Symbols follow the JEDEC drawings: D (body length) and D1 (the ball matrix's span between
/// outer ball centres) run along Y, E and E1 along X. A is the seated height, A1 the ball height
/// (seating plane to the body's underside), A2 the body's thickness, and b the ball diameter at
/// its widest.
/// </para>
/// <para>
/// Each ball is a sphere of diameter b resting on the seating plane, truncated where it meets its
/// pad on the body's underside at A1. A ball touches the plane at a point, so its terminal's seating
/// contact is its outline in plan: the circle a footprint's land must cover.
/// </para>
/// </remarks>
public sealed record Bga : PackageTemplate
{
    /// <summary>
    /// The family name ("FBGA", "PBGA", "CSP", …). Default: from the construction, and for a
    /// moulded body from its JESD30 profile and pitch: "VFBGA" for A ≤ 1.00 at a pitch under 1.00,
    /// "LBGA" for A ≤ 1.70 at 1.00 or more, and so on; "FCBGA" for flip chip; "WLCSP" at wafer level.
    /// </summary>
    public string? Kind { get; init; }

    /// <inheritdoc/>
    public override string Family => Kind ?? Construction switch
    {
        BgaConstruction.WaferLevel => "WLCSP",
        BgaConstruction.Lidded or BgaConstruction.BareDie => "FCBGA",
        _ => ProfileCode(A.Max ?? A.Nominal) + (Pitch.Nominal is > 0 and < 1.0 ? "F" : "") + "BGA",
    };

    /// <summary>How the body is built (default <see cref="BgaConstruction.Moulded"/>).</summary>
    public BgaConstruction Construction { get; init; } = BgaConstruction.Moulded;

    /// <summary>D: the body length along Y.</summary>
    public Dim D { get; init; }

    /// <summary>E: the body width along X.</summary>
    public Dim E { get; init; }

    /// <summary>A: the seated height, from the seating plane to the top of the body.</summary>
    public Dim A { get; init; }

    /// <summary>A1: the ball height, from the seating plane to the body's underside.</summary>
    public Dim A1 { get; init; }

    /// <summary>A2: the body's thickness (default A − A1). A1 + A2 may fall short of A, but not exceed it.</summary>
    public Dim? A2 { get; init; }

    /// <summary>b: the ball diameter, at its widest; for pillars, the pillar's side.</summary>
    public Dim BallDiameter { get; init; }

    /// <summary>The terminals' shape: solder balls (the default) or copper pillars.</summary>
    public BgaTerminalShape TerminalShape { get; init; }

    /// <summary>Pillars: the radius rounding their corners in plan (default 0.15 b; 0 for square).</summary>
    public Dim? PillarCornerRadius { get; init; }

    /// <summary>
    /// Pillars: the height of a solder cap under each pillar, between it and the board (default
    /// none: the pillar stands on the board). The pillar then rises from the cap to A1.
    /// </summary>
    public Dim? PillarCapHeight { get; init; }

    /// <summary>Pillars: the solder cap's diameter (default the pillar's side, b). With <see cref="PillarCapHeight"/>.</summary>
    public Dim? PillarCapDiameter { get; init; }

    /// <summary>e: the ball pitch, between columns (and between rows, unless <see cref="RowPitch"/> is given).</summary>
    public Dim Pitch { get; init; }

    /// <summary>The pitch between rows, along Y, where it differs from <see cref="Pitch"/>.</summary>
    public Dim? RowPitch { get; init; }

    /// <summary>Grid rows (lettered from the top, A, B, … skipping I, O, Q, S, X, Z; after Y come AA, AB, …).</summary>
    public int Rows { get; init; }

    /// <summary>Grid columns (numbered from the left).</summary>
    public int Columns { get; init; }

    /// <summary>D1: the span between the outer rows' centres, checked against (Rows − 1) × the row pitch.</summary>
    public Dim? D1 { get; init; }

    /// <summary>E1: the span between the outer columns' centres, checked against (Columns − 1) × the pitch.</summary>
    public Dim? E1 { get; init; }

    /// <summary>
    /// The distance from the body's −X edge to column 1's centre (ST's F), where the grid is off
    /// the body's centre (default centred). The body stays centred on the origin; the balls move.
    /// </summary>
    public Dim? FirstColumnOffset { get; init; }

    /// <summary>
    /// The distance from the body's +Y edge to row A's centre (ST's G), where the grid is off the
    /// body's centre (default centred). The body stays centred on the origin; the balls move.
    /// </summary>
    public Dim? FirstRowOffset { get; init; }

    /// <summary>How many outer rings of the grid are populated (default all).</summary>
    public int? Rings { get; init; }

    /// <summary>
    /// Whether only alternate places are populated, chequerboard fashion, A1 included (default
    /// false). For a staggered array, give the grid at the stagger's half pitch.
    /// </summary>
    public bool Staggered { get; init; }

    /// <summary>
    /// Balls put back after <see cref="Rings"/> and <see cref="Staggered"/> have taken theirs out:
    /// names ("H8") or blocks of the grid between two corners ("H8:N14"), for a central thermal array.
    /// </summary>
    public IReadOnlyList<string>? Populate { get; init; }

    /// <summary>Balls left out: names ("A1") or blocks between two corners ("A4:T6"). Applied last.</summary>
    public IReadOnlyList<string>? Omit { get; init; }

    /// <summary>Every ball, placed explicitly; overrides the grid.</summary>
    public IReadOnlyList<BgaBall>? Balls { get; init; }

    /// <summary>The laminate substrate's thickness (default proportional to A2). Not for wafer-level packages.</summary>
    public Dim? SubstrateThickness { get; init; }

    /// <summary>
    /// The size along Y of the cap, lid or die on the substrate, at its foot (default: a moulded cap
    /// fills the substrate, as when sawn; a lid stops short of its edge; a die is about 40 % of it).
    /// </summary>
    public Dim? CapD { get; init; }

    /// <summary>The size along X of the cap, lid or die on the substrate, at its foot.</summary>
    public Dim? CapE { get; init; }

    /// <summary>The draft of the cap's sides, in degrees (default 10 for a moulded cap smaller than the substrate, else none).</summary>
    public Dim? CapDraft { get; init; }

    /// <summary>The radius of the cap's or lid's corners in plan (default: 0 for a moulded cap, proportional for a lid; a die's are square).</summary>
    public Dim? CapCornerRadius { get; init; }

    /// <summary>The radius rounding the top edge of the cap or lid (default proportional for an overmoulded cap or a lid; none for a sawn cap or a die).</summary>
    public Dim? CapTopRound { get; init; }

    /// <summary>The thickness of a wafer-level die's backside coating (default none).</summary>
    public Dim? CoatingThickness { get; init; }

    /// <summary>
    /// The width of a strip of encapsulant under the substrate (default none), as on window
    /// (board-on-chip) BGAs, where it covers the bond wires through the substrate's slot. It runs
    /// along Y, centred on <see cref="UndersideStripX"/>, between the balls.
    /// </summary>
    public Dim? UndersideStripWidth { get; init; }

    /// <summary>How far the underside strip stands proud of the substrate's underside (default min(0.1, A1 / 3)); less than A1.</summary>
    public Dim? UndersideStripHeight { get; init; }

    /// <summary>The underside strip's length along Y (default the ball field's length less one pitch, within D less 2 × 0.3).</summary>
    public Dim? UndersideStripLength { get; init; }

    /// <summary>The underside strip's centre in X (default 0, the body's centre line).</summary>
    public Dim? UndersideStripX { get; init; }

    /// <summary>
    /// A lid with a stepped flange (<see cref="BgaConstruction.Lidded"/> only): the flange's
    /// thickness above the substrate (default none: a plain plate). The flange covers
    /// <see cref="CapD"/> × <see cref="CapE"/>; the lid's top stands on it, <see cref="LidTopD"/> × <see cref="LidTopE"/>.
    /// </summary>
    public Dim? LidFlangeThickness { get; init; }

    /// <summary>The raised top of a flanged lid along Y (default the lid less max(1.0, 10 % of its smaller side) each side).</summary>
    public Dim? LidTopD { get; init; }

    /// <summary>The raised top of a flanged lid along X (default as <see cref="LidTopD"/>).</summary>
    public Dim? LidTopE { get; init; }

    /// <summary>The chamfer on the body's A1 corner in plan, the index seen from above and below (default none).</summary>
    public Dim? CornerChamfer { get; init; }

    /// <summary>How the A1 corner is marked on the top (default a laser dot; none on a bare die).</summary>
    public Pin1Mark? Pin1 { get; init; }

    /// <summary>The diameter of the A1 mark.</summary>
    public Dim? Pin1Diameter { get; init; }

    /// <summary>
    /// The centre of a dot, dimple or square A1 mark on the top, from the body's centre in the top
    /// view (default near the A1 corner). It must keep as far in from the top's edges as the
    /// corner mark does, and clear an index chamfer.
    /// </summary>
    public Vec2? Pin1At { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        string kind = Family;
        bool wafer = Construction == BgaConstruction.WaferLevel;
        double d = ctx.Positive("D", D), e = ctx.Positive("E", E), a = ctx.Positive("A", A);
        double a1 = ctx.Positive("A1", A1), b = ctx.Positive("b", BallDiameter);
        double a2 = A2 is Dim givenA2 ? ctx.Positive("A2", givenA2) : ctx.Derive("A2", a - a1, "A − A1");
        double hx = e / 2, hy = d / 2, top = a1 + a2;
        bool pillar = TerminalShape == BgaTerminalShape.Pillar;
        if (!pillar && (PillarCornerRadius is not null || PillarCapHeight is not null || PillarCapDiameter is not null))
        {
            throw new ArgumentException($"{kind}: a pillar corner radius or solder cap is given, but the terminals are balls.");
        }

        if (PillarCapDiameter is not null && PillarCapHeight is null)
        {
            throw new ArgumentException($"{kind}: a solder cap diameter is given without its height.");
        }

        if (!pillar && !(a1 < b))
        {
            throw new ArgumentException($"{kind}: the ball height A1 ({a1}) must be less than the ball diameter b ({b}), or the ball does not reach the body.");
        }

        if (!(a2 > 0) || top > a + 1e-9)
        {
            throw new ArgumentException($"{kind}: the ball height A1 ({a1}) and body thickness A2 ({a2}) must fit under the height A ({a}).");
        }

        double chamfer = CornerChamfer is Dim givenChamfer ? ctx.Positive("corner chamfer", givenChamfer) : 0;
        if (!(chamfer < Math.Min(d, e) / 2))
        {
            throw new ArgumentException($"{kind}: the A1 corner chamfer ({chamfer}) must be less than half the body's smaller side.");
        }

        // The balls: spheres of diameter b on the seating plane, cut by their pads at A1. Pillars:
        // rounded squares b on a side, from the seating plane up to the body at A1.
        if (Balls is { Count: > 0 } && (FirstColumnOffset is not null || FirstRowOffset is not null))
        {
            throw new ArgumentException($"{kind}: the grid's offsets do not apply to balls placed one by one.");
        }

        List<(string Name, double X, double Y)> layout = Balls is { Count: > 0 } given ? [.. given.Select(x => (x.Name, x.X, x.Y))] : Grid(ctx, kind, hx, hy);
        Solid ball;
        Solid? cap = null;
        double planR = b / 2, capHeight = 0;
        if (pillar)
        {
            double rc = ctx.Use("pillar corner radius", PillarCornerRadius, 0.15 * b, "lightly rounded pillar");
            if (rc < 0 || !(rc <= b / 2))
            {
                throw new ArgumentException($"{kind}: the pillars' corner radius ({rc}) must be between 0 and half their side ({b / 2}).");
            }

            Profile square = rc > 0 ? Profile.RoundedRect(b, b, rc) : Profile.Rect(b, b);
            if (PillarCapHeight is Dim givenCap)
            {
                // A solder cap under each pillar: a cylinder from the board up to the pillar's foot.
                capHeight = ctx.Positive("pillar cap height", givenCap);
                double capD = ctx.Positive("pillar cap diameter", PillarCapDiameter ?? Dim.Derived(b, "the pillar's side"));
                if (!(capHeight < a1))
                {
                    throw new ArgumentException($"{kind}: the solder cap ({capHeight}) must be lower than the ball height A1 ({a1}), leaving some pillar.");
                }

                cap = Feature.Extrude(Profile.Circle(capD / 2), Workplane.XY, capHeight, new ExtrudeOptions(Name: "cap"));
                if (capD > b)
                {
                    CheckLayout(kind, layout, capD / 2, hx, hy, chamfer, e, d, square: false);
                }
            }

            ball = Feature.Extrude(square, Workplane.XY.Offset(capHeight), a1 - capHeight, new ExtrudeOptions(Name: "pillar"));
            CheckLayout(kind, layout, planR, hx, hy, chamfer, e, d, square: true);
        }
        else
        {
            double r = b / 2, padR = Math.Sqrt((r * r) - ((a1 - r) * (a1 - r)));
            planR = a1 >= r ? r : padR;
            CheckLayout(kind, layout, planR, hx, hy, chamfer, e, d, square: false);
            Profile meridian = Profile.Begin(Vec2.Zero).ArcTo(new Vec2(padR, a1), new Vec2(0, r), name: "ball").LineTo(new Vec2(0, a1), "pad").Close("axis");
            ball = Feature.Revolve(meridian, Workplane.XZ, Vec2.Zero, Vec2.UnitY, name: "ball");
        }

        // The body: the substrate (or the die itself, at wafer level), then what sits on it.
        Profile plan = chamfer > 0 ? Profile.ChamferedRect(e, d, new CornerSpec(TopLeft: EdgeTreatment.Chamfer(chamfer))) : Profile.Rect(e, d);
        var bodies = new List<(string Name, Solid Solid, Appearance Colour)>();
        (Solid Solid, double Top, double HalfX, double HalfY, Appearance Mark)? marked;
        if (wafer)
        {
            if (SubstrateThickness is not null || CapD is not null || CapE is not null || CapDraft is not null || CapCornerRadius is not null || CapTopRound is not null)
            {
                throw new ArgumentException($"{kind}: a wafer-level package is its die, with no substrate or cap: give its size as D and E.");
            }

            double coat = CoatingThickness is Dim c ? ctx.Positive("coating thickness", c) : 0;
            if (!(coat < a2))
            {
                throw new ArgumentException($"{kind}: the backside coating ({coat}) must be thinner than the body (A2 {a2}).");
            }

            Solid die = Feature.Extrude(plan, Workplane.XY.Offset(a1), a2 - coat, new ExtrudeOptions(Name: "die"));
            bodies.Add(("die", die, ctx.Palette.Silicon));
            if (coat > 0)
            {
                bodies.Add(("coating", Feature.Extrude(plan, Workplane.XY.Offset(top - coat), coat, new ExtrudeOptions(Name: "coating")), ctx.Palette.Epoxy));
            }

            marked = (bodies[^1].Solid, top, hx, hy, ctx.Palette.Marking);
        }
        else
        {
            if (CoatingThickness is not null)
            {
                throw new ArgumentException($"{kind}: only a wafer-level die takes a backside coating.");
            }

            marked = OnSubstrate(ctx, kind, plan, a1, a2, top, d, e, chamfer, bodies);
        }

        // The window BGA's encapsulant strip under the substrate, between the balls.
        if (UndersideStripWidth is Dim stripWidth)
        {
            if (wafer)
            {
                throw new ArgumentException($"{kind}: a wafer-level die has no substrate to carry an underside strip.");
            }

            double sw = ctx.Positive("underside strip width", stripWidth);
            double sh = ctx.Use("underside strip height", UndersideStripHeight, Math.Round(Math.Min(0.1, a1 / 3) * 1000) / 1000, "a thin encapsulant bead");
            double sx = UndersideStripX is Dim gx ? ctx.Use("underside strip X", gx) : 0;
            double fieldY = layout.Max(p => p.Y) - layout.Min(p => p.Y);
            double pitchY = RowPitch is Dim rp ? rp.At(ctx.Options.Variant) : Pitch.At(ctx.Options.Variant);
            double sl = UndersideStripLength is Dim gl ? ctx.Positive("underside strip length", gl)
                : ctx.Use("underside strip length", null, Math.Round(Math.Clamp(fieldY - pitchY, Math.Min(sw, d - 0.6), d - 0.6) * 100) / 100, "the ball field's length less one pitch");
            double sr = Math.Min(0.2, Math.Min(sw, sl) / 4);
            if (!(sh > 0) || !(sh < a1) || !(sl <= d + 1e-9) || !(Math.Abs(sx) + (sw / 2) <= hx + 1e-9))
            {
                throw new ArgumentException($"{kind}: the underside strip ({sw} × {sl}, {sh} proud at x = {sx}) must be lower than A1 ({a1}) and lie under the body ({e} × {d}).");
            }

            // The strip must stand clear of every ball's outline in plan (with 0.02 to spare).
            foreach ((string ballName, double x, double y) in layout)
            {
                double dx = Math.Max(0, Math.Abs(x - sx) - (sw / 2)), dy = Math.Max(0, Math.Abs(y) - (sl / 2));
                if ((dx * dx) + (dy * dy) < (planR + 0.02) * (planR + 0.02))
                {
                    throw new ArgumentException($"{kind}: the underside strip ({sw} wide at x = {sx}) runs into ball {ballName}.");
                }
            }

            Profile strip = Profile.RoundedRect(sw, sl, sr, new Vec2(sx, 0));
            bodies.Add(("strip", Feature.Extrude(strip, Workplane.XY.Offset(a1 - sh), sh, new ExtrudeOptions(Name: "strip")), ctx.Palette.Epoxy));
        }
        else if (UndersideStripHeight is not null || UndersideStripLength is not null || UndersideStripX is not null)
        {
            throw new ArgumentException($"{kind}: an underside strip's height, length or position is given without its width.");
        }

        // The A1 mark, near the A1 corner of the top, clear of any index chamfer.
        Pin1Mark mark = Pin1 ?? (Construction == BgaConstruction.BareDie ? Pin1Mark.None : Pin1Mark.Dot);
        if (mark != Pin1Mark.None && marked is (Solid surface, double z, double mx, double my, Appearance colour))
        {
            double small = 2 * Math.Min(mx, my);
            double dia = ctx.Use("pin-1 mark diameter", Pin1Diameter, Math.Min(1.0, 0.1 * small), "proportional to the top");
            double margin = Math.Min(0.5, 0.08 * small), edge = (dia / 2) + margin, clear = chamfer + (Math.Sqrt(2) * edge);
            double inset = Math.Max(edge, clear / 2);
            if (!(inset + (dia / 2) < Math.Min(mx, my)))
            {
                throw new ArgumentException($"{kind}: an A1 mark {dia} across does not fit on the top.");
            }

            // A placed mark keeps the corner mark's margin from the top's edges, and from the
            // index chamfer across the A1 corner: (x + mx) + (my − y) is √2 × its distance from
            // the corner's diagonal, which must reach the chamfer's plus the margin.
            Vec2 at = Pin1At is null ? new Vec2(-mx + inset, my - inset) : Shapes.Pin1Centre(kind, mark, Pin1At, new Vec2(-mx + edge, -my + edge), new Vec2(mx - edge, my - edge));
            if (chamfer > 0 && !((at.X + mx) + (my - at.Y) >= clear - 1e-9))
            {
                throw new ArgumentException(string.Create(CultureInfo.InvariantCulture,
                    $"{kind}: the A1 mark at ({at.X}, {at.Y}) runs into the {chamfer} index chamfer, or comes nearer it than {margin:0.###}."));
            }

            int i = bodies.FindIndex(x => ReferenceEquals(x.Solid, surface));
            bodies[i] = bodies[i] with { Solid = Shapes.MarkPin1(ctx, surface, mark, z, at, dia, Math.Min(0.05, 0.1 * (z - a1)), colour) };
        }
        else if (Pin1At is not null)
        {
            _ = Shapes.Pin1Centre(kind, mark == Pin1Mark.None ? mark : Pin1Mark.None, Pin1At, default, default);
        }

        string name = Name ?? string.Create(CultureInfo.InvariantCulture, $"{kind}-{layout.Count}");
        var part = new Part(name);
        foreach ((string bodyName, Solid solid, Appearance appearance) in bodies)
        {
            part = part.Add(bodyName, solid, appearance);
        }

        var terminals = new List<TerminalSpec>();
        string what = pillar ? "pillar" : "ball";
        foreach ((string ballName, double x, double y) in layout)
        {
            // A pillar's contact is its own underside on the plane (or its cap's); a ball's, its outline in plan.
            part = part.Add($"{what} {ballName}", ball.Translated(new Vec3(x, y, 0)), pillar ? ctx.Palette.Copper : ctx.Palette.Tin);
            if (cap is not null)
            {
                part = part.Add($"cap {ballName}", cap.Translated(new Vec3(x, y, 0)), ctx.Palette.Tin);
            }

            terminals.Add(new TerminalSpec(ballName, cap is null ? $"{what} {ballName}" : $"cap {ballName}", Contact: pillar ? null : Circle(x, y, planR)));
        }

        return new PackageBuild(part, new Envelope(new Box3(new Vec3(-hx, -hy, 0), new Vec3(hx, hy, a))), terminals);
    }

    /// <summary>
    /// The substrate and the cap, lid or die on it, added to <paramref name="bodies"/>; returns the
    /// body to mark, its top height, the half-size of its top face and the mark's colour.
    /// </summary>
    private (Solid, double, double, double, Appearance) OnSubstrate(BuildContext ctx, string kind, Profile plan, double a1, double a2, double top,
        double d, double e, double chamfer, List<(string, Solid, Appearance)> bodies)
    {
        double typical = Construction == BgaConstruction.Moulded ? Math.Clamp(0.35 * a2, 0.10, 0.56) : Math.Clamp(0.45 * a2, 0.30, 1.60);
        double st = ctx.Use("substrate thickness", SubstrateThickness, Math.Round(typical * 100) / 100, "typical laminate for the body thickness");
        double rise = a2 - st;
        if (!(rise > 0))
        {
            throw new ArgumentException($"{kind}: the substrate ({st}) leaves no room for the {TopName} under A1 + A2 ({top}).");
        }

        bodies.Add(("substrate", Feature.Extrude(plan, Workplane.XY.Offset(a1), st, new ExtrudeOptions(Name: "substrate")), ctx.Palette.Substrate));

        // The cap's, lid's or die's size at its foot.
        double small = Math.Min(d, e);
        (double defD, double defE, string note) = Construction switch
        {
            BgaConstruction.Moulded => (d, e, "the cap fills the substrate (sawn)"),
            BgaConstruction.Lidded => (d - (2 * Inset(small)), e - (2 * Inset(small)), "typical lid inset"),
            _ => (Math.Round(0.4 * d * 10) / 10, Math.Round(0.4 * e * 10) / 10, "typical die size"),
        };
        double cd = CapD is Dim gd ? ctx.Positive($"{TopName} D", gd)
            : Construction == BgaConstruction.Moulded ? ctx.Derive($"{TopName} D", defD, note) : ctx.Use($"{TopName} D", null, defD, note);
        double ce = CapE is Dim ge ? ctx.Positive($"{TopName} E", ge)
            : Construction == BgaConstruction.Moulded ? ctx.Derive($"{TopName} E", defE, note) : ctx.Use($"{TopName} E", null, defE, note);
        if (cd > d + 1e-9 || ce > e + 1e-9)
        {
            throw new ArgumentException($"{kind}: the {TopName} ({ce} × {cd}) is larger than the substrate ({e} × {d}).");
        }

        bool flush = Construction == BgaConstruction.Moulded && Math.Abs(cd - d) < 1e-9 && Math.Abs(ce - e) < 1e-9;
        bool inset = !flush && Construction == BgaConstruction.Moulded;
        double draft = CapDraft is Dim gDraft ? ctx.Use("cap draft", gDraft, DimensionUnit.Degree) : inset ? ctx.Use("cap draft", null, 10, "typical overmould draft", DimensionUnit.Degree) : 0;
        double corner = CapCornerRadius is Dim gr ? ctx.Use($"{TopName} corner radius", gr)
            : flush || Construction == BgaConstruction.BareDie ? 0
            : ctx.Use($"{TopName} corner radius", null, inset ? 0 : Math.Min(1.0, 0.05 * Math.Min(cd, ce)), inset ? "square cap corners" : "proportional to the lid");
        double round = CapTopRound is Dim gRound ? ctx.Use($"{TopName} top round", gRound)
            : flush || Construction == BgaConstruction.BareDie ? 0
            : ctx.Use($"{TopName} top round", null, Math.Min(inset ? 0.2 : 0.1, 0.2 * rise), "proportional to the thickness");
        if (draft < 0 || corner < 0 || round < 0 || !(corner < Math.Min(cd, ce) / 2) || !(round < rise))
        {
            throw new ArgumentException($"{kind}: the {TopName}'s draft, corner radius and top round must be non-negative and fit the {TopName} ({ce} × {cd} × {rise}).");
        }

        Profile outline = flush ? plan : corner > 0 ? Profile.RoundedRect(ce, cd, corner) : Profile.Rect(ce, cd);

        // A flanged lid: the flange over the whole lid, its top raised on it, smaller.
        if (LidFlangeThickness is Dim flangeGiven)
        {
            if (Construction != BgaConstruction.Lidded)
            {
                throw new ArgumentException($"{kind}: only a lid has a flange.");
            }

            double ft = ctx.Positive("lid flange thickness", flangeGiven);
            double step = Math.Round(Math.Max(1.0, 0.1 * Math.Min(cd, ce)) * 10) / 10;
            double td = LidTopD is Dim gtd ? ctx.Positive("lid top D", gtd) : ctx.Use("lid top D", null, cd - (2 * step), "the flange 10 % of the lid (at least 1.0) each side");
            double te = LidTopE is Dim gte ? ctx.Positive("lid top E", gte) : LidTopD is not null ? ctx.Derive("lid top E", td - cd + ce, "the flange as wide as along D")
                : ctx.Use("lid top E", null, ce - (2 * step), "the flange 10 % of the lid (at least 1.0) each side");
            if (!(ft < rise) || !(td < cd) || !(te < ce) || !(td > 0) || !(te > 0) || draft > 0)
            {
                throw new ArgumentException($"{kind}: the lid's flange ({ft} thick) must be thinner than the lid ({rise:0.###}), and its top ({te} × {td}) smaller than the lid ({ce} × {cd}), undrafted.");
            }

            if (!(round < rise - ft))
            {
                throw new ArgumentException($"{kind}: the lid's top round ({round}) must be less than the top's height above the flange ({rise - ft:0.###}).");
            }

            // The top's corners concentric with the flange's.
            double topCorner = Math.Max(0, corner - (Math.Min(cd - td, ce - te) / 2));
            Profile topOutline = topCorner > 0 ? Profile.RoundedRect(te, td, topCorner) : Profile.Rect(te, td);
            Solid flange = Feature.Extrude(outline, Workplane.XY.Offset(a1 + st), ft, new ExtrudeOptions(Name: "flange"));
            Solid raised = Shapes.Moulded(ctx, topOutline, a1 + st, top, a1 + st, 0, round, 0, TopName);
            Solid lid = flange.Union(raised);
            bodies.Add((TopName, lid, ctx.Palette.Lid));
            return (lid, top, Shapes.TopHalf(te / 2, rise, 0, round), Shapes.TopHalf(td / 2, rise, 0, round), ctx.Palette.LidMarking);
        }
        else if (LidTopD is not null || LidTopE is not null)
        {
            throw new ArgumentException($"{kind}: a lid top size is given without the flange's thickness.");
        }

        Solid cap = Shapes.Moulded(ctx, outline, a1 + st, top, a1 + st, draft, round, 0, TopName);
        (Appearance colour, Appearance mark) = Construction switch
        {
            BgaConstruction.Lidded => (ctx.Palette.Lid, ctx.Palette.LidMarking),
            BgaConstruction.BareDie => (ctx.Palette.Silicon, ctx.Palette.Marking),
            _ => (ctx.Palette.Epoxy, ctx.Palette.Marking),
        };
        bodies.Add((TopName, cap, colour));

        // The mark goes on the flat of the top: inside the draft and the round.
        double hxTop = Shapes.TopHalf(ce / 2, rise, draft, round), hyTop = Shapes.TopHalf(cd / 2, rise, draft, round);
        return (cap, top, hxTop, hyTop, mark);
    }

    private string TopName => Construction switch
    {
        BgaConstruction.Lidded => "lid",
        BgaConstruction.BareDie => "die",
        _ => "cap",
    };

    /// <summary>How far a lid stops short of the substrate's edge: 6 % of its smaller side, 0.5 to 3.0.</summary>
    private static double Inset(double small) => Math.Round(Math.Clamp(0.06 * small, 0.5, 3.0) * 10) / 10;

    /// <summary>The populated places of the grid, in row order, with their centres.</summary>
    private List<(string, double, double)> Grid(BuildContext ctx, string kind, double hx, double hy)
    {
        if (Rows < 1 || Columns < 1)
        {
            throw new ArgumentException($"{kind}: give the grid (Rows and Columns) or the Balls.");
        }

        double ex = ctx.Positive("e", Pitch), ey = RowPitch is Dim rp ? ctx.Positive("row pitch", rp) : ex;
        foreach ((string label, Dim? span, double expected) in (ReadOnlySpan<(string, Dim?, double)>)[("D1", D1, (Rows - 1) * ey), ("E1", E1, (Columns - 1) * ex)])
        {
            if (span is Dim s && Math.Abs(ctx.Use(label, s) - expected) > 1e-6)
            {
                throw new ArgumentException($"{kind}: {label} ({s.At(ctx.Options.Variant)}) does not match the grid, which spans {expected:0.####}.");
            }
        }

        if (Rings is < 1)
        {
            throw new ArgumentException($"{kind}: Rings must be at least 1.");
        }

        var keep = new bool[Rows, Columns];
        for (int i = 0; i < Rows; i++)
        {
            for (int j = 0; j < Columns; j++)
            {
                int ring = Math.Min(Math.Min(i, j), Math.Min(Rows - 1 - i, Columns - 1 - j));
                keep[i, j] = (Rings is not int rings || ring < rings) && (!Staggered || (i + j) % 2 == 0);
            }
        }

        foreach ((IReadOnlyList<string>? list, bool value) in (ReadOnlySpan<(IReadOnlyList<string>?, bool)>)[(Populate, true), (Omit, false)])
        {
            foreach (string entry in list ?? [])
            {
                (int r0, int c0, int r1, int c1) = Block(kind, entry);
                for (int i = r0; i <= r1; i++)
                {
                    for (int j = c0; j <= c1; j++)
                    {
                        keep[i, j] = value;
                    }
                }
            }
        }

        // Centred, unless F or G places column 1 or row A from the body's edge.
        double? x1 = FirstColumnOffset is Dim f ? -hx + ctx.Use("first column offset", f) : null;
        double? yA = FirstRowOffset is Dim g ? hy - ctx.Use("first row offset", g) : null;
        var balls = new List<(string, double, double)>();
        for (int i = 0; i < Rows; i++)
        {
            for (int j = 0; j < Columns; j++)
            {
                if (keep[i, j])
                {
                    balls.Add((Shapes.GridName(i, j), x1 is double x ? x + (j * ex) : (j - ((Columns - 1) / 2.0)) * ex, yA is double y ? y - (i * ey) : (((Rows - 1) / 2.0) - i) * ey));
                }
            }
        }

        return balls.Count > 0 ? balls : throw new ArgumentException($"{kind}: the grid has no balls left.");
    }

    /// <summary>The rows and columns (inclusive, from 0) of a name ("C3") or a block between two corners ("A4:T6").</summary>
    private (int, int, int, int) Block(string kind, string entry)
    {
        string[] corners = entry.Split(':');
        var at = new List<(int Row, int Column)>();
        foreach (string corner in corners)
        {
            if (corners.Length > 2 || !Shapes.TryParseGridName(corner.Trim(), out int row, out int column) || row >= Rows || column >= Columns)
            {
                throw new ArgumentException($"{kind}: '{entry}' is not a ball or a block of balls in the {Rows} × {Columns} grid.");
            }

            at.Add((row, column));
        }

        (int r0, int c0) = at[0];
        (int r1, int c1) = at[^1];
        return (Math.Min(r0, r1), Math.Min(c0, c1), Math.Max(r0, r1), Math.Max(c0, c1));
    }

    /// <summary>
    /// Unique names; every ball inside the body and clear of the A1 chamfer; no two balls touching.
    /// With <paramref name="square"/>, the terminals are squares 2 × <paramref name="radius"/> on a side.
    /// </summary>
    private static void CheckLayout(string kind, List<(string Name, double X, double Y)> balls, double radius, double hx, double hy, double chamfer, double e, double d, bool square)
    {
        if (balls.Select(x => x.Name).Distinct(StringComparer.Ordinal).Count() != balls.Count)
        {
            throw new ArgumentException($"{kind}: ball names must be unique.");
        }

        foreach ((string name, double x, double y) in balls)
        {
            // Inside the outline, and on the inner side of the chamfer line u + v = c measured from the A1 corner.
            if (x - radius < -hx - 1e-9 || x + radius > hx + 1e-9 || y - radius < -hy - 1e-9 || y + radius > hy + 1e-9
                || (chamfer > 0 && ((x + hx) + (hy - y) - chamfer) / Math.Sqrt(2) < (square ? radius * Math.Sqrt(2) : radius) - 1e-9))
            {
                throw new ArgumentException($"{kind}: ball {name} at ({x:0.###}, {y:0.###}) lies outside the {e} × {d} body.");
            }
        }

        // Neighbours by bucket: each ball is compared only with those in its own and the adjacent cells.
        double cell = 2 * radius;
        var buckets = new Dictionary<(long, long), List<int>>();
        for (int i = 0; i < balls.Count; i++)
        {
            (long cx, long cy) = ((long)Math.Floor(balls[i].X / cell), (long)Math.Floor(balls[i].Y / cell));
            for (long u = cx - 1; u <= cx + 1; u++)
            {
                for (long v = cy - 1; v <= cy + 1; v++)
                {
                    foreach (int k in buckets.GetValueOrDefault((u, v)) ?? [])
                    {
                        double dx = Math.Abs(balls[i].X - balls[k].X), dy = Math.Abs(balls[i].Y - balls[k].Y);
                        if (square ? dx < cell - 1e-9 && dy < cell - 1e-9 : Math.Sqrt((dx * dx) + (dy * dy)) < cell - 1e-9)
                        {
                            throw new ArgumentException($"{kind}: balls {balls[k].Name} and {balls[i].Name} overlap: {cell:0.###} across, closer than that apart.");
                        }
                    }
                }
            }

            if (!buckets.TryGetValue((cx, cy), out List<int>? list))
            {
                buckets[(cx, cy)] = list = [];
            }

            list.Add(i);
        }
    }

    /// <summary>A ball's outline in plan, as a 32-sided polygon (counter-clockwise).</summary>
    private static Vec2[] Circle(double x, double y, double radius) =>
        [.. Enumerable.Range(0, 32).Select(k => new Vec2(x + (radius * Math.Cos(k * Math.PI / 16)), y + (radius * Math.Sin(k * Math.PI / 16))))];

    /// <summary>The JEDEC name of the ball in grid row <paramref name="row"/> and column <paramref name="column"/> (both from 0): A1, B1, …, Y1, AA1, ….</summary>
    public static string BallName(int row, int column) => Shapes.GridName(row, column);

    /// <summary>The grid row and column (both from 0) of a JEDEC ball name such as "A1" or "AB12"; false if it is not one.</summary>
    public static bool TryParseBallName(string name, out int row, out int column)
    {
        ArgumentNullException.ThrowIfNull(name);
        return Shapes.TryParseGridName(name, out row, out column);
    }

    /// <summary>The JESD30 profile letter for a seated height: X ≤ 0.50, U ≤ 0.65, W ≤ 0.80, V ≤ 1.00, T ≤ 1.20, L ≤ 1.70, none above.</summary>
    private static string ProfileCode(double height) => height switch
    {
        <= 0 => "",
        <= 0.50 => "X",
        <= 0.65 => "U",
        <= 0.80 => "W",
        <= 1.00 => "V",
        <= 1.20 => "T",
        <= 1.70 => "L",
        _ => "",
    };

    /// <summary>
    /// A fine-pitch BGA on a laminate substrate, its moulded cap sawn flush (FBGA, CABGA): a full
    /// <paramref name="rows"/> × <paramref name="columns"/> grid at <paramref name="pitch"/> (0.30
    /// to 1.27) on an <paramref name="e"/> × <paramref name="d"/> body <paramref name="height"/>
    /// high, with the typical ball for the pitch (see <see cref="TypicalBall"/>).
    /// </summary>
    public static Bga Fbga(int rows, int columns, double pitch, double d, double e, double height = 1.20)
    {
        (Dim b, Dim a1) = TypicalBall(pitch);
        return new Bga
        {
            Rows = rows, Columns = columns, Pitch = pitch,
            D = Dim.Range(d - 0.10, d + 0.10, d), E = Dim.Range(e - 0.10, e + 0.10, e), A = new Dim(height, Max: height),
            A1 = a1, BallDiameter = b,
        };
    }

    /// <summary>
    /// An overmoulded plastic BGA (JEDEC MS-034): a <paramref name="body"/> square laminate 0.56
    /// thick under a drafted mould cap 1.17 thick that stops short of its edge, 2.33 high, with
    /// <paramref name="rows"/> × <paramref name="columns"/> balls at <paramref name="pitch"/> (1.27
    /// or 1.00), <paramref name="rings"/> outer rings populated if given.
    /// </summary>
    public static Bga Pbga(int rows, int columns, double body, double pitch = 1.27, int? rings = null)
    {
        (Dim b, Dim a1) = TypicalBall(pitch);
        double cap = body - (2 * Math.Max(1.5, Math.Round(0.07 * body * 10) / 10));
        return new Bga
        {
            Kind = "PBGA",
            Rows = rows, Columns = columns, Pitch = pitch, Rings = rings,
            D = Dim.Range(body - 0.20, body + 0.20, body), E = Dim.Range(body - 0.20, body + 0.20, body),
            A = Dim.Range(a1.Nominal + 1.53, a1.Nominal + 1.93, a1.Nominal + 1.73), A1 = a1, BallDiameter = b,
            SubstrateThickness = 0.56, CapD = Dim.Assumed(cap, "typical PBGA mould cap"), CapE = Dim.Assumed(cap, "typical PBGA mould cap"),
        };
    }

    /// <summary>
    /// A flip-chip BGA: a <paramref name="body"/> square laminate 1.15 thick with
    /// <paramref name="rows"/> × <paramref name="columns"/> balls at <paramref name="pitch"/>
    /// (1.00 or 0.80), under a 1.25 metal lid or (<paramref name="lid"/> false) with a 0.85 bare die.
    /// </summary>
    public static Bga FlipChip(int rows, int columns, double body, double pitch = 1.00, bool lid = true)
    {
        (Dim b, Dim a1) = TypicalBall(pitch);
        double a2 = 1.15 + (lid ? 1.25 : 0.85);
        return new Bga
        {
            Construction = lid ? BgaConstruction.Lidded : BgaConstruction.BareDie,
            Rows = rows, Columns = columns, Pitch = pitch,
            D = Dim.Range(body - 0.20, body + 0.20, body), E = Dim.Range(body - 0.20, body + 0.20, body),
            A = Dim.Range(a1.Nominal + a2 - 0.20, a1.Nominal + a2 + 0.20, a1.Nominal + a2), A1 = a1, BallDiameter = b,
            SubstrateThickness = 1.15,
        };
    }

    /// <summary>
    /// A wafer-level chip-scale package: a full <paramref name="rows"/> × <paramref name="columns"/>
    /// grid at <paramref name="pitch"/> (0.30 to 0.50) under an <paramref name="e"/> ×
    /// <paramref name="d"/> die 0.50 high with a 0.025 backside coating.
    /// </summary>
    public static Bga Wlcsp(int rows, int columns, double pitch, double d, double e)
    {
        if (pitch > 0.50)
        {
            throw new ArgumentOutOfRangeException(nameof(pitch), pitch, "WLCSP: standard pitches are 0.30, 0.35, 0.40 and 0.50.");
        }

        (Dim b, Dim a1) = TypicalBall(pitch);
        return new Bga
        {
            Construction = BgaConstruction.WaferLevel,
            Rows = rows, Columns = columns, Pitch = pitch,
            D = Dim.Range(d - 0.03, d + 0.03, d), E = Dim.Range(e - 0.03, e + 0.03, e), A = Dim.Range(0.45, 0.55, 0.50),
            A1 = a1, BallDiameter = b, CoatingThickness = Dim.Assumed(0.025, "typical backside coating"),
        };
    }

    /// <summary>
    /// The typical ball for a pitch: its diameter b and its height A1 once attached, as ranges.
    /// 1.27: Ø0.75, 0.60 high; 1.00: Ø0.60, 0.50; 0.80: Ø0.45, 0.30; 0.75: Ø0.40, 0.27; 0.65: Ø0.35, 0.23;
    /// 0.50: Ø0.30, 0.20; 0.40: Ø0.25, 0.17; 0.35: Ø0.22, 0.15; 0.30: Ø0.18, 0.12.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Not a standard BGA pitch.</exception>
    public static (Dim BallDiameter, Dim A1) TypicalBall(double pitch) => pitch switch
    {
        1.27 => (Dim.Range(0.60, 0.90, 0.75), Dim.Range(0.50, 0.70, 0.60)),
        1.00 => (Dim.Range(0.50, 0.70, 0.60), Dim.Range(0.40, 0.60, 0.50)),
        0.80 => (Dim.Range(0.40, 0.50, 0.45), Dim.Range(0.25, 0.35, 0.30)),
        0.75 => (Dim.Range(0.35, 0.45, 0.40), Dim.Range(0.22, 0.32, 0.27)),
        0.65 => (Dim.Range(0.30, 0.40, 0.35), Dim.Range(0.18, 0.28, 0.23)),
        0.50 => (Dim.Range(0.25, 0.35, 0.30), Dim.Range(0.15, 0.25, 0.20)),
        0.40 => (Dim.Range(0.20, 0.30, 0.25), Dim.Range(0.12, 0.22, 0.17)),
        0.35 => (Dim.Range(0.18, 0.26, 0.22), Dim.Range(0.11, 0.19, 0.15)),
        0.30 => (Dim.Range(0.15, 0.21, 0.18), Dim.Range(0.09, 0.15, 0.12)),
        _ => throw new ArgumentOutOfRangeException(nameof(pitch), pitch, "Standard BGA pitches are 0.30, 0.35, 0.40, 0.50, 0.65, 0.75, 0.80, 1.00 and 1.27."),
    };
}
