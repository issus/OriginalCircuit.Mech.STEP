using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>
/// Dual in-line through-hole packages (PDIP, JEDEC MS-001 at 300 mil and MS-011 at 600 mil): a
/// moulded body <see cref="D"/> × <see cref="E1"/> × <see cref="A2"/> standing <see cref="A1"/> off
/// the board, with two rows of <see cref="PinsPerSide"/> leads at <see cref="Pitch"/>. Each lead
/// leaves the body's side level, bends down and runs as a wide shoulder (<see cref="ShoulderWidth"/>)
/// to the seating plane, then on as a narrow tail (<see cref="LeadWidth"/>) through the board for
/// <see cref="L"/>. The tails stand straight, the rows <see cref="RowSpacing"/> apart.
/// </summary>
/// <remarks>
/// <para>
/// The rows run along Y; pin 1 is at the top of the left row, and pins are numbered down the left,
/// then up the right. The origin is at the body's centre, Z = 0 on the seating plane (the top of
/// the board, where the shoulders stop), so the tails' centres are the holes at (±eA/2, row
/// offsets).
/// </para>
/// <para>
/// Each terminal's seating contact is the tail's cross-section where it passes through the seating
/// plane: the hole's position and the lead it must take.
/// </para>
/// </remarks>
public sealed record Dip : PackageTemplate
{
    /// <summary>The family name used in the default name (default "PDIP").</summary>
    public string Kind { get; init; } = "PDIP";

    /// <inheritdoc/>
    public override string Family => Kind;

    /// <summary>D: the body's length along the rows (Y).</summary>
    public Dim D { get; init; }

    /// <summary>E1: the body's width across the rows (X), at the parting line.</summary>
    public Dim E1 { get; init; }

    /// <summary>A2: the body's thickness, from its underside to its top.</summary>
    public Dim A2 { get; init; }

    /// <summary>A1: the seating plane to the body's underside (default 0.51).</summary>
    public Dim? A1 { get; init; }

    /// <summary>
    /// A: the seated height, from the seating plane to the top of the body: a check on A1 + A2. The
    /// build warns where the body comes out taller. Usually a maximum on the drawing.
    /// </summary>
    public Dim? A { get; init; }

    /// <summary>e: the lead pitch along each row.</summary>
    public Dim Pitch { get; init; }

    /// <summary>eA: the rows' spacing, centre to centre, with the leads standing straight (7.62 or 15.24).</summary>
    public Dim RowSpacing { get; init; }

    /// <summary>b: the width of the lead's tail, below the seating plane.</summary>
    public Dim LeadWidth { get; init; }

    /// <summary>b2 (b1 on some drawings): the width of the lead's shoulder, from the body down to the seating plane.</summary>
    public Dim ShoulderWidth { get; init; }

    /// <summary>c: the lead thickness.</summary>
    public Dim LeadThickness { get; init; }

    /// <summary>L: the tail's length, from the seating plane to the lead's tip.</summary>
    public Dim L { get; init; }

    /// <summary>The number of lead places in each row.</summary>
    public int PinsPerSide { get; init; }

    /// <summary>
    /// Places left empty, numbered as though every place were filled: 1 at the top of the left row,
    /// down the left, then up the right.
    /// </summary>
    public IReadOnlyList<int>? Omit { get; init; }

    /// <summary>
    /// Whether the leads keep their places' numbers when places are omitted (default true): an
    /// eight-place DIP without place 6 has pins 1–5, 7 and 8, as DIP-8B and DIP-7 drawings number
    /// them. False numbers the leads that remain 1, 2, 3, … in order.
    /// </summary>
    public bool? NumberByPlace { get; init; }

    /// <summary>The height of the parting line, where the leads leave the body (their centre line) (default A1 + 0.4 A2).</summary>
    public Dim? ExitHeight { get; init; }

    /// <summary>The radius of the leads' bend down, to their centre line (default min(0.4, the room outside the body)).</summary>
    public Dim? BendRadius { get; init; }

    /// <summary>The draft of the body's sides, degrees, both ways from the parting line (default 8).</summary>
    public Dim? Draft { get; init; }

