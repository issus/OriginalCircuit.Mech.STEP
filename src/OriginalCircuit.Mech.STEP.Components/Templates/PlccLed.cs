using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>How a top-emitting LED's terminals are made.</summary>
public enum LedTerminals
{
    /// <summary>Flat lead-frame pads set into the housing's underside, flush with it (EMC parts: 2835, 3030, 5630).</summary>
    Pads,

    /// <summary>
    /// Leads out of the housing's left and right ends, down them in slots and folded back under the
    /// housing (PLCC-2, PLCC-4, PLCC-6: 3528, 5050).
    /// </summary>
    JLeads,
}

/// <summary>The plan shape of an LED's reflector cavity, at its top opening.</summary>
public enum LedCavity
{
    /// <summary>A circle (a cone, with draft).</summary>
    Round,

    /// <summary>A rectangle with rounded corners.</summary>
    RoundedRect,

    /// <summary>A rectangle with chamfered corners (an octagon).</summary>
    ChamferedRect,
}

/// <summary>What fills an LED's reflector cavity.</summary>
public enum LedFill
{
    /// <summary>Phosphor-loaded silicone: a white LED.</summary>
    Phosphor,

    /// <summary>Clear silicone: a coloured LED.</summary>
    Clear,

    /// <summary>Diffused (milky) silicone: RGB and indicator LEDs.</summary>
    Diffused,

    /// <summary>Nothing: the cavity is left open.</summary>
    None,
}

/// <summary>The colour of an LED's moulded housing.</summary>
public enum LedHousing
{
    /// <summary>White, the usual reflector moulding.</summary>
    White,

    /// <summary>Black, for display LEDs with a black face.</summary>
    Black,
}

/// <summary>How an LED's polarity (pin-1) corner is marked.</summary>
public enum LedMark
{
    /// <summary>No mark.</summary>
    None,

    /// <summary>
    /// A cut corner: a triangle cut down from the top for <see cref="PlccLed.MarkDepth"/>. Cut through
    /// the full height it is a chamfered corner (PLCC parts); shallow, it is the step on an EMC part's rim.
    /// </summary>
    Corner,

    /// <summary>A printed dot on the top.</summary>
    Dot,
}

/// <summary>
/// One flat pad on an LED's underside, as seen from above: a rectangle <see cref="Length"/> along X
/// by <see cref="Width"/> along Y centred on (<see cref="X"/>, <see cref="Y"/>), or any polygon
/// given as <see cref="Outline"/>.
/// </summary>
/// <param name="X">The pad's centre along X.</param>
/// <param name="Y">The pad's centre along Y.</param>
/// <param name="Length">Its size along X.</param>
/// <param name="Width">Its size along Y.</param>
public sealed record LedPad(double X, double Y, double Length, double Width)
{
    /// <summary>The pad's outline as a polygon, seen from above; when given, it replaces the rectangle.</summary>
    public IReadOnlyList<Vec2>? Outline { get; init; }

    /// <summary>A pad given by the coordinates of two opposite corners, seen from above.</summary>
    public static LedPad FromCorners(double x0, double y0, double x1, double y1) =>
        new((x0 + x1) / 2, (y0 + y1) / 2, Math.Abs(x1 - x0), Math.Abs(y1 - y0));
}

/// <summary>
/// Top-emitting moulded LEDs (2835, 3030, 3528, 5050 and their kind): a white (or black) housing
/// with a drafted reflector cavity in its top, filled with phosphor or silicone, on flat lead-frame
/// pads or folded J-leads, with the polarity corner marked by a cut corner or a dot.
/// </summary>
/// <remarks>
/// <para>
/// The origin is the body's centre, Z = 0 the seating plane. Pads are entered as seen from above,
/// where they are on the board; a drawing's bottom view is mirrored left to right. For IPC-7351 zero
/// orientation put pin 1 on the left: with two terminals pin 1 is the cathode ("K") and pin 2 the
/// anode ("A") unless <see cref="PinFunctions"/> says otherwise. J-leads are numbered down the left
/// end and up the right, pin 1 at the top left.
/// </para>
/// <para>
/// <see cref="L"/> and <see cref="W"/> are the overall plan size: J-leads lie in slots in the
/// housing's ends, flush with them, as they do on PLCC parts.
/// </para>
/// </remarks>
public sealed record PlccLed : PackageTemplate
{
    /// <inheritdoc/>
    public override string Family => "LED";

