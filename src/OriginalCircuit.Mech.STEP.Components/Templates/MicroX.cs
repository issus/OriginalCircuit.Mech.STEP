using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>The plan shape of a <see cref="MicroX"/> package's body.</summary>
public enum MicroXBody
{
    /// <summary>A regular octagon, its flats square to the leads.</summary>
    Octagon,

    /// <summary>A disc.</summary>
    Round,
}

/// <summary>
/// Micro-X ceramic packages, such as Qorvo (RFMD) NBB-300 and the Micro-X RF transistors and
/// amplifiers: a small ceramic body, octagonal or round in plan, with one flat strip lead out of
/// each of its four sides in a cross. The leads lie in the body's underside, flush with it. Pin 1
/// is the left lead (−X), then counter-clockwise from above: pin 2 at the bottom (−Y), 3 at the
/// right (+X), 4 at the top (+Y). Pin 1's tip has its corner toward +Y cut off at 45°.
/// </summary>
public sealed record MicroX : PackageTemplate
{
    /// <inheritdoc/>
    public override string Family => "MICROX";

    /// <summary>The body's plan shape (default <see cref="MicroXBody.Octagon"/>).</summary>
    public MicroXBody BodyShape { get; init; }

    /// <summary>The body's size in plan: across the flats of an octagon, or a disc's diameter.</summary>
    public Dim BodyAcross { get; init; }

    /// <summary>A: the overall height, from the leads' underside to the top of the body.</summary>
    public Dim A { get; init; }

    /// <summary>The leads' span tip to tip along X, pins 1 and 3.</summary>
    public Dim LeadSpan { get; init; }

    /// <summary>The leads' span tip to tip along Y, pins 2 and 4 (default <see cref="LeadSpan"/>).</summary>
    public Dim? LeadSpanY { get; init; }

    /// <summary>b: the leads' width.</summary>
    public Dim LeadWidth { get; init; }

    /// <summary>Lead widths that differ from <see cref="LeadWidth"/>, by pin number (1 to 4).</summary>
    public IReadOnlyDictionary<int, Dim>? PinWidths { get; init; }

    /// <summary>c: the leads' thickness.</summary>
    public Dim LeadThickness { get; init; }

    /// <summary>
    /// How far from the body's centre each lead's inner end lies, hidden under the body (default
    /// 0.3 of the body across, or clear of the widest lead's sides if that is further).
    /// </summary>
    public Dim? LeadReach { get; init; }

    /// <summary>The leg of the 45° cut on pin 1's tip, at its corner toward +Y (default 0.4 of pin 1's width; 0 for none).</summary>
    public Dim? Pin1Chamfer { get; init; }

    /// <summary>
    /// The height of a lid on the base, drawn as its own body in its own colour (default none: the
    /// body is one piece).
    /// </summary>
    public Dim? LidHeight { get; init; }

    /// <summary>The colour of the body, or of the base under a lid (default the palette's <c>Alumina</c>).</summary>
    public Appearance? BodyColour { get; init; }

