using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>
/// A moulded body with leads along its left and right sides (IPC-7351 zero orientation: the
/// rows run along Y, pin 1 at the top of the left side, numbered down the left and up the
/// right). The leads are gull-wing or flat. Places follow <see cref="PinsPerSide"/> at
/// <see cref="Pitch"/>, less any <see cref="Omit"/>ted; or every lead is placed explicitly with
/// <see cref="Leads"/>, for packages with irregular rows.
/// </summary>
public abstract record DualRowPackage : PackageTemplate
{
    /// <summary>D: the body length along the rows (Y).</summary>
    public Dim D { get; init; }

    /// <summary>E1: the body width across the rows (X), at the parting line.</summary>
    public Dim E1 { get; init; }

    /// <summary>E: the overall span from lead tip to lead tip (X).</summary>
    public Dim E { get; init; }

    /// <summary>A: the seated height (top of the body above the seating plane).</summary>
    public Dim A { get; init; }

    /// <summary>A1: the standoff, from the seating plane to the body's underside (default 0.1 for gull-wing leads, 0 for flat).</summary>
    public Dim? A1 { get; init; }

    /// <summary>e: the lead pitch.</summary>
    public Dim Pitch { get; init; }

    /// <summary>b: the lead width.</summary>
    public Dim LeadWidth { get; init; }

    /// <summary>c: the lead thickness.</summary>
    public Dim LeadThickness { get; init; }

    /// <summary>
    /// Gull-wing leads: JEDEC L, the foot, from the tip to where the lead's underside crosses the
    /// 0.25 gauge plane, so it includes the foot of the lower bend. Formed-under leads: the foot
    /// on the board, from the lead's outer face (at E/2) inwards. Flat leads: how far the lead
    /// runs in under the body (at most E1/4), so a drawing's underside length from the tip, less
    /// the stand-out (E − E1) / 2.
    /// </summary>
    public Dim L { get; init; }

    /// <summary>Lead places per side (when <see cref="Leads"/> is not given).</summary>
    public int PinsPerSide { get; init; }

    /// <summary>
    /// Places left empty, numbered as if every place were filled (1 at the top of the left side,
    /// down the left, up the right); the remaining leads are numbered in order.
    /// </summary>
    public IReadOnlyList<int>? Omit { get; init; }

    /// <summary>Lead widths that differ from <see cref="LeadWidth"/>, by pin number (after omission, or by place with <see cref="NumberByPlace"/>).</summary>
    public IReadOnlyDictionary<int, Dim>? PinWidths { get; init; }

    /// <summary>
    /// Whether the leads keep their places' numbers when places are <see cref="Omit"/>ted (default
    /// false): an SO-16 without places 11–14 has pins 1–10, 15 and 16. False numbers the leads that
    /// remain 1, 2, 3, … in order. Pin widths, pad joins and combs name leads by the same numbers.
    /// Not with <see cref="Leads"/>, whose leads are numbered in order.
    /// </summary>
    public bool? NumberByPlace { get; init; }

    /// <summary>Every lead's place, in pin order; overrides <see cref="PinsPerSide"/> and <see cref="Omit"/>.</summary>
    public IReadOnlyList<LeadPlacement>? Leads { get; init; }

    /// <summary>How the leads are formed.</summary>
    public LeadForm Form { get; init; } = LeadForm.GullWing;

    /// <summary>
    /// The draft of the body's sides, degrees, both ways from the parting line (default per
    /// family); with <see cref="DraftBelow"/>, above it only.
    /// </summary>
    public Dim? Draft { get; init; }

    /// <summary>The draft of the body's sides below the parting line, degrees, where it differs from above it (default <see cref="Draft"/>).</summary>
    public Dim? DraftBelow { get; init; }

    /// <summary>The height of the parting line, where gull-wing leads leave the body (their centre line).</summary>
    public Dim? ExitHeight { get; init; }

    /// <summary>The radius rounding the body's top perimeter.</summary>
    public Dim? TopRound { get; init; }

    /// <summary>The radius rounding the body's bottom perimeter.</summary>
    public Dim? BottomRound { get; init; }

    /// <summary>The radius of the body's corners seen from above (default 0, square).</summary>
    public Dim? CornerRadius { get; init; }

    /// <summary>
    /// J-bend leads (SOJ): the spacing of the J curls' inner legs, centre line to centre line (E on
    /// some SOJ drawings, where the overall span is E2) (default E − c − 1.6: curls 0.4 in radius).
    /// </summary>
    public Dim? JSpan { get; init; }

    /// <summary>The bend radius of gull-wing leads (to the lead's centre line).</summary>
    public Dim? BendRadius { get; init; }

    /// <summary>
    /// b1 (b2 on some drawings): a gull-wing lead's width from the body down to its lower bend,
    /// where it narrows to the foot's b (default b all the way).
    /// </summary>
    public Dim? ShoulderWidth { get; init; }

    /// <summary>
    /// The angle a gull-wing lead's drop makes with the board, degrees (default 80, steepening to
    /// 90 on small parts): 45 slopes it out from the body to the foot.
    /// </summary>
    public Dim? LeadAngle { get; init; }

    /// <summary>D2: the exposed pad's length along Y, centred on <see cref="PadX"/>, <see cref="PadY"/> (with <see cref="E2"/>; none if not given).</summary>
    public Dim? D2 { get; init; }

    /// <summary>E2: the exposed pad's width along X.</summary>
    public Dim? E2 { get; init; }

    /// <summary>The exposed pad's centre along X, from the body's centre (default 0).</summary>
    public Dim? PadX { get; init; }

    /// <summary>The exposed pad's centre along Y, from the body's centre (default 0).</summary>
    public Dim? PadY { get; init; }

    /// <summary>
    /// Flat leads only: the leads, by pin number, that are one piece of lead frame with the
    /// exposed pad, such as a drain tab that runs on under the body as the pad. The pad must reach
    /// each of them, and is cut back to them where it is drawn over them. The pad and each lead
    /// stay separate bodies, so each keeps its own contact.
    /// </summary>
    public IReadOnlyList<int>? PadJoins { get; init; }

    /// <summary>
    /// The height of the exposed pad's underside above the seating plane (default A1: flush with
    /// the moulding's underside). Less than A1, the pad stands proud of the moulding; 0 puts it
    /// down on the seating plane.
    /// </summary>
    public Dim? PadStandoff { get; init; }

    /// <summary>
    /// Exposed pads placed one by one, instead of the one pad of <see cref="D2"/>, <see cref="E2"/>,
    /// <see cref="PadX"/>, <see cref="PadY"/> and <see cref="PadJoins"/>. Each is lead frame at
    /// the pad's level, with its tabs. A pad or tab may run out past the moulding's sides as a
    /// lead-frame ear, short of the lead tips. Pads that touch or overlap are one piece.
    /// </summary>
    public IReadOnlyList<FlatLeadPad>? Pads { get; init; }

    /// <summary>
    /// Flat leads only: bars joining neighbouring leads of one side outside the body, as TOLL's
    /// source leads are joined along the body's edge (default none). Each runs out from the body's
    /// side by its length, across the leads it joins, filling the gaps between them: one body
    /// "comb {a}-{b}" per gap, between leads a and b.
    /// </summary>
    public IReadOnlyList<LeadComb>? LeadCombs { get; init; }

    /// <summary>How pin 1 is marked (default per family).</summary>
    public Pin1Mark? Pin1 { get; init; }

    /// <summary>The diameter of the pin-1 mark.</summary>
    public Dim? Pin1Diameter { get; init; }

    /// <summary>
    /// The centre of a dot, dimple or square pin-1 mark on the top, from the body's centre in the
    /// top view (default in the corner over pin 1). It must keep as far in from the top's edges as
    /// the corner mark does.
    /// </summary>
    public Vec2? Pin1At { get; init; }

    /// <summary>
    /// The width of a <see cref="Pin1Mark.Band"/> across the axis of pin 1's side (default 15 % of
    /// the body's length along it, E1 or D).
    /// </summary>
    public Dim? Pin1BandWidth { get; init; }

    /// <summary>
    /// The gap from the edge of the top's flat at pin 1's end to a <see cref="Pin1Mark.Band"/>'s
    /// near edge (default min(0.1, 0.05 × E1); any <see cref="Pin1Bevel"/> is added to it).
    /// </summary>
    public Dim? Pin1BandOffset { get; init; }

    /// <summary>
    /// A 45° bevel along the whole top edge on pin 1's side (−X), this far in from that edge
    /// across the top (default none), as NXP marks pin 1 on its SO packages. With or without a
    /// <see cref="Pin1"/> mark.
    /// </summary>
    public Dim? Pin1Bevel { get; init; }

    /// <summary>
    /// The diameter of a half-round notch in the top at pin 1's end (default none), as on some
    /// wide SOICs: centred on the end's edge at the parting line, as on a DIP. With or without a
    /// <see cref="Pin1"/> mark.
    /// </summary>
    public Dim? NotchDiameter { get; init; }

    /// <summary>The notch's depth below the top (default min(0.5, a quarter of the body above the parting line)).</summary>
    public Dim? NotchDepth { get; init; }

    /// <summary>
    /// Exposed metal on the top, such as a top-cooled part's drain clip (default none). Each is
    /// set into the moulding, flush with its top or standing <see cref="TopPadProtrusion"/> proud,
    /// in the terminals' finish. They are not terminals.
    /// </summary>
    public IReadOnlyList<TopPad>? TopPads { get; init; }

    /// <summary>How deep the top pads are set into the moulding (default min(0.1, A/4)).</summary>
    public Dim? TopPadThickness { get; init; }

