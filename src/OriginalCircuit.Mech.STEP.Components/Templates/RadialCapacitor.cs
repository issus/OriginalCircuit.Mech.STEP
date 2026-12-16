using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>Where a radial capacitor's polarity is printed.</summary>
public enum RadialPolarityMark
{
    /// <summary>A stripe down the sleeve over the cathode.</summary>
    Stripe,

    /// <summary>A segment of the top over the cathode, printed on the top disc; no stripe.</summary>
    Top,
}

/// <summary>How a radial through-hole part is mounted.</summary>
public enum RadialMounting
{
    /// <summary>Standing on its base, the leads straight down through the board: pin 1 (anode) on the left (−X).</summary>
    Vertical,

    /// <summary>
    /// Lying on its side to the left of the holes (−X), the leads bent 90° down at the seal: the
    /// holes on the Y axis, pin 1 (anode) to the north (+Y).
    /// </summary>
    Left,

    /// <summary>
    /// Lying on its side to the right of the holes (+X), the leads bent 90° down at the seal: the
    /// holes on the Y axis, pin 1 (anode) to the north (+Y). The mirror image of <see cref="Left"/>.
    /// </summary>
    Right,
}

/// <summary>
/// Radial through-hole aluminium electrolytic capacitors: a sleeved can of diameter
/// <see cref="D"/> and length <see cref="L"/> with two leads of diameter <see cref="LeadDiameter"/>
/// at pitch <see cref="F"/> through a rubber seal in its base. The sleeve wraps over the can's
/// rolled top edge round an aluminium top (with a vent score: a cross, Y or K), carries a rolled sealing groove
/// near the base and a polarity stripe on the cathode side. Mounted standing, or lying on its side
/// to the left or right of its holes (see <see cref="RadialMounting"/>).
/// </summary>
/// <remarks>
/// <para>
/// Names follow the capacitor makers' drawings: ϕD, L, F and ϕd. The origin is midway between the
/// holes, Z = 0 on the top of the board; the leads run on below it for
/// <see cref="LeadProtrusion"/>. Pin 1 is the anode ("+"), pin 2 the cathode ("−").
/// </para>
/// <para>
/// Each terminal's seating contact is the lead's cross-section where it passes through the
/// seating plane: the hole's position and the wire it must take.
/// </para>
/// </remarks>
public sealed record RadialCapacitor : PackageTemplate
{
    /// <inheritdoc/>
    public override string Family => "CAPPRD";

    /// <summary>How the capacitor is mounted (default <see cref="RadialMounting.Vertical"/>).</summary>
    public RadialMounting Mounting { get; init; }

    /// <summary>ϕD: the body diameter, over the sleeve.</summary>
    public Dim D { get; init; }

    /// <summary>L: the body length, from the base to the top of the sleeve.</summary>
    public Dim L { get; init; }

    /// <summary>F: the lead pitch, centre to centre.</summary>
    public Dim F { get; init; }

    /// <summary>ϕd: the lead diameter.</summary>
    public Dim LeadDiameter { get; init; }

    /// <summary>How far the leads reach below the seating plane (default 3.0: through a 1.6 board and on 1.4).</summary>
    public Dim? LeadProtrusion { get; init; }

    /// <summary>The gap between the body and the board (default 0: the body rests on it; 2.5 on formed leads).</summary>
    public Dim? Standoff { get; init; }

    /// <summary>
    /// Standing mounts: the pitch the leads are formed out (or in) to, the holes' spacing. The
    /// leads leave the seal at <see cref="F"/>, joggle across just under the base, so the body
    /// rests on the kinks, and run straight down through the holes (null: straight leads).
    /// </summary>
    public Dim? FormedPitch { get; init; }

    /// <summary>
    /// Formed leads: the height above the board where the joggle ends and the leads run straight
    /// down (default just under the base, the body resting on the kinks).
    /// </summary>
    public Dim? FormHeight { get; init; }

