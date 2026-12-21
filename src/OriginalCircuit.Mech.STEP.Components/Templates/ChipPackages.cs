using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>What a chip passive is, which sets its construction and colours.</summary>
public enum ChipKind
{
    /// <summary>A thick-film resistor: alumina substrate, black overcoat, terminations wrapped round the ends.</summary>
    Resistor,

    /// <summary>A multilayer ceramic capacitor: a rounded ceramic block with plated ends.</summary>
    Capacitor,

    /// <summary>A multilayer chip inductor or ferrite bead: as a capacitor, in ferrite.</summary>
    Inductor,

    /// <summary>
    /// A ceramic chip fuse, such as a square end-block fuse (Bel 0680L, 0678L): as a capacitor, a
    /// white ceramic block whose ends are plated silver, the plating flush with the ceramic.
    /// </summary>
    Fuse,
}

/// <summary>
/// Chip resistors, capacitors and inductors (EIA 0201 to 2512): L × W × T with a termination at
/// each end, pin 1 on the left. Capacitors and inductors are a block rounded on every edge and
/// split into the body and two end caps; resistors are an alumina substrate under a black
/// overcoat with C-shaped terminations reaching <see cref="Band"/> along the top and
/// <see cref="BandBottom"/> along the underside. The default name is the IPC-7351 one
/// (RESC1608X45, CAPC2012X125, INDC1608X80).
/// </summary>
public sealed record ChipPassive : PackageTemplate
{
    /// <summary>Resistor, capacitor or inductor.</summary>
    public ChipKind Kind { get; init; }

    /// <inheritdoc/>
    public override string Family => Kind switch { ChipKind.Resistor => "RESC", ChipKind.Inductor => "INDC", ChipKind.Fuse => "FUSC", _ => "CAPC" };

    /// <summary>L: the length over the terminations (X).</summary>
    public Dim L { get; init; }

    /// <summary>W: the width (Y).</summary>
    public Dim W { get; init; }

    /// <summary>T: the height.</summary>
    public Dim T { get; init; }

    /// <summary>The termination length from each end (along the top for a resistor).</summary>
    public Dim Band { get; init; }

    /// <summary>A resistor's termination length along the underside (default <see cref="Band"/>).</summary>
    public Dim? BandBottom { get; init; }

    /// <summary>The radius rounding the edges (a capacitor's or inductor's block; a resistor's termination ends).</summary>
    public Dim? EdgeRound { get; init; }

    /// <summary>The thickness of a resistor's termination and overcoat layers.</summary>
    public Dim? CoatThickness { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        double l = ctx.Positive("L", L), w = ctx.Positive("W", W), t = ctx.Positive("T", T), band = ctx.Positive("band", Band);
        if (!(band < l / 2))
        {
            throw new ArgumentException($"{Family}: the termination length ({band}) must be less than half the length ({l}).");
        }

        string name = Name ?? string.Create(CultureInfo.InvariantCulture, $"{Family}{Code(l)}{Code(w)}X{Math.Round(t * 100):0}");
        Part part = Kind == ChipKind.Resistor ? Resistor(ctx, name, l, w, t, band) : Monolithic(ctx, name, l, w, t, band);
        return new PackageBuild(part, Envelope.Centred(l, w, t), [new("1", "pin1"), new("2", "pin2")]);
    }

    private static string Code(double v) => Math.Round(v * 10).ToString("00", CultureInfo.InvariantCulture);