    /// <summary>How far the top pads stand above the moulding's top (default 0: flush). The envelope grows by it.</summary>
    public Dim? TopPadProtrusion { get; init; }

    private protected virtual double DefaultDraft => 8;

    /// <summary>True for pressed ceramic bodies, whose edges are left unrounded by default.</summary>
    private protected virtual bool SharpEdges => false;

    /// <summary>The pin-1 mark used when <see cref="Pin1"/> is not given, for the leads as placed.</summary>
    private protected virtual Pin1Mark DefaultPin1(IReadOnlyList<(PackageSide Side, double Offset, double Width)> places) => Pin1Mark.None;

    /// <summary>
    /// True when the leads look the same with the part turned half a turn: every lead has a twin
    /// of the same width on the other side, at the opposite offset. Then nothing but a mark on the
    /// body tells pin 1 from the last pin.
    /// </summary>
    private protected static bool HalfTurnSymmetric(IReadOnlyList<(PackageSide Side, double Offset, double Width)> places) =>
        places.All(p => places.Any(q => q.Side != p.Side && Math.Abs(q.Offset + p.Offset) < 1e-9 && Math.Abs(q.Width - p.Width) < 1e-9));

    /// <summary>The name used when <see cref="PackageTemplate.Name"/> is not given.</summary>
    private protected virtual string DefaultName(int pins) => $"{Family}-{pins}";

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        double d = ctx.Positive("D", D), e1 = ctx.Positive("E1", E1), e = ctx.Positive("E", E), a = ctx.Positive("A", A);
        bool flat = Form == LeadForm.Flat, jbend = Form == LeadForm.JBend, straight = Form == LeadForm.Straight, under = Form == LeadForm.FormedUnder;
        double c0 = LeadThickness.At(ctx.Options.Variant);
        double a1 = ctx.Use("A1", A1, flat || straight ? 0 : jbend ? 0.8 : under ? Math.Round((c0 + 0.05) * 1000) / 1000 : 0.1,
            flat || straight ? "the body sits on the seating plane" : jbend ? "typical SOJ standoff" : under ? "clear of the feet formed under it" : "typical standoff");
        double c = ctx.Positive("c", LeadThickness), b = ctx.Positive("b", LeadWidth);
        double l = jbend || straight ? 0 : ctx.Positive("L", L);
        if (JSpan is not null && !jbend)
        {
            throw new ArgumentException($"{Family}: JSpan applies to J-bend leads only.");
        }
        if (!(e > e1))
        {
            throw new ArgumentException($"{Family}: the lead span E ({e}) must exceed the body width E1 ({e1}).");
        }

        List<(PackageSide Side, double Offset, double Width)> places = Places(ctx, b);
        double draft = ctx.Use("draft", Draft, DefaultDraft, "typical mould draft", DimensionUnit.Degree);
        double exit = flat ? c / 2 : ctx.Use("exit height", ExitHeight, a1 + (0.4 * (a - a1)), "parting line 40 % up the body");
        if ((straight || under) && (!(exit - (c / 2) > a1) || !(exit + (c / 2) < a)))
        {
            throw new ArgumentException($"{Family}: {(straight ? "straight" : "formed-under")} leads (thickness {c}) must leave the body's side between its underside ({a1}) and top ({a}); exit height {exit}.");
        }

        // Formed-under feet tuck in under the body, which must stand above them.
        if (under && (e / 2) - l < e1 / 2 && !(a1 > c))
        {
            throw new ArgumentException($"{Family}: the formed-under feet run in under the body (to {(e / 2) - l:0.###} from the centre), so its underside (A1 {a1}) must be above the lead thickness ({c}).");
        }

        if (under && !((e / 2) - l > 0))
        {
            throw new ArgumentException($"{Family}: the formed-under feet (L {l}) reach past the body's centre line from E/2 ({e / 2}).");
        }
        double roundLimit = 0.05 * Math.Min(Math.Min(e1, d), 2 * (a - a1));

        // Rounded corners are drafted with the sides: each level's outline is the parting line's
        // taken in by the draft, so a corner's radius shrinks by that inset going away from the
        // parting line. It must stay above it at the top and the bottom, as the outline cannot
        // turn sharp part way up. The default top and bottom rounds then stay under a third of
        // the corners' radius there, the most a round can run on round a corner.
        double draftBelow = DraftBelow is Dim below ? ctx.Use("draft below", below, DimensionUnit.Degree) : draft;
        if (!(draftBelow >= 0) || !(draftBelow < 45))
        {
            throw new ArgumentException($"{Family}: the draft below the parting line ({draftBelow}°) must be from 0 to under 45°.");
        }

        double tan = Math.Tan(draft * Math.PI / 180), tanBelow = Math.Tan(draftBelow * Math.PI / 180);
        double insetTop = Math.Max(0, a - exit) * tan, insetBottom = Math.Max(0, exit - a1) * tanBelow;
        double cornerGiven = CornerRadius?.At(ctx.Options.Variant) ?? 0;
        double topDefault = SharpEdges ? 0 : Math.Min(0.1, roundLimit), bottomDefault = flat ? 0 : topDefault / 2;
        if (cornerGiven > 0)
        {
            double least = Math.Max(insetTop, insetBottom);
            if (!(cornerGiven > least + 1e-3))
            {
                throw new ArgumentException(string.Create(CultureInfo.InvariantCulture,
                    $"{Family}: the corner radius ({cornerGiven}) must be more than {least:0.###}, which the {(insetTop >= insetBottom ? draft : draftBelow)}° draft takes the sides in at the {(insetTop >= insetBottom ? "top" : "bottom")}; or 0 for square corners."));
            }

            // A round under 0.01 would not show: the edges are left square.
            topDefault = Math.Min(topDefault, (cornerGiven - insetTop) / 3);
            bottomDefault = Math.Min(bottomDefault, (cornerGiven - insetBottom) / 3);
            topDefault = topDefault < 0.01 ? 0 : topDefault;
            bottomDefault = bottomDefault < 0.01 ? 0 : bottomDefault;
        }

        double topRound = ctx.Use("top round", TopRound, topDefault, cornerGiven > 0 ? "proportional to the body, a third of the corners' radius at the top at most" : "proportional to the body");
        double bottomRound = ctx.Use("bottom round", BottomRound, bottomDefault, flat ? "flat leads: square underside" : "half the top round");
        double corner = ctx.Use("corner radius", CornerRadius, 0, "square corners");

        Profile outline = corner > 0 ? Profile.RoundedRect(e1, d, corner) : Profile.Rect(e1, d);

        // The pin-1 notch: a half-round cut into the top at the end nearer pin 1 (for leads on the
        // left and right, the end along Y nearer pin 1's lead; on the top and bottom, along X),
        // centred on that end's edge at the parting line. It is cut before the top is rounded, so
        // its rim is rounded with the top.
        double notch = NotchDiameter is Dim notchGiven ? ctx.Positive("notch diameter", notchGiven) : 0;
        (Vec2 Centre, Vec2 Min, Vec2 Max)? notchAt = null;
        Func<Solid, Solid>? cutNotch = null;
        if (notch > 0)
        {
            bool sides = places[0].Side is PackageSide.Left or PackageSide.Right;
            double toward = places[0].Offset >= 0 ? 1 : -1, across = sides ? e1 : d, end = sides ? d / 2 : e1 / 2;
            if (!(notch < across / 2))
            {
                throw new ArgumentException($"{Family}: the pin-1 notch ({notch}) must be less than half the body's width across its end ({across}).");
            }

            double above = a - exit;
            double depth = ctx.Use("notch depth", NotchDepth, Math.Min(0.5, 0.25 * above), "a quarter of the body above the parting line");
            if (!(depth > 0) || !(depth < above))
            {
                throw new ArgumentException($"{Family}: the notch's depth ({depth}) must be above 0 and less than the body above the parting line ({above:0.###}).");
            }

            Vec2 centre = sides ? new Vec2(0, toward * end) : new Vec2(toward * end, 0), half = new Vec2(notch / 2, notch / 2);
            notchAt = (centre, centre - half, centre + half);
            TopMetal.CheckClearOf(Family, TopPads, centre - half, centre + half);
            Solid cutter = Feature.Extrude(Profile.Circle(notch / 2, centre), Workplane.XY.Offset(a - depth), depth + 1, new ExtrudeOptions(Name: "notch"));
            cutNotch = s => ctx.Cosmetic("pin-1 notch", s, x => x.Subtract(cutter));
        }
        else if (NotchDepth is not null)
        {
            throw new ArgumentException($"{Family}: a notch depth is given, but no NotchDiameter.");
        }

        Solid body = Shapes.Moulded(ctx, outline, a1, a, exit, draft, topRound, bottomRound, beforeRound: cutNotch, draftBelowDegrees: DraftBelow is null ? null : draftBelow);

        // Each lead's pin number, and the lead (its index) each number names.
        int[] numbers = LeadNumbers(places.Count);
        var leadOf = new Dictionary<int, int>();
        for (int i = 0; i < numbers.Length; i++)
        {
            leadOf[numbers[i]] = i;
        }