    /// <summary>The radius rounding the body's top perimeter (default min(0.2, 0.05 × min(E1, D, A2))).</summary>
    public Dim? TopRound { get; init; }

    /// <summary>The radius rounding the body's bottom perimeter (default half the top round).</summary>
    public Dim? BottomRound { get; init; }

    /// <summary>The diameter of the half-round notch in the pin-1 end of the top (default min(1.6, 0.25 E1); 0 for none).</summary>
    public Dim? NotchDiameter { get; init; }

    /// <summary>The depth of the notch below the top (default min(0.5, 0.25 of the body above the parting line)).</summary>
    public Dim? NotchDepth { get; init; }

    /// <summary>A mark by pin 1 on the top: <see cref="Pin1Mark.None"/> (the default), <c>Dimple</c> or <c>Dot</c>.</summary>
    public Pin1Mark? Pin1 { get; init; }

    /// <summary>The diameter of the pin-1 mark (default min(1.0, 0.2 × min(E1, D))).</summary>
    public Dim? Pin1Diameter { get; init; }

    /// <summary>How far a lead runs into the body from its side.</summary>
    private const double Embed = 0.1;

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        string kind = Family;
        double d = ctx.Positive("D", D), e1 = ctx.Positive("E1", E1), a2 = ctx.Positive("A2", A2);
        double a1 = ctx.Use("A1", A1, 0.51, "typical standoff (0.020 in)");
        double ea = ctx.Positive("eA", RowSpacing), b = ctx.Positive("b", LeadWidth), b2 = ctx.Positive("b2", ShoulderWidth);
        double c = ctx.Positive("c", LeadThickness), l = ctx.Positive("L", L);
        double top = a1 + a2;
        if (A is Dim seated && ctx.Positive("A", seated) is double a && top > a + 1e-9)
        {
            ctx.Warn($"{kind}: the body's top (A1 + A2 = {top:0.###}) is above the seated height A ({a:0.###}).");
        }

        if (a1 < 0)
        {
            throw new ArgumentException($"{kind}: A1 ({a1}) must not be negative.");
        }

        if (!(b < b2))
        {
            throw new ArgumentException($"{kind}: the tail (b {b}) must be narrower than the shoulder (b2 {b2}).");
        }

        // The leads stand outside the body: the room between its side and the tails' centre lines.
        double room = (ea - e1) / 2;
        if (!(room > c / 2))
        {
            throw new ArgumentException($"{kind}: the rows (eA {ea}) must stand clear of the body (E1 {e1}) by more than half the lead thickness ({c / 2}) each side.");
        }

        double exit = ctx.Use("exit height", ExitHeight, a1 + (0.4 * a2), "parting line 40 % up the body");
        if (!(exit - (c / 2) > a1) || !(exit + (c / 2) < top))
        {
            throw new ArgumentException($"{kind}: the leads (thickness {c}) must leave the body's side between its underside ({a1}) and top ({top}); exit height {exit}.");
        }

        double r = ctx.Use("bend radius", BendRadius, Math.Min(0.4, room), "within the room outside the body");
        if (!(r > c / 2) || r > room + 1e-9 || r > exit - 1e-9)
        {
            throw new ArgumentException($"{kind}: the bend radius ({r}) must exceed half the lead thickness ({c / 2}) and fit outside the body ({room:0.###}) and above the seating plane ({exit}).");
        }

        // The places, in IPC order, and the numbers of the leads in them.
        if (PinsPerSide < 1)
        {
            throw new ArgumentException($"{kind}: give PinsPerSide.");
        }

        double pitch = ctx.Positive("e", Pitch);
        HashSet<int> omit = [.. Omit ?? []];
        if (omit.Any(p => p < 1 || p > 2 * PinsPerSide))
        {
            throw new ArgumentException($"{kind}: omitted places must be between 1 and {2 * PinsPerSide}.");
        }

        if (!(b2 < pitch))
        {
            throw new ArgumentException($"{kind}: the shoulders (b2 {b2}) must be narrower than the pitch ({pitch}).");
        }

        bool byPlace = NumberByPlace ?? true;
        var places = new List<(PackageSide Side, double Offset, int Number)>();
        int place = 0;
        foreach ((PackageSide side, double offset) in Shapes.DualPlaces(PinsPerSide, pitch))
        {
            if (!omit.Contains(++place))
            {
                places.Add((side, offset, byPlace ? place : places.Count + 1));
            }
        }