    private Part Monolithic(BuildContext ctx, string name, double l, double w, double t, double band)
    {
        double round = Kind == ChipKind.Fuse
            ? ctx.Use("edge round", EdgeRound, Math.Round(0.1 * Math.Min(w, t) * 100) / 100, "10 % of the smaller section side, as fuse bodies are drawn")
            : ctx.Use("edge round", EdgeRound, 0.06 * Math.Min(w, t), "6 % of the smaller section side");
        Solid block = Primitives.Box(new Vec3(-l / 2, -w / 2, 0), new Vec3(l / 2, w / 2, t), name: "block");
        block = Shapes.Round(ctx, block, Edges.All, Math.Min(round, 0.45 * band), "edge round");
        double a = (l / 2) - band;
        Solid body = block.CutPlane(new Vec3(a, 0, 0), Vec3.UnitX).CutPlane(new Vec3(-a, 0, 0), -Vec3.UnitX);
        Solid left = block.CutPlane(new Vec3(-a, 0, 0), Vec3.UnitX), right = block.CutPlane(new Vec3(a, 0, 0), -Vec3.UnitX);
        (Appearance bodyColour, Appearance ends) = Kind switch
        {
            ChipKind.Inductor => (ctx.Palette.Ferrite, ctx.Palette.Tin),
            ChipKind.Fuse => (ctx.Palette.Alumina, ctx.Palette.Silver),
            _ => (ctx.Palette.Ceramic, ctx.Palette.Tin),
        };
        return new Part(name).Add("body", body, bodyColour).Add("pin1", left, ends).Add("pin2", right, ends);
    }

    private Part Resistor(BuildContext ctx, string name, double l, double w, double h, double top)
    {
        double bottom = ctx.Use("band (underside)", BandBottom, top, "the same as along the top");
        double coat = ctx.Use("coat thickness", CoatThickness, Math.Min(0.03, 0.1 * h), "typical thick-film layer");
        double round = ctx.Use("edge round", EdgeRound, 0.6 * coat, "less than the coat, so the round stays on the end");
        if (!(coat < h / 2) || !(bottom < l / 2) || !(coat < Math.Min(top, bottom)))
        {
            throw new ArgumentException($"{Family}: the coat ({coat}) must be thinner than half the height and the terminations ({top}, {bottom}) shorter than half the length.");
        }

        double half = l / 2, a1 = half - top, a2 = half - bottom, ac = half - coat;
        Solid Across(Profile section, string feature) =>
            Feature.Extrude(section, Workplane.XZ, w, new ExtrudeOptions(Name: feature)).Translated(new Vec3(0, w / 2, 0));

        Solid substrate = Across(Profile.Polygon([new(-a2, 0), new(a2, 0), new(a2, coat), new(ac, coat), new(ac, h - coat), new(-ac, h - coat), new(-ac, coat), new(-a2, coat)]), "substrate");
        Solid overcoat = Primitives.Box(new Vec3(-a1, -w / 2, h - coat), new Vec3(a1, w / 2, h), name: "overcoat");
        Solid right = Across(Profile.Polygon([new(a2, 0), new(half, 0), new(half, h), new(a1, h), new(a1, h - coat), new(ac, h - coat), new(ac, coat), new(a2, coat)]), "termination");
        if (round > 0 && round < coat)
        {
            right = Shapes.Round(ctx, right, Edges.Of(Faces.Of("termination").Normal(Vec3.UnitX)), round, "end round");
        }

        Solid left = right.Rotated(Vec3.Zero, Vec3.UnitZ, Angle.Deg(180));
        return new Part(name).Add("substrate", substrate, ctx.Palette.Alumina).Add("overcoat", overcoat, ctx.Palette.Overcoat)
            .Add("pin1", left, ctx.Palette.Tin).Add("pin2", right, ctx.Palette.Tin);
    }

    private static (double L, double W, double Lt, double Wt) Size(string eia) => eia switch
    {
        "01005" => (0.40, 0.20, 0.02, 0.02),
        "0201" => (0.60, 0.30, 0.03, 0.03),
        "0402" => (1.00, 0.50, 0.05, 0.05),
        "0603" => (1.60, 0.80, 0.10, 0.10),
        "0805" => (2.00, 1.25, 0.10, 0.10),
        "1206" => (3.20, 1.60, 0.15, 0.15),
        "1210" => (3.20, 2.50, 0.15, 0.20),
        "1812" => (4.50, 3.20, 0.20, 0.20),
        "2010" => (5.00, 2.50, 0.15, 0.15),
        "2220" => (5.70, 5.00, 0.25, 0.25),
        "2512" => (6.35, 3.20, 0.15, 0.15),
        _ => throw new ArgumentOutOfRangeException(nameof(eia), eia, "Not an EIA chip size (01005 to 2512)."),
    };

