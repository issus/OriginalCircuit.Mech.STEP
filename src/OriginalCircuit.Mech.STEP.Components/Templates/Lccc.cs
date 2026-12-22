using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>
/// Leadless ceramic chip carriers (LCCC, JEDEC MS-004; TI "FK"): a square ceramic body with a
/// castellation plated through each side at every terminal, a pad on the underside running in
/// from each, a sealed lid on top and a chamfered index corner.
/// </summary>
/// <remarks>
/// <para>
/// The origin is the body's centre, Z = 0 on the seating plane: the pads' undersides, which stand
/// <see cref="A1"/> proud of the ceramic. Pin 1 is at the centre of the top side (+Y) seen from
/// above, and the pins are numbered counter-clockwise from it: on along the top to the left, down
/// the left side, along the bottom, up the right side and back along the top. With an even number
/// on the top side pin 1 is the one just left of centre. The index chamfer cuts the top-left corner.
/// </para>
/// <para>
/// Each terminal is one body: the pad on the underside, <see cref="LeadWidth"/> wide and
/// <see cref="L"/> long in from the edge, and the plating lining its castellation, a half-round
/// notch <see cref="CastellationDiameter"/> across running the body's height. Its seating contact
/// is the pad's underside.
/// </para>
/// </remarks>
public sealed record Lccc : PackageTemplate
{
    /// <summary>The family name (default "LCCC").</summary>
    public string Kind { get; init; } = "LCCC";

    /// <inheritdoc/>
    public override string Family => Kind;

    /// <summary>D: the body's length along Y.</summary>
    public Dim D { get; init; }

    /// <summary>E: the body's width along X.</summary>
    public Dim E { get; init; }

    /// <summary>A: the seated height, to the top of the lid.</summary>
    public Dim A { get; init; }

    /// <summary>A1: how far the pads stand proud of the ceramic's underside (default 0.03).</summary>
    public Dim? A1 { get; init; }

    /// <summary>The terminals on each of the left and right sides.</summary>
    public int ND { get; init; }

    /// <summary>The terminals on each of the top and bottom sides.</summary>
    public int NE { get; init; }

    /// <summary>e: the terminal pitch.</summary>
    public Dim Pitch { get; init; }

    /// <summary>b: the pads' width along their side.</summary>
    public Dim LeadWidth { get; init; }

    /// <summary>L: how far the pads run in from the body's edge on the underside.</summary>
    public Dim L { get; init; }

    /// <summary>The castellations' diameter (default 0.7 b).</summary>
    public Dim? CastellationDiameter { get; init; }

    /// <summary>The size of the 45° chamfer across the index (top-left) corner, along each side (default min(1.0, 6 % of the smaller side)); 0 for none.</summary>
    public Dim? IndexChamfer { get; init; }

    /// <summary>The lid's thickness (default min(0.25, 0.12 A)); 0 for no lid.</summary>
    public Dim? LidThickness { get; init; }

    /// <summary>The lid's side, square (default the smaller body side less the castellations' depth and 0.3 each side).</summary>
    public Dim? LidSize { get; init; }

    /// <summary>The radius of the lid's corners (default min(0.5, 10 % of its side)).</summary>
    public Dim? LidCornerRadius { get; init; }

    /// <summary>The plating's thickness, on the pads and in the castellations.</summary>
    private const double Plating = 0.03;

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        double d = ctx.Positive("D", D), e = ctx.Positive("E", E), a = ctx.Positive("A", A);
        double a1 = ctx.Use("A1", A1, 0.03, "plated pads a hair proud");
        double pitch = ctx.Positive("e", Pitch), b = ctx.Positive("b", LeadWidth), l = ctx.Positive("L", L);
        double cast = ctx.Use("castellation diameter", CastellationDiameter, Math.Round(0.7 * b * 100) / 100, "70 % of the pad width");
        double chamfer = ctx.Use("index chamfer", IndexChamfer, Math.Round(Math.Min(1.0, 0.06 * Math.Min(e, d)) * 100) / 100, "a typical index corner");
        double lidT = ctx.Use("lid thickness", LidThickness, Math.Round(Math.Min(0.25, 0.12 * a) * 100) / 100, "a thin sealed lid");
        if (ND < 1 || NE < 1)
        {
            throw new ArgumentException($"{Kind}: give the terminals on each side (ND and NE).");
        }