        // Each lead's inner end (a gull-wing's where it leaves the body) and tip, out from the
        // centre: the package's L and E unless a flat lead gives its own L or stand-out.
        var leadReach = new (double Inner, double Tip, bool Own)[places.Count];
        for (int i = 0; i < places.Count; i++)
        {
            LeadPlacement? placed = Leads is { Count: > 0 } ? Leads[i] : null;
            if (placed?.StandOut is null && placed?.L is null)
            {
                leadReach[i] = (flat ? (e1 / 2) - Math.Min(l, e1 / 4) : e1 / 2, e / 2, false);
                continue;
            }

            double standOut = placed.StandOut is Dim so ? ctx.Use($"stand-out (pin {i + 1})", so, 0, "") : (e - e1) / 2;
            double li = placed.L is Dim gl ? ctx.Positive($"L (pin {i + 1})", gl) : l;
            if (!flat || standOut < 0)
            {
                throw new ArgumentException($"{Family}: lead {i + 1}'s own stand-out or L applies to flat leads only, and stands out no less than 0 ({standOut}).");
            }

            leadReach[i] = ((e1 / 2) - Math.Min(li, e1 / 4), (e1 / 2) + standOut, true);
        }

        // A wide shoulder narrowing to the foot, and the drop's angle: gull-wing leads only. The
        // shoulders must clear each other along each side.
        double? shoulderWidth = ShoulderWidth is Dim sw ? ctx.Positive("b1 (shoulder)", sw) : null;
        double? leadAngle = LeadAngle is Dim la ? ctx.Use("lead angle", la, DimensionUnit.Degree) : null;
        if ((shoulderWidth is not null && (flat || straight || under)) || (leadAngle is not null && Form != LeadForm.GullWing))
        {
            throw new ArgumentException($"{Family}: a shoulder width shapes gull-wing and J-bend leads, and a lead angle gull-wing leads, only.");
        }

        // J-bend (SOJ) leads: out of the side, down outside it with the outer face at E/2, and
        // curled in under the body, the J's inner leg at JSpan / 2 (its centre line).
        double jRadius = 0, jBend = 0;
        if ((jbend || under) && places.Any(p => p.Side is not (PackageSide.Left or PackageSide.Right)))
        {
            throw new ArgumentException($"{Family}: {(jbend ? "J-bend" : "formed-under")} leads run along the left and right sides only.");
        }

        if (jbend)
        {
            double outerLeg = (e / 2) - (c / 2);
            double span = ctx.Use("J span", JSpan, Math.Round((e - c - 1.6) * 100) / 100, "J curls 0.4 in radius to the centre line");
            jRadius = (outerLeg - (span / 2)) / 2;
            jBend = ctx.Use("bend radius", BendRadius, Math.Max(c, 0.1), "about the lead thickness");
            if (!(jRadius >= 0.55 * c))
            {
                throw new ArgumentException($"{Family}: the J's inner legs (JSpan {span}) must stand further in from its outer legs (E {e}) than the lead thickness, so the J curl ({2 * jRadius:0.###} across) has room.");
            }
        }

        if (leadAngle is double angle && !(angle >= 20 && angle <= 90))
        {
            throw new ArgumentException($"{Family}: the lead angle ({angle}°) must be from 20° to 90°.");
        }

        if (shoulderWidth is double wideShoulder)
        {
            double closest = places.GroupBy(p => p.Side)
                .SelectMany(g => g.OrderBy(p => p.Offset).Zip(g.OrderBy(p => p.Offset).Skip(1), (p, q) => q.Offset - p.Offset))
                .DefaultIfEmpty(double.MaxValue).Min();
            if (places.Any(p => !(p.Width <= wideShoulder)) || !(wideShoulder < closest))
            {
                throw new ArgumentException($"{Family}: the shoulders (b1 {wideShoulder}) must be no narrower than the leads and narrower than their pitch ({closest:0.###}).");
            }
        }

        // One lead per distinct width and reach, built on the right at y = 0 and placed round the body.
        var leadCache = new Dictionary<(double, double, double), Solid>();
        Solid Lead(double width, double inner, double tip)
        {
            if (!leadCache.TryGetValue((width, inner, tip), out Solid? lead))
            {
                lead = flat
                    ? Shapes.FlatLead(inner, tip, c, width)
                    : straight
                    ? Shapes.FlatLead((e1 / 2) - Math.Min(0.1, e1 / 10), tip, c, width).Translated(new Vec3(0, 0, exit - (c / 2)))
                    : under
                    ? Shapes.FormedUnderLead(Family, (e1 / 2) - Math.Min(0.1, e1 / 10), e1 / 2, exit, e / 2, c, width,
                        ctx.Use("bend radius", BendRadius, Math.Max(c, 0.1), "about the lead thickness"), l)
                    : jbend
                    ? Shapes.SojLead(Family, (e1 / 2) - Math.Min(0.1, e1 / 10), e1 / 2, exit, e / 2, c, width, jBend, jRadius, a1, shoulderWidth)
                    : Shapes.GullWingLead(ctx, (e1 / 2) - Math.Min(0.1, e1 / 10), e1 / 2, exit, e / 2, c, width,
                        ctx.Use("bend radius", BendRadius, Math.Max(c, 0.1), "about the lead thickness"), l, shoulderWidth, leadAngle);
                leadCache[(width, inner, tip)] = lead;
            }

            return lead;
        }

        List<Solid> pins = [.. places.Select((p, i) => Shapes.Place(Lead(p.Width, leadReach[i].Inner, leadReach[i].Tip), p.Side, p.Offset))];

        // How far out the tips reach on each side: E / 2, or as far as that side's own stand-outs go.
        double Side(PackageSide side) => Enumerable.Range(0, places.Count).Where(i => places[i].Side == side).Select(i => leadReach[i].Tip).DefaultIfEmpty(e / 2).Max();
        double leftTip = Side(PackageSide.Left), rightTip = Side(PackageSide.Right);
        if (flat && a1 < c)
        {
            foreach (Solid pin in pins)
            {
                body = body.Subtract(pin);
            }
        }

        // The exposed pads: the lead frame's paddles showing through the underside. The one pad of
        // D2 × E2 is centred unless placed and lies inside the body; pads placed one by one may run
        // out past the moulding as ears. Each lead's footprint (seen from above) is checked against
        // each pad: those it joins it must reach, the rest it must stay clear of.
        var padSolids = new List<Solid>();
        bool padSeated = false;
        bool single = D2 is not null && E2 is not null;
        if (Pads is { Count: > 0 } && (D2 is not null || E2 is not null || PadX is not null || PadY is not null || PadJoins is not null))
        {
            throw new ArgumentException($"{Family}: give the Pads one by one, or one pad (D2, E2, PadX, PadY, PadJoins), not both.");
        }