    private static Dim Tol(double v, double t) => Dim.Range(v - t, v + t, v);

    /// <summary>
    /// A thick-film chip resistor of EIA size <paramref name="eia"/> ("0402", "0603", …) with
    /// typical heights and termination lengths.
    /// </summary>
    public static ChipPassive Resistor(string eia)
    {
        (double l, double w, double lt, double wt) = Size(eia);
        (double t, double top, double bottom) = eia switch
        {
            "01005" => (0.13, 0.10, 0.10),
            "0201" => (0.23, 0.10, 0.15),
            "0402" => (0.35, 0.20, 0.25),
            "0603" => (0.45, 0.30, 0.30),
            "0805" => (0.50, 0.35, 0.35),
            "1206" => (0.55, 0.45, 0.45),
            "1210" => (0.55, 0.50, 0.50),
            "1812" => (0.55, 0.50, 0.50),
            "2010" => (0.55, 0.60, 0.60),
            "2220" => (0.55, 0.60, 0.60),
            _ => (0.55, 0.60, 0.60),
        };
        return new ChipPassive { Kind = ChipKind.Resistor, L = Tol(l, lt), W = Tol(w, wt), T = Tol(t, 0.05), Band = top, BandBottom = bottom };
    }

    /// <summary>
    /// A multilayer ceramic capacitor of EIA size <paramref name="eia"/>, <paramref name="height"/>
    /// tall (by default the size's usual thickness: the width, up to 1.25 below 1206, 1.6 for
    /// 1206 and 2.0 above).
    /// </summary>
    public static ChipPassive Capacitor(string eia, double? height = null)
    {
        (double l, double w, double lt, double wt) = Size(eia);
        double t = height ?? Math.Min(w, l >= 4.5 ? 2.0 : l >= 3.2 ? 1.6 : 1.25);
        return new ChipPassive { Kind = ChipKind.Capacitor, L = Tol(l, lt), W = Tol(w, wt), T = Tol(t, Math.Max(0.03, 0.1 * t)), Band = Math.Round(0.22 * l * 20) / 20 };
    }

    /// <summary>
    /// A square end-block ceramic fuse: "2410" (6.10 ± 0.25 long, 2.54 ± 0.25 square, the plated
    /// ends 1.50 ± 0.15; Bel 0680L, 0679H, 0679L) or "3912" (9.8 ± 0.2 long, 3.05 ± 0.13 square, ends
    /// 2.03 ± 0.10; Bel 0678L, 0678H).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Not one of the listed sizes.</exception>
    public static ChipPassive SquareFuse(string size) => size switch
    {
        "2410" => new ChipPassive { Kind = ChipKind.Fuse, L = Tol(6.10, 0.25), W = Tol(2.54, 0.25), T = Tol(2.54, 0.25), Band = Tol(1.50, 0.15) },
        "3912" => new ChipPassive { Kind = ChipKind.Fuse, L = Tol(9.80, 0.20), W = Tol(3.05, 0.13), T = Tol(3.05, 0.13), Band = Tol(2.03, 0.10) },
        _ => throw new ArgumentOutOfRangeException(nameof(size), size, "The square fuse presets are 2410 and 3912; set L, W, T and Band for others."),
    };

    /// <summary>A multilayer chip inductor or ferrite bead of EIA size <paramref name="eia"/>, <paramref name="height"/> tall (default the width).</summary>
    public static ChipPassive Inductor(string eia, double? height = null) =>
        Capacitor(eia, height ?? Size(eia).W) with { Kind = ChipKind.Inductor };
}

/// <summary>How a chip array's terminations are formed.</summary>
public enum ChipArrayStyle
{
    /// <summary>Terminations wrapped flat round the substrate's straight edges.</summary>
    Convex,

    /// <summary>Terminations plated into half-round notches in the substrate's edges.</summary>
    Concave,
}

