using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>
/// A castellation: a notch in the side of a ceramic package's base, plated through its height.
/// </summary>
/// <param name="Side">The side it is cut into.</param>
/// <param name="Offset">Its centre's coordinate along the side (Y on the left and right, X on the top and bottom).</param>
/// <param name="Width">Its width along the side (a half-round notch's diameter).</param>
/// <param name="Depth">How far a rectangular notch reaches into the base; null for a half-round notch.</param>
public sealed record Castellation(PackageSide Side, double Offset, double Width, double? Depth = null);

/// <summary>
/// Ceramic SMD crystals and oscillators (the 2016 to 7050 sizes, two or four pads): a ceramic base
/// with gold pads on its underside and plated castellations in its corners and sides, a gold seal
/// ring on its top and a seam-welded metal lid on the ring.
/// </summary>
/// <remarks>
/// <para>
/// Dimensions are entered as the drawing's top view shows them: the length <see cref="L"/> along
/// its X, pins 1 and 2 along its bottom edge, pin 1 at the bottom left and the pads numbered
/// anticlockwise. Side castellations name their side in that view too. The part is then built in
/// IPC-7351 zero orientation: a four-pad part is turned a quarter turn clockwise, so that pin 1 is
/// at the top left, pins 1 and 2 run down the left and L runs along Y; a two-pad part keeps pin 1
/// on the left and L along X. <see cref="PackageTemplate.Rotation"/> turns it from there.
/// </para>
/// <para>
/// Drawings dimension the pads by size and the gaps between them; the template takes their size and
/// centre pitch, so the pitch is the gap plus the pad size.
/// </para>
/// </remarks>
public sealed record CrystalPackage : PackageTemplate
{
    /// <summary>The family name: "OSC", "XTAL", "TCXO", … (default "XTAL" with two pads, "OSC" with four).</summary>
    public string? Kind { get; init; }

    /// <inheritdoc/>
    public override string Family => Kind ?? (Pads == 2 ? "XTAL" : "OSC");

    /// <summary>The number of pads: 2 or 4 (default 4).</summary>
    public int Pads { get; init; } = 4;

    /// <summary>L: the body length, along the drawing's X (the side with pins 1 and 2).</summary>
    public Dim L { get; init; }

    /// <summary>W: the body width, along the drawing's Y.</summary>
    public Dim W { get; init; }

    /// <summary>A: the height, from the pads' undersides to the top of the lid.</summary>
    public Dim A { get; init; }

    /// <summary>A1: how far the pads stand proud of the ceramic's underside (default 0.02).</summary>
    public Dim? A1 { get; init; }

    /// <summary>The pad size along the drawing's X (along L).</summary>
    public Dim PadLength { get; init; }

    /// <summary>The pad size along the drawing's Y (along W).</summary>
    public Dim PadWidth { get; init; }

    /// <summary>The pads' centre distance along the drawing's X (along L).</summary>
    public Dim PitchX { get; init; }

    /// <summary>The pads' centre distance along the drawing's Y (four pads only).</summary>
    public Dim? PitchY { get; init; }

    /// <summary>The chamfer on the index pad's inner corner, seen from below (default: a quarter of the smaller pad side with four pads, none with two).</summary>
    public Dim? Pin1Chamfer { get; init; }

    /// <summary>
    /// The pad that carries the <see cref="Pin1Chamfer"/> (default 1). Some makers index a ground
    /// pad instead, such as pad 4.
    /// </summary>
    public int? ChamferedPad { get; init; }

    /// <summary>The radius of the plated quarter-round castellations in the base's four corners (default proportional; 0 for none).</summary>
    public Dim? CornerCastellation { get; init; }

    /// <summary>Further castellations in the base's sides, named as the drawing's top view shows them (default none).</summary>
    public IReadOnlyList<Castellation>? Castellations { get; init; }

    /// <summary>How far up from the seating plane the castellations' plating runs (default the full height of the base).</summary>
    public Dim? PlatingHeight { get; init; }

    /// <summary>The thickness of the castellations' plating (default 0.03, at most a third of the smallest castellation).</summary>
    public Dim? PlatingThickness { get; init; }

    /// <summary>The thickness of the gold seal ring between the base and the lid (default min(0.12, 0.1 A)).</summary>
    public Dim? SealRingThickness { get; init; }

    /// <summary>How far the seal ring stops short of the base's edge (default 0.05).</summary>
    public Dim? SealRingInset { get; init; }

    /// <summary>The lid's thickness (default min(0.10, 0.08 A)).</summary>
    public Dim? LidThickness { get; init; }