        List<FlatLeadPad> given = Pads is { Count: > 0 } list ? [.. list]
            : single ? [new FlatLeadPad(PadX is null ? 0 : ctx.Use("pad X", PadX, 0, "centred"), PadY is null ? 0 : ctx.Use("pad Y", PadY, 0, "centred"), ctx.Positive("E2", E2!.Value), ctx.Positive("D2", D2!.Value)) { Joins = PadJoins }]
            : [];
        if (given.Count > 0)
        {
            double z0 = ctx.Use("pad standoff", PadStandoff ?? Dim.Derived(a1, "flush with the moulding's underside"));
            if (z0 < 0 || z0 > a1 + 1e-9)
            {
                throw new ArgumentException($"{Family}: the exposed pad's underside ({z0}) must be between the seating plane and the moulding's underside (A1 {a1}).");
            }

            // Set into the moulding as far as on a quad flat pack: under the leads where they leave the body.
            double t = Math.Min(0.1, 0.5 * (flat ? a - a1 : exit - (c / 2) - a1));
            if (!(t > 0))
            {
                throw new ArgumentException($"{Family}: the leads leave the body too low (exit {exit}) for an exposed pad under them.");
            }

            var outlines = new List<Profile>();
            var cutBacks = new List<List<Solid>>();
            for (int k = 0; k < given.Count; k++)
            {
                FlatLeadPad pd = given[k];
                string which = single
                    ? string.Create(CultureInfo.InvariantCulture, $"{Family}: the exposed pad ({pd.Width} × {pd.Length} at {pd.X}, {pd.Y})")
                    : string.Create(CultureInfo.InvariantCulture, $"{Family}: pad {k + 1} ({pd.Width} × {pd.Length} at {pd.X}, {pd.Y})");
                (double X0, double X1, double Y0, double Y1) box = (pd.X - (pd.Width / 2), pd.X + (pd.Width / 2), pd.Y - (pd.Length / 2), pd.Y + (pd.Length / 2));
                if (!(pd.Width > 0) || !(pd.Length > 0))
                {
                    throw new ArgumentException($"{which} needs a size.");
                }

                if (single && (!(box.X0 > -e1 / 2) || !(box.X1 < e1 / 2) || !(box.Y0 > -d / 2) || !(box.Y1 < d / 2)))
                {
                    throw new ArgumentException($"{which} must lie inside the {e1} × {d} body.");
                }

                Profile shape = Profile.Rect(pd.Width, pd.Length, new Vec2(pd.X, pd.Y));
                for (int j = 0; j < (pd.Tabs?.Count ?? 0); j++)
                {
                    FlatNoLeadTab tab = pd.Tabs![j];
                    Profile rect = Profile.Rect(tab.Width, tab.Length, new Vec2(tab.X, tab.Y));
                    IReadOnlyList<Profile> whole = tab.Width > 0 && tab.Length > 0 && FlatNoLead.Touch(shape, rect) ? Profile.Boolean(shape, rect, ProfileBooleanOp.Union) : [];
                    if (whole.Count != 1)
                    {
                        throw new ArgumentException($"{which}: tab {j + 1} ({tab.Width} × {tab.Length} at {tab.X}, {tab.Y}) must have a size and meet the pad or an earlier tab.");
                    }

                    shape = FlatNoLead.WithoutSlivers(whole[0]);
                }

                (Vec2 lo, Vec2 hi) = shape.Bounds;
                if (lo.X < -leftTip - 1e-9 || hi.X > rightTip + 1e-9 || Profile.Boolean(shape, outline, ProfileBooleanOp.Intersect).Count == 0)
                {
                    throw new ArgumentException($"{which} must reach no further out than the lead tips (E {e}) and lie partly under the moulding.");
                }

                HashSet<int> joins = [.. pd.Joins ?? []];
                if (joins.Count > 0 && !flat)
                {
                    throw new ArgumentException($"{Family}: only flat leads can be one piece with an exposed pad ({(single ? "PadJoins" : "Joins")}).");
                }

                var cutBack = new List<Solid>();
                for (int i = 0; i < places.Count; i++)
                {
                    (PackageSide side, double offset, double width) = places[i];
                    (double x0, double x1) = side == PackageSide.Right ? (leadReach[i].Inner, leadReach[i].Tip) : (-leadReach[i].Tip, -leadReach[i].Inner);
                    Profile foot = Profile.Rect(x1 - x0, width, new Vec2((x0 + x1) / 2, offset));
                    bool touches = FlatNoLead.Touch(shape, foot);
                    if (!joins.Remove(numbers[i]))
                    {
                        if (touches)
                        {
                            throw new ArgumentException($"{which} overlaps or touches lead {numbers[i]}{(flat ? $"; list it in {(single ? "PadJoins" : "Joins")} if they are one piece" : "")}.");
                        }
                    }
                    else if (!touches)
                    {
                        throw new ArgumentException($"{which} joins lead {numbers[i]} but does not reach it.");
                    }
                    else if (Profile.Boolean(shape, foot, ProfileBooleanOp.Intersect).Count > 0)
                    {
                        cutBack.Add(pins[i]);
                    }
                }

                if (joins.Count > 0)
                {
                    throw new ArgumentException($"{which} joins lead {joins.Min()}, but there is no lead {joins.Min()}.");
                }

                outlines.Add(shape);
                cutBacks.Add(cutBack);
            }

            // Pads that touch or overlap are one piece of lead frame: join them, in the order of
            // their first pad.
            int[] group = [.. Enumerable.Range(0, given.Count)];
            int Find(int i) => group[i] == i ? i : group[i] = Find(group[i]);
            for (int i = 0; i < given.Count; i++)
            {
                for (int j = 0; j < i; j++)
                {
                    if (FlatNoLead.Touch(outlines[i], outlines[j]))
                    {
                        group[Find(i)] = Find(j);
                    }
                }
            }

            foreach (IGrouping<int, int> members in Enumerable.Range(0, given.Count).GroupBy(Find).OrderBy(g => g.Key))
            {
                Profile whole = outlines[members.First()];
                foreach (int m in members.Skip(1))
                {
                    IReadOnlyList<Profile> joined = Profile.Boolean(whole, outlines[m], ProfileBooleanOp.Union);
                    if (joined.Count != 1)
                    {
                        throw new ArgumentException($"{Family}: pad {m + 1} comes within {FlatNoLead.Apart} of pad {members.First() + 1} without meeting it.");
                    }

                    whole = FlatNoLead.WithoutSlivers(joined[0]);
                }

                Solid padSolid = Feature.Extrude(whole, Workplane.XY.Offset(z0), a1 + t - z0, new ExtrudeOptions(Name: "pad"));
                body = body.Subtract(padSolid);
                foreach (Solid lead in members.SelectMany(m => cutBacks[m]).Distinct())
                {
                    padSolid = padSolid.Subtract(lead);
                }

                padSolids.Add(padSolid);
            }

            padSeated = z0 <= 1e-9;
        }
        else if (D2 is not null || E2 is not null)
        {
            throw new ArgumentException($"{Family}: give the exposed pad's D2 with its E2.");
        }

        // Combs: bars along the body's side across neighbouring leads, filling the gaps between
        // them: one piece per gap, named by the leads either side of it.
        var combs = new List<(string Name, Solid Solid)>();
        foreach ((LeadComb comb, int k) in (LeadCombs ?? []).Select((x, k) => (x, k + 1)))
        {
            if (!flat)
            {
                throw new ArgumentException($"{Family}: only flat leads can be joined by a comb.");
            }

            if (comb.Pins is not { Count: >= 2 } || comb.Pins.Any(n => !leadOf.ContainsKey(n)) || comb.Pins.Distinct().Count() != comb.Pins.Count
                || comb.Pins.Select(n => places[leadOf[n]].Side).Distinct().Count() != 1)
            {
                throw new ArgumentException($"{Family}: comb {k} must join two or more different leads ({string.Join(", ", numbers)}) on one side.");
            }

            if (comb.Pins.Any(n => leadReach[leadOf[n]].Own))
            {
                throw new ArgumentException($"{Family}: comb {k} joins a lead with its own stand-out or L; combs join leads of the package's E and L.");
            }

            // Outside the body (the default): from the body's side out by Length, short of the tips.
            // From the slots' ends (SlotLength given, from the tips): inwards to the leads' inner
            // ends, or by Length, and under the moulding where it passes the body's side (HSOF).
            double leadInner = (e1 / 2) - Math.Min(l, e1 / 4), outer, inward;
            if (comb.SlotLength is double slot)
            {
                outer = (e / 2) - slot;
                if (!(slot > 0) || !(outer > leadInner + 1e-9))
                {
                    throw new ArgumentException($"{Family}: comb {k}'s slots ({slot}) must be longer than 0 and end on the leads, which run {(e / 2) - leadInner:0.###} in from their tips; lengthen L for a comb further in.");
                }

                inward = comb.Length ?? (outer - leadInner);
                if (!(inward > 0) || inward > outer - leadInner + 1e-9)
                {
                    throw new ArgumentException($"{Family}: comb {k} must run in from its slots' ends by more than 0 and no further than the leads' inner ends ({outer - leadInner:0.###}).");
                }
            }
            else
            {
                if (comb.Length is not double reach || !(reach > 0) || !(reach < (e - e1) / 2))
                {
                    throw new ArgumentException($"{Family}: comb {k} must reach out from the body by more than 0 and less than the leads do ({(e - e1) / 2:0.###}), or give its SlotLength.");
                }

                (outer, inward) = ((e1 / 2) + reach, reach);
            }

            PackageSide side = places[leadOf[comb.Pins[0]]].Side;
            double y0 = comb.Pins.Min(n => places[leadOf[n]].Offset - (places[leadOf[n]].Width / 2)), y1 = comb.Pins.Max(n => places[leadOf[n]].Offset + (places[leadOf[n]].Width / 2));
            for (int i = 0; i < places.Count; i++)
            {
                if (!comb.Pins.Contains(numbers[i]) && places[i].Side == side && places[i].Offset + (places[i].Width / 2) > y0 && places[i].Offset - (places[i].Width / 2) < y1)
                {
                    throw new ArgumentException($"{Family}: comb {k} would run across lead {numbers[i]}, which it does not join.");
                }
            }

            (double x0, double x1) = side == PackageSide.Right ? (outer - inward, outer) : (-outer, -outer + inward);
            List<int> order = [.. comb.Pins.OrderByDescending(n => places[leadOf[n]].Offset)];
            for (int g = 0; g + 1 < order.Count; g++)
            {
                (int upper, int lower) = (order[g], order[g + 1]);
                double top = places[leadOf[upper]].Offset - (places[leadOf[upper]].Width / 2), bottom = places[leadOf[lower]].Offset + (places[leadOf[lower]].Width / 2);
                if (top - bottom > 1e-9)
                {
                    Solid piece = Primitives.Box(new Vec3(x0, bottom, 0), new Vec3(x1, top, c), name: "comb");
                    if (padSolids.Any(ps => ps.Bounds is Box3 pb && pb.Min.X < x1 - 1e-9 && pb.Max.X > x0 + 1e-9 && pb.Min.Y < top - 1e-9 && pb.Max.Y > bottom + 1e-9))
                    {
                        throw new ArgumentException($"{Family}: comb {k} runs into the exposed pad.");
                    }

                    // Under the moulding the body is cut away round it, as round the leads.
                    if (a1 < c && Math.Min(Math.Abs(x0), Math.Abs(x1)) < (e1 / 2) - 1e-9)
                    {
                        body = body.Subtract(piece);
                    }

                    combs.Add(($"comb {Math.Min(upper, lower)}-{Math.Max(upper, lower)}", piece));
                }
            }
        }

        // The pin-1 bevel: a 45° cut along the top edge on pin 1's side, from `bevel` in across the
        // top (from the edge the top and the drafted side would meet in, ignoring the round). It
        // reaches down the side t = bevel / (1 − tan draft), which must stay above the leads.
        double slope = Math.Tan(Math.Max(0, draft) * Math.PI / 180), topEdge = (-e1 / 2) + (Math.Max(0, a - exit) * slope);
        double bevel = 0;
        if (Pin1Bevel is Dim pin1Bevel)
        {
            bevel = ctx.Positive("pin-1 bevel", pin1Bevel);
            double drop = bevel / (1 - slope);
            if (!(slope < 1) || !(drop < a - exit - (c / 2)) || !(bevel < -topEdge))
            {
                throw new ArgumentException($"{Family}: the pin-1 bevel ({bevel}) must stay above the leads (it reaches {drop:0.###} down the side, and they leave the body {a - exit - (c / 2):0.###} below the top) and short of the top's middle.");
            }

            const double Over = 0.05;
            double x0 = topEdge + bevel, outside = (-e1 / 2) - Over - (2 * drop);
            Profile cut = Profile.Polygon([new(x0 + Over, a + Over), new(x0 - drop - Over, a - drop - Over), new(outside, a - drop - Over), new(outside, a + Over)]);
            Solid wedge = Feature.Extrude(cut, Workplane.XZ, d + (2 * Over), new ExtrudeOptions(Name: "pin1 bevel")).Translated(new Vec3(0, (d / 2) + Over, 0));
            body = body.Subtract(wedge);
        }