/// <summary>
/// Chip resistor (or capacitor) arrays: an alumina substrate E × D × A with
/// <see cref="PinsPerSide"/> terminations along each long side at <see cref="Pitch"/>, under a
/// black overcoat. IPC orientation: the rows run along Y, pin 1 at the top of the left side.
/// Convex terminations wrap the straight edge; concave ones line half-round notches in it.
/// </summary>
public sealed record ChipArray : PackageTemplate
{
    /// <summary>Convex or concave terminations.</summary>
    public ChipArrayStyle Style { get; init; } = ChipArrayStyle.Convex;

    /// <inheritdoc/>
    public override string Family => Style == ChipArrayStyle.Concave ? "RESCAV" : "RESCAXE";

    /// <summary>D: the length along the rows (Y).</summary>
    public Dim D { get; init; }

    /// <summary>E: the width across the rows (X).</summary>
    public Dim E { get; init; }

    /// <summary>A: the height.</summary>
    public Dim A { get; init; }

    /// <summary>e: the termination pitch.</summary>
    public Dim Pitch { get; init; }

    /// <summary>Terminations per side.</summary>
    public int PinsPerSide { get; init; }

    /// <summary>b: the termination width.</summary>
    public Dim LeadWidth { get; init; }

    /// <summary>
    /// b1: the width of the first and last termination in each row, centred on its pitch position
    /// like the others (default <see cref="LeadWidth"/>).
    /// </summary>
    public Dim? EndLeadWidth { get; init; }

    /// <summary>L: how far the terminations reach in from the edge along the underside (and the top, unless <see cref="TopLength"/> is given).</summary>
    public Dim L { get; init; }

    /// <summary>How far the terminations reach in from the edge along the top (default <see cref="L"/>).</summary>
    public Dim? TopLength { get; init; }

    /// <summary>The thickness of the termination and overcoat layers.</summary>
    public Dim? CoatThickness { get; init; }

    /// <summary>The radius of a concave termination's notch.</summary>
    public Dim? NotchRadius { get; init; }

    /// <summary>
    /// The radius rounding every edge of the part, the fired ceramic's edge break (default none:
    /// square edges). On a convex array, where a termination wraps an edge its plating follows the
    /// round, the same thickness all the way round; a concave array's long edges, broken by the
    /// notches, stay square.
    /// </summary>
    public Dim? EdgeRound { get; init; }

    /// <summary>A mark printed on the overcoat at pin 1's corner: <see cref="Pin1Mark.Dot"/> or <see cref="Pin1Mark.Square"/> (default none).</summary>
    public Pin1Mark? Pin1 { get; init; }

    /// <summary>The pin-1 mark's diameter, or a square's side (default min(0.3, 30 % of the overcoat's narrower side)).</summary>
    public Dim? Pin1Size { get; init; }