    /// <summary>How the terminals are made (default <see cref="LedTerminals.Pads"/>).</summary>
    public LedTerminals Terminals { get; init; }

    /// <summary>L: the overall length, along X.</summary>
    public Dim L { get; init; }

    /// <summary>W: the overall width, along Y.</summary>
    public Dim W { get; init; }

    /// <summary>A: the height, from the seating plane to the top of the housing.</summary>
    public Dim A { get; init; }

    /// <summary>The housing's colour (default white).</summary>
    public LedHousing Housing { get; init; }

    /// <summary>The radius rounding the housing's top edges (default min(0.05, 0.08 A); 0 for sharp).</summary>
    public Dim? TopRound { get; init; }

    /// <summary>The pads, in pin order, as seen from above (<see cref="LedTerminals.Pads"/>).</summary>
    public IReadOnlyList<LedPad>? Pads { get; init; }

    /// <summary>The lead frame's thickness under the pads (default min(0.20, 0.3 A)).</summary>
    public Dim? PadThickness { get; init; }

    /// <summary>J-leads on each end (default 1).</summary>
    public int LeadsPerSide { get; init; } = 1;

    /// <summary>The J-leads' centre pitch along each end (more than one lead per side).</summary>
    public Dim? LeadPitch { get; init; }

    /// <summary>The J-leads' width.</summary>
    public Dim? LeadWidth { get; init; }

    /// <summary>The J-leads' thickness (default 0.10).</summary>
    public Dim? LeadThickness { get; init; }

    /// <summary>The height of the J-leads' centre line where they leave the housing (default max(0.3 A, 2.5 × the thickness + 0.05)).</summary>
    public Dim? LeadExit { get; init; }

    /// <summary>How far each J-lead's foot reaches under the housing from its end: the contact length (default min(0.8, 0.2 L)).</summary>
    public Dim? FootLength { get; init; }

    /// <summary>The cavity's shape (default round on J-lead parts, a rounded rectangle on pad parts).</summary>
    public LedCavity? Cavity { get; init; }

    /// <summary>The cavity's top opening along X; its diameter when round.</summary>
    public Dim? CavityLength { get; init; }

    /// <summary>The cavity's top opening along Y (not used when round).</summary>
    public Dim? CavityWidth { get; init; }

    /// <summary>The corner radius (rounded) or chamfer (chamfered) of the cavity's top opening.</summary>
    public Dim? CavityCorner { get; init; }

    /// <summary>The cavity's depth from the top.</summary>
    public Dim? CavityDepth { get; init; }

    /// <summary>The cavity walls' draft from vertical, degrees: the reflector's slope (default 20, less where the floor would get too small).</summary>
    public Dim? CavityDraft { get; init; }

    /// <summary>What fills the cavity (default phosphor).</summary>
    public LedFill Fill { get; init; }

    /// <summary>
    /// The emitters' colours, in the order they sit across the lens (default none: the lens is
    /// coloured by <see cref="Fill"/> alone, as before). The lens takes their colour: one colour,
    /// or several the same, tints it whole; several split it into bands across its longer side
    /// seen from above, −X to +X (or +Y to −Y), each emitter an equal share and neighbours of
    /// one colour one band. A white emitter keeps the phosphor's yellow. See
    /// <see cref="LedLensBands.Split"/>.
    /// </summary>
    public IReadOnlyList<LedColour>? Emitters { get; init; }

    /// <summary>
    /// The axis the <see cref="Emitters"/> sit along, as placed (default the lens's longer side,
    /// X when they are equal): bands from −X to +X, or from +Y to −Y. Ignored without <see cref="Emitters"/>.
    /// </summary>
    public LedEmitterAxis? EmitterAxis { get; init; }

    /// <summary>How far the fill lies below the top (default 0, flush).</summary>
    public Dim? FillRecess { get; init; }

    /// <summary>How the polarity corner is marked (default a cut corner).</summary>
    public LedMark? Mark { get; init; }

    /// <summary>The marked corner (default the corner nearest pin 1, the top one if pin 1 is centred).</summary>
    public PackageCorner? MarkCorner { get; init; }

    /// <summary>The cut corner's leg length along each side, or the dot's diameter.</summary>
    public Dim? MarkSize { get; init; }

    /// <summary>How deep the cut corner goes from the top (default the full height on J-lead parts where it clears the leads, min(0.2, 0.3 A) on pad parts).</summary>
    public Dim? MarkDepth { get; init; }