        Pin1Mark mark = Pin1 ?? DefaultPin1(places);
        if (mark == Pin1Mark.Band)
        {
            // Across the top's flat (inside the drafted sides, the round and any bevel) at the
            // end over pin 1's lead.
            PackageSide side = places[0].Side;
            double lean = Math.Max(0, a - exit) * slope, fx = (e1 / 2) - lean - topRound, fy = (d / 2) - lean - topRound;
            double length = side is PackageSide.Left or PackageSide.Right ? e1 : d;
            double width = ctx.Use("pin-1 band width", Pin1BandWidth, Math.Round(0.15 * length * 100) / 100, "15 % of the body's length");
            double inset = ctx.Use("pin-1 band offset", Pin1BandOffset, Math.Min(0.1, 0.05 * length), "just in from the flat's edge") + (side == PackageSide.Left ? bevel : 0);
            (Vec2 min, Vec2 max) = Shapes.Pin1BandRect(Family, side, fx, fy, width, inset);
            TopMetal.CheckClearOf(Family, TopPads, min, max);
            if (notchAt is (_, Vec2 nMin, Vec2 nMax) && nMin.X < max.X && nMax.X > min.X && nMin.Y < max.Y && nMax.Y > min.Y)
            {
                throw new ArgumentException($"{Family}: the pin-1 band runs into the pin-1 notch.");
            }
            body = Shapes.Band(ctx, body, a, min, max, ctx.Palette.Marking, "pin-1 band");
        }
        else if (Pin1BandWidth is not null || Pin1BandOffset is not null)
        {
            throw new ArgumentException($"{Family}: a pin-1 band width or offset is given, but pin 1 is not marked with a band.");
        }

        if (mark is Pin1Mark.None or Pin1Mark.Band)
        {
            _ = Shapes.Pin1Centre(Family, mark, Pin1At, default, default);
        }
        else if (mark != Pin1Mark.None)
        {
            double dia = ctx.Use("pin-1 mark diameter", Pin1Diameter, Math.Min(0.8, 0.3 * Math.Min(e1, d)), "proportional to the body");
            double inset = dia / 2 + Math.Max(topRound, 0.1 * dia) + (Math.Max(0, a - exit) * Math.Tan(draft * Math.PI / 180)) + 0.05;

            // Moved in across the top by the bevel, to stay on the flat.
            Vec2 at = Shapes.Pin1Centre(Family, mark, Pin1At, new Vec2((-e1 / 2) + inset + bevel, (-d / 2) + inset), new Vec2((e1 / 2) - inset, (d / 2) - inset));
            if (Pin1At is not null)
            {
                TopMetal.CheckClearOf(Family, TopPads, at - new Vec2(dia / 2, dia / 2), at + new Vec2(dia / 2, dia / 2));
            }

            if (notchAt is (Vec2 nc, _, _) && !((at - nc).Length >= (notch / 2) + (dia / 2) + 0.05))
            {
                throw new ArgumentException(string.Create(CultureInfo.InvariantCulture,
                    $"{Family}: the pin-1 mark at ({at.X}, {at.Y}) runs into the pin-1 notch; move it with Pin1At, or set Pin1 = Pin1Mark.None."));
            }

            body = Shapes.MarkPin1(ctx, body, mark, a, at, dia, Math.Min(0.05, 0.25 * (a - exit)));
        }

        // Exposed metal on the top: on its flat, inside the drafted sides and the round.
        (List<Solid> topPads, double proud) = (new List<Solid>(), 0.0);
        if (TopPads is { Count: > 0 } givenTop)
        {
            double depth = ctx.Use("top pad thickness", TopPadThickness, Math.Min(0.1, a / 4), "set a little into the moulding");
            proud = TopPadProtrusion is null ? 0 : ctx.Use("top pad protrusion", TopPadProtrusion, 0, "flush with the top");
            double lean = Math.Max(0, a - exit) * slope;
            if (!(depth > 0) || !(depth < a - exit - (c / 2)) || proud < 0)
            {
                throw new ArgumentException($"{Family}: the top pads must be set into the moulding by more than 0 and less than its height above the leads ({a - exit - (c / 2):0.###}), and stand no lower than its top.");
            }

            (body, topPads) = TopMetal.Apply(Family, body, givenTop, a, depth, proud, (e1 / 2) - lean - topRound, (d / 2) - lean - topRound);
        }
        else if (TopPadThickness is not null || TopPadProtrusion is not null)
        {
            throw new ArgumentException($"{Family}: a top pad thickness or protrusion is given, but no top pads.");
        }

        var terminals = new List<TerminalSpec>();
        string name = Name ?? DefaultName(pins.Count) + (padSolids.Count == 0 ? "" : "-EP");
        Part part = new Part(name).Add("body", body, ctx.Palette.Epoxy);
        for (int i = 0; i < pins.Count; i++)
        {
            string pin = numbers[i].ToString(CultureInfo.InvariantCulture);
            part = part.Add($"pin{pin}", pins[i], ctx.Palette.Tin);
            if (jbend)
            {
                // A J touches the board along a line under its curl: the contact is where it comes
                // within 0.05 of the board, a strip 2 √(2Rh − h²) wide for the curl's outer radius R.
                double outerR = jRadius + (c / 2), h = Math.Min(0.05, outerR / 2), halfW = Math.Sqrt((2 * outerR * h) - (h * h));
                double xc = ((e / 2) - (c / 2) - jRadius) * (places[i].Side == PackageSide.Left ? -1 : 1), y0 = places[i].Offset - (places[i].Width / 2), y1 = places[i].Offset + (places[i].Width / 2);
                terminals.Add(new TerminalSpec(pin, $"pin{pin}", Contact: [new(xc - halfW, y0), new(xc + halfW, y0), new(xc + halfW, y1), new(xc - halfW, y1)]));
                continue;
            }

            terminals.Add(new TerminalSpec(pin, $"pin{pin}", Seated: !straight));
        }

        part = TopMetal.Add(part, topPads, ctx.Palette.Tin);
        foreach ((string combName, Solid combSolid) in combs)
        {
            part = part.Add(combName, combSolid, ctx.Palette.Tin);
        }

        for (int k = 0; k < padSolids.Count; k++)
        {
            string padName = padSolids.Count == 1 ? "pad" : string.Create(CultureInfo.InvariantCulture, $"pad {k + 1}");
            part = part.Add(padName, padSolids[k], ctx.Palette.Tin);
            terminals.Add(new TerminalSpec((numbers.Max() + k + 1).ToString(CultureInfo.InvariantCulture), padName, "pad", Seated: padSeated));
        }

        double halfY = Math.Max(d / 2, places.Max(p => p.Side is PackageSide.Left or PackageSide.Right ? Math.Abs(p.Offset) + (p.Width / 2) : 0));
        halfY = padSolids.Aggregate(halfY, (y, ps) => Math.Max(y, Math.Max(ps.Bounds.Max.Y, -ps.Bounds.Min.Y)));
        var envelope = new Envelope(new Box3(new Vec3(-Math.Max(leftTip, e1 / 2), -halfY, 0), new Vec3(Math.Max(rightTip, e1 / 2), halfY, a + proud)));
        return new PackageBuild(part, envelope, terminals);
    }

    private List<(PackageSide Side, double Offset, double Width)> Places(BuildContext ctx, double b)
    {
        if (Leads is { Count: > 0 } leads)
        {
            if (leads.Any(p => p.Side is PackageSide.Top or PackageSide.Bottom))
            {
                throw new ArgumentException($"{Family}: a dual-row package has leads on its left and right sides only.");
            }

            return [.. leads.Select((p, i) => (p.Side, p.Offset, p.Width is Dim w ? ctx.Positive($"b (pin {i + 1})", w) : b))];
        }

        if (PinsPerSide < 1)
        {
            throw new ArgumentException($"{Family}: give PinsPerSide or Leads.");
        }

        double pitch = ctx.Positive("e", Pitch);
        HashSet<int> omit = [.. Omit ?? []];
        var places = new List<(PackageSide, double, double)>();
        int pin = 0, place = 0;
        foreach ((PackageSide side, double offset) in Shapes.DualPlaces(PinsPerSide, pitch))
        {
            if (omit.Contains(++place))
            {
                continue;
            }

            pin = NumberByPlace == true ? place : pin + 1;
            double width = PinWidths is not null && PinWidths.TryGetValue(pin, out Dim w) ? ctx.Positive($"b (pin {pin})", w) : b;
            places.Add((side, offset, width));
        }

        return places;
    }

    /// <summary>Each lead's pin number, in lead order: its place's with <see cref="NumberByPlace"/>, else 1, 2, 3, ….</summary>
    private int[] LeadNumbers(int count)
    {
        if (NumberByPlace != true)
        {
            return [.. Enumerable.Range(1, count)];
        }

        if (Leads is { Count: > 0 })
        {
            throw new ArgumentException($"{Family}: NumberByPlace numbers places left by Omit; leads placed with Leads are numbered in order.");
        }

        HashSet<int> omit = [.. Omit ?? []];
        return [.. Enumerable.Range(1, 2 * PinsPerSide).Where(place => !omit.Contains(place))];
    }
}