    /// <summary>The pin-1 mark's colour (default the palette's <see cref="Palette.Marking"/>).</summary>
    public Appearance? Pin1Colour { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        if (PinsPerSide < 1)
        {
            throw new ArgumentException($"{Family}: give PinsPerSide.");
        }

        int n = PinsPerSide;
        double d = ctx.Positive("D", D), e = ctx.Positive("E", E), a = ctx.Positive("A", A), pitch = ctx.Positive("e", Pitch);
        double b = ctx.Positive("b", LeadWidth), l = ctx.Positive("L", L);
        double b1 = ctx.Use("b1 (end terminations)", EndLeadWidth, b, "the same as b");
        double lt = ctx.Use("L (top)", TopLength, l, "the same as L");
        double coat = ctx.Use("coat thickness", CoatThickness, Math.Min(0.03, 0.1 * a), "typical thick-film layer");
        bool concave = Style == ChipArrayStyle.Concave;
        double r = concave ? ctx.Use("notch radius", NotchRadius, 0.3 * b, "30 % of the termination width") : 0;
        double lmin = Math.Min(l, lt), lmax = Math.Max(l, lt);
        if (!(b1 > 0) || !(lt > 0) || !(lmax < e / 2) || !(coat < a / 2) || !(coat < lmin) || (concave && !(r + coat < Math.Min(Math.Min(b, b1) / 2, lmin))))
        {
            throw new ArgumentException($"{Family}: the terminations (b {b}, b1 {b1}, L {l}, top {lt}, coat {coat}, notch {r}) do not fit the substrate.");
        }

        double Width(int j) => j == 0 || j == n - 1 ? b1 : b;
        for (int j = 0; j + 1 < n; j++)
        {
            if (!((Width(j) + Width(j + 1)) / 2 < pitch))
            {
                throw new ArgumentException($"{Family}: neighbouring terminations {Width(j)} and {Width(j + 1)} wide overlap at pitch {pitch}.");
            }
        }

        double half = e / 2, hd = d / 2;
        Solid Slab(Profile p, double z0, double z1, string feature) =>
            Feature.Extrude(p, Workplane.XY.Offset(z0), z1 - z0, new ExtrudeOptions(Name: feature));
        Profile Pad(double length, double y0, double y1) => Profile.Rect(length, y1 - y0, new Vec2(half - (length / 2), (y0 + y1) / 2));

        Solid substrate = Primitives.Box(new Vec3(-half, -hd, 0), new Vec3(half, hd, a), name: "substrate");
        List<(PackageSide Side, double Offset)> places = Shapes.DualPlaces(n, pitch);
        var pins = new List<Solid>();
        for (int i = 0; i < places.Count; i++)
        {
            (PackageSide side, double offset) = places[i];
            double w = Width(i % n);

            // An end termination reaching past the substrate's end is cut off flush with it
            // (datasheet pitches often do not close at nominal). Work in the right-hand frame at
            // y = 0, where the left side's terminations are turned half round.
            double lo = offset - (w / 2), hi = offset + (w / 2);
            lo = lo < -hd + 1e-9 ? -hd : lo;
            hi = hi > hd - 1e-9 ? hd : hi;
            if (!(Math.Abs(offset) < hd) || (concave && !(offset - r - coat >= lo - 1e-9 && offset + r + coat <= hi + 1e-9)))
            {
                throw new ArgumentException($"{Family}: termination {i + 1} at {offset} falls off the end of the substrate (D {d}).");
            }

            (double y0, double y1) = side == PackageSide.Left ? (offset - hi, offset - lo) : (lo - offset, hi - offset);
            Solid termination;
            Profile edge;
            if (concave)
            {
                // Pads on the top and underside, joined down the edge by the lining of a half-round notch.
                Profile notch = Profile.Circle(r, new Vec2(half, 0));
                edge = Profile.Circle(r + coat, new Vec2(half, 0));
                Profile pad = Pad(lmax, y0, y1);
                termination = Slab(pad.Subtract(notch), 0, a, "termination").Subtract(Slab(pad.Subtract(edge), coat, a - coat, "termination"));
                if (lmin < lmax)
                {
                    double zt = l < lt ? 0 : a / 2;
                    termination = termination.Subtract(Primitives.Box(new Vec3(half - lmax - 0.01, y0 - 0.01, zt - 0.01), new Vec3(half - lmin, y1 + 0.01, zt + (a / 2) + 0.01), name: "termination"));
                }

                substrate = substrate.Subtract(Shapes.Place(Slab(Pad(l, y0, y1).Union(notch), 0, coat, "pad"), side, offset))
                    .Subtract(Shapes.Place(Slab(Pad(lt, y0, y1).Union(notch), a - coat, a, "pad"), side, offset));
            }
            else
            {
                // A strip wrapped round the straight edge from the underside pad to the top pad.
                Profile section = Profile.Polygon([new(half - l, 0), new(half, 0), new(half, a), new(half - lt, a), new(half - lt, a - coat), new(half - coat, a - coat), new(half - coat, coat), new(half - l, coat)]);
                termination = Feature.Extrude(section, Workplane.XZ, y1 - y0, new ExtrudeOptions(Name: "termination")).Translated(new Vec3(0, y1, 0));
                edge = Profile.Rect(coat, y1 - y0, new Vec2(half - (coat / 2), (y0 + y1) / 2));
                substrate = substrate.Subtract(Shapes.Place(Slab(Pad(l, y0, y1), 0, coat, "pad"), side, offset))
                    .Subtract(Shapes.Place(Slab(Pad(lt, y0, y1), a - coat, a, "pad"), side, offset));
            }

            pins.Add(Shapes.Place(termination, side, offset));
            substrate = substrate.Subtract(Shapes.Place(Slab(edge, 0, a, "edge"), side, offset));
        }

        // The overcoat between the rows, clear of the terminations' top pads.
        double gap = Math.Min(0.05, 0.1 * lt), inner = half - lt, oy = hd - gap;
        Solid overcoat = Primitives.Box(new Vec3(-inner + gap, -oy, a - coat), new Vec3(inner - gap, oy, a), name: "overcoat");
        substrate = substrate.Subtract(overcoat);

        // The edge break: every body is clipped to the part's outline with its edges rounded. On a
        // convex array, where
        // a termination wraps a long edge, the plating is made to follow the round: the layer
        // between the rounded outline and the substrate's core (rounded coat less, its edges along
        // Y only) is added to the termination over the part of it within the shorter pad's length,
        // less any notch, and taken from the substrate.
        double round = EdgeRound is Dim edgeRound ? ctx.Positive("edge round", edgeRound) : 0;
        if (round > 0)
        {
            if (!(round < a / 2) || !(round < lmin) || !(round < hd))
            {
                throw new ArgumentException($"{Family}: the edge round ({round}) must be less than half the height ({a}), half the length ({d}) and the terminations' reach ({lmin}).");
            }

            // A concave array's long edges, broken by the notches, are left square: only its
            // corners and ends are rounded.
            EdgeQuery rounded = concave ? Edges.All.Where(x => !(x.Curve is LineGeom line && Math.Abs(line.Direction.Y) > 0.99), "across or up") : Edges.All;
            Solid outline = Primitives.Box(new Vec3(-half, -hd, 0), new Vec3(half, hd, a), name: "edge round").Fillet(rounded, round, "edge round");
            Solid? core = concave ? null : round > coat + 1e-9
                ? Feature.Extrude(Profile.RoundedRect(e - (2 * coat), a - (2 * coat), round - coat, new Vec2(0, a / 2)), Workplane.XZ, d + 0.2, new ExtrudeOptions(Name: "core")).Translated(new Vec3(0, hd + 0.1, 0))
                : Primitives.Box(new Vec3(-half + coat, -hd - 0.1, coat), new Vec3(half - coat, hd + 0.1, a - coat), name: "core");
            Solid? layer = core is null ? null : outline.Subtract(core);
            for (int i = 0; i < pins.Count; i++)
            {
                if (concave)
                {
                    pins[i] = pins[i].Intersect(outline);
                    continue;
                }

                (PackageSide side, double offset) = places[i];
                Box3 tb = pins[i].Bounds;
                (double x0, double x1) = side == PackageSide.Right ? (half - lmin, half + 0.1) : (-half - 0.1, -half + lmin);
                Solid region = Primitives.Box(new Vec3(x0, tb.Min.Y, -0.1), new Vec3(x1, tb.Max.Y, a + 0.1), name: "plating");

                Solid plating = layer!.Intersect(region);
                pins[i] = pins[i].Union(plating).Intersect(outline);
                substrate = substrate.Subtract(plating);
            }

            substrate = substrate.Intersect(outline);
            overcoat = overcoat.Intersect(outline);
        }

        // A printed pin-1 mark on the overcoat, in the corner nearest pin 1 (−X, +Y).
        Pin1Mark mark = Pin1 ?? Pin1Mark.None;
        if (mark is Pin1Mark.Dot or Pin1Mark.Square)
        {
            double ox = inner - gap, narrow = 2 * Math.Min(ox, oy);
            double size = ctx.Use("pin-1 mark size", Pin1Size, Math.Min(0.3, 0.3 * narrow), "proportional to the overcoat");
            double margin = Math.Min(0.05, 0.1 * narrow);
            if (!(size > 0) || !(size + (2 * margin) <= narrow + 1e-9))
            {
                throw new ArgumentException($"{Family}: a pin-1 mark {size} across must fit the overcoat ({2 * ox:0.###} × {2 * oy:0.###}).");
            }

            Vec2 at = new(-ox + margin + (size / 2), oy - margin - (size / 2));
            overcoat = Shapes.MarkPin1(ctx, overcoat, mark, a, at, size, 0, Pin1Colour);
        }
        else if (mark != Pin1Mark.None || Pin1Size is not null || Pin1Colour is not null)
        {
            throw new ArgumentException($"{Family}: a chip array's pin-1 mark is a printed dot or square, given with Pin1.");
        }

        var terminals = new List<TerminalSpec>();
        string name = Name ?? string.Create(CultureInfo.InvariantCulture, $"{Family}{Math.Round(pitch * 100):0}P{Math.Round(d * 100):0}X{Math.Round(e * 100):0}X{Math.Round(a * 100):0}-{2 * n}");
        Part part = Shapes.AddPins(new Part(name).Add("substrate", substrate, ctx.Palette.Alumina).Add("overcoat", overcoat, ctx.Palette.Overcoat),
            pins, ctx.Palette.Tin, terminals);
        return new PackageBuild(part, Envelope.Centred(e, d, a), terminals);
    }