    /// <summary>What each pin is, in pin order (default "K", "A" with two terminals, none otherwise).</summary>
    public IReadOnlyList<string>? PinFunctions { get; init; }

    /// <summary>The narrowest wall left between features (mm).</summary>
    private const double Wall = 0.05;

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        double l = ctx.Positive("L", L), w = ctx.Positive("W", W), a = ctx.Positive("A", A);
        double hx = l / 2, hy = w / 2, small = Math.Min(l, w);
        bool leaded = Terminals == LedTerminals.JLeads;

        // The terminals, with the plan regions they occupy and how high each reaches, which the
        // cavity and the mark must keep clear of.
        var pins = new List<Solid>();
        var pockets = new List<Solid>();
        var keepOut = new List<(string Name, Profile Plan, double Top)>();
        Vec2 pin1;
        Profile body = Profile.Rect(l, w);
        if (!leaded)
        {
            if (Pads is not { Count: > 0 } pads)
            {
                throw new ArgumentException("LED: pad parts need their pads (Pads).");
            }

            double padT = ctx.Use("pad thickness", PadThickness, Round2(Math.Min(0.20, 0.3 * a)), "typical lead frame");
            if (!(padT > 0) || !(padT < a / 2))
            {
                throw new ArgumentException($"LED: the pad thickness ({padT}) must be more than 0 and less than half the height ({a}).");
            }

            for (int i = 0; i < pads.Count; i++)
            {
                Profile plan = PadPlan(pads[i], i);
                if (Profile.Boolean(plan, body, ProfileBooleanOp.Subtract).Count > 0)
                {
                    throw new ArgumentException($"LED: pad {i + 1} reaches outside the {l} × {w} body.");
                }

                foreach ((string name, Profile other, _) in keepOut)
                {
                    if (Overlaps(plan, other))
                    {
                        throw new ArgumentException($"LED: pad {i + 1} overlaps {name}.");
                    }
                }

                pins.Add(Feature.Extrude(plan, Workplane.XY, padT, new ExtrudeOptions(Name: "pad")));
                keepOut.Add(($"pad {i + 1}", plan, padT));
            }

            (Vec2 min, Vec2 max) = keepOut[0].Plan.Bounds;
            pin1 = (min + max) * 0.5;
        }
        else
        {
            int n = LeadsPerSide;
            if (n < 1)
            {
                throw new ArgumentException($"LED: there must be at least one J-lead per side (got {n}).");
            }

            double b = ctx.Positive("lead width", LeadWidth ?? throw new ArgumentException("LED: J-lead parts need their lead width (LeadWidth)."));
            double t = ctx.Use("lead thickness", LeadThickness, 0.10, "typical PLCC lead frame");
            double pitch = n > 1 ? ctx.Positive("lead pitch", LeadPitch ?? throw new ArgumentException("LED: more than one J-lead per side needs their pitch (LeadPitch).")) : 0;
            if (n > 1 && !(pitch > b))
            {
                throw new ArgumentException($"LED: J-leads {b} wide overlap at a pitch of {pitch}.");
            }

            if (((n - 1) * pitch) + b > w + 1e-9)
            {
                throw new ArgumentException($"LED: {n} J-leads {b} wide at a pitch of {pitch} do not fit along the {w} end.");
            }

            double exit = ctx.Use("lead exit height", LeadExit, Round2(Math.Max(0.3 * a, (2.5 * t) + 0.05)), "typical PLCC");
            double foot = ctx.Use("foot length", FootLength, Round2(Math.Min(0.8, 0.2 * l)), "typical PLCC");
            if (!(t > 0) || exit < (2.5 * t) - 1e-9 || !(exit + (t / 2) <= a - 0.1))
            {
                throw new ArgumentException($"LED: J-leads {t} thick leaving at {exit} do not fit: the exit must be at least 2.5 × the thickness up and leave 0.1 above it in the height ({a}).");
            }

            if (!(foot > (1.5 * t) + 1e-9) || !(2 * foot < l - 0.2))
            {
                throw new ArgumentException($"LED: a J-lead foot of {foot} must be longer than 1.5 × the lead thickness ({t}) and leave 0.2 between the feet.");
            }

            // Each lead leaves the back of a slot in the housing's end 2t deep, runs down it with its
            // outer face flush with the end, and folds under into a pocket as deep as itself.
            Solid lead = Shapes.JBendLead(hx - (2 * t), exit, hx, t, b, foot);
            Solid slot = Primitives.Box(new Vec3(hx - (2 * t), -b / 2, 0), new Vec3(hx, b / 2, exit + (t / 2)), name: "slot");
            Solid under = Primitives.Box(new Vec3(hx - foot, -b / 2, 0), new Vec3(hx, b / 2, t), name: "slot");
            int k = 0;
            foreach ((PackageSide side, double offset) in Shapes.DualPlaces(n, pitch))
            {
                k++;
                double sx = side == PackageSide.Left ? -1 : 1;
                pins.Add(Shapes.Place(lead, side, offset));
                pockets.Add(Shapes.Place(slot, side, offset));
                pockets.Add(Shapes.Place(under, side, offset));
                keepOut.Add(($"lead {k}", Profile.Rect(2 * t, b, new Vec2(sx * (hx - t), offset)), exit + (t / 2)));
                keepOut.Add(($"lead {k}", Profile.Rect(foot, b, new Vec2(sx * (hx - (foot / 2)), offset)), t));
            }

            pin1 = new Vec2(-hx, Shapes.Offsets(PackageSide.Left, n, pitch).First());
        }

