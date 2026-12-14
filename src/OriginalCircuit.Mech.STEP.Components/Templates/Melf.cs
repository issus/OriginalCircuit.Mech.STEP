using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>What a MELF part's body is made of.</summary>
public enum MelfBody
{
    /// <summary>Glass, as on MiniMELF and MELF diodes: translucent amber, with a black cathode band.</summary>
    Glass,

    /// <summary>Plastic or epoxy, as on MELF resistors: opaque, with a light band.</summary>
    Plastic,
}

/// <summary>
/// MELF, MiniMELF (SOD-80) and MicroMELF parts: a cylinder of diameter <see cref="D"/> lying along
/// X with a metal end cap <see cref="T"/> long at each end, and an optional band next to the
/// cathode's cap.
/// </summary>
/// <remarks>
/// The part is centred, its axis along X at Z = D/2, so the caps rest on the seating plane at
/// Z = 0. Pin 1 (the cathode on a diode) is the left-hand (−X) cap and the band, if any, is next
/// to it. With <see cref="AnodeFirst"/> the part is turned end for end: the band is next to
/// pin 2, on the right. A cap touches the board along a line, so its terminal's seating contact
/// is its outline in plan, T × D: the area its land must cover.
/// </remarks>
public sealed record Melf : PackageTemplate
{
    /// <inheritdoc/>
    public override string Family => "MELF";

    /// <summary>L: the overall length along X, over the caps.</summary>
    public Dim L { get; init; }

    /// <summary>D: the diameter (of the caps, the largest part).</summary>
    public Dim D { get; init; }

    /// <summary>T: each end cap's length.</summary>
    public Dim T { get; init; }

    /// <summary>The body's diameter between the caps (default <see cref="D"/>; at most D).</summary>
    public Dim? BodyDiameter { get; init; }

    /// <summary>The radius rounding each cap's outer end edge (default min(0.05, 0.05 D); 0 for sharp).</summary>
    public Dim? CapRound { get; init; }

    /// <summary>The width of the band next to the cathode's cap (default 15 % of L; 0 for none, as on a resistor).</summary>
    public Dim? BandWidth { get; init; }

    /// <summary>What the body is made of (default <see cref="MelfBody.Glass"/>).</summary>
    public MelfBody Body { get; init; }

    /// <summary>The body's colour (default the palette's <see cref="Palette.Glass"/> for glass, <see cref="Palette.Epoxy"/> for plastic).</summary>
    public Appearance? BodyColour { get; init; }

    /// <summary>The band's colour (default the palette's <see cref="Palette.Epoxy"/> on glass, <see cref="Palette.Band"/> on plastic).</summary>
    public Appearance? BandColour { get; init; }

    /// <summary>Whether pin 1 is the anode: the part is turned end for end, so the band is next to pin 2.</summary>
    public bool AnodeFirst { get; init; }

    /// <summary>What each pin is, in pin order (default "K", "A" with a band, or "A", "K" with <see cref="AnodeFirst"/>; none without a band).</summary>
    public IReadOnlyList<string>? PinFunctions { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        double l = ctx.Positive("L", L), d = ctx.Positive("D", D), t = ctx.Positive("T", T);
        double half = l / 2, r = d / 2;
        double bodyD = ctx.Use("body diameter", BodyDiameter, d, "the same as the caps");
        double round = ctx.Use("cap round", CapRound, ChipLed.Round2(Math.Min(0.05, 0.05 * d)), "a lightly rounded cap");
        double band = ctx.Use("band width", BandWidth, ChipLed.Round2(0.15 * l), "15 % of the length");
        double inner = half - t;
        if (!(inner > ChipLed.Gap))
        {
            throw new ArgumentException($"{Family}: caps {t} long leave no body between them in the length ({l}).");
        }

        if (!(bodyD > 0) || bodyD > d + 1e-9)
        {
            throw new ArgumentException($"{Family}: the body's diameter ({bodyD}) must be positive and no more than D ({d}).");
        }

        if (round < 0 || !(round < Math.Min(t, r) / 2))
        {
            throw new ArgumentException($"{Family}: the cap round ({round}) must be under half the cap's length and radius ({Math.Min(t, r)}).");
        }

        if (band < 0 || !(band < inner))
        {
            throw new ArgumentException($"{Family}: a band {band} wide must stay in the cathode's half of the body ({inner:0.###}).");
        }

        if (PinFunctions is { } functions && functions.Count != 2)
        {
            throw new ArgumentException($"{Family}: give one pin function per cap (2), not {functions.Count}.");
        }

        // Cylinders along X, extruded from the YZ plane, their axis at Z = D/2.
        Solid Rod(double x0, double x1, double radius, string feature) =>
            Feature.Extrude(Profile.Circle(radius, new Vec2(0, r)), Workplane.YZ.Offset(x0), x1 - x0, new ExtrudeOptions(Name: feature));

        Solid cap = Rod(inner, half, r, "cap");
        cap = Shapes.Round(ctx, cap, Edges.Of(Faces.Of("cap").Normal(Vec3.UnitX)), round, "cap round");
        Solid body = Rod(-inner + band, inner, bodyD / 2, "body");
        Solid? stripe = band > 0 ? Rod(-inner, -inner + band, bodyD / 2, "band") : null;

        (Appearance bodyColour, Appearance bandColour) = Body == MelfBody.Glass
            ? (BodyColour ?? ctx.Palette.Glass, BandColour ?? ctx.Palette.Epoxy)
            : (BodyColour ?? ctx.Palette.Epoxy, BandColour ?? ctx.Palette.Band);

        // With AnodeFirst the part is turned end for end, so the anode (built on the right) is pin 1.
        Solid Turn(Solid s) => AnodeFirst ? s.Transformed(ChipLed.HalfTurn) : s;
        string prefix = band > 0 ? "DIO" : "RES";
        string name = Name ?? string.Create(CultureInfo.InvariantCulture, $"{prefix}MELF{ChipLed.Code(l)}{ChipLed.Code(d)}");
        var part = new Part(name).Add("body", Turn(body), bodyColour);
        if (stripe is not null)
        {
            part = part.Add("band", Turn(stripe), bandColour);
        }

        Solid left = cap.Transformed(ChipLed.HalfTurn), right = cap;
        part = part.Add("pin1", left, ctx.Palette.Tin).Add("pin2", right, ctx.Palette.Tin);
        IReadOnlyList<string>? names = PinFunctions ?? (band > 0 ? (AnodeFirst ? ["A", "K"] : ["K", "A"]) : null);
        IReadOnlyList<Vec2> Plan(double x0, double x1) => [new(x0, -r), new(x1, -r), new(x1, r), new(x0, r)];
        var terminals = new List<TerminalSpec>
        {
            new("1", "pin1", names?[0], Contact: Plan(-half, -inner)),
            new("2", "pin2", names?[1], Contact: Plan(inner, half)),
        };
        return new PackageBuild(part, Envelope.Centred(l, d, d), terminals);
    }
}
