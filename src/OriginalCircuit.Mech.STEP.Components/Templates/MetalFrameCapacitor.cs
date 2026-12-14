using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>
/// Metal-frame multilayer ceramic capacitors (TDK CKG MegaCap, KEMET KPS, Murata KRM): one chip, or
/// two stacked, held between two metal frames. Each frame is a plate up the end of the chip stack,
/// bent in at the bottom into a foot under the body; the chips stand off the board above the feet.
/// </summary>
/// <remarks>
/// <para>
/// Along X, pin 1 the −X frame, centred in X and Y, Z = 0 the seating plane. Each chip fills the
/// length between the frames' inner faces, the full width W, and its share of the height from
/// <see cref="Standoff"/> to T, less <see cref="ChipGap"/> between stacked chips. A chip is rounded
/// on every edge and plated <see cref="ChipBand"/> in from each end, its ends touching the frames.
/// </para>
/// <para>
/// A frame is <see cref="FrameThickness"/> thick and <see cref="FrameWidth"/> wide, from the board
/// to T. Its foot, <see cref="FootWidth"/> wide and as thick as the frame, runs
/// <see cref="FootLength"/> in from the outer end on the seating plane. Beside a foot narrower than
/// the frame, the plate starts at the bend, the foot's top, so only the foot seats.
/// </para>
/// </remarks>
public sealed record MetalFrameCapacitor : PackageTemplate
{
    /// <inheritdoc/>
    public override string Family => "CAPMF";

    /// <summary>L: the length over the frames (X).</summary>
    public Dim L { get; init; }

    /// <summary>W: the width (Y).</summary>
    public Dim W { get; init; }

    /// <summary>T: the overall height from the seating plane.</summary>
    public Dim T { get; init; }

    /// <summary>E: the foot's length from the outer end inward, under the body.</summary>
    public Dim FootLength { get; init; }

    /// <summary>The foot's width across Y (default <see cref="FrameWidth"/>).</summary>
    public Dim? FootWidth { get; init; }

    /// <summary>The frame's width across Y (default W).</summary>
    public Dim? FrameWidth { get; init; }

    /// <summary>The frame's sheet thickness (default 0.1).</summary>
    public Dim? FrameThickness { get; init; }

    /// <summary>The number of chips stacked between the frames: 1 or 2 (default 1).</summary>
    public int Stack { get; init; } = 1;

    /// <summary>The lowest chip's underside above the seating plane (default the frame's thickness plus 0.1).</summary>
    public Dim? Standoff { get; init; }

    /// <summary>The gap between stacked chips (default 0.1).</summary>
    public Dim? ChipGap { get; init; }

    /// <summary>Each chip's termination length from its ends (default min(0.6, 0.2 × the chip's length)).</summary>
    public Dim? ChipBand { get; init; }

