using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>The leadframeless moulded chips the moulded-capacitor templates share.</summary>
internal static class LeadframelessChip
{
    /// <summary>The moulding's colour and its anode band's, by dielectric.</summary>
    public static (Appearance Body, Appearance Band) Colours(BuildContext ctx, CapacitorDielectric dielectric) => dielectric switch
    {
        CapacitorDielectric.Polymer => (ctx.Palette.Epoxy, ctx.Palette.Band),
        CapacitorDielectric.Niobium => (Appearance.FromHex("#E07B24", "niobium orange"), Appearance.FromHex("#5A3214", "anode band")),
        _ => (ctx.Palette.Tantalum, Appearance.FromHex("#6B4A1E", "anode band")),
    };

    /// <summary>
    /// An MLCC-style chip in the box from (<paramref name="x0"/>, <paramref name="y0"/>,
    /// <paramref name="z0"/>) to (<paramref name="x1"/>, <paramref name="y1"/>, <paramref name="z1"/>):
    /// a plated cap <paramref name="cap"/> long over each end, and between them the moulding, inset
    /// by the plating's thickness <paramref name="t"/> on every side, its top perimeter rounded.
    /// </summary>
    public static (Solid Moulding, Solid Cap1, Solid Cap2) Plated(BuildContext ctx, double x0, double x1, double y0, double y1, double z0, double z1,
        double cap, double t, double round, string name)
    {
        double length = x1 - x0, width = y1 - y0, height = z1 - z0;
        if (!(t > 0) || !(t < Math.Min(width, height) / 2) || !(cap > t) || !(2 * cap < length) || round < 0 || !(round < Math.Min(width, height - (2 * t)) / 2))
        {
            throw new ArgumentException($"{name}: plated caps {cap} long and {t} thick must be longer than they are thick and not meet on the {length:0.###} × {width:0.###} × {height:0.###} chip, its round ({round}) under half its moulding's section.");
        }

        Solid cap1 = Primitives.Box(new Vec3(x0, y0, z0), new Vec3(x0 + cap, y1, z1), name: "cap");
        Solid cap2 = Primitives.Box(new Vec3(x1 - cap, y0, z0), new Vec3(x1, y1, z1), name: "cap");
        Solid moulding = Feature.Extrude(Profile.Rect(length - (2 * cap), width - (2 * t), new Vec2((x0 + x1) / 2, (y0 + y1) / 2)),
            Workplane.XY.Offset(z0 + t), height - (2 * t), new ExtrudeOptions(Name: "body"));
        moulding = Shapes.Round(ctx, moulding, Edges.Of(Faces.Of("body").Role(FaceRole.EndCap)), round, "top round");
        return (moulding, cap1, cap2);
    }
}

/// <summary>What chips a <see cref="StackedCapacitor"/> holds.</summary>
public enum StackedChip
{
    /// <summary>MLCC-style chips with plated caps over their ends (Vishay EE chips, in the E stacks).</summary>
    PlatedCap,

    /// <summary>Plain moulded blocks, their end plates hidden under the frames (Vishay M1 chips, in the M2 stack).</summary>
    Plain,
}

/// <summary>
/// Stacked moulded chip capacitors (Vishay T54 M2, E2, E3, E4, E6, 3E, 6E): <see cref="Rows"/>
/// high by <see cref="Columns"/> across of discrete chips, held at each end by a metal frame. Each
/// frame is a plate <see cref="F"/> wide up the end, folded <see cref="S"/> long under the
/// bottom and over the top. The anode (pin 1, "+") is the frame on the left (−X).
/// </summary>
/// <remarks>
/// <para>
/// Centred in X and Y, Z = 0 on the board. L × W × H is the overall size. The frames are
/// <see cref="FrameThickness"/> thick; the chips stand <see cref="EndGap"/> in from them along X,
/// on the bottom folds and under the top folds, <see cref="RowGap"/> apart in height and
/// <see cref="ColumnGap"/> apart across, sharing the room equally.
/// </para>
/// <para>
/// Each frame's end plate has a pressed dimple over each chip it covers: a disc
/// <see cref="DimpleDiameter"/> across, pressed <see cref="DimpleDepth"/> in from the outside
/// and standing as far proud inside. A chip whose dimple would pass the plate's edge has none.
/// Each top-row chip carries the anode band on its top, at the anode end, just clear of the
/// frame's top fold. The seating contact is each frame's bottom fold.
/// </para>
/// </remarks>
public sealed record StackedCapacitor : PackageTemplate
{
    /// <inheritdoc/>
    public override string Family => "CAPMP-stack";

    /// <summary>The dielectric (sets the colours; default polymer).</summary>
    public CapacitorDielectric Dielectric { get; init; } = CapacitorDielectric.Polymer;

    /// <summary>L: the overall length over the frames (X).</summary>
    public Dim L { get; init; }