        if (places.Count == 0)
        {
            throw new ArgumentException($"{kind}: every place is omitted.");
        }

        // The body, drafted both ways from the parting line; the notch at the pin-1 end (+Y).
        double draft = ctx.Use("draft", Draft, 8, "typical mould draft", DimensionUnit.Degree);
        double topRound = ctx.Use("top round", TopRound, Math.Min(0.2, 0.05 * Math.Min(Math.Min(e1, d), a2)), "proportional to the body");
        double bottomRound = ctx.Use("bottom round", BottomRound, topRound / 2, "half the top round");
        double notch = ctx.Use("notch diameter", NotchDiameter, Math.Min(1.6, 0.25 * e1), "typical pin-1 notch");
        if (notch < 0 || notch >= e1 / 2)
        {
            throw new ArgumentException($"{kind}: the notch ({notch}) must be less than half the body's width ({e1}).");
        }

        double above = top - exit;
        double depth = notch > 0 ? ctx.Use("notch depth", NotchDepth, Math.Min(0.5, 0.25 * above), "a quarter of the body above the parting line") : 0;
        if (notch > 0 && (!(depth > 0) || !(depth < above)))
        {
            throw new ArgumentException($"{kind}: the notch's depth ({depth}) must be above 0 and less than the body above the parting line ({above:0.###}).");
        }

        // The notch is cut before the top is rounded: its side then meets only the planar top and end.
        Solid body = Feature.Extrude(Profile.Rect(e1, d), Workplane.XY.Offset(a1), a2,
            new ExtrudeOptions(Draft: Angle.Deg(draft), NeutralOffset: exit - a1, Name: "body"));
        if (notch > 0)
        {
            Solid cutter = Feature.Extrude(Profile.Circle(notch / 2, new Vec2(0, d / 2)), Workplane.XY.Offset(top - depth), depth + 1, new ExtrudeOptions(Name: "notch"));
            body = ctx.Cosmetic("pin-1 notch", body, s => s.Subtract(cutter));
        }

        body = Shapes.Round(ctx, body, Edges.Of(Faces.Of("body").Role(FaceRole.EndCap)), topRound, "top round");
        body = Shapes.Round(ctx, body, Edges.Of(Faces.Of("body").Role(FaceRole.StartCap)), bottomRound, "bottom round");

        Pin1Mark mark = Pin1 ?? Pin1Mark.None;
        if (mark != Pin1Mark.None)
        {
            double dia = ctx.Use("pin-1 mark diameter", Pin1Diameter, Math.Min(1.0, 0.2 * Math.Min(e1, d)), "proportional to the body");
            double inset = (dia / 2) + Math.Max(topRound, 0.1 * dia) + (above * Math.Tan(draft * Math.PI / 180)) + 0.3;
            body = Shapes.MarkPin1(ctx, body, mark, top, new Vec2((-e1 / 2) + inset, (d / 2) - inset), dia, Math.Min(0.1, 0.25 * above));
        }

        // One lead, built on the right at y = 0: level out of the side, down round the bend to the
        // seating plane as the wide shoulder, then the narrow tail on below it.
        double x0 = (e1 / 2) - Math.Min(Embed, e1 / 10), xc = ea / 2;
        PlanarPath path = PlanarPath.Begin(Workplane.XZ, new Vec2(x0, exit), Vec2.UnitX).Line(xc - r - x0).Arc(r, Angle.Deg(-90));
        if (exit - r > 1e-9)
        {
            path = path.Line(exit - r);
        }

        Solid shoulder = Feature.Sweep(Profile.Rect(c, b2), path, "shoulder");
        Solid tail = Primitives.Box(new Vec3(xc - (c / 2), -b / 2, -l), new Vec3(xc + (c / 2), b / 2, 0), name: "tail");
        Solid lead = shoulder.Union(tail);

