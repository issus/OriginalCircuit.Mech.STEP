using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>The safety vent stamped into the top of an aluminium electrolytic's can.</summary>
public enum VentShape
{
    /// <summary>A plain top.</summary>
    None,

    /// <summary>A cross: four arms at right angles.</summary>
    Cross,

    /// <summary>A Y: three arms 120° apart, one pointing along +Y.</summary>
    Y,

    /// <summary>A K: an upright stem on the left, with two arms from its middle to the right.</summary>
    K,
}

/// <summary>
/// Surface-mount aluminium electrolytic capacitors (V-chip): an aluminium can of diameter
/// <see cref="D"/> on a square plastic seat plate <see cref="A"/> wide, with two flat terminals
/// running out under the plate to an overall length <see cref="C"/>. Pin 1 (positive) is on the
/// left, where the plate's corners are chamfered; the can's top is printed dark over the
/// negative half. Names follow the Panasonic drawings, with <see cref="H"/> the overall height.
/// </summary>
public sealed record AluminiumElectrolytic : PackageTemplate
{
    /// <inheritdoc/>
    public override string Family => "CAPAE";

    /// <summary>D: the can diameter.</summary>
    public Dim D { get; init; }

    /// <summary>H: the overall height above the seating plane.</summary>
    public Dim H { get; init; }

    /// <summary>A: the seat plate's side (square).</summary>
    public Dim A { get; init; }

    /// <summary>C: the overall length over the terminals (X).</summary>
    public Dim C { get; init; }

    /// <summary>W: the terminal width.</summary>
    public Dim W { get; init; }

    /// <summary>P: the gap between the terminals' inner ends.</summary>
    public Dim P { get; init; }

    /// <summary>The terminal thickness.</summary>
    public Dim? TerminalThickness { get; init; }

    /// <summary>The seat plate's height.</summary>
    public Dim? PlateHeight { get; init; }

    /// <summary>The size of the chamfers on the seat plate's positive corners.</summary>
    public Dim? PlateChamfer { get; init; }

    /// <summary>The radius rounding the can's top edge.</summary>
    public Dim? TopRound { get; init; }

    /// <summary>The radius of the sealing groove rolled round the can near its foot (0 for none).</summary>
    public Dim? GrooveRadius { get; init; }

    /// <summary>The vent stamped into the can's top (default a cross for ϕD of 8 and more, else none).</summary>
    public VentShape? Vent { get; init; }