    /// <summary>The radius rounding each chip's edges (default 6 % of the smaller of the chip's width and height).</summary>
    public Dim? EdgeRound { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        double l = ctx.Positive("L", L), w = ctx.Positive("W", W), t = ctx.Positive("T", T), e = ctx.Positive("foot length", FootLength);
        double ft = ctx.Use("frame thickness", FrameThickness, 0.1, "typical metal frame");
        double fw = ctx.Use("frame width", FrameWidth, w, "the full width");
        double footW = ctx.Use("foot width", FootWidth, fw, "the frame's width");
        if (Stack is not (1 or 2))
        {
            throw new ArgumentException($"{Family}: a stack of {Stack} chips; 1 or 2 are made.");
        }

        double standoff = ctx.Use("standoff", Standoff, ChipLed.Round2(ft + 0.1), "just clear of the feet");
        double gap = Stack == 1 ? 0 : ctx.Use("chip gap", ChipGap, 0.1, "a small gap between the chips");
        if (Stack == 1 && ChipGap is not null)
        {
            throw new ArgumentException($"{Family}: a chip gap is given for a single chip.");
        }

        double half = l / 2, inner = half - ft, chipL = 2 * inner;
        if (!(ft > 0) || !(chipL > 0) || !(fw > 0) || fw > w || !(footW > 0) || footW > fw)
        {
            throw new ArgumentException($"{Family}: the frames ({ft} thick, {fw} wide, feet {footW} wide) must leave room between them in L ({l}), be no wider than W ({w}), and the feet no wider than the frames.");
        }

        if (!(e > ft) || e > half)
        {
            throw new ArgumentException($"{Family}: a foot ({e}) must reach past the frame ({ft}) and no further than half the length ({half}).");
        }

        double chipH = (t - standoff - (gap * (Stack - 1))) / Stack;
        if (standoff < ft || !(standoff < t) || gap < 0 || !(chipH > 0))
        {
            throw new ArgumentException($"{Family}: the chips must stand clear of the feet (standoff {standoff}, feet {ft} thick) and fit under T ({t}) with the gap ({gap}) between them.");
        }

        double band = ctx.Use("chip band", ChipBand, ChipLed.Round2(Math.Min(0.6, 0.2 * chipL)), "typical for large MLCCs");
        double round = ctx.Use("edge round", EdgeRound, ChipLed.Round2(0.06 * Math.Min(w, chipH)), "6 % of the chip's smaller section side");
        if (!(band > 0) || !(band < inner) || round < 0 || !(round < Math.Min(w, chipH) / 2))
        {
            throw new ArgumentException($"{Family}: each chip's termination ({band}) must be shorter than half the chip ({inner}), and its round ({round}) less than half its smaller section side.");
        }

        // The frames: a plate up the end from the bend, and the foot under it, one piece.
        Solid Frame(double sign)
        {
            double x0 = sign * half, x1 = sign * inner, xf = sign * (half - e);
            Solid plate = Primitives.Box(new Vec3(Math.Min(x0, x1), -fw / 2, ft), new Vec3(Math.Max(x0, x1), fw / 2, t), name: "frame");
            Solid foot = Primitives.Box(new Vec3(Math.Min(x0, xf), -footW / 2, 0), new Vec3(Math.Max(x0, xf), footW / 2, ft), name: "foot");
            return plate.Union(foot);
        }

        string name = Name ?? string.Create(CultureInfo.InvariantCulture, $"{Family}{ChipLed.Code(l)}{ChipLed.Code(w)}X{Math.Round(t * 100):0}");
        var part = new Part(name);
        for (int k = 0; k < Stack; k++)
        {
            double z0 = standoff + (k * (chipH + gap));
            Solid block = Primitives.Box(new Vec3(-inner, -w / 2, z0), new Vec3(inner, w / 2, z0 + chipH), name: "chip");
            if (round > 0)
            {
                block = Shapes.Round(ctx, block, Edges.All, Math.Min(round, 0.45 * band), "edge round");
            }

            double a = inner - band;
            Solid body = block.CutPlane(new Vec3(a, 0, 0), Vec3.UnitX).CutPlane(new Vec3(-a, 0, 0), -Vec3.UnitX);
            Solid left = block.CutPlane(new Vec3(-a, 0, 0), Vec3.UnitX), right = block.CutPlane(new Vec3(a, 0, 0), -Vec3.UnitX);
            string chip = Stack == 1 ? "chip" : string.Create(CultureInfo.InvariantCulture, $"chip {k + 1}");
            part = part.Add(chip, body, ctx.Palette.Ceramic).Add($"{chip} end 1", left, ctx.Palette.Tin).Add($"{chip} end 2", right, ctx.Palette.Tin);
        }

        part = part.Add("pin1", Frame(-1), ctx.Palette.Tin).Add("pin2", Frame(1), ctx.Palette.Tin);
        return new PackageBuild(part, Envelope.Centred(l, w, t), [new("1", "pin1"), new("2", "pin2")]);
    }
}