    /// <summary>How far the lid stops short of the base's edge, all round (default 6 % of the smaller body side, 0.12 to 0.35).</summary>
    public Dim? LidInset { get; init; }

    /// <summary>The radius of the lid's corners in plan (default 8 % of the lid's smaller side, at most 0.30).</summary>
    public Dim? LidCornerRadius { get; init; }

    /// <summary>The radius rounding the lid's top edge (default min(0.04, 0.4 × the lid thickness)).</summary>
    public Dim? LidEdgeRound { get; init; }

    /// <summary>How pin 1 is marked on the lid: <see cref="Pin1Mark.Dot"/> or <see cref="Pin1Mark.None"/> (default a dot with four pads, none with two).</summary>
    public Pin1Mark? Pin1 { get; init; }

    /// <summary>The diameter of the pin-1 dot.</summary>
    public Dim? Pin1Diameter { get; init; }

    /// <summary>What each pin is, in pin order ("OE", "GND", "OUT", "VDD"); default none.</summary>
    public IReadOnlyList<string>? PinFunctions { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        string kind = Family;
        if (Pads is not (2 or 4))
        {
            throw new ArgumentException($"{kind}: the pad count must be 2 or 4 (got {Pads}).");
        }

        if (PinFunctions is { } functions && functions.Count != Pads)
        {
            throw new ArgumentException($"{kind}: give one pin function per pad ({Pads}), not {functions.Count}.");
        }

        double l = ctx.Positive("L", L), w = ctx.Positive("W", W), a = ctx.Positive("A", A);
        double a1 = ctx.Use("A1", A1, 0.02, "pads stand proud of the ceramic");
        double hx = l / 2, hy = w / 2, small = Math.Min(l, w);

        // The pads.
        double pl = ctx.Positive("pad length", PadLength), pw = ctx.Positive("pad width", PadWidth), ex = ctx.Positive("pitch X", PitchX);
        double ey = Pads == 4 ? ctx.Positive("pitch Y", PitchY ?? throw new ArgumentException($"{kind}: four pads need their Y pitch (PitchY).")) : 0;
        double chamfer = ctx.Use("pin-1 chamfer", Pin1Chamfer, Pads == 4 ? Math.Round(0.25 * Math.Min(pl, pw) * 100) / 100 : 0,
            Pads == 4 ? "typical index on pad 1" : "two-pad parts are seldom indexed");
        if (!(ex > pl) || (Pads == 4 && !(ey > pw)))
        {
            throw new ArgumentException($"{kind}: pads {pl} × {pw} overlap at a pitch of {ex}{(Pads == 4 ? $" × {ey}" : "")}.");
        }

        if (!((ex + pl) / 2 <= hx + 1e-9) || !((ey + pw) / 2 <= hy + 1e-9))
        {
            throw new ArgumentException($"{kind}: pads {pl} × {pw} at a pitch of {ex}{(Pads == 4 ? $" × {ey}" : "")} reach outside the {l} × {w} body.");
        }

        if (chamfer < 0 || !(chamfer < Math.Min(pl, pw)))
        {
            throw new ArgumentException($"{kind}: the pin-1 chamfer ({chamfer}) must be smaller than the pad.");
        }

        int indexed = ChamferedPad ?? 1;
        if (indexed < 1 || indexed > Pads)
        {
            throw new ArgumentException($"{kind}: the chamfered pad ({indexed}) must be one of pads 1 to {Pads}.");
        }

        // The stack: ceramic base, seal ring, lid.
        double ringT = ctx.Use("seal ring thickness", SealRingThickness, Math.Min(0.12, 0.1 * a), "typical seal ring");
        double lidT = ctx.Use("lid thickness", LidThickness, Math.Min(0.10, 0.08 * a), "typical lid");
        double padT = a1 + Math.Min(0.02, 0.05 * a);
        double baseTop = ctx.Derive("base height", a - ringT - lidT, "A less the seal ring and lid");
        if (ringT <= 0 || lidT <= 0 || !(baseTop > padT + 0.05))
        {
            throw new ArgumentException($"{kind}: the seal ring ({ringT}) and lid ({lidT}) leave no room for the ceramic base under the height A ({a}).");
        }

        double ringInset = ctx.Use("seal ring inset", SealRingInset, 0.05, "typical seal ring");
        double lidInset = ctx.Use("lid inset", LidInset, Math.Round(Math.Clamp(0.06 * small, 0.12, 0.35) * 100) / 100, "proportional to the body");
        double lidL = l - (2 * lidInset), lidW = w - (2 * lidInset);
        if (ringInset < 0 || !(lidInset >= ringInset) || !(lidL > 0) || !(lidW > 0))
        {
            throw new ArgumentException($"{kind}: the lid inset ({lidInset}) must be at least the seal ring inset ({ringInset}) and leave a lid.");
        }

        // The pads' centres, in pin order.
        List<Vec2> centres = Pads == 4
            ? [new(-ex / 2, -ey / 2), new(ex / 2, -ey / 2), new(ex / 2, ey / 2), new(-ex / 2, ey / 2)]
            : [new(-ex / 2, 0), new(ex / 2, 0)];

        // The castellations: each a notch in plan, cut from the base and lined with plating. The
        // default corner radius is proportional, but where that would graze a pad it grows to bite
        // into it, as the corner plating on real parts runs into the pads.
        Profile outline = Profile.Rect(l, w);
        double proportional = Math.Round(Math.Min(0.25, 0.07 * small) * 100) / 100;
        double nearest = centres.Min(c => Math.Sqrt(Square(Math.Max(0, hx - Math.Abs(c.X) - (pl / 2))) + Square(Math.Max(0, hy - Math.Abs(c.Y) - (pw / 2)))));
        if (Math.Abs(proportional - nearest) < 0.03)
        {
            proportional = Math.Round((nearest + 0.05) * 100) / 100;
        }

        double corner = ctx.Use("corner castellation", CornerCastellation, proportional, "proportional to the body");
        var notches = new List<(string Name, Profile Notch, double Size)>();
        if (corner > 0)
        {
            if (!(corner < Math.Min(hx, hy) / 2))
            {
                throw new ArgumentException($"{kind}: corner castellations of radius {corner} are too large for the {l} × {w} body.");
            }

            notches.Add(("corner 1", Profile.Circle(corner, new Vec2(-hx, -hy)), corner));
            notches.Add(("corner 2", Profile.Circle(corner, new Vec2(hx, -hy)), corner));
            notches.Add(("corner 3", Profile.Circle(corner, new Vec2(hx, hy)), corner));
            notches.Add(("corner 4", Profile.Circle(corner, new Vec2(-hx, hy)), corner));
        }
        else if (corner < 0)
        {
            throw new ArgumentException($"{kind}: the corner castellation radius must not be negative.");
        }

        foreach ((Castellation c, int i) in (Castellations ?? []).Select((c, i) => (c, i)))
        {
            notches.Add(($"side {i + 1}", SideNotch(c, hx, hy, kind), c.Depth is double d ? Math.Min(c.Width / 2, d) : c.Width / 2));
        }

        for (int i = 0; i < notches.Count; i++)
        {
            for (int j = i + 1; j < notches.Count; j++)
            {
                if (Overlaps(notches[i].Notch, notches[j].Notch))
                {
                    throw new ArgumentException($"{kind}: castellations {notches[i].Name} and {notches[j].Name} overlap.");
                }
            }
        }

        double plating = notches.Count == 0 ? 0
            : ctx.Use("plating thickness", PlatingThickness, Math.Min(0.03, notches.Min(n => n.Size) / 3), "visible plating");
        if (notches.Count > 0 && (plating <= 0 || !(plating < notches.Min(n => n.Size))))
        {
            throw new ArgumentException($"{kind}: the plating ({plating}) must be thinner than the smallest castellation.");
        }

        double platingTop = baseTop;
        if (notches.Count > 0)
        {
            platingTop = PlatingHeight is Dim ph
                ? ctx.Positive("plating height", ph)
                : ctx.Derive("plating height", baseTop, "the full height of the base");
            if (!(platingTop > padT) || platingTop > baseTop + 1e-9)
            {
                throw new ArgumentException($"{kind}: the plating height ({platingTop}) must be above the pads ({padT}) and no higher than the base ({baseTop}).");
            }
        }

        // The lid's corners: proportional, or rounder where that is needed to clear the corner
        // castellations' keep-out. A corner of radius R inset i from the body's corner comes within
        // (i + R)√2 − R of it, which must be at least the keep-out radius plus a margin.
        double lidRound = Math.Min(0.30, 0.08 * Math.Min(lidL, lidW));
        if (corner > 0)
        {
            lidRound = Math.Max(lidRound, (corner + ringInset + Sliver - (lidInset * Math.Sqrt(2))) / (Math.Sqrt(2) - 1));
        }

        double lidR = ctx.Use("lid corner radius", LidCornerRadius, Math.Ceiling(lidRound * 100) / 100, "proportional to the lid, clear of the corner castellations");
        if (lidR < 0 || !(lidR < Math.Min(lidL, lidW) / 2))
        {
            throw new ArgumentException($"{kind}: the lid corner radius ({lidR}) must be less than half the lid's smaller side.");
        }

        // The pads; each stops at any castellation it meets, whose plating carries on up the side.
        var pins = new List<Solid>();
        for (int i = 0; i < centres.Count; i++)
        {
            Profile pad = PadOutline(centres[i], pl, pw, i == indexed - 1 ? chamfer : 0);
            Profile margin = pad.Offset(Sliver);
            foreach ((string name, Profile notch, _) in notches)
            {
                if (Overlaps(pad, notch))
                {
                    // A bite thinner than the sliver tolerance leaves a crack-thin wall or point.
                    if (!Overlaps(pad.Offset(-Sliver), notch) || Profile.Boolean(pad, notch, ProfileBooleanOp.Subtract).Count != 1)
                    {
                        throw new ArgumentException($"{kind}: castellation {name} only grazes pad {i + 1}; make it clear the pad or reach into it.");
                    }

                    pad = pad.Subtract(notch);
                }
                else if (Overlaps(margin, notch))
                {
                    throw new ArgumentException($"{kind}: castellation {name} passes within {Sliver} of pad {i + 1}; make it clear the pad or reach into it.");
                }
            }

            pins.Add(Feature.Extrude(pad, Workplane.XY, padT, new ExtrudeOptions(Name: "pad")));
        }

        // The base: the outline less the notches, from the standoff up, with the pads set into its underside.
        Profile plan = outline;
        foreach ((_, Profile notch, _) in notches)
        {
            plan = plan.Subtract(notch);
        }

        Solid ceramic = Feature.Extrude(plan, Workplane.XY.Offset(a1), baseTop - a1, new ExtrudeOptions(Name: "base"));

        foreach (Solid pin in pins)
        {
            ceramic = ceramic.Subtract(pin);
        }

        // The plating in each notch, from the seating plane up to the plating height.
        var linings = new List<(string Name, Solid Lining)>();
        foreach ((string name, Profile notch, _) in notches)
        {
            Profile lining = notch.Intersect(outline).Subtract(notch.Offset(-plating));
            linings.Add((name, Feature.Extrude(lining, Workplane.XY, platingTop, new ExtrudeOptions(Name: "castellation"))));
        }

        // The seal ring, inset from the edge and clear of the castellations, and the lid on it.
        Profile ring = Profile.Rect(l - (2 * ringInset), w - (2 * ringInset));
        foreach ((_, Profile notch, _) in notches)
        {
            Profile keepOut = notch.Offset(ringInset);
            if (Overlaps(ring, keepOut))
            {
                ring = ring.Subtract(keepOut);
            }
        }

        Profile lidPlan = lidR > 0 ? Profile.RoundedRect(lidL, lidW, lidR) : Profile.Rect(lidL, lidW);
        if (notches.Any(n => Overlaps(lidPlan, n.Notch.Offset(ringInset))))
        {
            throw new ArgumentException($"{kind}: the lid ({lidL} × {lidW}) overhangs the castellations; increase the lid inset or its corner radius.");
        }

        Solid sealRing = Feature.Extrude(ring, Workplane.XY.Offset(baseTop), ringT, new ExtrudeOptions(Name: "seal ring"));
        Solid lid = Feature.Extrude(lidPlan, Workplane.XY.Offset(baseTop + ringT), lidT, new ExtrudeOptions(Name: "lid"));
        double round = ctx.Use("lid edge round", LidEdgeRound, Math.Min(0.04, 0.4 * lidT), "typical drawn lid");
        if (round < 0 || !(round < lidT))
        {
            throw new ArgumentException($"{kind}: the lid edge round ({round}) must be less than the lid thickness ({lidT}).");
        }

        lid = Shapes.Round(ctx, lid, Edges.Of(Faces.Of("lid").Role(FaceRole.EndCap)), round, "lid edge round");

        Pin1Mark mark = Pin1 ?? (Pads == 4 ? Pin1Mark.Dot : Pin1Mark.None);
        if (mark is Pin1Mark.Dimple or Pin1Mark.Band or Pin1Mark.Square)
        {
            throw new ArgumentException($"{kind}: a metal lid is marked with a dot, not a {mark.ToString().ToLowerInvariant()}.");
        }

        if (mark == Pin1Mark.Dot)
        {
            double dia = ctx.Use("pin-1 mark diameter", Pin1Diameter, Math.Round(Math.Min(0.40, 0.12 * Math.Min(lidL, lidW)) * 100) / 100, "proportional to the lid");
            double inset = (dia / 2) + round + Math.Max(Math.Min(0.25, 0.08 * Math.Min(lidL, lidW)), 0.3 * lidR);
            if (!(dia > 0) || !(2 * inset < Math.Min(lidL, lidW)))
            {
                throw new ArgumentException($"{kind}: a pin-1 dot {dia} across does not fit on the {lidL} × {lidW} lid.");
            }

            Vec2 at = new(-(lidL / 2) + inset, Pads == 4 ? -(lidW / 2) + inset : 0);
            double top = a;
            lid = ctx.Cosmetic("pin-1 dot", lid, s => s.Imprint(Profile.Circle(dia / 2, at), Workplane.XY.Offset(top), "pin1dot")
                .Paint(Faces.Of("pin1dot").Role(FaceRole.Imprint), ctx.Palette.LidMarking));
        }

        string partName = Name ?? string.Create(CultureInfo.InvariantCulture,
            $"{kind}{Math.Round(l * 100):0}X{Math.Round(w * 100):0}X{Math.Round(a * 100):0}-{Pads}");
        var part = new Part(partName)
            .Add("base", ceramic, ctx.Palette.CeramicPackage)
            .Add("seal ring", sealRing, ctx.Palette.Gold)
            .Add("lid", lid, ctx.Palette.Lid);
        foreach ((string name, Solid lining) in linings)
        {
            part = part.Add($"castellation {name}", lining, ctx.Palette.Gold);
        }

        var terminals = new List<TerminalSpec>();
        part = Shapes.AddPins(part, pins, ctx.Palette.Gold, terminals, PinFunctions is { } f ? i => f[i - 1] : null);

        // Built in the drawing's frame; a four-pad part turns a quarter clockwise into IPC zero
        // orientation (pin 1 from the bottom left to the top left).
        var build = new PackageBuild(part, Envelope.Centred(l, w, a), terminals);
        return Pads == 4 ? build.Turned(-90) : build;
    }