        if (PinFunctions is { } functions && functions.Count != pins.Count)
        {
            throw new ArgumentException($"LED: give one pin function per terminal ({pins.Count}), not {functions.Count}.");
        }

        double round = ctx.Use("top round", TopRound, Round2(Math.Min(0.05, 0.08 * a)), "typical moulding");
        if (round < 0 || !(round < a / 4))
        {
            throw new ArgumentException($"LED: the top round ({round}) must be less than a quarter of the height ({a}).");
        }

        // The reflector cavity, at its top opening.
        LedCavity shape = Cavity ?? (leaded ? LedCavity.Round : LedCavity.RoundedRect);
        double cl, cw;
        if (shape == LedCavity.Round)
        {
            cl = cw = ctx.Positive("cavity diameter", CavityLength ?? Dim.Assumed(Round2(small - (2 * Math.Max(0.2, 0.08 * small))), "proportional to the body"));
        }
        else
        {
            double side = Math.Max(0.2, 0.1 * small);
            cl = ctx.Positive("cavity length", CavityLength ?? Dim.Assumed(Round2(l - (2 * side)), "proportional to the body"));
            cw = ctx.Positive("cavity width", CavityWidth ?? Dim.Assumed(Round2(w - (2 * side)), "proportional to the body"));
        }

        double floorDefault = leaded ? 0.5 * a : 0.8 * (a - keepOut.Max(k => k.Top));
        double depth = ctx.Positive("cavity depth", CavityDepth ?? Dim.Assumed(Round2(floorDefault), "typical reflector"));
        double halfMin = Math.Min(cl, cw) / 2;
        double draftDefault = Math.Min(20, Math.Floor(Math.Atan(0.5 * halfMin / depth) * 180 / Math.PI));
        double draft = ctx.Use("cavity draft", CavityDraft, draftDefault, "typical reflector, keeping half the opening at the floor", DimensionUnit.Degree);
        if (draft < 0 || !(draft < 60))
        {
            throw new ArgumentException($"LED: the cavity draft ({draft}°) must be from 0 up to 60°.");
        }

        double inset = depth * Math.Tan(draft * Math.PI / 180);
        if (!(halfMin - inset > Wall))
        {
            throw new ArgumentException($"LED: a cavity {cl} × {cw} drafted {draft}° closes up before its depth ({depth}); reduce the draft or the depth.");
        }

        double corner = 0;
        if (shape == LedCavity.RoundedRect)
        {
            corner = ctx.Positive("cavity corner radius", CavityCorner ?? Dim.Assumed(Round2(Math.Max(0.25 * Math.Min(cl, cw), inset + 0.05)), "proportional to the opening"));
            if (!(corner > inset + 1e-6))
            {
                throw new ArgumentException($"LED: the cavity's corner radius ({corner}) must be more than its depth × tan(draft) ({inset:0.###}), or its corners close up at the floor.");
            }
        }
        else if (shape == LedCavity.ChamferedRect)
        {
            corner = ctx.Positive("cavity chamfer", CavityCorner ?? Dim.Assumed(Round2(0.2 * Math.Min(cl, cw)), "proportional to the opening"));

            // Offsetting an octagon inwards by i shortens each 45° chamfer by 2i·tan 22.5°.
            if (!(corner * Math.Sqrt(2) > (2 * inset * Math.Tan(Math.PI / 8)) + 1e-6))
            {
                throw new ArgumentException($"LED: the cavity's chamfer ({corner}) closes up at the floor with a draft of {draft}°; enlarge it or reduce the draft.");
            }
        }