    /// <summary>The width of the vent's scored arms (default 0.03ϕD, 0.1 to 0.4).</summary>
    public Dim? VentWidth { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        double d = ctx.Positive("D", D), h = ctx.Positive("H", H), a = ctx.Positive("A", A), c = ctx.Positive("C", C);
        double w = ctx.Positive("W", W), p = ctx.Positive("P", P);
        double t = ctx.Use("terminal thickness", TerminalThickness, 0.15, "typical terminal strip");
        double plate = ctx.Use("plate height", PlateHeight, Math.Min(1.0, 0.12 * h), "12 % of the height, at most 1.0");
        double chamfer = ctx.Use("plate chamfer", PlateChamfer, 0.12 * a, "12 % of the plate");
        double r = d / 2, round = ctx.Use("top round", TopRound, Math.Min(0.4, 0.06 * d), "rolled can edge");
        double groove = ctx.Use("groove radius", GrooveRadius, Math.Min(0.25, 0.04 * d), "sealing groove");
        if (!(p / 2 < a / 2) || !(c / 2 > p / 2) || !(h > plate + (2 * round) + (4 * groove)) || !(w < a - (2 * chamfer)))
        {
            throw new ArgumentException("CAPAE: the terminals, plate and can do not fit together (check P < A < C, W and the height).");
        }

        string name = Name ?? string.Create(CultureInfo.InvariantCulture, $"CAPAE{Math.Round(a * 100):0}X{Math.Round(h * 100):0}");

        // The seat plate, its positive (left) corners chamfered, with the terminals flush in its underside.
        double s = a / 2;
        Solid seat = Feature.Extrude(Profile.Polygon([new(-s + chamfer, -s), new(s, -s), new(s, s), new(-s + chamfer, s), new(-s, s - chamfer), new(-s, -s + chamfer)]),
            Workplane.XY, plate, new ExtrudeOptions(Name: "seat plate"));
        Solid terminal = Shapes.FlatLead(p / 2, c / 2, t, w, "terminal");
        Solid pin1 = Shapes.Place(terminal, PackageSide.Left, 0), pin2 = terminal;
        seat = seat.Subtract(pin1).Subtract(pin2);

        // The can: revolved from its meridian, with a rounded foot, the sealing groove and the rolled top.
        double foot = Math.Min(0.2, round), zg = plate + Math.Max(0.15 * (h - plate), (2 * groove) + foot + 0.05), top = h;
        ProfileBuilder m = Profile.Begin(new Vec2(0, plate)).LineTo(new Vec2(r - foot, plate))
            .ArcTo(new Vec2(r, plate + foot), new Vec2(r - foot, plate + foot));
        if (groove > 0)
        {
            m = m.LineTo(new Vec2(r, zg - groove)).ArcTo(new Vec2(r, zg + groove), new Vec2(r, zg), clockwise: true, name: "groove");
        }

        Profile meridian = m.LineTo(new Vec2(r, top - round)).ArcTo(new Vec2(r - round, top), new Vec2(r - round, top - round), name: "rim")
            .LineTo(new Vec2(0, top), "top").Close("axis");
        Solid can = Feature.Revolve(meridian, Workplane.XZ, Vec2.Zero, Vec2.UnitY, name: "can");

        // The negative half of the top printed dark: a segment of the top disc on the right.
        double rt = r - round - 0.05, x0 = 0.1 * r;
        if (rt > x0)
        {
            double y0 = Math.Sqrt((rt * rt) - (x0 * x0));
            Profile mark = Profile.Begin(new Vec2(x0, -y0)).ArcTo(new Vec2(x0, y0), Vec2.Zero).Close();
            can = ctx.Cosmetic("polarity mark", can, x => x.Imprint(mark, Workplane.XY.Offset(top), "polarity mark")
                .Paint(Faces.Of("polarity mark").Role(FaceRole.Imprint), ctx.Palette.CanMarking));
        }

        // The vent: scored arms within the flat of the top, printed dark like the marking.
        VentShape vent = Vent ?? (d >= 8 - 1e-9 ? VentShape.Cross : VentShape.None);
        if (vent != VentShape.None)
        {
            double vw = ctx.Use("vent width", VentWidth, Math.Clamp(0.03 * d, 0.1, 0.4), "pressed score"), arm = 0.7 * (r - round);
            if (!(vw > 0) || !(vw < arm / 2))
            {
                throw new ArgumentException($"CAPAE: a vent {vw} wide does not fit on the top (ϕ{2 * (r - round):0.###} flat).");
            }

            Profile score = VentOutline(vent, arm, vw);
            can = ctx.Cosmetic("vent", can, x => x.Imprint(score, Workplane.XY.Offset(top), "vent")
                .Paint(Faces.Of("vent").Role(FaceRole.Imprint), ctx.Palette.CanMarking));
        }

        Part part = new Part(name).Add("can", can, ctx.Palette.Aluminium).Add("seat plate", seat, ctx.Palette.SeatPlate)
            .Add("pin1", pin1, ctx.Palette.Tin).Add("pin2", pin2, ctx.Palette.Tin);
        double halfX = Math.Max(c, Math.Max(a, d)) / 2, halfY = Math.Max(a, d) / 2;
        return new PackageBuild(part, new Envelope(new Box3(new Vec3(-halfX, -halfY, 0), new Vec3(halfX, halfY, h))),
            [new("1", "pin1", "+"), new("2", "pin2", "-")]);
    }

    /// <summary>
    /// A vent's outline, centred on the top: arms <paramref name="arm"/> long from the centre
    /// (the K's strokes reach as far) and <paramref name="width"/> wide.
    /// </summary>
    private static Profile VentOutline(VentShape shape, double arm, double width)
    {
        double h = width / 2;
        if (shape == VentShape.K)
        {
            // An upright stem left of centre and two arms from its middle out to the right.
            static Profile Bar(Vec2 from, Vec2 to, double w)
            {
                Vec2 along = to - from;
                return Profile.Rect(along.Length, w).Rotated(Angle.Rad(Math.Atan2(along.Y, along.X))).Translated((from + to) * 0.5);
            }

            double x0 = -0.4 * arm, y = 0.9 * arm;
            var junction = new Vec2(x0, 0);
            return Bar(new Vec2(x0, -y), new Vec2(x0, y), width)
                .Union(Bar(junction, new Vec2(0.5 * arm, y), width))
                .Union(Bar(junction, new Vec2(0.5 * arm, -y), width));
        }

        // Equal arms round the centre: each arm's two tip corners, then the corner where its
        // edge meets the next arm's, on the bisector h / sin(half the angle between) out.
        int n = shape == VentShape.Y ? 3 : 4;
        double step = 2 * Math.PI / n, first = Math.PI / 2, inner = h / Math.Sin(step / 2);
        var points = new List<Vec2>();
        for (int i = 0; i < n; i++)
        {
            double a = first + (i * step);
            Vec2 u = new(Math.Cos(a), Math.Sin(a)), across = new(-u.Y, u.X);
            points.Add((u * arm) - (across * h));
            points.Add((u * arm) + (across * h));
            points.Add(new Vec2(Math.Cos(a + (step / 2)), Math.Sin(a + (step / 2))) * inner);
        }

        return Profile.Polygon(points);
    }

