using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>The shape of a bumped die's round bumps.</summary>
public enum DieBumpShape
{
    /// <summary>Low flat-topped bumps (EPC's eGaN dies): short cylinders of the bump's diameter.</summary>
    Flat,

    /// <summary>Solder balls: spheres of the bump's diameter resting on the board, cut off at the die.</summary>
    Spherical,
}

/// <summary>
/// One terminal of a <see cref="BumpedDie"/>, from the die's centre seen from above: a round bump
/// (<see cref="Bump"/>) or a stadium-shaped solder bar (<see cref="Bar"/>).
/// </summary>
/// <param name="Name">The terminal's name.</param>
/// <param name="X">Its centre's X.</param>
/// <param name="Y">Its centre's Y.</param>
/// <param name="Width">A bump's diameter, or a bar's width.</param>
/// <param name="Length">A bar's overall length, its rounded ends included; null for a bump.</param>
/// <param name="Rotation">A bar's turn from lying along X, degrees anticlockwise seen from above.</param>
public sealed record DieTerminal(string Name, double X, double Y, double Width, double? Length = null, double Rotation = 0)
{
    /// <summary>A round bump <paramref name="diameter"/> across, centred at (<paramref name="x"/>, <paramref name="y"/>).</summary>
    public static DieTerminal Bump(string name, double x, double y, double diameter) => new(name, x, y, diameter);

    /// <summary>
    /// A solder bar: a flat-topped stadium <paramref name="length"/> long overall and
    /// <paramref name="width"/> wide, its ends rounded to half the width, lying along X turned by
    /// <paramref name="rotation"/> degrees anticlockwise.
    /// </summary>
    public static DieTerminal Bar(string name, double x, double y, double length, double width, double rotation = 0) =>
        new(name, x, y, width, length, rotation);

    /// <summary>Whether it is a bar.</summary>
    public bool IsBar => Length is not null;
}

/// <summary>
/// A bare flip-chip die standing on its bumps and bars (EPC eGaN FETs and other bumped dies): a
/// plain silicon block <see cref="E"/> × <see cref="D"/> × <see cref="DieThickness"/>, its
/// underside <see cref="BumpHeight"/> above the board, on terminals placed one by one.
/// </summary>
/// <remarks>
/// Z = 0 is the board, where the bumps' bottoms sit. Round bumps are flat-topped cylinders or
/// truncated solder spheres (<see cref="BumpShape"/>); bars are flat-topped stadium extrusions.
/// A flat terminal's contact is its own underside; a spherical bump's, its outline in plan.
/// </remarks>
public sealed record BumpedDie : PackageTemplate
{
    /// <summary>The family name (default "DIE").</summary>
    public string? Kind { get; init; }

    /// <inheritdoc/>
    public override string Family => Kind ?? "DIE";

    /// <summary>D: the die's length along Y.</summary>
    public Dim D { get; init; }

    /// <summary>E: the die's width along X.</summary>
    public Dim E { get; init; }

    /// <summary>The die's thickness, its backside coating included.</summary>
    public Dim DieThickness { get; init; }

    /// <summary>A1: the bump height, from the board to the die's underside.</summary>
    public Dim BumpHeight { get; init; }

    /// <summary>The round bumps' shape (default <see cref="DieBumpShape.Flat"/>). Bars are always flat.</summary>
    public DieBumpShape BumpShape { get; init; }

    /// <summary>The terminals, each a bump or a bar; at least one.</summary>
    public IReadOnlyList<DieTerminal>? Terminals { get; init; }

    /// <summary>The thickness of a coating on the die's backside (default none).</summary>
    public Dim? CoatingThickness { get; init; }

    /// <summary>The coating's colour (default the palette's black epoxy).</summary>
    public Appearance? CoatingColour { get; init; }

    /// <summary>An orientation mark on the die's top, such as a laser dot (default none).</summary>
    public Pin1Mark? Pin1 { get; init; }

    /// <summary>The mark's diameter (default min(1.0, 10 % of the die's smaller side)).</summary>
    public Dim? Pin1Diameter { get; init; }