        if (shape != LedCavity.Round && !(corner < halfMin))
        {
            throw new ArgumentException($"LED: the cavity's corner ({corner}) must be less than half its smaller side ({2 * halfMin}).");
        }

        Profile cavity = shape switch
        {
            LedCavity.Round => Profile.Circle(cl / 2),
            LedCavity.RoundedRect => Profile.RoundedRect(cl, cw, corner),
            _ => Profile.ChamferedRect(cl, cw, corner),
        };
        double floor = a - depth;
        foreach ((string name, Profile plan, double top) in keepOut)
        {
            if (Overlaps(cavity, plan) && floor < top + Wall - 1e-9)
            {
                throw new ArgumentException($"LED: the cavity's floor ({floor:0.###}) would break into {name} (up to {top:0.###}); make the cavity shallower or smaller.");
            }
        }

        double recess = Fill == LedFill.None ? 0 : ctx.Use("fill recess", FillRecess, 0, "flush with the top");
        if (recess < 0 || !(recess < depth))
        {
            throw new ArgumentException($"LED: the fill recess ({recess}) must be from 0 up to the cavity depth ({depth}).");
        }

        // The polarity mark.
        LedMark mark = Mark ?? LedMark.Corner;
        PackageCorner markCorner = MarkCorner ?? (pin1.X < 0
            ? (pin1.Y < -1e-9 ? PackageCorner.BottomLeft : PackageCorner.TopLeft)
            : (pin1.Y < -1e-9 ? PackageCorner.BottomRight : PackageCorner.TopRight));
        (double sxm, double sym) = markCorner switch
        {
            PackageCorner.TopLeft => (-1.0, 1.0),
            PackageCorner.BottomLeft => (-1.0, -1.0),
            PackageCorner.BottomRight => (1.0, -1.0),
            _ => (1.0, 1.0),
        };
        Profile clearOfCavity = cavity.Offset(Wall);
        Profile? cut = null;
        double markSize = 0, markDepth = 0;
        double dotSize = 0;
        Vec2 dotAt = default;
        if (mark == LedMark.Corner)
        {
            double size = MarkSize is Dim given ? ctx.Positive("mark size", given) : FitDefault(Round2((leaded ? 0.15 : 0.25) * small), s => !Overlaps(Triangle(s), clearOfCavity));
            if (MarkSize is null)
            {
                ctx.Use("mark size", Dim.Assumed(size, "proportional to the body, clear of the cavity"));
            }

            markSize = size;
            cut = Triangle(size);
            if (!(size < small / 2) || Overlaps(cut, clearOfCavity))
            {
                throw new ArgumentException($"LED: a cut corner of {size} reaches the cavity or past the middle of the body.");
            }

            // The deepest the cut may go: the full height where it clears the terminals, else down to
            // just above the highest one under it.
            double under = keepOut.Where(k => Overlaps(cut, k.Plan)).Select(k => k.Top).DefaultIfEmpty(0).Max();
            double deepest = under > 0 ? a - under - Wall : a;
            markDepth = MarkDepth is Dim md
                ? ctx.Positive("mark depth", md)
                : ctx.Use("mark depth", null, leaded ? Math.Floor(deepest * 100) / 100 : Round2(Math.Min(0.2, 0.3 * a)),
                    leaded ? (under > 0 ? "down to just above the leads" : "the full height") : "typical EMC rim step");
            if (markDepth > deepest + 1e-9)
            {
                throw new ArgumentException($"LED: a cut corner {markDepth} deep would break into the terminals under it (at most {deepest:0.###}).");
            }
        }
        else if (mark == LedMark.Dot)
        {
            Vec2 At(double d) => new(sxm * (hx - (d / 2) - round - 0.1), sym * (hy - (d / 2) - round - 0.1));
            dotSize = MarkSize is Dim given ? ctx.Positive("mark size", given) : FitDefault(Round2(Math.Min(0.4, 0.12 * small)), d => !Overlaps(Profile.Circle(d / 2, At(d)), clearOfCavity));
            if (MarkSize is null)
            {
                ctx.Use("mark size", Dim.Assumed(dotSize, "proportional to the body, clear of the cavity"));
            }

            dotAt = At(dotSize);
            if (!(dotSize < small / 2) || Overlaps(Profile.Circle(dotSize / 2, dotAt), clearOfCavity))
            {
                throw new ArgumentException($"LED: a dot {dotSize} across does not fit between the cavity and the corner.");
            }
        }