    /// <summary>
    /// A pad's outline, its inner corner (the one towards the body's centre; the +Y one for a pad on
    /// the centre line) chamfered by <paramref name="chamfer"/>.
    /// </summary>
    private static Profile PadOutline(Vec2 centre, double length, double width, double chamfer)
    {
        if (chamfer <= 0)
        {
            return Profile.Rect(length, width, centre);
        }

        // Built for a pad left of and below the centre, whose inner corner is its +X, +Y one, then
        // mirrored to the pad's own quadrant.
        double sx = centre.X > 1e-12 ? -1 : 1, sy = centre.Y > 1e-12 ? -1 : 1, h = length / 2, v = width / 2;
        Vec2[] corners = [new(-h, -v), new(h, -v), new(h, v - chamfer), new(h - chamfer, v), new(-h, v)];
        Vec2[] placed = [.. corners.Select(c => new Vec2(centre.X + (sx * c.X), centre.Y + (sy * c.Y)))];
        return Profile.Polygon(sx * sy < 0 ? [.. placed.Reverse()] : placed);
    }

    /// <summary>
    /// A side castellation's notch, symmetric about the edge so that its part inside the body is the
    /// notch itself: a circle of the castellation's width, or a rectangle twice its depth across.
    /// </summary>
    private static Profile SideNotch(Castellation c, double hx, double hy, string kind)
    {
        bool vertical = c.Side is PackageSide.Left or PackageSide.Right;
        double along = vertical ? hy : hx;
        if (!(c.Width > 0) || c.Depth is <= 0 || Math.Abs(c.Offset) + (c.Width / 2) > along + 1e-9)
        {
            throw new ArgumentException($"{kind}: a castellation {c.Width} wide at {c.Offset} on the {c.Side.ToString().ToLowerInvariant()} side does not fit.");
        }

        Vec2 centre = c.Side switch
        {
            PackageSide.Left => new(-hx, c.Offset),
            PackageSide.Right => new(hx, c.Offset),
            PackageSide.Bottom => new(c.Offset, -hy),
            _ => new(c.Offset, hy),
        };
        if (c.Depth is not double depth)
        {
            return Profile.Circle(c.Width / 2, centre);
        }

        if (!(depth < (vertical ? hx : hy) / 2))
        {
            throw new ArgumentException($"{kind}: a castellation {depth} deep reaches too far into the base.");
        }

        return vertical ? Profile.Rect(2 * depth, c.Width, centre) : Profile.Rect(c.Width, 2 * depth, centre);
    }