    /// <summary>
    /// The terminal the mark is over: it goes at the corner of the top nearest that terminal, inset
    /// from both edges (default the top-left corner).
    /// </summary>
    public string? Pin1Terminal { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        string kind = Family;
        double d = ctx.Positive("D", D), e = ctx.Positive("E", E), t = ctx.Positive("die thickness", DieThickness), a1 = ctx.Positive("A1", BumpHeight);
        double coat = CoatingThickness is Dim c ? ctx.Positive("coating thickness", c) : 0;
        if (!(coat < t))
        {
            throw new ArgumentException($"{kind}: the backside coating ({coat}) must be thinner than the die ({t}).");
        }

        if (CoatingColour is not null && coat == 0)
        {
            throw new ArgumentException($"{kind}: a coating colour is given, but no coating thickness.");
        }

        if (Terminals is not { Count: > 0 } terminalList)
        {
            throw new ArgumentException($"{kind}: give the die's terminals.");
        }

        double hx = e / 2, hy = d / 2;
        Profile die = Profile.Rect(e, d);
        var outlines = new List<(DieTerminal T, Profile Plan, double PlanR)>();
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (DieTerminal term in terminalList)
        {
            if (string.IsNullOrWhiteSpace(term.Name) || !names.Add(term.Name))
            {
                throw new ArgumentException($"{kind}: every terminal needs a name of its own ('{term.Name}').");
            }

            if (!(term.Width > 0) || term.Length is double len && !(len > term.Width))
            {
                throw new ArgumentException($"{kind}: terminal {term.Name} needs a positive size, and a bar must be longer than it is wide.");
            }

            Profile plan;
            double planR = term.Width / 2;
            if (term.Length is double length)
            {
                double run = (length - term.Width) / 2, angle = term.Rotation * Math.PI / 180;
                Vec2 along = new(run * Math.Cos(angle), run * Math.Sin(angle)), centre = new(term.X, term.Y);
                plan = Profile.Slot(centre - along, centre + along, term.Width);
            }
            else
            {
                if (BumpShape == DieBumpShape.Spherical)
                {
                    // A sphere of diameter b on the board, cut at the die: as wide as b if it reaches
                    // its equator below the die, else as wide as its cut.
                    double r = term.Width / 2;
                    if (!(a1 < term.Width))
                    {
                        throw new ArgumentException($"{kind}: bump {term.Name} ({term.Width} across) must be taller than A1 ({a1}) to reach the die.");
                    }

                    planR = a1 >= r ? r : Math.Sqrt((r * r) - ((a1 - r) * (a1 - r)));
                }

                plan = Profile.Circle(term.Width / 2, new Vec2(term.X, term.Y));
            }

            (Vec2 min, Vec2 max) = plan.Bounds;
            if (min.X < -hx - 1e-9 || max.X > hx + 1e-9 || min.Y < -hy - 1e-9 || max.Y > hy + 1e-9)
            {
                throw new ArgumentException($"{kind}: terminal {term.Name} reaches outside the {e} × {d} die.");
            }

            outlines.Add((term, plan, planR));
        }

        // No two terminals may meet: test the outlines themselves where their boxes come close.
        for (int i = 0; i < outlines.Count; i++)
        {
            (Vec2 iMin, Vec2 iMax) = outlines[i].Plan.Bounds;
            for (int j = i + 1; j < outlines.Count; j++)
            {
                (Vec2 jMin, Vec2 jMax) = outlines[j].Plan.Bounds;
                if (iMax.X < jMin.X || jMax.X < iMin.X || iMax.Y < jMin.Y || jMax.Y < iMin.Y)
                {
                    continue;
                }

                if (Profile.Boolean(outlines[i].Plan, outlines[j].Plan, ProfileBooleanOp.Intersect).Count > 0)
                {
                    throw new ArgumentException($"{kind}: terminals {outlines[i].T.Name} and {outlines[j].T.Name} overlap.");
                }
            }
        }

        string name = Name ?? string.Create(CultureInfo.InvariantCulture, $"{kind}{Math.Round(e * 100):0}X{Math.Round(d * 100):0}-{outlines.Count}");
        Solid dieSolid = Feature.Extrude(die, Workplane.XY.Offset(a1), t - coat, new ExtrudeOptions(Name: "die"));
        Solid? coatSolid = coat > 0 ? Feature.Extrude(die, Workplane.XY.Offset(a1 + t - coat), coat, new ExtrudeOptions(Name: "coating")) : null;

        // The orientation mark, at the corner of the top nearest its terminal (else the top left),
        // inset as the BGA's A1 mark is.
        Pin1Mark mark = Pin1 ?? Pin1Mark.None;
        if (mark != Pin1Mark.None)
        {
            double small = Math.Min(d, e);
            double dia = ctx.Use("pin-1 mark diameter", Pin1Diameter, Math.Min(1.0, 0.1 * small), "proportional to the top");
            double inset = (dia / 2) + Math.Min(0.5, 0.08 * small);
            if (!(dia > 0) || !(inset + (dia / 2) < small / 2))
            {
                throw new ArgumentException($"{kind}: a pin-1 mark {dia} across does not fit on the top.");
            }

            (double sx, double sy) = (-1, 1);
            if (Pin1Terminal is string pin1)
            {
                DieTerminal over = terminalList.FirstOrDefault(x => x.Name == pin1)
                    ?? throw new ArgumentException($"{kind}: the pin-1 mark is over terminal '{pin1}', which the die does not have.");
                (sx, sy) = (over.X > 0 ? 1 : -1, over.Y < 0 ? -1 : 1);
            }

            Vec2 at = new(sx * (hx - inset), sy * (hy - inset));
            if (coatSolid is not null)
            {
                coatSolid = Shapes.MarkPin1(ctx, coatSolid, mark, a1 + t, at, dia, Math.Min(0.05, 0.5 * coat), ctx.Palette.Marking);
            }
            else
            {
                dieSolid = Shapes.MarkPin1(ctx, dieSolid, mark, a1 + t, at, dia, Math.Min(0.05, 0.1 * t), ctx.Palette.Marking);
            }
        }
        else if (Pin1Diameter is not null || Pin1Terminal is not null)
        {
            throw new ArgumentException($"{kind}: a pin-1 mark diameter or terminal is given, but no mark.");
        }

        var part = new Part(name).Add("die", dieSolid, ctx.Palette.Silicon);
        if (coatSolid is not null)
        {
            part = part.Add("coating", coatSolid, CoatingColour ?? ctx.Palette.Epoxy);
        }

        // One spherical bump per diameter, built at the origin and moved into place.
        var spheres = new Dictionary<double, Solid>();
        var terminals = new List<TerminalSpec>();
        foreach ((DieTerminal term, Profile plan, double planR) in outlines)
        {
            Solid solid;
            bool round = BumpShape == DieBumpShape.Spherical && !term.IsBar;
            if (round)
            {
                if (!spheres.TryGetValue(term.Width, out Solid? sphere))
                {
                    double r = term.Width / 2, padR = Math.Sqrt((r * r) - ((a1 - r) * (a1 - r)));
                    Profile meridian = Profile.Begin(Vec2.Zero).ArcTo(new Vec2(padR, a1), new Vec2(0, r), name: "bump").LineTo(new Vec2(0, a1), "pad").Close("axis");
                    sphere = Feature.Revolve(meridian, Workplane.XZ, Vec2.Zero, Vec2.UnitY, name: "bump");
                    spheres[term.Width] = sphere;
                }

                solid = sphere.Translated(new Vec3(term.X, term.Y, 0));
            }
            else
            {
                solid = Feature.Extrude(plan, Workplane.XY, a1, new ExtrudeOptions(Name: term.IsBar ? "bar" : "bump"));
            }

            string body = $"{(term.IsBar ? "bar" : "bump")} {term.Name}";
            part = part.Add(body, solid, ctx.Palette.Tin);
            terminals.Add(new TerminalSpec(term.Name, body, Contact: round ? Circle(term.X, term.Y, planR) : null));
        }

        return new PackageBuild(part, new Envelope(new Box3(new Vec3(-hx, -hy, 0), new Vec3(hx, hy, a1 + t))), terminals);
    }

    private static Vec2[] Circle(double x, double y, double radius) =>
        [.. Enumerable.Range(0, 32).Select(k => new Vec2(x + (radius * Math.Cos(k * Math.PI / 16)), y + (radius * Math.Sin(k * Math.PI / 16))))];
}