        // The housing: through-height cut corners are part of its plan, so the top round follows them.
        bool fullDepth = cut is not null && markDepth >= a - 1e-9;
        EdgeTreatment bevel = EdgeTreatment.Chamfer(markSize);
        Profile outline = !fullDepth ? body : Profile.ChamferedRect(l, w, markCorner switch
        {
            PackageCorner.TopLeft => new CornerSpec(TopLeft: bevel),
            PackageCorner.BottomLeft => new CornerSpec(BottomLeft: bevel),
            PackageCorner.BottomRight => new CornerSpec(BottomRight: bevel),
            _ => new CornerSpec(TopRight: bevel),
        });
        if (Profile.Boolean(clearOfCavity.Offset(round), outline, ProfileBooleanOp.Subtract).Count > 0)
        {
            throw new ArgumentException($"LED: the cavity ({cl} × {cw}) leaves less than {Wall + round:0.###} of wall to the body's edge.");
        }

        Solid housing = Feature.Extrude(outline, Workplane.XY, a, new ExtrudeOptions(Name: "housing"));
        housing = Shapes.Round(ctx, housing, Edges.Of(Faces.Of("housing").Role(FaceRole.EndCap)), round, "top round");
        foreach (Solid pocket in pockets)
        {
            housing = housing.Subtract(pocket);
        }

        if (!leaded)
        {
            foreach (Solid pad in pins)
            {
                housing = housing.Subtract(pad);
            }
        }

        var cavityOptions = new ExtrudeOptions(Draft: Angle.Deg(draft), Name: "cavity");
        housing = housing.Cut(cavity, Workplane.XY.Offset(a), depth, cavityOptions);
        if (cut is not null && !fullDepth)
        {
            Profile notch = cut;
            double d = markDepth;
            housing = ctx.Cosmetic("cathode mark", housing, s => s.Cut(notch, Workplane.XY.Offset(a), d, new ExtrudeOptions(Name: "mark")));
        }
        else if (mark == LedMark.Dot)
        {
            Profile dot = Profile.Circle(dotSize / 2, dotAt);
            housing = ctx.Cosmetic("cathode mark", housing, s => s.Imprint(dot, Workplane.XY.Offset(a), "mark")
                .Paint(Faces.Of("mark").Role(FaceRole.Imprint), ctx.Palette.CathodeMark));
        }

        string partName = Name ?? string.Create(CultureInfo.InvariantCulture,
            $"LED{Math.Round(l * 100):0}X{Math.Round(w * 100):0}X{Math.Round(a * 100):0}-{pins.Count}");
        var part = new Part(partName).Add("housing", housing, Housing == LedHousing.Black ? ctx.Palette.Epoxy : ctx.Palette.LedHousing);
        if (Fill != LedFill.None)
        {
            Solid lens = Feature.Extrude(cavity, Workplane.XY.Offset(floor), depth - recess, cavityOptions with { NeutralOffset = depth, Name = "lens" });
            part = LedLensBands.AddLens(part, lens, Emitters, Fill, ctx.Palette, Fill switch
            {
                LedFill.Phosphor => ctx.Palette.Phosphor,
                LedFill.Clear => ctx.Palette.ClearLens,
                _ => ctx.Palette.DiffusedLens,
            }, EmitterAxis);
        }
        else if (Emitters is not null)
        {
            throw new ArgumentException("LED: emitter colours colour the lens, and an open cavity (Fill None) has none.");
        }

        var terminals = new List<TerminalSpec>();
        Func<int, string?>? function = PinFunctions is { } f ? i => f[i - 1] : pins.Count == 2 ? i => i == 1 ? "K" : "A" : null;
        part = Shapes.AddPins(part, pins, ctx.Palette.Silver, terminals, function);
        return new PackageBuild(part, Envelope.Centred(l, w, a), terminals);

