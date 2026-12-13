using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>
/// SOT-89-style packages (JEDEC TO-243): flat leads on the left lying on the seating plane, the
/// centre one wider and running on under the body as a paddle that comes out of the right side as
/// the tab. The body sits on its leads; the tab is the same terminal as the centre lead.
/// </summary>
/// <remarks>
/// Leads on the left, tab on the right (IPC-7351 zero orientation for tab packages); the origin
/// is the body's centre, so the package is not centred between lead tips and tab tip. SOT-89-5
/// adds two leads on the tab side (<see cref="TabSideLeads"/>), either side of a narrower tab.
/// </remarks>
public sealed record Sot89 : PackageTemplate
{
    /// <inheritdoc/>
    public override string Family => "SOT-89";

    /// <summary>D: the body length along the row of leads (Y).</summary>
    public Dim D { get; init; }

    /// <summary>E1: the body width from the lead side to the tab side (X).</summary>
    public Dim E1 { get; init; }

    /// <summary>E (H<sub>E</sub>): the overall length from the lead tips to the tab's end (X).</summary>
    public Dim E { get; init; }

    /// <summary>A: the height.</summary>
    public Dim A { get; init; }

    /// <summary>e: the lead pitch.</summary>
    public Dim Pitch { get; init; }

    /// <summary>b: the width of the outer leads.</summary>
    public Dim LeadWidth { get; init; }

    /// <summary>b1: the width of the centre lead.</summary>
    public Dim CentreLeadWidth { get; init; }

    /// <summary>b2 (D1): the width of the tab.</summary>
    public Dim TabWidth { get; init; }

    /// <summary>c: the lead and tab thickness.</summary>
    public Dim LeadThickness { get; init; }

    /// <summary>L: how far the leads stand out of the body; the tab stands out E − E1 − L.</summary>
    public Dim L { get; init; }

    /// <summary>The number of leads on the lead side (odd; the centre one carries the tab).</summary>
    public int Leads { get; init; } = 3;

    /// <summary>
    /// Leads on the tab side (0, the default, or 2): one either side of the tab, at ±<see cref="Pitch"/>,
    /// <see cref="LeadWidth"/> wide and standing out <see cref="L"/>. They are numbered on from the lead
    /// side, anticlockwise: the lower one first.
    /// </summary>
    public int TabSideLeads { get; init; }

    /// <summary>How far the tab stands out of the body (default E − E1 − L). Shorter where the tab is cut to a stub between tab-side leads.</summary>
    public Dim? TabProtrusion { get; init; }

    /// <summary>The radius of the tab's outer corners in plan (default square); on a <see cref="TabStubWidth"/> stub, the stub's.</summary>
    public Dim? TabCornerRadius { get; init; }

    /// <summary>
    /// How far the tab-side leads stand out of the body (default <see cref="L"/>; only with
    /// <see cref="TabSideLeads"/>). E is then E1 + L + this.
    /// </summary>
    public Dim? TabSideLeadLength { get; init; }

    /// <summary>
    /// The tab's width beyond the body's edge (default <see cref="TabWidth"/>): narrower, the tab
    /// steps down there to a centred stub that runs out to <see cref="TabProtrusion"/>.
    /// </summary>
    public Dim? TabStubWidth { get; init; }

    /// <summary>How far the leads and the paddle run in under the body from its lead side.</summary>
    public Dim? LeadDepth { get; init; }

    /// <summary>The draft of the body's sides, degrees.</summary>
    public Dim? Draft { get; init; }