    /// <summary>
    /// Formed leads: how far the joggle leans from vertical, in degrees, up to 85 (default 45, or
    /// steeper, up to 85, where 45 does not fit between the form height and the base). Less
    /// where the two bends alone cover the distance.
    /// </summary>
    public Dim? JoggleAngle { get; init; }

    /// <summary>Lying mounts: the distance from the holes' centres to the body's base (default max(1.5, 3ϕd)).</summary>
    public Dim? BendOffset { get; init; }

    /// <summary>Lying mounts and formed leads: the radius of the leads' bends, to their centre line (default ϕd).</summary>
    public Dim? BendRadius { get; init; }

    /// <summary>The width round the circumference of the polarity stripe, in degrees (default 70; 0 for none).</summary>
    public Dim? StripeAngle { get; init; }

    /// <summary>
    /// Whether the stripe is printed on both sides, as on bipolar parts: a second stripe of
    /// <see cref="StripeAngle"/> centred opposite the first, over the anode (default false).
    /// </summary>
    public bool StripeBothSides { get; init; }

    /// <summary>Where the polarity is printed: a stripe down the sleeve, or a segment of the top (default the stripe).</summary>
    public RadialPolarityMark PolarityMark { get; init; }

    /// <summary>
    /// With <see cref="RadialPolarityMark.Top"/>, the distance of the mark's chord from the can's
    /// axis (default 0.1 × the can's radius): the mark is the segment of the top beyond it, over
    /// the cathode.
    /// </summary>
    public Dim? TopMarkInset { get; init; }

    /// <summary>The radius of the sleeve's rolled top edge (default min(0.4, 0.08ϕD)).</summary>
    public Dim? TopRound { get; init; }

    /// <summary>How far the sleeve's lip reaches in over the top, from the outside (default max(top round + 0.15, min(0.8, 0.1ϕD))).</summary>
    public Dim? TopRim { get; init; }

    /// <summary>How far the aluminium top lies below the sleeve's lip (default min(0.3, 0.04L)).</summary>
    public Dim? TopRecess { get; init; }

    /// <summary>The radius of the sleeve's bottom edge (default min(0.3, 0.05ϕD)).</summary>
    public Dim? BottomRound { get; init; }

    /// <summary>How far the sleeve's lip reaches in under the base, from the outside (default max(bottom round + 0.1, min(0.6, 0.08ϕD))).</summary>
    public Dim? BottomRim { get; init; }

    /// <summary>How far the rubber seal lies inside the sleeve's bottom lip (default min(0.3, 0.04L)).</summary>
    public Dim? SealRecess { get; init; }

    /// <summary>The radius of the sealing groove rolled round the can near its base (default min(0.3, 0.04ϕD); 0 for none).</summary>
    public Dim? GrooveRadius { get; init; }

    /// <summary>The height of the groove's centre above the base (default max(2 × groove + bottom round + 0.1, min(1.5, 0.2L))).</summary>
    public Dim? GrooveHeight { get; init; }

    /// <summary>The vent scored into the top (default a cross for ϕD of 6.3 and more, else none).</summary>
    public VentShape? Vent { get; init; }

    /// <summary>The width of the vent score's arms (default 0.03ϕD, 0.1 to 0.4).</summary>
    public Dim? VentWidth { get; init; }

    /// <summary>The steepest joggle a formed lead takes, in degrees from vertical.</summary>
    private const double MaxJoggle = 85;

    /// <summary>The aluminium top's thickness under its visible face: hidden, inside the sleeve.</summary>
    private const double TopDisc = 0.1;

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        const string kind = "CAPPRD";
        double dia = ctx.Positive("D", D), l = ctx.Positive("L", L), f = ctx.Positive("F", F), d = ctx.Positive("d", LeadDiameter);
        double r = dia / 2;
        double protrusion = ctx.Positive("lead protrusion", LeadProtrusion ?? Dim.Assumed(3.0, "through a 1.6 board and 1.4 beyond"));
        bool lying = Mounting != RadialMounting.Vertical;
        if (lying && FormedPitch is not null)
        {
            throw new ArgumentException($"{kind}: formed leads are for standing mounts only.");
        }