        Profile Triangle(double s)
        {
            Vec2 c = new(sxm * hx, sym * hy);
            return Profile.Polygon([c, new(c.X - (sxm * s), c.Y), new(c.X, c.Y - (sym * s))]);
        }
    }

    /// <summary>A pad's outline: its polygon, or its rectangle.</summary>
    private static Profile PadPlan(LedPad pad, int index)
    {
        if (pad.Outline is { } outline)
        {
            if (outline.Count < 3)
            {
                throw new ArgumentException($"LED: pad {index + 1}'s outline needs at least three points.");
            }

            return Profile.Polygon(outline);
        }

        if (!(pad.Length > 0) || !(pad.Width > 0))
        {
            throw new ArgumentException($"LED: pad {index + 1} must have a positive length and width.");
        }

        return Profile.Rect(pad.Length, pad.Width, new Vec2(pad.X, pad.Y));
    }

    /// <summary>A default size, made smaller in steps of 0.05 (to no less than 0.15) until <paramref name="fits"/>.</summary>
    private static double FitDefault(double size, Func<double, bool> fits)
    {
        while (size > 0.15 + 1e-9 && !fits(size))
        {
            size = Round2(size - 0.05);
        }

        return size;
    }

    private static double Round2(double x) => Math.Round(x * 100) / 100;

    private static bool Overlaps(Profile a, Profile b) => Profile.Boolean(a, b, ProfileBooleanOp.Intersect).Count > 0;

    /// <summary>
    /// A common top-emitting LED of size <paramref name="size"/>: "2835" and "3030" (EMC, two flat
    /// pads, pin 1 the cathode on the left, the larger pad), "3528" (PLCC-2, one J-lead each end)
    /// or "5050" (PLCC-6, three J-leads each end). These are representative values, not a standard:
    /// pad layouts in particular differ between makers, so for a library enter the maker's drawing.
    /// </summary>
    public static PlccLed Standard(string size) => size switch
    {
        "2835" => new PlccLed
        {
            L = Dim.Range(3.4, 3.6, 3.5), W = Dim.Range(2.7, 2.9, 2.8), A = Dim.Range(0.6, 0.8, 0.7),
            Pads = [LedPad.FromCorners(-1.75, -0.95, 0.27, 0.95), LedPad.FromCorners(0.79, -0.95, 1.75, 0.95)],
            PadThickness = 0.20,
            Cavity = LedCavity.ChamferedRect, CavityLength = 2.85, CavityWidth = 2.33, CavityCorner = 0.46, CavityDepth = 0.40, CavityDraft = 20,
        },
        "3030" => new PlccLed
        {
            L = Dim.Range(2.9, 3.1, 3.0), W = Dim.Range(2.9, 3.1, 3.0), A = Dim.Range(0.55, 0.65, 0.6),
            Pads = [LedPad.FromCorners(-1.40, -1.20, -0.10, 1.20), LedPad.FromCorners(0.50, -1.20, 1.40, 1.20)],
            PadThickness = 0.15,
            Cavity = LedCavity.Round, CavityLength = 2.60, CavityDepth = 0.35, CavityDraft = 20,
        },
        "3528" => new PlccLed
        {
            Terminals = LedTerminals.JLeads,
            L = Dim.Range(3.3, 3.7, 3.5), W = Dim.Range(2.6, 3.0, 2.8), A = Dim.Range(1.7, 2.1, 1.9),
            LeadsPerSide = 1, LeadWidth = 2.20, LeadThickness = 0.10, FootLength = 0.70,
            Cavity = LedCavity.Round, CavityLength = 2.40, CavityDepth = 0.90, CavityDraft = 20,
            MarkSize = 0.40,
        },
        "5050" => new PlccLed
        {
            Terminals = LedTerminals.JLeads,
            L = Dim.Range(4.8, 5.2, 5.0), W = Dim.Range(4.8, 5.2, 5.0), A = Dim.Range(1.4, 1.8, 1.6),
            LeadsPerSide = 3, LeadPitch = 1.60, LeadWidth = 0.90, LeadThickness = 0.10, FootLength = 0.80,
            Cavity = LedCavity.Round, CavityLength = 4.20, CavityDepth = 0.80, CavityDraft = 20,
            MarkSize = 0.60,
        },
        _ => throw new ArgumentOutOfRangeException(nameof(size), size, "PLCC LED presets come in 2835, 3030, 3528 and 5050."),
    };
}