        string name = Name ?? string.Create(CultureInfo.InvariantCulture,
            $"{kind}-{places.Count}{(Math.Abs(ea - 7.62) < 0.05 ? "" : $"-{Math.Round(ea / 0.0254):0}MIL")}");
        var part = new Part(name).Add("body", body, ctx.Palette.Epoxy);
        var terminals = new List<TerminalSpec>();
        foreach ((PackageSide side, double offset, int number) in places)
        {
            string pin = number.ToString(CultureInfo.InvariantCulture);
            part = part.Add($"pin{pin}", Shapes.Place(lead, side, offset), ctx.Palette.Tin);
            double x = side == PackageSide.Left ? -xc : xc;
            terminals.Add(new TerminalSpec(pin, $"pin{pin}", Contact:
                [new(x - (c / 2), offset - (b / 2)), new(x + (c / 2), offset - (b / 2)), new(x + (c / 2), offset + (b / 2)), new(x - (c / 2), offset + (b / 2))]));
        }

        double halfX = Math.Max(e1 / 2, xc + (c / 2));
        double halfY = Math.Max(d / 2, places.Max(p => Math.Abs(p.Offset)) + (b2 / 2));
        return new PackageBuild(part, new Envelope(new Box3(new Vec3(-halfX, -halfY, -l), new Vec3(halfX, halfY, top))), terminals);
    }

    /// <summary>
    /// A 300-mil plastic DIP (JEDEC MS-001) with <paramref name="pins"/> leads (8, 14, 16, 18 or
    /// 20): 6.35 wide body, 3.30 thick on a 0.38 standoff, rows 7.62 apart, 2.54 pitch.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Not one of the listed sizes.</exception>
    public static Dip Standard(int pins)
    {
        Dim d = pins switch
        {
            8 => Dim.Range(9.02, 10.16, 9.27),
            14 => Dim.Range(18.67, 19.69, 19.05),
            16 => Dim.Range(18.80, 19.94, 19.30),
            18 => Dim.Range(22.35, 23.37, 22.86),
            20 => Dim.Range(24.89, 26.92, 26.16),
            _ => throw new ArgumentOutOfRangeException(nameof(pins), pins, "The 300-mil presets have 8, 14, 16, 18 or 20 leads; set D and PinsPerSide for others."),
        };
        return new Dip
        {
            PinsPerSide = pins / 2,
            D = d,
            E1 = Dim.Range(6.10, 7.11, 6.35),
            A2 = Dim.Range(2.92, 4.95, 3.30),
            A1 = 0.38,
            A = 5.33,
            Pitch = 2.54,
            RowSpacing = 7.62,
            LeadWidth = Dim.Range(0.36, 0.56, 0.46),
            ShoulderWidth = Dim.Range(1.14, 1.78, 1.52),
            LeadThickness = Dim.Range(0.20, 0.36, 0.25),
            L = Dim.Range(2.92, 3.81, 3.30),
        };
    }

    /// <summary>
    /// A 600-mil plastic DIP (JEDEC MS-011) with <paramref name="pins"/> leads (24, 28 or 40):
    /// 13.97 wide body, 3.81 thick on a 0.38 standoff, rows 15.24 apart, 2.54 pitch.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Not one of the listed sizes.</exception>
    public static Dip Wide(int pins)
    {
        Dim d = pins switch
        {
            24 => Dim.Range(29.21, 32.77, 31.75),
            28 => Dim.Range(35.05, 39.75, 36.83),
            40 => Dim.Range(50.29, 53.21, 52.07),
            _ => throw new ArgumentOutOfRangeException(nameof(pins), pins, "The 600-mil presets have 24, 28 or 40 leads; set D and PinsPerSide for others."),
        };
        return new Dip
        {
            PinsPerSide = pins / 2,
            D = d,
            E1 = Dim.Range(12.32, 14.73, 13.97),
            A2 = Dim.Range(3.18, 4.95, 3.81),
            A1 = 0.38,
            A = 6.35,
            Pitch = 2.54,
            RowSpacing = 15.24,
            LeadWidth = Dim.Range(0.36, 0.56, 0.46),
            ShoulderWidth = Dim.Range(0.76, 1.78, 1.27),
            LeadThickness = Dim.Range(0.20, 0.38, 0.25),
            L = Dim.Range(2.92, 5.08, 3.30),
        };
    }
}