        double? formed = FormedPitch is Dim fp ? ctx.Positive("formed pitch", fp) : null;
        double gap = formed is null ? ctx.Use("standoff", Standoff, 0, "the body rests on the board")
            : ctx.Use("standoff", Standoff, 2.5, "the body resting on the kinks");
        double rt = ctx.Use("top round", TopRound, Math.Min(0.4, 0.08 * dia), "rolled can edge");
        double rimT = ctx.Use("top rim", TopRim, Math.Max(rt + 0.15, Math.Min(0.8, 0.1 * dia)), "sleeve lip over the top");
        double recessT = ctx.Use("top recess", TopRecess, Math.Min(0.3, 0.04 * l), "top below the sleeve lip");
        double rb = ctx.Use("bottom round", BottomRound, Math.Min(0.3, 0.05 * dia), "sleeve edge at the base");
        double rimB = ctx.Use("bottom rim", BottomRim, Math.Max(rb + 0.1, Math.Min(0.6, 0.08 * dia)), "sleeve lip under the base");
        double recessB = ctx.Use("seal recess", SealRecess, Math.Min(0.3, 0.04 * l), "seal inside the sleeve lip");
        double groove = ctx.Use("groove radius", GrooveRadius, Math.Min(0.3, 0.04 * dia), "rolled sealing groove");
        double zg = groove > 0 ? ctx.Use("groove height", GrooveHeight, Math.Max((2 * groove) + rb + 0.1, Math.Min(1.5, 0.2 * l)), "near the base") : 0;
        bool topMark = PolarityMark == RadialPolarityMark.Top;
        if (topMark && (StripeBothSides || StripeAngle is not null))
        {
            throw new ArgumentException($"{kind}: a can marked on its top has no sleeve stripe.");
        }

        if (!topMark && TopMarkInset is not null)
        {
            throw new ArgumentException($"{kind}: a top mark inset is given, but the polarity is marked by the stripe.");
        }

        double stripe = topMark ? 0 : ctx.Use("stripe angle", StripeAngle, 70, "typical polarity stripe", DimensionUnit.Degree);
        VentShape vent = Vent ?? (dia >= 6.3 - 1e-9 ? VentShape.Cross : VentShape.None);
        double sealT = Math.Min(0.5, 0.05 * l);

        if (gap < 0 || rt < 0 || rb < 0 || groove < 0 || recessT < 0 || recessB < 0 || stripe < 0 || stripe >= 180)
        {
            throw new ArgumentException($"{kind}: the standoff, rounds, recesses and groove must not be negative, and the stripe must be under 180°.");
        }

        if (!(d < f) || (f / 2) + (d / 2) > r - rimB + 1e-9)
        {
            throw new ArgumentException($"{kind}: leads ϕ{d} at pitch {f} must be apart and come out of the seal inside the sleeve's bottom lip (ϕ{2 * (r - rimB):0.###}).");
        }

        if (!(rimT > rt) || !(rimB > rb) || !(rimT < r) || !(rimB < r))
        {
            throw new ArgumentException($"{kind}: the sleeve's lips (top {rimT}, bottom {rimB}) must be wider than its rounds (top {rt}, bottom {rb}) and less than the radius {r}.");
        }

        double floorB = recessB + sealT, floorT = l - recessT - TopDisc;
        if (!(floorT > floorB + 0.1) || (groove > 0 && (!(zg - groove > rb) || !(zg + groove < l - rt))))
        {
            throw new ArgumentException($"{kind}: the body ({l} long) has no room for its seal, top, rounds and groove.");
        }

        // The sleeve's meridian, in the body's own frame: the base at z = 0, the axis along z.
        ProfileBuilder m = Profile.Begin(new Vec2(0, floorB)).LineTo(new Vec2(r - rimB, floorB), "floor");
        if (floorB > 1e-9)
        {
            m = m.LineTo(new Vec2(r - rimB, 0), "bottom lip");
        }