    /// <summary>
    /// The narrowest gap or overlap allowed between a castellation and a pad (mm). Drawings put
    /// R0.15 corner castellations by pads 0.10 in from both edges, a bite of 0.009, so this is
    /// smaller than that; gaps below it (0.001 has been seen) leave faces too thin to mesh.
    /// </summary>
    private const double Sliver = 0.005;

    private static double Square(double x) => x * x;

    private static bool Overlaps(Profile a, Profile b) => Profile.Boolean(a, b, ProfileBooleanOp.Intersect).Count > 0;

    /// <summary>
    /// A ceramic oscillator of size <paramref name="size"/> ("2016", "2520", "3225", "5032" or
    /// "7050"), four pads, with typical pads and height. These are representative values, not a
    /// standard: for a library, enter the manufacturer's drawing.
    /// </summary>
    public static CrystalPackage Oscillator(string size) => FourPad(size) with { Kind = "OSC" };

    /// <summary>
    /// A ceramic crystal of size <paramref name="size"/>: four pads (2016 to 7050, as
    /// <see cref="Oscillator"/>, pins 1 and 3 the crystal), or two pads at the ends
    /// (<paramref name="pads"/> = 2: "3215", "5032" or "6035"). Representative values, not a standard.
    /// </summary>
    public static CrystalPackage Crystal(string size, int pads = 4)
    {
        if (pads == 4)
        {
            return FourPad(size) with { Kind = "XTAL", Pin1 = Pin1Mark.None };
        }

        if (pads != 2)
        {
            throw new ArgumentOutOfRangeException(nameof(pads), pads, "Crystals have two or four pads.");
        }

        // (L, W, A nominal, A max, pad length, pad width, pitch X). The 3215 is the 32.768 kHz
        // tuning-fork size: its pads follow the Abracon ABS07, NDK NX3215SA and SII SC-32S drawings
        // (0.60 to 0.75 long, 1.30 wide, 1.70 to 1.80 apart).
        (double l, double w, double a, double amax, double pl, double pw, double ex) = size switch
        {
            "3215" => (3.2, 1.5, 0.80, 0.90, 0.65, 1.30, 2.35),
            "5032" => (5.0, 3.2, 1.00, 1.10, 1.60, 2.40, 3.20),
            "6035" => (6.0, 3.5, 1.00, 1.20, 1.80, 2.60, 4.00),
            _ => throw new ArgumentOutOfRangeException(nameof(size), size, "Two-pad crystal presets come in 3215, 5032 and 6035."),
        };
        double t = l < 4 ? 0.10 : 0.15;
        return new CrystalPackage
        {
            Kind = "XTAL",
            Pads = 2,
            L = Dim.Range(l - t, l + t, l), W = Dim.Range(w - t, w + t, w), A = new Dim(a, Max: amax),
            PadLength = pl, PadWidth = pw, PitchX = ex,
        };
    }