    /// <summary>
    /// A standard can size, diameter × height: 4 × 5.4, 5 × 5.4, 6.3 × 5.4, 6.3 × 7.7, 8 × 6.2,
    /// 8 × 10.2, 10 × 10.2 (typical Panasonic seat plates and terminals).
    /// </summary>
    public static AluminiumElectrolytic Can(double diameter, double height)
    {
        (double a, double c, double w, double p) = (diameter, height) switch
        {
            (4, 5.4) => (4.3, 5.1, 0.65, 1.0),
            (5, 5.4) => (5.3, 6.1, 0.65, 1.5),
            (6.3, 5.4) or (6.3, 7.7) => (6.6, 7.4, 0.65, 1.8),
            (8, 6.2) => (8.3, 9.0, 0.90, 2.2),
            (8, 10.2) => (8.3, 9.0, 0.90, 3.1),
            (10, 10.2) => (10.3, 11.0, 0.90, 4.6),
            _ => throw new ArgumentOutOfRangeException(nameof(diameter), $"{diameter} x {height}", "Not a standard V-chip can size."),
        };
        return new AluminiumElectrolytic
        {
            D = Dim.Range(diameter - 0.5, diameter + 0.5, diameter), H = Dim.Range(height - 0.3, height + 0.3, height),
            A = Dim.Range(a - 0.2, a + 0.2, a), C = Dim.Range(c - 0.2, c + 0.2, c), W = Dim.Range(w - 0.15, w + 0.15, w), P = p,
        };
    }
}

/// <summary>How a wire-wound power inductor is built.</summary>
public enum InductorStyle
{
    /// <summary>A shielded inductor: a ferrite block (corners chamfered) with L-shaped terminals at its ends.</summary>
    Shielded,

    /// <summary>An unshielded drum core: a square base plate, the copper winding, and a round top flange.</summary>
    Unshielded,
}

/// <summary>
/// SMD wire-wound power inductors, L × W × H, with a terminal under each end (pin 1 on the
/// left): shielded (a ferrite block whose terminals run up its end faces) or unshielded (a drum
/// core: square base plate, exposed copper winding, round top flange).
/// </summary>
public sealed record WireWoundInductor : PackageTemplate
{
    /// <summary>Shielded or unshielded.</summary>
    public InductorStyle Style { get; init; } = InductorStyle.Shielded;

    /// <inheritdoc/>
    public override string Family => "INDM";

    /// <summary>L: the length over the terminals (X).</summary>
    public Dim L { get; init; }

    /// <summary>W: the width (Y).</summary>
    public Dim W { get; init; }

    /// <summary>H: the height.</summary>
    public Dim H { get; init; }

    /// <summary>The terminal width (Y).</summary>
    public Dim TerminalWidth { get; init; }

    /// <summary>The terminal's contact length under the body, from the end.</summary>
    public Dim TerminalLength { get; init; }

    /// <summary>The terminal thickness.</summary>
    public Dim? TerminalThickness { get; init; }

    /// <summary>How far a shielded inductor's terminals run up its end faces.</summary>
    public Dim? TerminalHeight { get; init; }

    /// <summary>The chamfer on the body's (or base plate's) vertical corners.</summary>
    public Dim? CornerChamfer { get; init; }

    /// <summary>An unshielded inductor's base plate height.</summary>
    public Dim? BaseHeight { get; init; }

    /// <summary>An unshielded inductor's top flange diameter.</summary>
    public Dim? FlangeDiameter { get; init; }

    /// <summary>An unshielded inductor's winding diameter.</summary>
    public Dim? WindingDiameter { get; init; }