    /// <summary>The radius rounding the body's top perimeter.</summary>
    public Dim? TopRound { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        double d = ctx.Positive("D", D), e1 = ctx.Positive("E1", E1), e = ctx.Positive("E", E), a = ctx.Positive("A", A);
        double pitch = ctx.Positive("e", Pitch), b = ctx.Positive("b", LeadWidth), b1 = ctx.Positive("b1", CentreLeadWidth), b2 = ctx.Positive("b2", TabWidth);
        double c = ctx.Positive("c", LeadThickness), l = ctx.Positive("L", L);
        if (Leads < 1 || Leads % 2 == 0)
        {
            throw new ArgumentException($"SOT-89: the number of leads must be odd (the centre lead carries the tab), not {Leads}.");
        }

        if (TabSideLeads is not (0 or 2))
        {
            throw new ArgumentException($"SOT-89: the tab side has 0 or 2 leads, not {TabSideLeads}.");
        }

        double reach = e - e1 - l;
        if (reach < 0)
        {
            throw new ArgumentException($"SOT-89: the overall length E ({e}) is less than the body E1 ({e1}) plus the leads L ({l}).");
        }

        if (TabSideLeads == 0 && TabSideLeadLength is not null)
        {
            throw new ArgumentException("SOT-89: a tab-side lead length needs tab-side leads.");
        }

        double l2 = TabSideLeads > 0 && TabSideLeadLength is Dim side ? ctx.Positive("tab-side lead length", side) : l;
        double tabOut = TabProtrusion is Dim given ? ctx.Use("tab protrusion", given) : ctx.Derive("tab protrusion", reach, "E − E1 − L");
        if (tabOut < 0 || tabOut > reach + 1e-9 || (TabSideLeads > 0 && l2 > reach + 1e-9))
        {
            throw new ArgumentException($"SOT-89: the tab ({tabOut}){(TabSideLeads > 0 ? $" and the tab-side leads ({l2})" : "")} must stand out of the body no further than E − E1 − L ({reach:0.###}).");
        }

        if (!(b2 >= b1) || !((b2 / 2) + (b / 2) < pitch) || !(c < a))
        {
            throw new ArgumentException("SOT-89: the tab must be at least as wide as the centre lead and clear of the outer leads (b2/2 + b/2 < e), and the leads thinner than the body.");
        }

        double depth = ctx.Use("lead depth", LeadDepth, e1 / 4, "a quarter of the body under its lead side");
        double draft = ctx.Use("draft", Draft, 8, "typical mould draft", DimensionUnit.Degree);
        double topRound = ctx.Use("top round", TopRound, Math.Min(0.1, 0.05 * Math.Min(e1, a)), "proportional to the body");
        double xTip = -(e1 / 2) - l, xTab = (e1 / 2) + tabOut, xPaddle = (-e1 / 2) + depth;

        // The leads lie on the seating plane and the body is moulded down round them, so it sits on them.
        Solid body = Shapes.Moulded(ctx, Profile.Rect(e1, d), 0, a, c / 2, draft, topRound, 0);
        Solid lead = Shapes.FlatLead((e1 / 2) - depth, (e1 / 2) + l, c, b);

        // The centre lead runs into the paddle and out of the far side as the tab: one T-shaped piece.
        double h1 = b1 / 2, h2 = b2 / 2;
        double round = TabCornerRadius is Dim r ? ctx.Use("tab corner radius", r) : 0;

        // A stub: the tab steps down at the body's edge to a narrower width, centred.
        Profile tee;
        double hs = h2;
        if (TabStubWidth is Dim stubWidth)
        {
            hs = ctx.Positive("tab stub width", stubWidth) / 2;
            if (!(hs <= h2) || (hs < h2 && !(tabOut > 0)))
            {
                throw new ArgumentException($"SOT-89: the tab's stub ({2 * hs}) must be no wider than the tab ({b2}) and stand out of the body.");
            }
        }

        if (hs < h2)
        {
            double xEdge = e1 / 2;
            if (round < 0 || (round > 0 && !(round < Math.Min(hs, tabOut))))
            {
                throw new ArgumentException($"SOT-89: the tab's corner radius ({round}) must be less than half the stub's width ({hs}) and its length ({tabOut:0.###}).");
            }

            ProfileBuilder half = Profile.Begin(new Vec2(xTip, -h1)).LineTo(new Vec2(xPaddle, -h1)).LineTo(new Vec2(xPaddle, -h2)).LineTo(new Vec2(xEdge, -h2)).LineTo(new Vec2(xEdge, -hs));
            half = round > 0
                ? half.LineTo(new Vec2(xTab - round, -hs)).ArcTo(new Vec2(xTab, -hs + round), new Vec2(xTab - round, -hs + round)).LineTo(new Vec2(xTab, hs - round))
                    .ArcTo(new Vec2(xTab - round, hs), new Vec2(xTab - round, hs - round))
                : half.LineTo(new Vec2(xTab, -hs)).LineTo(new Vec2(xTab, hs));
            tee = half.LineTo(new Vec2(xEdge, hs)).LineTo(new Vec2(xEdge, h2)).LineTo(new Vec2(xPaddle, h2)).LineTo(new Vec2(xPaddle, h1)).LineTo(new Vec2(xTip, h1)).Close();
        }
        else if (round < 0 || (round > 0 && !(round < Math.Min(h2, xTab - xPaddle))))
        {
            throw new ArgumentException($"SOT-89: the tab's corner radius ({round}) must be less than half its width ({h2}) and the paddle and tab's length ({xTab - xPaddle:0.###}).");
        }
        else
        {
            // Traced from the exact coordinates, so the written points stay as round as the inputs.
            tee = round > 0
                ? Profile.Begin(new Vec2(xTip, -h1)).LineTo(new Vec2(xPaddle, -h1)).LineTo(new Vec2(xPaddle, -h2)).LineTo(new Vec2(xTab - round, -h2))
                    .ArcTo(new Vec2(xTab, -h2 + round), new Vec2(xTab - round, -h2 + round)).LineTo(new Vec2(xTab, h2 - round))
                    .ArcTo(new Vec2(xTab - round, h2), new Vec2(xTab - round, h2 - round)).LineTo(new Vec2(xPaddle, h2)).LineTo(new Vec2(xPaddle, h1))
                    .LineTo(new Vec2(xTip, h1)).Close()
                : Profile.Polygon([new(xTip, -h1), new(xPaddle, -h1), new(xPaddle, -h2), new(xTab, -h2),
                    new(xTab, h2), new(xPaddle, h2), new(xPaddle, h1), new(xTip, h1)]);
        }

        Solid tab = Feature.Extrude(tee, Workplane.XY, c, new ExtrudeOptions(Name: "lead"));

        int centre = (Leads + 1) / 2;
        List<Solid> pins = [.. Shapes.Offsets(PackageSide.Left, Leads, pitch).Select((o, i) => i + 1 == centre ? tab.Translated(new Vec3(0, o, 0)) : Shapes.Place(lead, PackageSide.Left, o))];
        if (TabSideLeads == 2)
        {
            // Anticlockwise on from the lead side: the lower one, then the upper.
            Solid sideLead = l2 == l ? lead : Shapes.FlatLead((e1 / 2) - depth, (e1 / 2) + l2, c, b);
            pins.Add(Shapes.Place(sideLead, PackageSide.Right, -pitch));
            pins.Add(Shapes.Place(sideLead, PackageSide.Right, pitch));
        }

        foreach (Solid pin in pins)
        {
            body = body.Subtract(pin);
        }

        var terminals = new List<TerminalSpec>();
        int count = Leads + TabSideLeads;
        string name = Name ?? (count == 3 ? "SOT-89" : string.Create(CultureInfo.InvariantCulture, $"SOT-89-{count}"));
        Part part = Shapes.AddPins(new Part(name).Add("body", body, ctx.Palette.Epoxy), pins, ctx.Palette.Tin, terminals);
        double halfY = Math.Max(d / 2, ((Leads - 1) * pitch / 2) + (b / 2));
        double xRight = Math.Max(xTab, TabSideLeads > 0 ? (e1 / 2) + l2 : xTab);
        return new PackageBuild(part, new Envelope(new Box3(new Vec3(xTip, -halfY, 0), new Vec3(xRight, halfY, a))), terminals);
    }