        m = rb > 0 ? m.LineTo(new Vec2(r - rb, 0), "base").ArcTo(new Vec2(r, rb), new Vec2(r - rb, rb), name: "foot") : m.LineTo(new Vec2(r, 0), "base");
        if (groove > 0)
        {
            m = m.LineTo(new Vec2(r, zg - groove), "side").ArcTo(new Vec2(r, zg + groove), new Vec2(r, zg), clockwise: true, name: "groove");
        }

        m = m.LineTo(new Vec2(r, l - rt), "side");
        m = rt > 0 ? m.ArcTo(new Vec2(r - rt, l), new Vec2(r - rt, l - rt), name: "rim") : m;
        Profile meridian = m.LineTo(new Vec2(r - rimT, l), "top lip").LineTo(new Vec2(r - rimT, floorT), "lip").LineTo(new Vec2(0, floorT), "top floor").Close("axis");

        // The stripe faces the cathode: +X standing (pin 2 on the right), −Y lying (anode to the north).
        double cathode = lying ? -90 : 0;
        Solid Sector(double from, double sweep, string name) =>
            Feature.Revolve(meridian, Workplane.XZ, Vec2.Zero, Vec2.UnitY, sweep >= 360 ? null : Angle.Deg(sweep), name)
                .Rotated(Vec3.Zero, Vec3.UnitZ, Angle.Deg(from));
        var bodies = new List<(string Name, Solid Solid, Appearance Colour)>();
        if (stripe > 0 && StripeBothSides)
        {
            // Two stripes, cathode side and anode side, split the sleeve into two halves.
            bodies.Add(("sleeve", Sector(cathode + (stripe / 2), 180 - stripe, "sleeve"), ctx.Palette.Sleeve));
            bodies.Add(("sleeve 2", Sector(cathode + 180 + (stripe / 2), 180 - stripe, "sleeve"), ctx.Palette.Sleeve));
            bodies.Add(("stripe", Sector(cathode - (stripe / 2), stripe, "stripe"), ctx.Palette.SleeveStripe));
            bodies.Add(("stripe 2", Sector(cathode + 180 - (stripe / 2), stripe, "stripe"), ctx.Palette.SleeveStripe));
        }
        else
        {
            bodies.Add(("sleeve", stripe > 0 ? Sector(cathode + (stripe / 2), 360 - stripe, "sleeve") : Sector(0, 360, "sleeve"), ctx.Palette.Sleeve));
            if (stripe > 0)
            {
                bodies.Add(("stripe", Sector(cathode - (stripe / 2), stripe, "stripe"), ctx.Palette.SleeveStripe));
            }
        }

        // The aluminium top, its vent score imprinted; the rubber seal in the base.
        double topR = r - rimT;
        Solid top = Feature.Extrude(Profile.Circle(topR), Workplane.XY.Offset(floorT), TopDisc, new ExtrudeOptions(Name: "top"));

        // A printed top: the segment beyond a chord over the cathode, on the visible top.
        double markR = topR - 0.05, x0 = 0;
        if (topMark)
        {
            x0 = ctx.Use("top mark inset", TopMarkInset, ChipLed.Round2(0.1 * r), "a tenth of the radius");
            if (x0 < 0 || !(x0 < markR))
            {
                throw new ArgumentException($"{kind}: the top mark's chord ({x0} from the axis) must lie on the top (radius {topR:0.###}).");
            }

            top = ctx.Cosmetic("polarity mark", top, s => s.Imprint(Shapes.TopSegment(markR, x0, cathode), Workplane.XY.Offset(l - recessT), "polarity mark")
                .Paint(Faces.Of("polarity mark").Role(FaceRole.Imprint), ctx.Palette.PolarityMark ?? ctx.Palette.CanMarking));
        }