    /// <summary>
    /// A four-element array: "0402" (2.00 × 1.00, 0.50 pitch, 0.35 tall) or "0603" (3.20 × 1.60,
    /// 0.80 pitch, 0.50 tall), convex or concave.
    /// </summary>
    public static ChipArray Quad(string size, ChipArrayStyle style = ChipArrayStyle.Convex) => size switch
    {
        "0402" => new() { Style = style, PinsPerSide = 4, D = Dim.Range(1.90, 2.10, 2.00), E = Dim.Range(0.90, 1.10, 1.00), A = Dim.Range(0.30, 0.40, 0.35), Pitch = 0.50, LeadWidth = Dim.Range(0.25, 0.35, 0.30), L = Dim.Range(0.15, 0.35, 0.25) },
        "0603" => new() { Style = style, PinsPerSide = 4, D = Dim.Range(3.00, 3.40, 3.20), E = Dim.Range(1.45, 1.75, 1.60), A = Dim.Range(0.40, 0.60, 0.50), Pitch = 0.80, LeadWidth = Dim.Range(0.40, 0.60, 0.50), L = Dim.Range(0.20, 0.50, 0.35) },
        _ => throw new ArgumentOutOfRangeException(nameof(size), size, "Four-element arrays come in 0402 and 0603."),
    };