    /// <summary>
    /// SOT-89 (JEDEC TO-243AA): 4.50 × 2.50 body, 1.50 tall, three leads at 1.50 pitch standing out
    /// 1.00, 4.10 overall with the 1.73 wide tab.
    /// </summary>
    public static Sot89 Standard() => new()
    {
        D = Dim.Range(4.40, 4.60, 4.50), E1 = Dim.Range(2.40, 2.60, 2.50), E = Dim.Range(3.94, 4.25, 4.10), A = Dim.Range(1.40, 1.60, 1.50),
        Pitch = 1.50, LeadWidth = Dim.Range(0.36, 0.48, 0.42), CentreLeadWidth = Dim.Range(0.44, 0.56, 0.50), TabWidth = Dim.Range(1.62, 1.83, 1.73),
        LeadThickness = Dim.Range(0.35, 0.44, 0.40), L = Dim.Range(0.89, 1.20, 1.00),
    };
}

/// <summary>
/// Power packages with a heat-sink tab (DPAK / TO-252, D²PAK / TO-263 and their multi-lead
/// forms): gull-wing leads leave the body on the left; the metal tab lies on the seating plane
/// under the body and stands out of the right side. A lead can be cut to a stub (the centre lead
/// of the three-lead forms), in which case the tab takes its number.
/// </summary>
/// <remarks>
/// Symbols follow the JEDEC drawings, which measure D in the lead direction: here D and H run
/// along X (leads on the left, tab on the right) and E across, along Y. The origin is the body's
/// centre.
/// </remarks>
public sealed record PowerTabPackage : PackageTemplate
{
    /// <summary>The family name ("TO-252", "TO-263").</summary>
    public string Kind { get; init; } = "TO-252";