/// <summary>
/// SOJ: small-outline J-lead packages (memories in 300 and 400 mil bodies), the leads coming out
/// of the sides, down and curled in under the body. E is the span over the leads' outer faces,
/// <see cref="DualRowPackage.JSpan"/> the spacing of the curls' inner legs; L is not used.
/// </summary>
public sealed record Soj : DualRowPackage
{
    /// <summary>Creates the template with J-bend leads.</summary>
    public Soj()
    {
        Form = LeadForm.JBend;
    }

    /// <inheritdoc/>
    public override string Family => "SOJ";

    private protected override double DefaultDraft => 7;

    private protected override Pin1Mark DefaultPin1(IReadOnlyList<(PackageSide Side, double Offset, double Width)> places) => Pin1Mark.Dimple;

    /// <summary>
    /// A 300-mil SOJ with <paramref name="pins"/> leads (20, 24, 26, 28 or 32) at 1.27 pitch, with
    /// the typical dimensions of memory makers' drawings (Alliance's SOJ-28 among them): body 7.62
    /// wide, span 8.51, J span 6.73, A 3.51, A1 0.97, b 0.46 under a 0.74 shoulder, c 0.22, and D
    /// the leads' run plus 0.64.
    /// </summary>
    public static Soj Standard(int pins) => pins is 20 or 24 or 26 or 28 or 32
        ? Common(pins) with { E1 = Dim.Range(7.49, 7.75, 7.62), E = Dim.Range(8.38, 8.64, 8.51), JSpan = Dim.Range(6.48, 6.99, 6.73) }
        : throw new ArgumentOutOfRangeException(nameof(pins), pins, "The 300-mil SOJ presets have 20, 24, 26, 28 or 32 leads; set D and PinsPerSide for others.");

    /// <summary>A 400-mil SOJ with <paramref name="pins"/> leads (32, 36, 40, 42 or 44): as <see cref="Standard"/>, the body 10.16 wide, span 11.18, J span 9.40.</summary>
    public static Soj Wide(int pins) => pins is 32 or 36 or 40 or 42 or 44
        ? Common(pins) with { E1 = Dim.Range(10.03, 10.29, 10.16), E = Dim.Range(11.05, 11.30, 11.18), JSpan = Dim.Range(9.14, 9.65, 9.40) }
        : throw new ArgumentOutOfRangeException(nameof(pins), pins, "The 400-mil SOJ presets have 32, 36, 40, 42 or 44 leads; set D and PinsPerSide for others.");

    private static Soj Common(int pins)
    {
        double d = Math.Round(((pins / 2) * 1.27) + 0.64, 2);
        return new()
        {
            PinsPerSide = pins / 2,
            D = Dim.Range(d - 0.13, d + 0.13, d), A = Dim.Range(3.25, 3.76, 3.51), A1 = Dim.Range(0.66, 1.17, 0.97),
            Pitch = 1.27, LeadWidth = Dim.Range(0.41, 0.51, 0.46), ShoulderWidth = Dim.Range(0.66, 0.81, 0.74), LeadThickness = Dim.Range(0.18, 0.25, 0.22),
        };
    }
}

/// <summary>
/// Ceramic flatpacks (CFP; TI "W", MIL-STD-1835 GDFP): a ceramic body, pressed square, with flat
/// leads running straight out of its sides in the air, as supplied. Set
/// <see cref="DualRowPackage.Form"/> to <see cref="LeadForm.GullWing"/>, with the formed span as E
/// and the foot as L, for the leads as the user forms them to the board.
/// </summary>
public sealed record Cfp : DualRowPackage
{
    /// <summary>Creates the template with straight leads.</summary>
    public Cfp()
    {
        Form = LeadForm.Straight;
    }

    /// <inheritdoc/>
    public override string Family => "CFP";

    private protected override double DefaultDraft => 0;

    private protected override bool SharpEdges => true;

    private protected override Pin1Mark DefaultPin1(IReadOnlyList<(PackageSide Side, double Offset, double Width)> places) => Pin1Mark.None;

    /// <summary>
    /// TI's 14-lead "W" (R-GDFP-F14, 4040180, MIL-STD-1835 GDFP1-F14): body 5.97–6.60 wide and
    /// 8.51–9.91 long, 1.14–2.03 high, the leads 0.38–0.48 wide and 0.10–0.20 thick at 1.27, running
    /// 6.35–9.14 out of each side with their centre line 0.66–1.14 up; the index a half-round notch
    /// in the cap at the pin-1 end.
    /// </summary>
    public static Cfp W14() => new()
    {
        PinsPerSide = 7,
        D = Dim.Range(8.51, 9.91), E1 = Dim.Range(5.97, 6.60), E = Dim.Range(5.97 + 12.70, 6.60 + 18.28, 6.285 + 15.49), A = Dim.Range(1.14, 2.03),
        ExitHeight = Dim.Range(0.66, 1.14), Pitch = 1.27, LeadWidth = Dim.Range(0.38, 0.48), LeadThickness = Dim.Range(0.10, 0.20),
        NotchDiameter = 0.8,
    };
}

/// <summary>SOIC (JEDEC MS-012/MS-013): gull-wing leads at 1.27 pitch, a pin-1 dimple.</summary>
public sealed record Soic : DualRowPackage
{
    /// <inheritdoc/>
    public override string Family => "SOIC";

    private protected override double DefaultDraft => 7;

    private protected override Pin1Mark DefaultPin1(IReadOnlyList<(PackageSide Side, double Offset, double Width)> places) => Pin1Mark.Dimple;

    /// <summary>
    /// JEDEC MS-012 (3.90 wide) with <paramref name="pins"/> leads (8, 14 or 16): D 4.90/8.65/9.90,
    /// E 6.00, A 1.75 maximum (1.65 nominal over a 0.175 standoff), b 0.41, c 0.20, L 0.635.
    /// </summary>
    public static Soic Narrow(int pins) => new()
    {
        PinsPerSide = pins / 2,
        D = pins switch { 8 => Dim.Range(4.80, 5.00), 14 => Dim.Range(8.55, 8.75), 16 => Dim.Range(9.80, 10.00), _ => throw new ArgumentOutOfRangeException(nameof(pins), pins, "MS-012 has 8, 14 or 16 leads.") },
        E1 = Dim.Range(3.80, 4.00), E = Dim.Range(5.80, 6.20), A = Dim.Range(1.35, 1.75, 1.65), A1 = Dim.Range(0.10, 0.25, 0.175),
        Pitch = 1.27, LeadWidth = Dim.Range(0.31, 0.51, 0.41), LeadThickness = Dim.Range(0.17, 0.25, 0.20), L = Dim.Range(0.40, 1.27, 0.635),
    };

    /// <summary>JEDEC MS-013 (7.50 wide) with <paramref name="pins"/> leads (16, 18, 20, 24 or 28): E 10.30, A 2.65 maximum.</summary>
    public static Soic Wide(int pins) => new()
    {
        PinsPerSide = pins / 2,
        D = pins switch { 16 => 10.30, 18 => 11.55, 20 => 12.80, 24 => 15.40, 28 => 17.90, _ => throw new ArgumentOutOfRangeException(nameof(pins), pins, "MS-013 has 16 to 28 leads.") },
        E1 = Dim.Range(7.40, 7.60), E = Dim.Range(10.00, 10.65, 10.30), A = Dim.Range(2.35, 2.65, 2.50), A1 = Dim.Range(0.10, 0.30, 0.20),
        Pitch = 1.27, LeadWidth = Dim.Range(0.31, 0.51, 0.41), LeadThickness = Dim.Range(0.20, 0.33, 0.25), L = Dim.Range(0.40, 1.27, 0.835),
    };
}

/// <summary>Shrink and thin small-outline packages (SOP, SSOP, TSOP, TSSOP, MSOP): gull-wing leads, steeper draft, a pin-1 dimple.</summary>
public sealed record Sop : DualRowPackage
{
    /// <summary>The family name ("TSSOP", "SSOP", "MSOP", "TSOP", "SOP").</summary>
    public string Kind { get; init; } = "SOP";

    /// <inheritdoc/>
    public override string Family => Kind;

    private protected override double DefaultDraft => 12;

    private protected override Pin1Mark DefaultPin1(IReadOnlyList<(PackageSide Side, double Offset, double Width)> places) => Pin1Mark.Dimple;

    /// <summary>
    /// TSSOP (JEDEC MO-153, 4.40 body, 0.65 pitch) with <paramref name="pins"/> leads (8 to 28):
    /// E 6.40, A 1.20 maximum (1.10 nominal over a 0.10 standoff), b 0.245, c 0.15, L 0.60.
    /// </summary>
    public static Sop Tssop(int pins) => new()
    {
        Kind = "TSSOP",
        PinsPerSide = pins / 2,
        D = pins switch { 8 => 3.00, 14 or 16 => 5.00, 20 => 6.50, 24 => 7.80, 28 => 9.70, _ => throw new ArgumentOutOfRangeException(nameof(pins), pins, "MO-153 at 0.65 pitch has 8 to 28 leads.") },
        E1 = Dim.Range(4.30, 4.50), E = Dim.Range(6.20, 6.60), A = Dim.Range(1.00, 1.20, 1.10), A1 = Dim.Range(0.05, 0.15, 0.10),
        Pitch = 0.65, LeadWidth = Dim.Range(0.19, 0.30, 0.245), LeadThickness = Dim.Range(0.09, 0.20, 0.15), L = Dim.Range(0.45, 0.75, 0.60),
    };