        if (vent != VentShape.None)
        {
            double w = ctx.Use("vent width", VentWidth, Math.Clamp(0.03 * dia, 0.1, 0.4), "pressed score"), arm = 0.7 * topR;
            if (!(w < arm))
            {
                throw new ArgumentException($"{kind}: a vent {w} wide does not fit on the top (ϕ{2 * topR:0.###}).");
            }

            Profile score = Shapes.VentOutline(vent, arm, w);
            // Within a printed mark the print does not fill the score, so there it shows bare metal.
            bool InMark(Face f) => topMark && Shapes.InTopSegment(f, x0, cathode);
            top = ctx.Cosmetic("vent", top, s => s.Imprint(score, Workplane.XY.Offset(l - recessT), "vent")
                .Paint(Faces.Of("vent").Role(FaceRole.Imprint).Where(f => !InMark(f), "outside the mark"), ctx.Palette.CanMarking)
                .Paint(Faces.Of("vent").Role(FaceRole.Imprint).Where(InMark, "within the mark"), ctx.Palette.Aluminium));
        }

        bodies.Add(("top", top, ctx.Palette.Aluminium));
        bodies.Add(("seal", Feature.Extrude(Profile.Circle(r - rimB), Workplane.XY.Offset(recessB), sealT, new ExtrudeOptions(Name: "seal")), ctx.Palette.Rubber));

        // Place the body: standing on the board, or lying with its base facing the holes.
        double bend = 0, bendR = 0;
        Func<Solid, Solid> place;
        LeadJoggle? joggle = null;
        double formHeight = 0;
        if (formed is double ff)
        {
            bendR = ctx.Use("bend radius", BendRadius, d, "one wire diameter");
            if (!(ff > d) || !(bendR > d / 2))
            {
                throw new ArgumentException($"{kind}: formed leads ϕ{d} at pitch {ff} must be apart, and their bends (radius {bendR}) wider than half the wire.");
            }

            // The lean: as given, else 45°, else the shallowest lean (up to 85°) whose drop fits
            // between the form height (or the board) and the base. The drop falls as the lean grows.
            double shift = (ff - f) / 2, room = gap - (FormHeight is Dim fh ? fh.At(ctx.Options.Variant) : 0);
            double lean;
            if (JoggleAngle is Dim given)
            {
                lean = ctx.Use("joggle angle", given, DimensionUnit.Degree);
                if (!(lean > 0) || !(lean <= MaxJoggle))
                {
                    throw new ArgumentException($"{kind}: the joggle angle ({lean}°) must be more than 0° and at most {MaxJoggle}° from vertical.");
                }
            }
            else if (LeadJoggle.Across(shift, bendR, 45).Drop <= room + 1e-9 || LeadJoggle.Across(shift, bendR, MaxJoggle).Drop > room + 1e-9)
            {
                lean = ctx.Use("joggle angle", null, 45, "a 45° joggle", DimensionUnit.Degree);
            }
            else
            {
                double lo = 45, hi = MaxJoggle;
                for (int k = 0; k < 60; k++)
                {
                    double mid = (lo + hi) / 2;
                    (LeadJoggle.Across(shift, bendR, mid).Drop > room ? ref lo : ref hi) = mid;
                }

                lean = ctx.Derive("joggle angle", hi, "steep enough to fit between the board and the base", DimensionUnit.Degree);
            }

            joggle = LeadJoggle.Across(shift, bendR, lean);
            double drop = joggle.Value.Drop;
            formHeight = FormHeight is null ? ctx.Derive("form height", gap - drop, "the joggle just under the base") : ctx.Use("form height", FormHeight.Value);
            if (!(formHeight >= 0) || !(formHeight + drop <= gap + 1e-9))
            {
                throw new ArgumentException($"{kind}: the leads' joggle from pitch {f} to {ff} drops {drop:0.###} at {lean:0.#}°; it must end at or above the board ({formHeight:0.###}) and start at or below the base ({gap}).");
            }
        }