    /// <inheritdoc/>
    public override string Family => Kind;

    /// <summary>D: the body length from the lead side to the tab side (X).</summary>
    public Dim D { get; init; }

    /// <summary>E: the body width along the row of leads (Y).</summary>
    public Dim E { get; init; }

    /// <summary>H: the overall length from the lead tips to the tab's end (X).</summary>
    public Dim H { get; init; }

    /// <summary>A: the height.</summary>
    public Dim A { get; init; }

    /// <summary>e: the lead pitch.</summary>
    public Dim Pitch { get; init; }

    /// <summary>b: the lead width.</summary>
    public Dim LeadWidth { get; init; }

    /// <summary>c: the lead thickness.</summary>
    public Dim LeadThickness { get; init; }

    /// <summary>JEDEC L: the foot, from the tip to where the lead's underside crosses the 0.25 gauge plane, so it includes the foot of the lower bend.</summary>
    public Dim L { get; init; }

    /// <summary>b3: the tab's width (Y).</summary>
    public Dim TabWidth { get; init; }

    /// <summary>c2: the tab's thickness.</summary>
    public Dim TabThickness { get; init; }

    /// <summary>L3: how far the tab stands out of the body's right side.</summary>
    public Dim TabProtrusion { get; init; }

    /// <summary>D1: the length of the tab's exposed underside, from its end inwards.</summary>
    public Dim? TabLength { get; init; }

    /// <summary>
    /// The width of the tab's outer end (default the tab's width, <see cref="TabPlateWidth"/>:
    /// square). Narrower, the tab's outer corners are chamfered in to it, at <see cref="TabChamferAngle"/>.
    /// </summary>
    public Dim? TabEndWidth { get; init; }

    /// <summary>
    /// The tab plate's width, out of the body and under it, where it is wider than its exposed
    /// underside (<see cref="TabWidth"/>, the default): under the body, the moulding covers the
    /// plate's underside beyond b3. No wider than E.
    /// </summary>
    public Dim? TabPlateWidth { get; init; }

    /// <summary>
    /// The angle, degrees, between each of the tab's corner chamfers and its end (default 15, with
    /// <see cref="TabEndWidth"/>): each runs back (b3 − end width) / 2 · tan(angle) from the end.
    /// </summary>
    public Dim? TabChamferAngle { get; init; }

    /// <summary>The number of lead places.</summary>
    public int Leads { get; init; } = 3;

    /// <summary>The place (1 at the top) whose lead is cut to a stub, if any.</summary>
    public int? CutLead { get; init; }

    /// <summary>The tab's terminal name (default: the cut lead's number, else one past the last lead).</summary>
    public string? TabPin { get; init; }

    /// <summary>How far a cut lead's stub stands out of the body.</summary>
    public Dim? StubLength { get; init; }

    /// <summary>The height of the leads' centre line where they leave the body.</summary>
    public Dim? ExitHeight { get; init; }

    /// <summary>The bend radius of the leads (to their centre line).</summary>
    public Dim? BendRadius { get; init; }

    /// <summary>The draft of the body's sides, degrees.</summary>
    public Dim? Draft { get; init; }

    /// <summary>The radius rounding the body's top perimeter.</summary>
    public Dim? TopRound { get; init; }

    /// <summary>
    /// Slots through the tab (default none), as LFPAK's mounting base has across the body's edge:
    /// each a <see cref="TabSlot"/> placed from the body's centre. Under the body the moulding
    /// fills them; outside it they are open.
    /// </summary>
    public IReadOnlyList<TabSlot>? TabSlots { get; init; }

    /// <summary>How pin 1 is marked on the top (default none).</summary>
    public Pin1Mark? Pin1 { get; init; }