    /// <summary>MSOP (JEDEC MO-187, 3.00 × 3.00 body) with 8 leads at 0.65 or 10 at 0.50: E 4.90, A 1.10 maximum.</summary>
    public static Sop Msop(int pins) => new()
    {
        Kind = "MSOP",
        PinsPerSide = pins / 2,
        D = 3.00, E1 = 3.00, E = Dim.Range(4.75, 5.05, 4.90), A = Dim.Range(0.95, 1.10, 1.02), A1 = Dim.Range(0.05, 0.15, 0.10),
        Pitch = pins switch { 8 => 0.65, 10 => 0.50, _ => throw new ArgumentOutOfRangeException(nameof(pins), pins, "MSOP has 8 or 10 leads.") },
        LeadWidth = pins == 8 ? Dim.Range(0.22, 0.38, 0.30) : Dim.Range(0.17, 0.27, 0.22),
        LeadThickness = Dim.Range(0.08, 0.23, 0.15), L = Dim.Range(0.40, 0.70, 0.55),
    };

    /// <summary>SSOP (JEDEC MO-150, 5.30 body, 0.65 pitch) with <paramref name="pins"/> leads (14 to 30): E 7.80, A 2.00 maximum.</summary>
    public static Sop Ssop(int pins) => new()
    {
        Kind = "SSOP",
        PinsPerSide = pins / 2,
        D = pins switch { 14 or 16 => 6.20, 20 => 7.20, 24 => 8.20, 28 => 10.20, 30 => 10.20, _ => throw new ArgumentOutOfRangeException(nameof(pins), pins, "MO-150 has 14 to 30 leads.") },
        E1 = Dim.Range(5.00, 5.60, 5.30), E = Dim.Range(7.40, 8.20, 7.80), A = Dim.Range(1.65, 2.00, 1.85), A1 = Dim.Range(0.05, 0.25, 0.10),
        Pitch = 0.65, LeadWidth = Dim.Range(0.22, 0.38, 0.30), LeadThickness = Dim.Range(0.09, 0.25, 0.15), L = Dim.Range(0.55, 0.95, 0.75),
    };

    /// <summary>
    /// TSOP type II (JEDEC MS-024, leads on the long sides) with <paramref name="pins"/> leads at
    /// <paramref name="pitch"/> on a 10.16 wide body <paramref name="length"/> long: E 11.76, A 1.20 maximum.
    /// </summary>
    public static Sop TsopII(int pins, double pitch, double length) => new()
    {
        Kind = "TSOP",
        PinsPerSide = pins / 2,
        D = length, E1 = Dim.Range(10.03, 10.29, 10.16), E = Dim.Range(11.56, 11.96, 11.76), A = Dim.Range(1.00, 1.20, 1.10), A1 = Dim.Range(0.05, 0.15, 0.10),
        Pitch = pitch, LeadWidth = pitch >= 0.8 ? 0.35 : 0.22, LeadThickness = Dim.Range(0.12, 0.21, 0.15), L = Dim.Range(0.40, 0.60, 0.50),
    };
}

/// <summary>
/// SOT-23 and its smaller relatives (SC-70, SC-88) with gull-wing leads: 3, 5, 6, 8 or any
/// arrangement of leads on a small moulded body (set <see cref="DualRowPackage.Omit"/> or
/// <see cref="DualRowPackage.Leads"/>).
/// </summary>
public sealed record Sot23 : DualRowPackage
{
    /// <summary>The family name ("SOT-23", "SC-70").</summary>
    public string Kind { get; init; } = "SOT-23";

    /// <inheritdoc/>
    public override string Family => Kind;

    private protected override double DefaultDraft => 10;

    /// <summary>
    /// A dimple when the leads alone do not show which end pin 1 is at (six or eight leads, or
    /// four equal ones); none when they do (three or five).
    /// </summary>
    private protected override Pin1Mark DefaultPin1(IReadOnlyList<(PackageSide Side, double Offset, double Width)> places) =>
        HalfTurnSymmetric(places) ? Pin1Mark.Dimple : Pin1Mark.None;

    /// <summary>
    /// SOT-23 with <paramref name="leads"/> leads: 3 (JEDEC TO-236AB: pins 1 and 2 on the left,
    /// 3 on the right; 1.30 body, 2.40 span), 5 or 6 (MO-178: 1.60 body, 2.80 span; with 5, the
    /// middle place on the right is empty) or 8 (MO-178 BA, 0.65 pitch).
    /// </summary>
    public static Sot23 Standard(int leads) => leads switch
    {
        3 => new()
        {
            PinsPerSide = 3, Omit = [2, 4, 6],
            D = Dim.Range(2.80, 3.04, 2.92), E1 = Dim.Range(1.20, 1.40, 1.30), E = Dim.Range(2.10, 2.64, 2.40), A = Dim.Range(0.89, 1.12, 1.00), A1 = Dim.Range(0.01, 0.10, 0.05),
            Pitch = 0.95, LeadWidth = Dim.Range(0.30, 0.50, 0.40), LeadThickness = Dim.Range(0.08, 0.20, 0.12), L = Dim.Range(0.30, 0.60, 0.45),
        },
        5 or 6 => new()
        {
            PinsPerSide = 3, Omit = leads == 5 ? [5] : null,
            D = Dim.Range(2.75, 3.05, 2.90), E1 = Dim.Range(1.45, 1.75, 1.60), E = Dim.Range(2.60, 3.00, 2.80), A = Dim.Range(0.90, 1.45, 1.175), A1 = Dim.Range(0.00, 0.15, 0.075),
            Pitch = 0.95, LeadWidth = Dim.Range(0.30, 0.50, 0.40), LeadThickness = Dim.Range(0.08, 0.22, 0.15), L = Dim.Range(0.30, 0.60, 0.45),
        },
        8 => new()
        {
            PinsPerSide = 4,
            D = Dim.Range(2.75, 3.05, 2.90), E1 = Dim.Range(1.45, 1.75, 1.60), E = Dim.Range(2.60, 3.00, 2.80), A = Dim.Range(0.90, 1.45, 1.175), A1 = Dim.Range(0.00, 0.15, 0.075),
            Pitch = 0.65, LeadWidth = Dim.Range(0.22, 0.38, 0.30), LeadThickness = Dim.Range(0.08, 0.22, 0.15), L = Dim.Range(0.30, 0.60, 0.45),
        },
        _ => throw new ArgumentOutOfRangeException(nameof(leads), leads, "SOT-23 has 3, 5, 6 or 8 leads; use Omit or Leads for others."),
    };

    /// <summary>
    /// SC-70 (JEDEC MO-203) with 3, 5 or 6 leads at 0.65 pitch: 1.25 × 2.00 body, 2.10 span, A 1.10
    /// maximum. With 3 leads, pins 1 and 2 are on the left and 3 on the right; with 5, the middle
    /// place on the right is empty.
    /// </summary>
    public static Sot23 Sc70(int leads) => new()
    {
        Kind = "SC-70",
        PinsPerSide = 3,
        Omit = leads switch { 3 => [2, 4, 6], 5 => [5], 6 => null, _ => throw new ArgumentOutOfRangeException(nameof(leads), leads, "SC-70 has 3, 5 or 6 leads.") },
        D = Dim.Range(1.80, 2.20, 2.00), E1 = Dim.Range(1.15, 1.35, 1.25), E = Dim.Range(1.80, 2.40, 2.10), A = Dim.Range(0.80, 1.10, 0.95), A1 = Dim.Range(0.00, 0.10, 0.05),
        Pitch = 0.65, LeadWidth = Dim.Range(0.15, 0.30, 0.22), LeadThickness = Dim.Range(0.08, 0.22, 0.12), L = Dim.Range(0.26, 0.46, 0.36),
    };
}

/// <summary>
/// Small-outline transistors with flat leads lying on the seating plane (SOT-23F, SOT-563,
/// SOT-666, SOT-723, SC-89 and the like): 3, 5, 6 or any arrangement of leads.
/// </summary>
public sealed record SotFlatLead : DualRowPackage
{
    /// <summary>Creates the template with flat leads.</summary>
    public SotFlatLead()
    {
        Form = LeadForm.Flat;
    }

    /// <summary>The family name ("SOT-563", "SOT-23F", …).</summary>
    public string Kind { get; init; } = "SOT-FL";

    /// <inheritdoc/>
    public override string Family => Kind;

    private protected override double DefaultDraft => 8;

    private protected override string DefaultName(int pins) => Kind == "SOT-FL" ? $"SOT-FL-{pins}" : Kind;

    /// <summary>SOT-563 (six flat leads at 0.50 pitch, 1.60 × 1.20 body, 1.60 span, 0.55 tall).</summary>
    public static SotFlatLead Sot563() => new()
    {
        Kind = "SOT-563",
        PinsPerSide = 3,
        D = Dim.Range(1.50, 1.70, 1.60), E1 = Dim.Range(1.10, 1.30, 1.20), E = Dim.Range(1.50, 1.70, 1.60), A = Dim.Range(0.50, 0.60, 0.55),
        Pitch = 0.50, LeadWidth = Dim.Range(0.17, 0.27, 0.22), LeadThickness = Dim.Range(0.08, 0.18, 0.12), L = Dim.Range(0.10, 0.30, 0.20),
    };