        double ceramic = a - a1 - lidT;
        if (a1 < 0 || lidT < 0 || !(ceramic > 0))
        {
            throw new ArgumentException($"{Kind}: the pads' standoff ({a1}) and lid ({lidT}) must leave the ceramic some height under A ({a}).");
        }

        if (!(b < pitch) || !(cast > 2 * Plating) || !(cast <= b) || !(l > cast / 2) || !(l < Math.Min(e, d) / 2))
        {
            throw new ArgumentException($"{Kind}: the pads ({b} wide, {l} long) must be narrower than the pitch ({pitch}) and reach past their castellation (Ø{cast}, no wider than the pad), short of the middle.");
        }

        // The terminals in pin order: their side and offset along it.
        var sides = new List<(PackageSide Side, double Offset)>();
        double Off(int n, int i) => (i - ((n - 1) / 2.0)) * pitch;
        int topPin1 = (NE - 1) / 2;
        for (int i = topPin1; i >= 0; i--)
        {
            sides.Add((PackageSide.Top, Off(NE, i)));
        }

        for (int i = ND - 1; i >= 0; i--)
        {
            sides.Add((PackageSide.Left, Off(ND, i)));
        }

        for (int i = 0; i < NE; i++)
        {
            sides.Add((PackageSide.Bottom, Off(NE, i)));
        }

        for (int i = 0; i < ND; i++)
        {
            sides.Add((PackageSide.Right, Off(ND, i)));
        }

        for (int i = NE - 1; i > topPin1; i--)
        {
            sides.Add((PackageSide.Top, Off(NE, i)));
        }

        // Each side's run must stay clear of the corners (and the index chamfer) by the pad's half width.
        double reachX = Off(NE, NE - 1) + (b / 2), reachY = Off(ND, ND - 1) + (b / 2);
        // Corner pads of neighbouring sides overlap only if each reaches into the other's run.
        if (!(reachX < e / 2) || !(reachY < d / 2) || (reachX > (e / 2) - l && reachY > (d / 2) - l))
        {
            throw new ArgumentException($"{Kind}: the end pads (reaching {reachX:0.###} along the top and bottom, {reachY:0.###} along the sides) must stay clear of the pads on the next side, {l} in from the edge.");
        }

        // The chamfer cuts where (x + E/2) + (D/2 − y) < chamfer: the end pads' outer corners must lie outside it.
        if (chamfer < 0 || !(chamfer < Math.Min(e, d) / 2) || (chamfer > 0 && (!((e / 2) - reachX >= chamfer) || !((d / 2) - reachY >= chamfer))))
        {
            throw new ArgumentException($"{Kind}: the index chamfer ({chamfer}) must be less than half the body and clear the corner pads.");
        }

        // The ceramic: chamfered across the index corner, castellated at every terminal.
        Profile plan = chamfer > 0 ? Profile.ChamferedRect(e, d, new CornerSpec(TopLeft: EdgeTreatment.Chamfer(chamfer))) : Profile.Rect(e, d);
        Solid body = Feature.Extrude(plan, Workplane.XY.Offset(a1), ceramic, new ExtrudeOptions(Name: "body"));
        double r = cast / 2;
        var terminals = new List<TerminalSpec>();
        var pins = new List<Solid>();
        foreach ((PackageSide side, double offset) in sides)
        {
            // Built on the right (+X) at y = 0, then placed.
            Solid notch = Feature.Extrude(Profile.Circle(r, new Vec2(e / 2, 0)), Workplane.XY.Offset(a1 - 1), ceramic + 2, new ExtrudeOptions(Name: "castellation"));
            Solid lining = Feature.Extrude(Profile.Circle(r, new Vec2(e / 2, 0)), Workplane.XY, a1 + ceramic, new ExtrudeOptions(Name: "lining"))
                .Subtract(Feature.Extrude(Profile.Circle(r - Plating, new Vec2(e / 2, 0)), Workplane.XY.Offset(-1), a1 + ceramic + 2, new ExtrudeOptions(Name: "bore")))
                .Intersect(Primitives.Box(new Vec3((e / 2) - r - 1, -r - 1, -1), new Vec3(e / 2, r + 1, a + 1), name: "inside"));
            Solid pad = Primitives.Box(new Vec3((e / 2) - l, -b / 2, 0), new Vec3(e / 2, b / 2, a1 + Plating), name: "pad");
            Solid terminal = pad.Union(lining);
            Solid Placed(Solid s) => side switch
            {
                PackageSide.Right => s.Translated(new Vec3(0, offset, 0)),
                PackageSide.Left => s.Rotated(Vec3.Zero, Vec3.UnitZ, Angle.Deg(180)).Translated(new Vec3(0, offset, 0)),
                PackageSide.Top => s.Translated(new Vec3((d / 2) - (e / 2), 0, 0)).Rotated(Vec3.Zero, Vec3.UnitZ, Angle.Deg(90)).Translated(new Vec3(offset, 0, 0)),
                _ => s.Translated(new Vec3((d / 2) - (e / 2), 0, 0)).Rotated(Vec3.Zero, Vec3.UnitZ, Angle.Deg(-90)).Translated(new Vec3(offset, 0, 0)),
            };
            body = body.Subtract(Placed(notch));
            pins.Add(Placed(terminal));
        }