    /// <summary>The diameter of the pin-1 mark (default proportional to the body).</summary>
    public Dim? Pin1Diameter { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        double d = ctx.Positive("D", D), e = ctx.Positive("E", E), h = ctx.Positive("H", H), a = ctx.Positive("A", A);
        double pitch = ctx.Positive("e", Pitch), b = ctx.Positive("b", LeadWidth), c = ctx.Positive("c", LeadThickness), l = ctx.Positive("L", L);
        double b3 = ctx.Positive("b3", TabWidth), c2 = ctx.Positive("c2", TabThickness), l3 = ctx.Use("L3", TabProtrusion);
        if (Leads < 1)
        {
            throw new ArgumentException($"{Kind}: give the number of lead places.");
        }

        if (CutLead is int cut && (cut < 1 || cut > Leads))
        {
            throw new ArgumentOutOfRangeException(nameof(CutLead), cut, $"{Kind}: the cut lead must be one of the {Leads} places.");
        }

        double xEnd = (d / 2) + l3, xTip = xEnd - h, reach = -xTip - (d / 2);
        if (!(reach > l) || l3 < 0)
        {
            throw new ArgumentException($"{Kind}: the leads stand out {reach:0.###} (H − D − L3), which leaves no room for their {l:0.###} foot.");
        }

        double d1 = ctx.Use("D1", TabLength, l3 + (0.7 * d), "the tab under 70 % of the body");
        double exit = ctx.Use("exit height", ExitHeight, Math.Max(0.4 * a, c2 + c), "leads leave 40 % up the body, above the tab");
        if (!(exit - (c / 2) > c2) || !(exit + (c / 2) < a) || !(d1 > l3) || !(d1 < d + l3))
        {
            throw new ArgumentException($"{Kind}: the leads must leave the body between the tab ({c2}) and the top ({a}), and the tab's underside must end inside the body.");
        }

        double draft = ctx.Use("draft", Draft, 7, "typical mould draft", DimensionUnit.Degree);
        double topRound = ctx.Use("top round", TopRound, Math.Min(0.2, 0.05 * Math.Min(d, a)), "proportional to the body");
        double bend = ctx.Use("bend radius", BendRadius, c, "the lead thickness");
        double inset = Math.Min(0.2, d / 10);

        // The tab lies on the seating plane, set into the body's underside and out of its right side.
        // Its outer corners may be chamfered in to a narrower end, outside the body. The plate may
        // be wider than its exposed underside, the moulding covering the rest underneath.
        double plate = TabPlateWidth is Dim givenPlate ? ctx.Positive("tab plate width", givenPlate) : b3;
        if (plate < b3 || plate > e)
        {
            throw new ArgumentException($"{Kind}: the tab plate ({plate}) must be at least as wide as its exposed underside (b3 {b3}) and no wider than the body (E {e}).");
        }

        double endWidth = plate;
        if (TabEndWidth is Dim givenEnd)
        {
            endWidth = ctx.Positive("tab end width", givenEnd);
            if (endWidth > plate)
            {
                throw new ArgumentException($"{Kind}: the tab's end ({endWidth}) must be no wider than the tab ({plate}).");
            }
        }
        else if (TabChamferAngle is not null)
        {
            throw new ArgumentException($"{Kind}: give the tab's end width with its chamfer angle.");
        }

        Solid tab;
        if (endWidth < plate)
        {
            double angle = ctx.Use("tab chamfer angle", TabChamferAngle, 15, "typical tab chamfer", DimensionUnit.Degree);
            double run = (plate - endWidth) / 2 * Math.Tan(angle * Math.PI / 180);
            if (!(angle > 0) || !(angle < 90) || !(run <= l3 + 1e-9))
            {
                throw new ArgumentException($"{Kind}: the tab's chamfers ({angle}° to its end) must lie between 0° and 90° and run back ({run:0.###}) no further than the tab stands out (L3 {l3}).");
            }

            double hb = plate / 2, he = endWidth / 2;
            Profile outline = Profile.Polygon([new(xEnd - d1, -hb), new(xEnd - run, -hb), new(xEnd, -he), new(xEnd, he), new(xEnd - run, hb), new(xEnd - d1, hb)]);
            tab = Feature.Extrude(outline, Workplane.XY, c2, new ExtrudeOptions(Name: "tab"));
        }
        else
        {
            tab = Primitives.Box(new Vec3(xEnd - d1, -plate / 2, 0), new Vec3(xEnd, plate / 2, c2), name: "tab");
        }

        if (plate > b3)
        {
            // Under the body the plate's sides beyond b3 are stepped up half its thickness, so the
            // moulding fills under them and only b3 shows; out of the body it is full thickness.
            const double Over = 0.05;
            foreach (double side in (ReadOnlySpan<double>)[-1, 1])
            {
                double y0 = side * (b3 / 2), y1 = side * ((plate / 2) + Over);
                tab = tab.Subtract(Primitives.Box(new Vec3(xEnd - d1 - Over, Math.Min(y0, y1), -Over), new Vec3(d / 2, Math.Max(y0, y1), c2 / 2), name: "tab step"));
            }
        }

        // Slots through the tab, cut before the moulding is fitted round it so that it fills them.
        foreach ((TabSlot slot, int k) in (TabSlots ?? []).Select((x, k) => (x, k + 1)))
        {
            if (!(slot.Width > 0) || !(slot.Length > 0) || slot.CornerRadius < 0 || !(slot.CornerRadius <= Math.Min(slot.Width, slot.Length) / 2)
                || slot.X - (slot.Width / 2) < xEnd - d1 - 1e-9 || slot.X + (slot.Width / 2) > xEnd + 1e-9
                || Math.Abs(slot.Y) + (slot.Length / 2) > (plate / 2) + 1e-9)
            {
                throw new ArgumentException($"{Kind}: tab slot {k} ({slot.Width} × {slot.Length} at {slot.X}, {slot.Y}) must have a size, a corner radius up to half its smaller side, and lie on the tab (x {xEnd - d1:0.###} to {xEnd:0.###}, y ±{plate / 2:0.###}).");
            }

            Vec2 at = new(slot.X, slot.Y);
            Profile hole = slot.CornerRadius > 0 ? Profile.RoundedRect(slot.Width, slot.Length, slot.CornerRadius, at) : Profile.Rect(slot.Width, slot.Length, at);
            tab = tab.Subtract(Feature.Extrude(hole, Workplane.XY.Offset(-0.05), c2 + 0.1, new ExtrudeOptions(Name: "tab slot")));
        }

        Solid body = Shapes.Moulded(ctx, Profile.Rect(d, e), 0, a, exit, draft, topRound, 0).Subtract(tab);
        Pin1Mark mark = Pin1 ?? Pin1Mark.None;
        if (mark != Pin1Mark.None)
        {
            // Near pin 1's corner (the top left), in from the drafted sides and the round.
            double dia = ctx.Use("pin-1 mark diameter", Pin1Diameter, Math.Min(1.0, 0.15 * Math.Min(d, e)), "proportional to the body");
            double lean = Math.Max(0, a - exit) * Math.Tan(draft * Math.PI / 180), markInset = lean + topRound + (dia / 2) + Math.Min(0.3, 0.05 * Math.Min(d, e));
            if (!(markInset + (dia / 2) < Math.Min(d, e) / 2))
            {
                throw new ArgumentException($"{Kind}: a pin-1 mark {dia} across does not fit on the top.");
            }

            body = Shapes.MarkPin1(ctx, body, mark, a, new Vec2((-d / 2) + markInset, (e / 2) - markInset), dia, Math.Min(0.05, 0.1 * (a - exit)));
        }

        Solid lead = Shapes.GullWingLead(ctx, (d / 2) - inset, d / 2, exit, -xTip, c, b, bend, l);
        Solid? stub = null;
        if (CutLead is not null)
        {
            double s = ctx.Use("stub length", StubLength, Math.Min(1.0, 0.3 * reach), "cut close to the body");
            stub = Primitives.Box(new Vec3((d / 2) - inset, -b / 2, exit - (c / 2)), new Vec3((d / 2) + s, b / 2, exit + (c / 2)), name: "stub");
        }

        var terminals = new List<TerminalSpec>();
        string name = Name ?? string.Create(CultureInfo.InvariantCulture, $"{Kind}-{Leads}");
        Part part = new Part(name).Add("body", body, ctx.Palette.Epoxy);
        int place = 0;
        foreach (double offset in Shapes.Offsets(PackageSide.Left, Leads, pitch))
        {
            string pin = (++place).ToString(CultureInfo.InvariantCulture);
            if (place == CutLead)
            {
                part = part.Add($"stub{pin}", Shapes.Place(stub!, PackageSide.Left, offset), ctx.Palette.Tin);
                continue;
            }

            part = part.Add($"pin{pin}", Shapes.Place(lead, PackageSide.Left, offset), ctx.Palette.Tin);
            terminals.Add(new TerminalSpec(pin, $"pin{pin}"));
        }

        string tabPin = TabPin ?? (CutLead ?? (Leads + 1)).ToString(CultureInfo.InvariantCulture);
        part = part.Add("tab", tab, ctx.Palette.Tin);
        terminals.Add(new TerminalSpec(tabPin, "tab"));

        double halfY = Math.Max(Math.Max(e, b3) / 2, ((Leads - 1) * pitch / 2) + (b / 2));
        return new PackageBuild(part, new Envelope(new Box3(new Vec3(xTip, -halfY, 0), new Vec3(xEnd, halfY, a))), terminals);
    }