    /// <summary>W: the overall width (Y).</summary>
    public Dim W { get; init; }

    /// <summary>H: the overall height, over the frames' folds.</summary>
    public Dim H { get; init; }

    /// <summary>F: the frames' width (W2 on Vishay's drawing).</summary>
    public Dim F { get; init; }

    /// <summary>S: the frames' folds' length under the bottom and over the top, from the end (P on Vishay's drawing).</summary>
    public Dim S { get; init; }

    /// <summary>The number of chips stacked in height (default 1).</summary>
    public int Rows { get; init; } = 1;

    /// <summary>The number of chips side by side across Y (default 1).</summary>
    public int Columns { get; init; } = 1;

    /// <summary>What chips the frames hold (default plated-cap chips).</summary>
    public StackedChip Chips { get; init; }

    /// <summary>The frames' thickness (default 0.15).</summary>
    public Dim? FrameThickness { get; init; }

    /// <summary>The gap along X between each frame and the chips' ends (default 0.20).</summary>
    public Dim? EndGap { get; init; }

    /// <summary>The gap between rows of chips (default 0.10).</summary>
    public Dim? RowGap { get; init; }

    /// <summary>The gap between columns of chips (default 0.20).</summary>
    public Dim? ColumnGap { get; init; }

    /// <summary>Plated-cap chips: each cap's length over its chip's end (default min(1.3, 0.2 × the chip's length)).</summary>
    public Dim? ChipCapLength { get; init; }

    /// <summary>Plated-cap chips: the caps' plating thickness (default 0.05).</summary>
    public Dim? ChipCapThickness { get; init; }

    /// <summary>The frames' dimples' diameter (default 1.5).</summary>
    public Dim? DimpleDiameter { get; init; }

    /// <summary>How far each dimple is pressed in (default 0.05; 0 for none).</summary>
    public Dim? DimpleDepth { get; init; }

    /// <summary>The radius rounding each chip's top perimeter (default 0.05).</summary>
    public Dim? TopRound { get; init; }