        if (lying)
        {
            bend = ctx.Use("bend offset", BendOffset, Math.Max(1.5, 3 * d), "leads bent clear of the seal");
            bendR = ctx.Use("bend radius", BendRadius, d, "one wire diameter");
            if (!(bendR > d / 2) || !(bend > d / 2) || bend + recessB < bendR - 1e-9)
            {
                throw new ArgumentException($"{kind}: the leads' bend (radius {bendR}) must be wider than half the wire ({d / 2}) and fit between the holes and the seal ({bend + recessB:0.###}).");
            }

            // A quarter turn about Y (exact terms) takes the body's axis to +X (right) or −X (left).
            double s = Mounting == RadialMounting.Right ? 1 : -1;
            var turn = new Matrix4(
                0, 0, s, 0,
                0, 1, 0, 0,
                -s, 0, 0, 0,
                0, 0, 0, 1);
            place = x => x.Transformed(turn).Translated(new Vec3(s * bend, 0, gap + r));
        }
        else
        {
            place = x => x.Translated(new Vec3(0, 0, gap));
        }

        string name = Name ?? string.Create(CultureInfo.InvariantCulture,
            $"{kind}{Math.Round((formed ?? f) * 100):0}W{Math.Round(d * 100):0}D{Math.Round(dia * 100):0}H{Math.Round(l * 100):0}{Mounting switch { RadialMounting.Left => "-L", RadialMounting.Right => "-R", _ => "" }}{(formed is null ? "" : string.Create(CultureInfo.InvariantCulture, $"-F{Math.Round(f * 100):0}"))}");
        var part = new Part(name);
        foreach ((string bodyName, Solid solid, Appearance colour) in bodies)
        {
            part = part.Add(bodyName, place(solid), colour);
        }

        // The leads: pin 1 (anode) on the left standing, to the north lying.
        double pitch = formed ?? f;
        Vec2[] holes = lying ? [new(0, f / 2), new(0, -f / 2)] : [new(-pitch / 2, 0), new(pitch / 2, 0)];
        var terminals = new List<TerminalSpec>();
        for (int i = 0; i < 2; i++)
        {
            Solid lead = lying ? BentLead(holes[i].Y, bend + recessB, bendR, gap + r, protrusion, d, Mounting == RadialMounting.Right)
                : joggle is LeadJoggle j ? FormedLead(i == 0 ? -1 : 1, f / 2, j, gap + recessB, formHeight, protrusion, d)
                : Feature.Extrude(Profile.Circle(d / 2, holes[i]), Workplane.XY.Offset(-protrusion), protrusion + gap + recessB, new ExtrudeOptions(Name: "lead"));
            string pin = (i + 1).ToString(CultureInfo.InvariantCulture);
            part = part.Add($"pin{pin}", lead, ctx.Palette.Tin);
            terminals.Add(new TerminalSpec(pin, $"pin{pin}", i == 0 ? "+" : "-", Contact: Circle(holes[i], d / 2)));
        }