    /// <summary>SOT-723 (three flat leads: pins 1 and 2 on the left at 0.80 pitch, pin 3 opposite; 1.20 × 0.80 body, 1.20 span, 0.50 tall).</summary>
    public static SotFlatLead Sot723() => new()
    {
        Kind = "SOT-723",
        Leads = [new(PackageSide.Left, 0.40), new(PackageSide.Left, -0.40), new(PackageSide.Right, 0, 0.32)],
        D = Dim.Range(1.15, 1.25, 1.20), E1 = Dim.Range(0.75, 0.85, 0.80), E = Dim.Range(1.15, 1.25, 1.20), A = Dim.Range(0.45, 0.55, 0.50),
        Pitch = 0.80, LeadWidth = Dim.Range(0.15, 0.27, 0.22), LeadThickness = Dim.Range(0.08, 0.15, 0.12), L = Dim.Range(0.15, 0.25, 0.20),
    };

    /// <summary>SOT-23F (three flat leads on a SOT-23 footprint: 2.90 × 1.60 body, 2.80 span, 0.80 tall).</summary>
    public static SotFlatLead Sot23F() => new()
    {
        Kind = "SOT-23F",
        PinsPerSide = 3, Omit = [2, 4, 6],
        D = Dim.Range(2.80, 3.00, 2.90), E1 = Dim.Range(1.50, 1.70, 1.60), E = Dim.Range(2.60, 3.00, 2.80), A = Dim.Range(0.70, 0.90, 0.80),
        Pitch = 0.95, LeadWidth = Dim.Range(0.30, 0.50, 0.40), LeadThickness = Dim.Range(0.10, 0.20, 0.15), L = Dim.Range(0.40, 0.70, 0.55),
    };
}

/// <summary>
/// SOT-143 and SOT-343: four gull-wing leads, pin 1 wider than the rest. Pins 1 and 2 are on
/// the left (pin 1 at the top), 3 and 4 on the right (4 at the top, opposite pin 1); pins 2, 3
/// and 4 sit at ±<see cref="DualRowPackage.Pitch"/>/2 and pin 1 is <see cref="Pitch1"/> above pin 2.
/// </summary>
public sealed record Sot143 : DualRowPackage
{
    /// <summary>The family name ("SOT-143", "SOT-343").</summary>
    public string Kind { get; init; } = "SOT-143";

    /// <inheritdoc/>
    public override string Family => Kind;

    /// <summary>e1: the pitch from pin 2 to the wide pin 1.</summary>
    public Dim Pitch1 { get; init; }

    /// <summary>b1: the width of pin 1.</summary>
    public Dim LeadWidth1 { get; init; }

    private protected override double DefaultDraft => 10;

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        double e = ctx.Positive("e", Pitch), e1 = ctx.Positive("e1", Pitch1);
        return (this with
        {
            Leads = Leads ?? [new(PackageSide.Left, (-e / 2) + e1, LeadWidth1), new(PackageSide.Left, -e / 2), new(PackageSide.Right, -e / 2), new(PackageSide.Right, e / 2)],
        }).ConstructBase(ctx);
    }

    private PackageBuild ConstructBase(BuildContext ctx) => base.Construct(ctx);

    private protected override string DefaultName(int pins) => Kind;

    /// <summary>SOT-143B (TO-253): 2.90 × 1.30 body, 2.40 span, pitch 1.90, pin 1 0.85 wide at 1.70 from pin 2.</summary>
    public static Sot143 Sot143B() => new()
    {
        D = Dim.Range(2.80, 3.00, 2.90), E1 = Dim.Range(1.20, 1.40, 1.30), E = Dim.Range(2.10, 2.64, 2.40), A = Dim.Range(0.90, 1.10, 1.00), A1 = Dim.Range(0.01, 0.10, 0.05),
        Pitch = 1.90, Pitch1 = 1.70, LeadWidth = Dim.Range(0.38, 0.48, 0.43), LeadWidth1 = Dim.Range(0.78, 0.89, 0.835),
        LeadThickness = Dim.Range(0.09, 0.15, 0.12), L = Dim.Range(0.25, 0.55, 0.40),
    };

    /// <summary>SOT-343 (SC-70-4): 2.00 × 1.25 body, 2.10 span, pitch 1.30, pin 1 0.60 wide at 1.15 from pin 2.</summary>
    public static Sot143 Sot343() => new()
    {
        Kind = "SOT-343",
        D = Dim.Range(1.80, 2.20, 2.00), E1 = Dim.Range(1.15, 1.35, 1.25), E = Dim.Range(1.80, 2.40, 2.10), A = Dim.Range(0.80, 1.10, 0.95), A1 = Dim.Range(0.00, 0.10, 0.05),
        Pitch = 1.30, Pitch1 = 1.15, LeadWidth = Dim.Range(0.25, 0.40, 0.30), LeadWidth1 = Dim.Range(0.55, 0.70, 0.60),
        LeadThickness = Dim.Range(0.08, 0.22, 0.12), L = Dim.Range(0.26, 0.46, 0.36),
    };
}

/// <summary>
/// SOT-223-style packages: gull-wing leads on the left and a wide gull-wing tab lead on the right
/// (pin <c>PinsPerSide + 1</c>, <see cref="TabWidth"/> wide, centred).
/// </summary>
public sealed record Sot223 : DualRowPackage
{
    /// <summary>b2: the width of the tab lead.</summary>
    public Dim TabWidth { get; init; }

    /// <inheritdoc/>
    public override string Family => "SOT-223";

    private protected override double DefaultDraft => 10;

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        if (PinsPerSide < 1)
        {
            throw new ArgumentException("SOT-223: give the number of leads on the left (PinsPerSide).");
        }

        double e = ctx.Positive("e", Pitch);
        List<LeadPlacement> leads = [.. Shapes.Offsets(PackageSide.Left, PinsPerSide, e).Select(o => new LeadPlacement(PackageSide.Left, o)), new(PackageSide.Right, 0, TabWidth)];
        return (this with { Leads = Leads ?? leads }).ConstructBase(ctx);
    }

    private PackageBuild ConstructBase(BuildContext ctx) => base.Construct(ctx);

    private protected override string DefaultName(int pins) => pins == 4 ? "SOT-223" : $"SOT-223-{pins}";

    /// <summary>
    /// SOT-223 (JEDEC TO-261AA) with three leads, or five (TO-261BA: 1.27 pitch): 6.50 × 3.50 body,
    /// 7.00 span, A 1.80 maximum, the 3.00 tab opposite.
    /// </summary>
    public static Sot223 Standard(int leads = 3) => new()
    {
        PinsPerSide = leads,
        D = Dim.Range(6.30, 6.70, 6.50), E1 = Dim.Range(3.30, 3.70, 3.50), E = Dim.Range(6.70, 7.30, 7.00), A = Dim.Range(1.50, 1.80, 1.65), A1 = Dim.Range(0.02, 0.10, 0.06),
        Pitch = leads switch { 3 => 2.30, 5 => 1.27, _ => throw new ArgumentOutOfRangeException(nameof(leads), leads, "SOT-223 has 3 or 5 leads.") },
        LeadWidth = leads == 3 ? Dim.Range(0.60, 0.84, 0.72) : Dim.Range(0.50, 0.70, 0.60), TabWidth = Dim.Range(2.90, 3.10, 3.00),
        LeadThickness = Dim.Range(0.24, 0.32, 0.28), L = Dim.Range(0.75, 1.10, 0.90),
    };
}

/// <summary>
/// A bar joining neighbouring flat leads of a <see cref="DualRowPackage"/>, filling the gaps
/// between the leads <paramref name="Pins"/>. By default it lies outside the body, from the body's
/// side out by <paramref name="Length"/> (TOLL's source comb). With <see cref="SlotLength"/> it
/// starts that far in from the leads' tips, where the slots between them end, and runs inwards to
/// the leads' inner ends (or by <paramref name="Length"/>), under the moulding where it passes the
/// body's side (Infineon HSOF's source comb, exposed only on the underside).
/// </summary>
/// <param name="Pins">The leads it joins, by pin number; two or more on one side, with no other lead between.</param>
/// <param name="Length">
/// Without <see cref="SlotLength"/>: how far it reaches out from the body's side, short of the
/// leads' tips (required). With it: how far it runs in from the slots' ends (default: to the
/// leads' inner ends).
/// </param>
public sealed record LeadComb(IReadOnlyList<int> Pins, double? Length = null)
{
    /// <summary>
    /// How long the slots between the leads are, from their tips to the comb (drawing L4; default
    /// none: the comb reaches out from the body's side by <see cref="Length"/>). The slots must end
    /// on the leads: lengthen L for a comb further in.
    /// </summary>
    public double? SlotLength { get; init; }
}

/// <summary>
/// One exposed pad of a dual-row package placed explicitly, as seen from above: a rectangle
/// centred at (<paramref name="X"/>, <paramref name="Y"/>) from the body's centre,
/// <paramref name="Width"/> along X and <paramref name="Length"/> along Y.
/// </summary>
/// <param name="X">The pad centre's X.</param>
/// <param name="Y">The pad centre's Y.</param>
/// <param name="Width">Its size along X.</param>
/// <param name="Length">Its size along Y.</param>
public sealed record FlatLeadPad(double X, double Y, double Width, double Length)
{
    /// <summary>
    /// The leads (by number) that are one piece of lead frame with the pad (flat leads only): it
    /// must reach each of them, and is cut back to them where it is drawn over them.
    /// </summary>
    public IReadOnlyList<int>? Joins { get; init; }

    /// <summary>
    /// Rectangles one piece with the pad, such as a tie bar's ears: each must meet the pad or an
    /// earlier tab, and may run out past the moulding's sides.
    /// </summary>
    public IReadOnlyList<FlatNoLeadTab>? Tabs { get; init; }
}