    /// <summary>The radius rounding the top edges.</summary>
    public Dim? TopRound { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        double l = ctx.Positive("L", L), w = ctx.Positive("W", W), h = ctx.Positive("H", H);
        double b = ctx.Positive("terminal width", TerminalWidth), tl = ctx.Positive("terminal length", TerminalLength);
        double t = ctx.Use("terminal thickness", TerminalThickness, 0.10, "typical terminal strip");
        double k = ctx.Use("corner chamfer", CornerChamfer, 0.1 * Math.Min(l, w), "10 % of the smaller side");
        if (!(b < w - (2 * k)) || !(tl < l / 2))
        {
            throw new ArgumentException("INDM: the terminals must fit within the body's flat end faces and less than half its length.");
        }

        string name = Name ?? string.Create(CultureInfo.InvariantCulture, $"INDM{Math.Round(l * 100):0}X{Math.Round(w * 100):0}X{Math.Round(h * 100):0}");
        Profile outline = Profile.ChamferedRect(l, w, k);
        double rise = Style == InductorStyle.Shielded ? ctx.Use("terminal height", TerminalHeight, 0.35 * h, "a third of the way up the ends") : 0;
        double base_ = Style == InductorStyle.Unshielded ? ctx.Use("base height", BaseHeight, 0.2 * h, "a fifth of the height") : h;

        // The right terminal: a pad under the end, and (shielded) a strip up the end face.
        double x = l / 2;
        List<Vec2> section = rise > t
            ? [new(x - tl, 0), new(x, 0), new(x, rise), new(x - t, rise), new(x - t, t), new(x - tl, t)]
            : [new(x - tl, 0), new(x, 0), new(x, t), new(x - tl, t)];
        Solid pin2 = Feature.Extrude(Profile.Polygon(section), Workplane.XZ, b, new ExtrudeOptions(Name: "terminal")).Translated(new Vec3(0, b / 2, 0));
        Solid pin1 = Shapes.Place(pin2, PackageSide.Left, 0);

        Solid core = Feature.Extrude(outline, Workplane.XY, Math.Min(base_, h), new ExtrudeOptions(Name: "core"));
        core = core.Subtract(pin1).Subtract(pin2);
        double round = ctx.Use("top round", TopRound, Math.Min(0.2, 0.04 * Math.Min(Math.Min(l, w), h)), "proportional to the body");
        Part part = new Part(name);
        if (Style == InductorStyle.Shielded)
        {
            core = Shapes.Round(ctx, core, Edges.Of(Faces.Of("core").Role(FaceRole.EndCap)), round, "top round");
            part = part.Add("body", core, ctx.Palette.Ferrite);
        }
        else
        {
            double flange = ctx.Use("flange diameter", FlangeDiameter, 0.95 * Math.Min(l, w), "just inside the base plate");
            double winding = ctx.Use("winding diameter", WindingDiameter, 0.82 * flange, "most of the flange");
            double cap = 0.2 * h;
            if (!(base_ + cap < h) || !(winding < flange))
            {
                throw new ArgumentException("INDM: the base plate, winding and flange do not fit the height or each other.");
            }

            Solid Disc(double diameter, double z0, double z1, string feature) =>
                Feature.Extrude(Profile.Circle(diameter / 2), Workplane.XY.Offset(z0), z1 - z0, new ExtrudeOptions(Name: feature));
            Solid top = Disc(flange, h - cap, h, "flange");
            top = Shapes.Round(ctx, top, Edges.Of(Faces.Of("flange").Role(FaceRole.EndCap)), round, "top round");
            part = part.Add("base", core, ctx.Palette.Ferrite).Add("winding", Disc(winding, base_, h - cap, "winding"), ctx.Palette.Copper)
                .Add("flange", top, ctx.Palette.Ferrite);
        }

        part = part.Add("pin1", pin1, ctx.Palette.Tin).Add("pin2", pin2, ctx.Palette.Tin);
        return new PackageBuild(part, Envelope.Centred(l, w, h), [new("1", "pin1"), new("2", "pin2")]);
    }

    /// <summary>A shielded inductor <paramref name="size"/> square and <paramref name="height"/> tall, with proportional terminals.</summary>
    public static WireWoundInductor Shielded(double size, double height) => new()
    {
        Style = InductorStyle.Shielded,
        L = Dim.Range(size - 0.2, size + 0.2, size), W = Dim.Range(size - 0.2, size + 0.2, size), H = Dim.Range(height - 0.2, height, height - 0.1),
        TerminalWidth = Dim.Assumed(Math.Round(0.4 * size, 2), "proportional to the body"), TerminalLength = Dim.Assumed(Math.Round(0.22 * size, 2), "proportional to the body"),
    };

    /// <summary>An unshielded drum-core inductor <paramref name="length"/> × <paramref name="width"/> and <paramref name="height"/> tall (CD54: 5.8 × 5.2 × 4.5).</summary>
    public static WireWoundInductor Unshielded(double length, double width, double height) => new()
    {
        Style = InductorStyle.Unshielded,
        L = Dim.Range(length - 0.3, length + 0.3, length), W = Dim.Range(width - 0.3, width + 0.3, width), H = Dim.Range(height - 0.3, height, height - 0.15),
        TerminalWidth = Dim.Assumed(Math.Round(0.4 * width, 2), "proportional to the body"), TerminalLength = Dim.Assumed(Math.Round(0.25 * length, 2), "proportional to the body"),
    };
}