    /// <summary>
    /// A two-element array: "0402" (1.00 × 1.00, 0.65 pitch, 0.35 tall) or "0603" (1.60 × 1.60,
    /// 0.80 pitch, 0.50 tall), convex or concave.
    /// </summary>
    public static ChipArray Dual(string size, ChipArrayStyle style = ChipArrayStyle.Convex) => size switch
    {
        "0402" => new() { Style = style, PinsPerSide = 2, D = Dim.Range(0.90, 1.10, 1.00), E = Dim.Range(0.90, 1.10, 1.00), A = Dim.Range(0.30, 0.40, 0.35), Pitch = 0.65, LeadWidth = Dim.Range(0.25, 0.40, 0.35), L = Dim.Range(0.15, 0.35, 0.25) },
        "0603" => new() { Style = style, PinsPerSide = 2, D = Dim.Range(1.45, 1.75, 1.60), E = Dim.Range(1.45, 1.75, 1.60), A = Dim.Range(0.40, 0.60, 0.50), Pitch = 0.80, LeadWidth = Dim.Range(0.40, 0.60, 0.50), L = Dim.Range(0.20, 0.50, 0.35) },
        _ => throw new ArgumentOutOfRangeException(nameof(size), size, "Two-element arrays come in 0402 and 0603."),
    };
}