        string name = Name ?? string.Create(CultureInfo.InvariantCulture, $"{Kind}-{sides.Count}");
        Part part = new(name);
        if (lidT > 0)
        {
            double lid = LidSize is Dim ls ? ctx.Positive("lid size", ls) : ctx.Use("lid size", null, Math.Round((Math.Min(e, d) - (2 * (r + 0.3))) * 100) / 100, "inside the castellations by 0.3");
            double lidR = ctx.Use("lid corner radius", LidCornerRadius, Math.Round(Math.Min(0.5, 0.1 * lid) * 100) / 100, "lightly rounded");
            if (!(lid > 0) || lid > Math.Min(e, d) - (2 * r) + 1e-9 || lidR < 0 || !(lidR < lid / 2))
            {
                throw new ArgumentException($"{Kind}: the lid ({lid} square, corners {lidR}) must sit inside the castellations ({Math.Min(e, d) - (2 * r):0.###}) with corners less than half its side.");
            }

            Profile lidPlan = lidR > 0 ? Profile.RoundedRect(lid, lid, lidR) : Profile.Rect(lid, lid);
            part = part.Add("lid", Feature.Extrude(lidPlan, Workplane.XY.Offset(a1 + ceramic), lidT, new ExtrudeOptions(Name: "lid")), ctx.Palette.Gold);
        }
        else if (LidSize is not null || LidCornerRadius is not null)
        {
            throw new ArgumentException($"{Kind}: a lid size or corner radius is given with no lid.");
        }

        part = part.Add("body", body, ctx.Palette.CeramicPackage);
        for (int i = 0; i < pins.Count; i++)
        {
            string pin = (i + 1).ToString(CultureInfo.InvariantCulture);
            part = part.Add($"pin{pin}", pins[i], ctx.Palette.Gold);
            terminals.Add(new TerminalSpec(pin, $"pin{pin}"));
        }

        return new PackageBuild(part, Envelope.Centred(e, d, a), terminals);
    }

    /// <summary>
    /// A JEDEC MS-004 LCCC with <paramref name="pins"/> terminals (20, 28, 44, 68 or 84), all at 1.27
    /// pitch, a quarter on each side: square, (terminals per side + 2) × 1.27 ± 0.20, A 1.63–2.03 up
    /// to 44 terminals and 1.63–2.54 above, pads 0.56–0.71 wide and 1.14–1.40 long.
    /// </summary>
    public static Lccc Standard(int pins)
    {
        if (pins is not (20 or 28 or 44 or 68 or 84))
        {
            throw new ArgumentOutOfRangeException(nameof(pins), pins, "The LCCC presets have 20, 28, 44, 68 or 84 terminals; set D, E, ND and NE for others.");
        }

        int perSide = pins / 4;
        double side = Math.Round((perSide + 2) * 1.27, 2);
        return new Lccc
        {
            ND = perSide, NE = perSide,
            D = Dim.Range(side - 0.20, side + 0.20, side), E = Dim.Range(side - 0.20, side + 0.20, side),
            A = pins <= 44 ? Dim.Range(1.63, 2.03, 1.83) : Dim.Range(1.63, 2.54, 2.03),
            Pitch = 1.27, LeadWidth = Dim.Range(0.56, 0.71, 0.635), L = Dim.Range(1.14, 1.40, 1.27),
        };
    }
}