    /// <summary>The colour of the lid (default the palette's <c>CeramicPackage</c>).</summary>
    public Appearance? LidColour { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        double across = ctx.Positive("body across", BodyAcross), a = ctx.Positive("A", A);
        double spanX = ctx.Positive("lead span", LeadSpan), spanY = ctx.Use("lead span Y", LeadSpanY, spanX, "the X span");
        double b = ctx.Positive("b", LeadWidth), t = ctx.Positive("c", LeadThickness);
        if (PinWidths is not null && PinWidths.Keys.Any(k => k is < 1 or > 4))
        {
            throw new ArgumentException($"{Family}: pin widths are given by pin number, 1 to 4.");
        }

        double[] widths = new double[4];
        for (int i = 0; i < 4; i++)
        {
            widths[i] = PinWidths is not null && PinWidths.TryGetValue(i + 1, out Dim w) ? ctx.Positive($"b (pin {i + 1})", w) : b;
        }

        double r = across / 2;
        if (!(spanX / 2 > r) || !(spanY / 2 > r) || widths.Any(w => !(w <= across)))
        {
            throw new ArgumentException($"{Family}: the leads ({spanX} × {spanY} over the tips, up to {widths.Max()} wide) must reach out past the body ({across} across) and be no wider than it.");
        }

        double widest = widths.Max();
        double reach = ctx.Use("lead reach", LeadReach, Math.Max(0.3 * across, (widest / 2) + 0.05), "0.3 of the body, clear of the widest lead");
        if (!(reach >= 0) || !(reach < r))
        {
            throw new ArgumentException($"{Family}: the leads' inner ends ({reach} from the centre) must lie under the body (less than {r}).");
        }

        // Pins 1 and 3 run along X and 2 and 4 along Y; one of each pair meets only if each one's
        // inner end lies within the other's sides.
        for (int i = 0; i < 4; i++)
        {
            int next = (i + 1) % 4;
            if (reach < widths[next] / 2 && reach < widths[i] / 2)
            {
                throw new ArgumentException($"{Family}: leads {i + 1} and {next + 1} meet under the body: set LeadReach to at least half the wider of them.");
            }
        }

        double chamfer = ctx.Use("pin 1 chamfer", Pin1Chamfer, 0.4 * widths[0], "0.4 of pin 1's width");
        if (!(chamfer >= 0) || !(chamfer < widths[0]) || !(chamfer < (spanX / 2) - r))
        {
            throw new ArgumentException($"{Family}: pin 1's chamfer ({chamfer}) must be less than its width ({widths[0]}) and its length outside the body ({(spanX / 2) - r:0.###}).");
        }

        double lid = LidHeight is null ? 0 : ctx.Use("lid height", LidHeight, 0, "one-piece body");
        if (!(lid >= 0) || !(a - lid > t))
        {
            throw new ArgumentException($"{Family}: the body ({a} high, less a lid of {lid}) must stand above the leads ({t}).");
        }

        string name = Name ?? string.Create(CultureInfo.InvariantCulture, $"{Family}-{Math.Round(spanX * 100):0}X{Math.Round(a * 100):0}");

        // The leads, each from its inner end out to its tip, in the order the pins are numbered:
        // left, bottom, right, top. Each lead's outline is drawn along +X and turned into place.
        double[] halfSpans = [spanX / 2, spanY / 2, spanX / 2, spanY / 2];
        var pins = new Solid[4];
        for (int i = 0; i < 4; i++)
        {
            double tip = halfSpans[i], hw = widths[i] / 2;

            // Pin 1 is drawn along −X: its corner toward +Y is at local (tip, −hw) after the turn by 180°.
            Vec2[] outline = i == 0 && chamfer > 0
                ? [new(reach, -hw), new(tip - chamfer, -hw), new(tip, -hw + chamfer), new(tip, hw), new(reach, hw)]
                : [new(reach, -hw), new(tip, -hw), new(tip, hw), new(reach, hw)];
            Angle turn = Angle.Deg(180 + (90 * i));
            Vec2[] placed = [.. outline.Select(p => Rotate(p, turn))];
            pins[i] = Feature.Extrude(Profile.Polygon(placed), Workplane.XY, t, new ExtrudeOptions(Name: "lead"));
        }

        Profile Plan() => BodyShape switch
        {
            MicroXBody.Octagon => Profile.Polygon(Enumerable.Range(0, 8).Select(k =>
            {
                double angle = (22.5 + (45 * k)) * Math.PI / 180, corner = r / Math.Cos(Math.PI / 8);
                return new Vec2(corner * Math.Cos(angle), corner * Math.Sin(angle));
            })),
            MicroXBody.Round => Profile.Circle(r),
            _ => throw new ArgumentOutOfRangeException(nameof(BodyShape), BodyShape, null),
        };

        // The body from the leads' underside up, the leads set into its underside.
        Solid body = Feature.Extrude(Plan(), Workplane.XY, a - lid, new ExtrudeOptions(Name: "body"));
        body = pins.Aggregate(body, (s, pin) => s.Subtract(pin));
        Part part = new Part(name).Add("body", body, BodyColour ?? ctx.Palette.Alumina);
        if (lid > 0)
        {
            part = part.Add("lid", Feature.Extrude(Plan(), Workplane.XY.Offset(a - lid), lid, new ExtrudeOptions(Name: "lid")), LidColour ?? ctx.Palette.CeramicPackage);
        }
        else if (LidColour is not null)
        {
            throw new ArgumentException($"{Family}: a lid colour is given, but no lid.");
        }

        var terminals = new List<TerminalSpec>();
        for (int i = 0; i < 4; i++)
        {
            string pin = (i + 1).ToString(CultureInfo.InvariantCulture);
            part = part.Add($"pin{pin}", pins[i], ctx.Palette.Gold);
            terminals.Add(new TerminalSpec(pin, $"pin{pin}"));
        }

        return new PackageBuild(part, Envelope.Centred(spanX, spanY, a), terminals);
    }

    private static Vec2 Rotate(Vec2 p, Angle by)
    {
        double c = Math.Cos(by.Radians), s = Math.Sin(by.Radians);
        return new Vec2((p.X * c) - (p.Y * s), (p.X * s) + (p.Y * c));
    }
}