    /// <summary>
    /// DPAK (JEDEC TO-252): with 3 places (TO-252AA, 2.29 pitch, the centre lead cut and the tab
    /// pin 2) or 5 (TO-252AD, 1.14 pitch, all leads, the tab pin 6). 6.10 × 6.54 body, 2.29 tall,
    /// 9.91 overall, the 5.21 wide tab standing out 1.02.
    /// </summary>
    public static PowerTabPackage Dpak(int leads = 3) => new()
    {
        Kind = "TO-252",
        Leads = leads, CutLead = leads == 3 ? 2 : null,
        D = Dim.Range(5.97, 6.22, 6.10), E = Dim.Range(6.35, 6.73, 6.54), H = Dim.Range(9.40, 10.41, 9.91), A = Dim.Range(2.18, 2.39, 2.29),
        Pitch = leads switch { 3 => 2.29, 5 => 1.14, _ => throw new ArgumentOutOfRangeException(nameof(leads), leads, "DPAK has 3 or 5 lead places.") },
        LeadWidth = leads == 3 ? Dim.Range(0.64, 0.89, 0.76) : Dim.Range(0.50, 0.70, 0.60), LeadThickness = Dim.Range(0.46, 0.61, 0.51), L = Dim.Range(1.40, 1.78, 1.59),
        TabWidth = Dim.Range(4.95, 5.46, 5.21), TabThickness = Dim.Range(0.46, 0.61, 0.51), TabProtrusion = Dim.Range(0.89, 1.27, 1.02),
    };