    /// <summary>The width of the anode band on each top chip (default 15 % of the chip's moulding; 0 for none).</summary>
    public Dim? BandWidth { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        const string kind = "CAPMP-stack";
        double l = ctx.Positive("L", L), w = ctx.Positive("W", W), h = ctx.Positive("H", H), f = ctx.Positive("F", F), s = ctx.Positive("S", S);
        int rows = Rows, cols = Columns;
        if (rows < 1 || cols < 1)
        {
            throw new ArgumentException($"{kind}: give at least one row ({rows}) and one column ({cols}) of chips.");
        }

        double ft = ctx.Use("frame thickness", FrameThickness, 0.15, "typical frame");
        double endGap = ctx.Use("end gap", EndGap, 0.20, "between the frame and the chips");
        double rowGap = rows > 1 ? ctx.Use("row gap", RowGap, 0.10, "between stacked chips") : 0;
        double colGap = cols > 1 ? ctx.Use("column gap", ColumnGap, 0.20, "between chips side by side") : 0;
        double round = ctx.Use("top round", TopRound, 0.05, "slightly rounded moulding");
        if ((rows == 1 && RowGap is not null) || (cols == 1 && ColumnGap is not null))
        {
            throw new ArgumentException($"{kind}: a gap is given between rows or columns there are not.");
        }

        if (!(ft > 0) || !(s > ft) || !(s < l / 2) || f > w + 1e-9 || !(2 * ft < h))
        {
            throw new ArgumentException($"{kind}: the frames ({f} wide, {ft} thick, folds {s} long) must fold past their thickness, not meet, and fit the {w} × {h} end.");
        }

        // The chips' size: the room between the frames and folds, shared out.
        double bx = (l / 2) - ft - endGap;
        double bh = (h - (2 * ft) - ((rows - 1) * rowGap)) / rows, bw = (w - ((cols - 1) * colGap)) / cols;
        if (endGap < 0 || rowGap < 0 || colGap < 0 || !(bx > 0) || !(bh > 0) || !(bw > 0))
        {
            throw new ArgumentException($"{kind}: no room for {rows} × {cols} chips between the frames.");
        }

        bool capped = Chips == StackedChip.PlatedCap;
        double cap = 0, capT = 0;
        if (capped)
        {
            cap = ctx.Use("chip cap length", ChipCapLength, ChipLed.Round2(Math.Min(1.3, 0.2 * 2 * bx)), "as on an EE chip");
            capT = ctx.Use("chip cap thickness", ChipCapThickness, 0.05, "typical plating");
        }
        else if (ChipCapLength is not null || ChipCapThickness is not null)
        {
            throw new ArgumentException($"{kind}: plain chips have no caps.");
        }

        double dimple = ctx.Use("dimple diameter", DimpleDiameter, 1.5, "pressed into the frame");
        double press = ctx.Use("dimple depth", DimpleDepth, 0.05, "pressed into the frame");
        if (press < 0 || !(press < ft) || !(press < endGap) || !(dimple > 0))
        {
            throw new ArgumentException($"{kind}: a dimple ({dimple} across, {press} deep) must be shallower than the frame ({ft}) and the gap to the chips ({endGap}).");
        }

        (Appearance colour, Appearance bandColour) = LeadframelessChip.Colours(ctx, Dielectric);
        string name = Name ?? string.Create(CultureInfo.InvariantCulture, $"CAPMP-{l:0.0}x{w:0.0}x{h:0.0}-{rows}x{cols}");
        var part = new Part(name);

        // The anode band runs from just clear of the top fold.
        double bandFrom = Math.Max((-l / 2) + s, capped ? -bx + cap : -bx + round) + 0.05;
        double bandDefault = ChipLed.Round2(0.15 * 2 * (capped ? bx - cap : bx));
        double band = ctx.Use("band width", BandWidth, bandDefault, "15 % of the chip's moulding");
        double Z(int r) => ft + (r * (bh + rowGap));
        double Y(int c) => (-w / 2) + (c * (bw + colGap));
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                double z0 = Z(r), y0 = Y(c);
                string chip = string.Create(CultureInfo.InvariantCulture, $"chip {(r * cols) + c + 1}");
                Solid moulding;
                Solid? cap1 = null, cap2 = null;
                if (capped)
                {
                    (moulding, cap1, cap2) = LeadframelessChip.Plated(ctx, -bx, bx, y0, y0 + bw, z0, z0 + bh, cap, capT, round, kind);
                }
                else
                {
                    moulding = Primitives.Box(new Vec3(-bx, y0, z0), new Vec3(bx, y0 + bw, z0 + bh), name: "body");
                    moulding = Shapes.Round(ctx, moulding, Edges.Of(Faces.Of("body").Normal(Vec3.UnitZ)), round, "top round");
                }

                if (r == rows - 1 && band > 0)
                {
                    double top = z0 + bh - (capped ? capT : 0), inset = (capped ? capT : 0) + round + 0.05;
                    double to = Math.Min(bandFrom + band, 0);
                    if (!(to > bandFrom) || !(bw / 2 > inset))
                    {
                        throw new ArgumentException($"{kind}: the anode band ({band}) does not fit on the top chips clear of the frame's fold.");
                    }

                    moulding = Shapes.Band(ctx, moulding, top, new Vec2(bandFrom, y0 + inset), new Vec2(to, y0 + bw - inset), bandColour, "polarity band");
                }

                part = part.Add(chip, moulding, colour);
                if (cap1 is not null)
                {
                    part = part.Add($"{chip} cap 1", cap1, ctx.Palette.Tin).Add($"{chip} cap 2", cap2!, ctx.Palette.Tin);
                }
            }
        }

        // The frames: the end plate, the folds under and over, and a dimple over each chip.
        Solid Frame(double sign)
        {
            double xo = sign * l / 2, xi = sign * ((l / 2) - ft), xf = sign * ((l / 2) - s);
            Solid frame = Primitives.Box(new Vec3(Math.Min(xo, xi), -f / 2, 0), new Vec3(Math.Max(xo, xi), f / 2, h), name: "frame")
                .Union(Primitives.Box(new Vec3(Math.Min(xo, xf), -f / 2, 0), new Vec3(Math.Max(xo, xf), f / 2, ft), name: "bottom fold"))
                .Union(Primitives.Box(new Vec3(Math.Min(xo, xf), -f / 2, h - ft), new Vec3(Math.Max(xo, xf), f / 2, h), name: "top fold"));
            if (press > 0)
            {
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        double zc = Z(r) + (bh / 2), yc = Y(c) + (bw / 2);
                        if (Math.Abs(yc) + (dimple / 2) > (f / 2) - 0.05 || dimple > bh - 0.1)
                        {
                            continue;
                        }

                        // Pressed in from the outside, standing as far proud inside.
                        Profile disc = Profile.Circle(dimple / 2, new Vec2(yc, zc));
                        double xOut = sign > 0 ? xo - press : xo, xIn = sign > 0 ? xi - press : xi;
                        frame = frame.Subtract(Feature.Extrude(disc, Workplane.YZ.Offset(xOut), press, new ExtrudeOptions(Name: "dimple")))
                            .Union(Feature.Extrude(disc, Workplane.YZ.Offset(xIn), press, new ExtrudeOptions(Name: "dimple")));
                    }
                }
            }

            return frame;
        }

        part = part.Add("pin1", Frame(-1), ctx.Palette.Tin).Add("pin2", Frame(1), ctx.Palette.Tin);
        return new PackageBuild(part, Envelope.Centred(l, w, h), [new("1", "pin1", "+"), new("2", "pin2", "-")]);
    }
}