        // The envelope: the body and the leads, down to their ends below the board.
        double halfLeads = (Math.Max(f, pitch) / 2) + (d / 2);
        Box3 bounds = Mounting switch
        {
            RadialMounting.Right => new Box3(new Vec3(-d / 2, -Math.Max(r, halfLeads), -protrusion), new Vec3(bend + l, Math.Max(r, halfLeads), gap + dia)),
            RadialMounting.Left => new Box3(new Vec3(-bend - l, -Math.Max(r, halfLeads), -protrusion), new Vec3(d / 2, Math.Max(r, halfLeads), gap + dia)),
            _ => new Box3(new Vec3(-Math.Max(r, halfLeads), -r, -protrusion), new Vec3(Math.Max(r, halfLeads), r, gap + l)),
        };
        return new PackageBuild(part, new Envelope(bounds), terminals);
    }

    /// <summary>
    /// A lead of a lying capacitor at y: out of the seal at x = ±<paramref name="start"/> (height
    /// <paramref name="axis"/>), back towards the hole at x = 0, bent 90° down there and on
    /// through the board to <paramref name="protrusion"/> below it.
    /// </summary>
    private static Solid BentLead(double y, double start, double bendR, double axis, double protrusion, double d, bool right)
    {
        double s = right ? 1 : -1;
        PlanarPath path = PlanarPath.Begin(Workplane.XZ, new Vec2(s * start, axis), new Vec2(-s, 0));
        if (start - bendR > 1e-9)
        {
            path = path.Line(start - bendR);
        }

        // Heading −X a left (counter-clockwise) turn points it down; heading +X a right turn does.
        path = path.Arc(bendR, Angle.Deg(s * 90)).Line(axis - bendR + protrusion);
        return Feature.Sweep(Profile.Circle(d / 2), path, "lead").Translated(new Vec3(0, y, 0));
    }

    /// <summary>
    /// A formed lead on side <paramref name="side"/> (−1 left, +1 right): from inside the seal at
    /// height <paramref name="start"/> down at x = side × <paramref name="half"/>, across the
    /// joggle to end <paramref name="formHeight"/> above the board, and straight down through it to
    /// <paramref name="protrusion"/> below.
    /// </summary>
    private static Solid FormedLead(int side, double half, LeadJoggle j, double start, double formHeight, double protrusion, double d)
    {
        PlanarPath path = PlanarPath.Begin(Workplane.XZ, new Vec2(side * half, start), new Vec2(0, -1));
        double above = start - formHeight - j.Drop;
        if (above > 1e-9)
        {
            path = path.Line(above);
        }

        if (Math.Abs(j.Shift) > 1e-9)
        {
            // Heading down, a left (counter-clockwise) turn swings the lead towards +X.
            double outwards = side * Math.Sign(j.Shift);
            path = path.Arc(j.Radius, Angle.Rad(outwards * j.Angle));
            if (j.Run > 1e-9)
            {
                path = path.Line(j.Run);
            }

            path = path.Arc(j.Radius, Angle.Rad(-outwards * j.Angle));
        }

        return Feature.Sweep(Profile.Circle(d / 2), path.Line(formHeight + protrusion), "lead");
    }

    /// <summary>A lead's cross-section on the seating plane, as a 32-sided polygon (counter-clockwise).</summary>
    private static Vec2[] Circle(Vec2 centre, double radius) =>
        [.. Enumerable.Range(0, 32).Select(k => new Vec2(centre.X + (radius * Math.Cos(k * Math.PI / 16)), centre.Y + (radius * Math.Sin(k * Math.PI / 16))))];

    /// <summary>
    /// A standard radial aluminium electrolytic, ϕD × L, with the usual lead pitch and wire for its
    /// diameter: ϕ4 F1.5 ϕd0.45; ϕ5 F2.0 ϕ0.5; ϕ6.3 F2.5 ϕ0.5; ϕ8 F3.5 ϕ0.6; ϕ10 F5.0 ϕ0.6;
    /// ϕ12.5 F5.0 ϕ0.6; ϕ16 F7.5 ϕ0.8; ϕ18 F7.5 ϕ0.8. ϕD is +0.5 at most, L +1.5 (+2.0 from 20 long).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Not a standard diameter.</exception>
    public static RadialCapacitor Electrolytic(double diameter, double length, RadialMounting mounting = RadialMounting.Vertical)
    {
        (double f, double d) = diameter switch
        {
            4 => (1.5, 0.45),
            5 => (2.0, 0.5),
            6.3 => (2.5, 0.5),
            8 => (3.5, 0.6),
            10 => (5.0, 0.6),
            12.5 => (5.0, 0.6),
            16 => (7.5, 0.8),
            18 => (7.5, 0.8),
            _ => throw new ArgumentOutOfRangeException(nameof(diameter), diameter, "Standard radial electrolytic diameters are 4, 5, 6.3, 8, 10, 12.5, 16 and 18."),
        };
        return new RadialCapacitor
        {
            Mounting = mounting,
            D = Dim.Range(diameter, diameter + 0.5, diameter),
            L = Dim.Range(length, length + (length >= 20 ? 2.0 : 1.5), length),
            F = f,
            LeadDiameter = Dim.Range(d - 0.05, d + 0.05, d),
        };
    }
}