    /// <summary>
    /// D²PAK (JEDEC TO-263): with 3 places (TO-263AB, 2.54 pitch, the centre lead cut and the tab
    /// pin 2), 5 (TO-263BA, 1.70 pitch) or 7 (TO-263CA, 1.27 pitch), all leads, the tab one past
    /// the last. 9.15 × 10.16 body, 4.45 tall, 15.24 overall.
    /// </summary>
    public static PowerTabPackage D2pak(int leads = 3) => new()
    {
        Kind = "TO-263",
        Leads = leads, CutLead = leads == 3 ? 2 : null,
        D = Dim.Range(8.38, 9.65, 9.15), E = Dim.Range(9.65, 10.67, 10.16), H = Dim.Range(14.61, 15.88, 15.24), A = Dim.Range(4.06, 4.83, 4.45),
        Pitch = leads switch { 3 => 2.54, 5 => 1.70, 7 => 1.27, _ => throw new ArgumentOutOfRangeException(nameof(leads), leads, "D2PAK has 3, 5 or 7 lead places.") },
        LeadWidth = leads == 7 ? Dim.Range(0.50, 0.70, 0.60) : Dim.Range(0.51, 0.99, 0.81), LeadThickness = Dim.Range(0.38, 0.74, 0.50), L = Dim.Range(1.78, 2.79, 2.29),
        TabWidth = Dim.Assumed(8.00, "typical exposed tab"), TabThickness = Dim.Range(1.14, 1.65, 1.27), TabProtrusion = Dim.Assumed(1.40, "typical tab protrusion"),
    };
}

/// <summary>
/// A slot through a <see cref="PowerTabPackage"/>'s tab: a rectangle <paramref name="Width"/> (X)
/// × <paramref name="Length"/> (Y) centred at (<paramref name="X"/>, <paramref name="Y"/>) from the
/// body's centre, seen from above.
/// </summary>
/// <param name="X">Its centre's X.</param>
/// <param name="Y">Its centre's Y.</param>
/// <param name="Width">Its size along X.</param>
/// <param name="Length">Its size along Y.</param>
public sealed record TabSlot(double X, double Y, double Width, double Length)
{
    /// <summary>The radius rounding its corners (default 0: square; half the smaller side for round ends).</summary>
    public double CornerRadius { get; init; }
}