    private static CrystalPackage FourPad(string size)
    {
        // (L, W, A nominal, A max, pad length, pad width, pitch X, pitch Y): pads 0.10 in from each edge.
        (double l, double w, double a, double amax, double pl, double pw, double ex, double ey) = size switch
        {
            "2016" => (2.0, 1.6, 0.70, 0.80, 0.65, 0.50, 1.15, 0.90),
            "2520" => (2.5, 2.0, 0.80, 0.90, 0.80, 0.65, 1.50, 1.15),
            "3225" => (3.2, 2.5, 1.00, 1.20, 0.90, 0.65, 2.10, 1.65),
            "5032" => (5.0, 3.2, 1.20, 1.50, 1.10, 0.70, 3.70, 2.30),
            "7050" => (7.0, 5.0, 1.60, 1.80, 1.40, 1.20, 5.08, 3.80),
            _ => throw new ArgumentOutOfRangeException(nameof(size), size, "Four-pad presets come in 2016, 2520, 3225, 5032 and 7050."),
        };
        double t = l >= 5 ? 0.20 : 0.15;
        return new CrystalPackage
        {
            Pads = 4,
            L = Dim.Range(l - t, l + t, l), W = Dim.Range(w - t, w + t, w), A = new Dim(a, Max: amax),
            PadLength = pl, PadWidth = pw, PitchX = ex, PitchY = ey,
        };
    }
}
