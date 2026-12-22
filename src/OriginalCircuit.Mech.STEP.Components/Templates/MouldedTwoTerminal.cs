using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>The dimensions of a moulded two-terminal body, resolved.</summary>
internal sealed record TwoTerminalSpec(
    string Name, double BodyLength, double BodyWidth, double Overall, double Height, double Standoff,
    double LeadWidth, double LeadThickness, double Contact, LeadForm Form, double Draft, double Exit,
    double TopRound, double BandWidth, Appearance Body, Appearance Band, string Function1, string Function2, bool Undertab = false,
    CentrePlate? Centre = null);

/// <summary>A third terminal under the middle of the body: <see cref="Length"/> along it (X), <see cref="Width"/> across, centred <see cref="Offset"/> along X.</summary>
internal readonly record struct CentrePlate(double Length, double Width, double Offset, string Function);

/// <summary>A moulded body with one lead at each end (pin 1 on the left), marked with a polarity band at the pin-1 end.</summary>
internal static class TwoTerminal
{
    public static PackageBuild Build(BuildContext ctx, TwoTerminalSpec s)
    {
        double bodyHalf = s.BodyLength / 2, tip = s.Overall / 2, c = s.LeadThickness;
        if (!(tip > bodyHalf - 1e-9))
        {
            throw new ArgumentException($"{s.Name}: the overall length ({s.Overall}) must not be less than the body length ({s.BodyLength}).");
        }

        Solid body = Shapes.Moulded(ctx, Profile.Rect(s.BodyLength, s.BodyWidth), s.Standoff, s.Height, s.Exit, s.Draft, s.TopRound,
            s.Form == LeadForm.GullWing ? s.TopRound / 2 : 0);
        Solid lead = s.Undertab ? Shapes.FlatLead(bodyHalf - s.Contact, bodyHalf, c, s.LeadWidth) : s.Form switch
        {
            LeadForm.GullWing => Shapes.GullWingLead(ctx, bodyHalf - Math.Min(0.1, bodyHalf / 5), bodyHalf, s.Exit, tip, c, s.LeadWidth, Math.Max(c, 0.1), s.Contact),
            LeadForm.Flat => Shapes.FlatLead(bodyHalf - Math.Min(s.Contact, bodyHalf / 2), tip, c, s.LeadWidth),
            _ => JBend(s, bodyHalf, tip),
        };

        Solid pin1 = Shapes.Place(lead, PackageSide.Left, 0), pin2 = lead;
        if (s.Form == LeadForm.Flat && s.Standoff < c)
        {
            body = body.Subtract(pin1).Subtract(pin2);
        }

        // A centre plate: flush in the underside like the end plates (or under the body where it
        // stands off), clear of both end terminals and within the body's width.
        Solid? pin3 = null;
        if (s.Centre is CentrePlate centre)
        {
            double x0 = centre.Offset - (centre.Length / 2), x1 = centre.Offset + (centre.Length / 2);
            if (!(centre.Length > 0) || !(centre.Width > 0) || !(centre.Width <= s.BodyWidth + 1e-9) || !(x0 > pin1.Bounds.Max.X + 0.05) || !(x1 < pin2.Bounds.Min.X - 0.05))
            {
                throw new ArgumentException($"{s.Name}: the centre terminal ({centre.Length} × {centre.Width} at {centre.Offset}) must lie under the body, at least 0.05 clear of the end terminals ({pin1.Bounds.Max.X:0.###} to {pin2.Bounds.Min.X:0.###}).");
            }

            pin3 = Primitives.Box(new Vec3(x0, -centre.Width / 2, 0), new Vec3(x1, centre.Width / 2, c), "centre terminal");
            if (s.Standoff < c)
            {
                body = body.Subtract(pin3);
            }
        }

        if (s.BandWidth > 0)
        {
            double rise = Math.Max(0, s.Height - s.Exit), margin = 0.05;
            double hx = Shapes.TopHalf(bodyHalf, rise, s.Draft, s.TopRound) - margin, hy = Shapes.TopHalf(s.BodyWidth / 2, rise, s.Draft, s.TopRound) - margin;
            double width = Math.Min(s.BandWidth, hx);
            if (hx > 0 && hy > 0)
            {
                body = Shapes.Band(ctx, body, s.Height, new Vec2(-hx, -hy), new Vec2(-hx + width, hy), s.Band, "polarity band");
            }
        }

        var terminals = new List<TerminalSpec>
        {
            new("1", "pin1", s.Function1),
            new("2", "pin2", s.Function2),
        };
        Part part = new Part(s.Name).Add("body", body, s.Body).Add("pin1", pin1, ctx.Palette.Tin).Add("pin2", pin2, ctx.Palette.Tin);
        if (pin3 is not null)
        {
            part = part.Add("pin3", pin3, ctx.Palette.Tin);
            terminals.Add(new("3", "pin3", s.Centre!.Value.Function));
        }

        double halfY = Math.Max(s.BodyWidth, s.LeadWidth) / 2;
        return new PackageBuild(part, new Envelope(new Box3(new Vec3(-tip, -halfY, 0), new Vec3(tip, halfY, s.Height))), terminals);
    }

    private static Solid JBend(TwoTerminalSpec s, double bodyHalf, double tip)
    {
        double c = s.LeadThickness;
        if (tip - c < bodyHalf - 1e-9)
        {
            throw new ArgumentException($"{s.Name}: J-bend leads ({c} thick) do not fit between the body ({s.BodyLength}) and the overall length ({s.Overall}).");
        }

        if (s.Standoff < c - 1e-9)
        {
            throw new ArgumentException($"{s.Name}: the body must stand at least the lead thickness ({c}) off the seating plane for the leads to fold under it.");
        }

        return Shapes.JBendLead(bodyHalf - (c + 0.05), s.Exit, tip, c, s.LeadWidth, s.Contact);
    }
}

/// <summary>
/// Moulded two-terminal diodes: SOD-123/323/523 with gull-wing or flat leads, and DO-214
/// (SMA, SMB, SMC) with J-bend leads folded under the body. Pin 1 is the cathode, on the left,
/// marked with a band. Dimensions follow the dual-row convention: E1 and E run across the leads
/// (X), D along the body's width (Y).
/// </summary>
public sealed record Sod : PackageTemplate
{
    /// <summary>The family name ("SOD-123", "SMA", …).</summary>
    public string Kind { get; init; } = "SOD";

    /// <inheritdoc/>
    public override string Family => Kind;

    /// <summary>E1: the body length between its ends (X).</summary>
    public Dim E1 { get; init; }

    /// <summary>D: the body width (Y).</summary>
    public Dim D { get; init; }

    /// <summary>E: the overall length from lead end to lead end (X).</summary>
    public Dim E { get; init; }

    /// <summary>A: the seated height.</summary>
    public Dim A { get; init; }

    /// <summary>A1: the body's standoff (default 0.05 for gull-wing, 0 for flat, the lead thickness for J-bend leads).</summary>
    public Dim? A1 { get; init; }

    /// <summary>b: the lead width.</summary>
    public Dim LeadWidth { get; init; }

    /// <summary>c: the lead thickness.</summary>
    public Dim LeadThickness { get; init; }

    /// <summary>L: the lead's contact length on the seating plane, from its outer end; for gull-wing leads JEDEC's L, measured to the 0.25 gauge plane, so it includes the foot of the lower bend.</summary>
    public Dim L { get; init; }

    /// <summary>How the leads are formed.</summary>
    public LeadForm Form { get; init; } = LeadForm.GullWing;

    /// <summary>The draft of the body's sides, degrees (default 8).</summary>
    public Dim? Draft { get; init; }

    /// <summary>The height where gull-wing or J-bend leads leave the body (their centre line).</summary>
    public Dim? ExitHeight { get; init; }

    /// <summary>The radius rounding the body's top perimeter.</summary>
    public Dim? TopRound { get; init; }

    /// <summary>The width of the cathode band on the top (0 for none).</summary>
    public Dim? BandWidth { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        double e1 = ctx.Positive("E1", E1), d = ctx.Positive("D", D), e = ctx.Positive("E", E), a = ctx.Positive("A", A);
        double c = ctx.Positive("c", LeadThickness);
        if (Form is not (LeadForm.GullWing or LeadForm.Flat or LeadForm.JBend))
        {
            throw new ArgumentException($"{Kind}: the leads are gull-wing, flat or J-bend (folded under the body).");
        }

        double a1 = ctx.Use("A1", A1, Form switch { LeadForm.JBend => c, LeadForm.Flat => 0, _ => 0.05 },
            Form == LeadForm.JBend ? "the leads fold under the body" : "typical standoff");
        double exit = Form == LeadForm.Flat ? c / 2 : ctx.Use("exit height", ExitHeight, a1 + ((Form == LeadForm.JBend ? 0.35 : 0.4) * (a - a1)), "typical lead exit");
        double round = ctx.Use("top round", TopRound, Math.Min(0.1, 0.05 * Math.Min(Math.Min(e1, d), 2 * (a - a1))), "proportional to the body");
        var spec = new TwoTerminalSpec(Name ?? Kind, e1, d, e, a, a1, ctx.Positive("b", LeadWidth), c, ctx.Positive("L", L), Form,
            ctx.Use("draft", Draft, 8, "typical mould draft", DimensionUnit.Degree), exit, round, ctx.Use("band width", BandWidth, 0.15 * e1, "15 % of the body length"),
            ctx.Palette.Epoxy, ctx.Palette.Band, "K", "A");
        return TwoTerminal.Build(ctx, spec);
    }

    /// <summary>SOD-123: 2.70 × 1.60 body, 3.70 overall, gull-wing leads 0.55 wide.</summary>
    public static Sod Sod123() => new()
    {
        Kind = "SOD-123",
        E1 = Dim.Range(2.55, 2.85, 2.70), D = Dim.Range(1.40, 1.80, 1.60), E = Dim.Range(3.55, 3.85, 3.70), A = Dim.Range(0.95, 1.35, 1.15), A1 = Dim.Range(0, 0.10, 0.05),
        LeadWidth = Dim.Range(0.45, 0.65, 0.55), LeadThickness = Dim.Range(0.10, 0.20, 0.15), L = Dim.Range(0.25, 0.50, 0.35),
    };

    /// <summary>SOD-323: 1.70 × 1.25 body, 2.50 overall, gull-wing leads 0.30 wide.</summary>
    public static Sod Sod323() => new()
    {
        Kind = "SOD-323",
        E1 = Dim.Range(1.60, 1.80, 1.70), D = Dim.Range(1.15, 1.35, 1.25), E = Dim.Range(2.30, 2.70, 2.50), A = Dim.Range(0.80, 1.10, 0.95), A1 = Dim.Range(0, 0.10, 0.05),
        LeadWidth = Dim.Range(0.25, 0.40, 0.30), LeadThickness = Dim.Range(0.08, 0.15, 0.12), L = Dim.Range(0.20, 0.40, 0.30),
    };

    /// <summary>SOD-123F (flat leads): 2.70 × 1.70 body, 3.65 overall, 0.95 tall, leads 0.85 wide.</summary>
    public static Sod Sod123F() => new()
    {
        Kind = "SOD-123F", Form = LeadForm.Flat,
        E1 = Dim.Range(2.55, 2.85, 2.70), D = Dim.Range(1.60, 1.80, 1.70), E = Dim.Range(3.40, 3.90, 3.65), A = Dim.Range(0.85, 1.00, 0.95),
        LeadWidth = Dim.Range(0.70, 1.00, 0.85), LeadThickness = Dim.Range(0.10, 0.20, 0.15), L = Dim.Range(0.50, 0.80, 0.60),
    };

    /// <summary>SOD-323F (flat leads): 1.70 × 1.25 body, 2.50 overall, 0.70 tall.</summary>
    public static Sod Sod323F() => new()
    {
        Kind = "SOD-323F", Form = LeadForm.Flat,
        E1 = Dim.Range(1.60, 1.80, 1.70), D = Dim.Range(1.15, 1.35, 1.25), E = Dim.Range(2.30, 2.70, 2.50), A = Dim.Range(0.65, 0.80, 0.70),
        LeadWidth = Dim.Range(0.25, 0.40, 0.30), LeadThickness = Dim.Range(0.08, 0.15, 0.12), L = Dim.Range(0.20, 0.40, 0.30),
    };

    /// <summary>SOD-523 (flat leads): 1.20 × 0.80 body, 1.60 overall, 0.60 tall.</summary>
    public static Sod Sod523() => new()
    {
        Kind = "SOD-523", Form = LeadForm.Flat,
        E1 = Dim.Range(1.15, 1.25, 1.20), D = Dim.Range(0.75, 0.85, 0.80), E = Dim.Range(1.50, 1.70, 1.60), A = Dim.Range(0.55, 0.65, 0.60),
        LeadWidth = Dim.Range(0.25, 0.35, 0.30), LeadThickness = Dim.Range(0.08, 0.15, 0.12), L = Dim.Range(0.15, 0.25, 0.20),
    };

    /// <summary>SMA (JEDEC DO-214AC): 4.30 × 2.60 body, 5.20 overall, J-bend leads 1.40 wide.</summary>
    public static Sod Sma() => new()
    {
        Kind = "SMA", Form = LeadForm.JBend,
        E1 = Dim.Range(4.00, 4.60, 4.30), D = Dim.Range(2.50, 2.90, 2.60), E = Dim.Range(4.80, 5.60, 5.20), A = Dim.Range(1.97, 2.30, 2.15),
        LeadWidth = Dim.Range(1.25, 1.65, 1.40), LeadThickness = Dim.Range(0.15, 0.31, 0.20), L = Dim.Range(0.76, 1.52, 1.00),
    };

    /// <summary>SMB (JEDEC DO-214AA): 4.30 × 3.60 body, 5.40 overall, J-bend leads 2.00 wide.</summary>
    public static Sod Smb() => new()
    {
        Kind = "SMB", Form = LeadForm.JBend,
        E1 = Dim.Range(4.06, 4.57, 4.30), D = Dim.Range(3.30, 3.94, 3.60), E = Dim.Range(5.21, 5.59, 5.40), A = Dim.Range(1.96, 2.44, 2.30),
        LeadWidth = Dim.Range(1.96, 2.21, 2.00), LeadThickness = Dim.Range(0.15, 0.31, 0.20), L = Dim.Range(0.76, 1.52, 1.00),
    };

    /// <summary>SMC (JEDEC DO-214AB): 6.85 × 5.90 body, 7.95 overall, J-bend leads 3.00 wide.</summary>
    public static Sod Smc() => new()
    {
        Kind = "SMC", Form = LeadForm.JBend,
        E1 = Dim.Range(6.60, 7.11, 6.85), D = Dim.Range(5.59, 6.22, 5.90), E = Dim.Range(7.75, 8.13, 7.95), A = Dim.Range(1.96, 2.44, 2.30),
        LeadWidth = Dim.Range(2.75, 3.18, 3.00), LeadThickness = Dim.Range(0.15, 0.31, 0.20), L = Dim.Range(0.76, 1.52, 1.00),
    };
}

/// <summary>The dielectric of a moulded chip capacitor, which sets its body colour.</summary>
public enum CapacitorDielectric
{
    /// <summary>Tantalum (MnO₂): a yellow moulding with a brown anode band.</summary>
    Tantalum,

    /// <summary>Niobium oxide: an orange moulding.</summary>
    Niobium,

    /// <summary>Polymer: a black moulding with a light anode band.</summary>
    Polymer,
}

/// <summary>How a moulded chip capacitor's terminations are formed.</summary>
public enum CapacitorTerminations
{
    /// <summary>Lead frame running out of each end, down it and folded under the body (J-bend).</summary>
    Wraparound,

    /// <summary>
    /// Plates under the body only, flush with its ends; nothing runs up the ends (undertab and
    /// face-down parts). The moulding runs the full length L.
    /// </summary>
    BottomOnly,

    /// <summary>
    /// Leadframeless, MLCC-style: a square-edged moulded block between two plated caps, each S
    /// long over its end face, top, underside and sides (Vishay T54/T59 case EE, "3-sided
    /// wraparound"). The moulding is inset from the caps' outsides by the plating's thickness.
    /// </summary>
    PlatedCap,

    /// <summary>
    /// Leadframeless, L-shaped: a square-edged moulded block, at each end a plate F wide up the end
    /// face and S long under the body, set flush into the underside, with an optional notch at its
    /// outer edge (Vishay T54/T59 cases EL and M1, "L-shape J-style").
    /// </summary>
    LShape,
}

/// <summary>
/// Moulded tantalum, niobium-oxide and polymer chip capacitors (EIA case sizes A–E and low
/// profiles): a moulded body with its terminations running down each end and folding under it,
/// or as plates under it only (<see cref="Terminations"/>), the anode (pin 1, "+") on the left
/// under a printed band. Names follow the KEMET drawings: L × W × H overall, F the termination
/// width, S its contact length under the body.
/// </summary>
public sealed record MouldedCapacitor : PackageTemplate
{
    /// <summary>The dielectric (sets the colours).</summary>
    public CapacitorDielectric Dielectric { get; init; } = CapacitorDielectric.Tantalum;

    /// <summary>The EIA case code for the default name ("3528-21").</summary>
    public string? CaseCode { get; init; }

    /// <inheritdoc/>
    public override string Family => Dielectric switch
    {
        CapacitorDielectric.Polymer => "CAPMP-polymer",
        CapacitorDielectric.Niobium => "CAPMP-niobium",
        _ => "CAPMP-tantalum",
    };

    /// <summary>L: the overall length over the terminations (X).</summary>
    public Dim L { get; init; }

    /// <summary>W: the body width (Y).</summary>
    public Dim W { get; init; }

    /// <summary>H: the height.</summary>
    public Dim H { get; init; }

    /// <summary>F: the termination width.</summary>
    public Dim F { get; init; }

    /// <summary>S: the termination's contact length under the body, from the end.</summary>
    public Dim S { get; init; }

    /// <summary>The termination thickness (default 0.10).</summary>
    public Dim? TerminationThickness { get; init; }

    /// <summary>How the terminations are formed (default <see cref="CapacitorTerminations.Wraparound"/>).</summary>
    public CapacitorTerminations Terminations { get; init; }

    /// <summary>
    /// Bottom-only terminations: the moulding's underside above the seating plane, from 0 (the
    /// default: the plates set flush into the underside) to the termination thickness (the
    /// moulding sitting on the plates).
    /// </summary>
    public Dim? Standoff { get; init; }

    /// <summary>The height at which the terminations leave the body's ends.</summary>
    public Dim? ExitHeight { get; init; }

    /// <summary>The width of the anode band on the top (0 for none).</summary>
    public Dim? BandWidth { get; init; }

    /// <summary>The radius rounding the body's top perimeter.</summary>
    public Dim? TopRound { get; init; }

    /// <summary>
    /// A third terminal under the middle of the body (pin 3, "−", a second cathode, as on
    /// Panasonic SP-Cap GX-L parts): its length along the body (X). Null (the default) for none.
    /// </summary>
    public Dim? CentreTerminalLength { get; init; }

    /// <summary>The centre terminal's width across the body (Y; default <see cref="F"/>).</summary>
    public Dim? CentreTerminalWidth { get; init; }

    /// <summary>The centre terminal's centre along the body from the body's centre (X; default 0).</summary>
    public Dim? CentreTerminalOffset { get; init; }

    /// <summary>L-shaped terminations: the width (across Y) of the notch at the under-plate's outer edge (B on Vishay's drawing; default none).</summary>
    public Dim? NotchWidth { get; init; }

    /// <summary>L-shaped terminations: the notch's depth in from the end (D on Vishay's drawing).</summary>
    public Dim? NotchDepth { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        double l = ctx.Positive("L", L), w = ctx.Positive("W", W), h = ctx.Positive("H", H);
        if (Terminations is CapacitorTerminations.PlatedCap or CapacitorTerminations.LShape)
        {
            return Leadframeless(ctx, l, w, h);
        }

        if (NotchWidth is not null || NotchDepth is not null)
        {
            throw new ArgumentException("CAPMP: a termination notch is only for L-shaped terminations.");
        }

        double c = ctx.Use("termination thickness", TerminationThickness, 0.10, "typical lead-frame thickness");
        bool under = Terminations == CapacitorTerminations.BottomOnly;
        if (!under && Standoff is not null)
        {
            throw new ArgumentException("CAPMP: a standoff is given, but wraparound terminations set it (the lead thickness).");
        }

        double body = under ? l : ctx.Derive("body length", l - (2 * c), "L less the terminations on the ends");
        (Appearance colour, Appearance band) = LeadframelessChip.Colours(ctx, Dielectric);
        string name = Name ?? $"CAPMP-{CaseCode ?? $"{l:0.0}x{w:0.0}x{h:0.0}"}";
        double f = ctx.Positive("F", F), s = ctx.Positive("S", S);
        double topRound = ctx.Use("top round", TopRound, Math.Min(0.1, 0.05 * Math.Min(w, h)), "proportional to the body");
        double bandWidth = ctx.Use("band width", BandWidth, 0.15 * body, "15 % of the body length");
        CentrePlate? centre = null;
        if (CentreTerminalLength is Dim cl)
        {
            centre = new CentrePlate(ctx.Positive("centre terminal length", cl), ctx.Use("centre terminal width", CentreTerminalWidth, f, "as wide as the end terminations"),
                ctx.Use("centre terminal offset", CentreTerminalOffset, 0, "centred"), "-");
        }
        else if (CentreTerminalWidth is not null || CentreTerminalOffset is not null)
        {
            throw new ArgumentException($"{name}: the centre terminal's width or offset is given without its length.");
        }
        if (!under)
        {
            return TwoTerminal.Build(ctx, new TwoTerminalSpec(name, body, w, l, h, c, f, c, s, LeadForm.JBend, 3,
                ctx.Use("exit height", ExitHeight, c + (0.35 * (h - c)), "terminations leave a third of the way up"),
                topRound, bandWidth, colour, band, "+", "-", Centre: centre));
        }

        // Plates under the body only, F × S from each end inwards, c thick; the moulding over the
        // full length, its parting line at its underside so its ends are flush with the plates.
        double standoff = ctx.Use("standoff", Standoff, 0, "plates set flush into the underside");
        if (standoff < 0 || standoff > c + 1e-9 || !(c < h))
        {
            throw new ArgumentException($"{name}: the standoff ({standoff}) must be between 0 and the termination thickness ({c}), and the terminations thinner than the part is tall ({h}).");
        }

        if (!(2 * s < l) || f > w + 1e-9)
        {
            throw new ArgumentException($"{name}: the plates ({f} × {s}) must fit under the {l} × {w} body without meeting.");
        }

        return TwoTerminal.Build(ctx, new TwoTerminalSpec(name, body, w, l, h, standoff, f, c, s, LeadForm.Flat, 3,
            ctx.Use("exit height", ExitHeight, standoff, "parting line at the underside, the ends flush with the plates"),
            topRound, bandWidth, colour, band, "+", "-", Undertab: true, Centre: centre));
    }

    /// <summary>The leadframeless forms: plated caps, or L-shaped plates, on a square-edged block.</summary>
    private PackageBuild Leadframeless(BuildContext ctx, double l, double w, double h)
    {
        bool capped = Terminations == CapacitorTerminations.PlatedCap;
        string name = Name ?? $"CAPMP-{CaseCode ?? $"{l:0.0}x{w:0.0}x{h:0.0}"}";
        if (Standoff is not null || ExitHeight is not null || CentreTerminalLength is not null || CentreTerminalWidth is not null || CentreTerminalOffset is not null)
        {
            throw new ArgumentException($"{name}: leadframeless terminations take no standoff, exit height or centre terminal.");
        }

        double s = ctx.Positive("S", S);
        double t = ctx.Use("termination thickness", TerminationThickness, capped ? 0.05 : 0.10, capped ? "typical plating" : "typical end plate");
        double round = ctx.Use("top round", TopRound, 0.05, "slightly rounded moulding");
        (Appearance colour, Appearance bandColour) = LeadframelessChip.Colours(ctx, Dielectric);
        Solid body, pin1, pin2;
        double top, x0, x1, halfY;
        if (capped)
        {
            if (F.Nominal != 0 && Math.Abs(F.Nominal - w) > 1e-9)
            {
                throw new ArgumentException($"{name}: plated caps are the full width W ({w}); F ({F.Nominal}) is not used.");
            }

            if (NotchWidth is not null || NotchDepth is not null)
            {
                throw new ArgumentException($"{name}: a termination notch is only for L-shaped terminations.");
            }

            (body, pin1, pin2) = LeadframelessChip.Plated(ctx, -l / 2, l / 2, -w / 2, w / 2, 0, h, s, t, round, name);
            (top, x0, x1, halfY) = (h - t, (-l / 2) + s, (l / 2) - s, (w / 2) - t - round);
        }
        else
        {
            double f = ctx.Positive("F", F);
            if (!(t < s) || !(s < l / 2) || f > w + 1e-9 || !(t < h - 0.05))
            {
                throw new ArgumentException($"{name}: the plates ({f} wide, {t} thick, {s} under the body) must be thinner than they run under it, not meet, and fit the {w} × {h} end.");
            }

            double nb = 0, nd = 0;
            if (NotchWidth is Dim gb && NotchDepth is Dim gd)
            {
                (nb, nd) = (ctx.Positive("notch width", gb), ctx.Positive("notch depth", gd));
                if (!(nb < f) || !(nd < s))
                {
                    throw new ArgumentException($"{name}: the notch ({nb} × {nd}) must be narrower than the plate ({f}) and shallower than its run under the body ({s}).");
                }
            }
            else if (NotchWidth is not null || NotchDepth is not null)
            {
                throw new ArgumentException($"{name}: give the notch's width and depth together.");
            }

            // The block, L less the end plates, its top perimeter rounded; each plate up the end face
            // (stopping 0.05 below the top) and under the end, set into a pocket in the underside.
            double mx = (l / 2) - t;
            body = Feature.Extrude(Profile.Rect(2 * mx, w), Workplane.XY, h, new ExtrudeOptions(Name: "body"));
            body = Shapes.Round(ctx, body, Edges.Of(Faces.Of("body").Role(FaceRole.EndCap)), round, "top round");
            Solid Plate(double sign)
            {
                double xEnd = sign * l / 2, xIn = sign * ((l / 2) - s), xFace = sign * mx;
                Solid plate = Primitives.Box(new Vec3(Math.Min(xEnd, xFace), -f / 2, 0), new Vec3(Math.Max(xEnd, xFace), f / 2, h - 0.05), name: "end plate")
                    .Union(Primitives.Box(new Vec3(Math.Min(xEnd, xIn), -f / 2, 0), new Vec3(Math.Max(xEnd, xIn), f / 2, t), name: "under plate"));
                if (nb > 0)
                {
                    // The cutter runs past the end, never past the notch's inner edge.
                    double xn = sign * ((l / 2) - nd), xOut = xEnd + (sign * 0.01);
                    plate = plate.Subtract(Primitives.Box(new Vec3(Math.Min(xOut, xn), -nb / 2, -0.01), new Vec3(Math.Max(xOut, xn), nb / 2, t + 0.01), name: "notch"));
                }

                return plate;
            }

            (pin1, pin2) = (Plate(-1), Plate(1));
            body = body.Subtract(pin1).Subtract(pin2);
            (top, x0, x1, halfY) = (h, -mx + round, mx - round, (w / 2) - round);
        }

        // The anode band across the top at pin 1's end.
        double bandWidth = ctx.Use("band width", BandWidth, ChipLed.Round2(0.15 * (x1 - x0)), "15 % of the moulding's length");
        if (bandWidth > 0)
        {
            double from = x0 + 0.05, to = Math.Min(from + bandWidth, 0);
            if (!(to > from) || !(halfY - 0.05 > 0))
            {
                throw new ArgumentException($"{name}: the anode band ({bandWidth}) does not fit on the top.");
            }

            body = Shapes.Band(ctx, body, top, new Vec2(from, -(halfY - 0.05)), new Vec2(to, halfY - 0.05), bandColour, "polarity band");
        }

        Part part = new Part(name).Add("body", body, colour).Add("pin1", pin1, ctx.Palette.Tin).Add("pin2", pin2, ctx.Palette.Tin);
        return new PackageBuild(part, Envelope.Centred(l, w, h), [new("1", "pin1", "+"), new("2", "pin2", "-")]);
    }

    /// <summary>
    /// A standard EIA case: "A" (3216-18), "B" (3528-21), "C" (6032-28), "D" (7343-31), "E"
    /// (7343-43), "S" (3216-12), "T" (3528-12), "U" (6032-15), "W" (7343-15), "V" (7343-20).
    /// </summary>
    public static MouldedCapacitor Case(string code, CapacitorDielectric dielectric = CapacitorDielectric.Tantalum)
    {
        (string eia, Dim l, Dim w, Dim h, double f, Dim s) = code.ToUpperInvariant() switch
        {
            "A" => ("3216-18", Dim.Range(3.0, 3.4, 3.2), Dim.Range(1.4, 1.8, 1.6), Dim.Range(1.4, 1.8, 1.6), 1.2, Dim.Range(0.5, 1.1, 0.8)),
            "B" => ("3528-21", Dim.Range(3.3, 3.7, 3.5), Dim.Range(2.6, 3.0, 2.8), Dim.Range(1.7, 2.1, 1.9), 2.2, Dim.Range(0.5, 1.1, 0.8)),
            "C" => ("6032-28", Dim.Range(5.7, 6.3, 6.0), Dim.Range(2.9, 3.5, 3.2), Dim.Range(2.2, 2.8, 2.5), 2.2, Dim.Range(1.0, 1.6, 1.3)),
            "D" => ("7343-31", Dim.Range(7.0, 7.6, 7.3), Dim.Range(4.0, 4.6, 4.3), Dim.Range(2.5, 3.1, 2.8), 2.4, Dim.Range(1.0, 1.6, 1.3)),
            "E" => ("7343-43", Dim.Range(7.0, 7.6, 7.3), Dim.Range(4.0, 4.6, 4.3), Dim.Range(3.7, 4.3, 4.0), 2.4, Dim.Range(1.0, 1.6, 1.3)),
            "S" => ("3216-12", Dim.Range(3.0, 3.4, 3.2), Dim.Range(1.4, 1.8, 1.6), Dim.Range(0.9, 1.2, 1.1), 1.2, Dim.Range(0.5, 1.1, 0.8)),
            "T" => ("3528-12", Dim.Range(3.3, 3.7, 3.5), Dim.Range(2.6, 3.0, 2.8), Dim.Range(0.9, 1.2, 1.1), 2.2, Dim.Range(0.5, 1.1, 0.8)),
            "U" => ("6032-15", Dim.Range(5.7, 6.3, 6.0), Dim.Range(2.9, 3.5, 3.2), Dim.Range(1.2, 1.5, 1.4), 2.2, Dim.Range(1.0, 1.6, 1.3)),
            "W" => ("7343-15", Dim.Range(7.0, 7.6, 7.3), Dim.Range(4.0, 4.6, 4.3), Dim.Range(1.2, 1.5, 1.4), 2.4, Dim.Range(1.0, 1.6, 1.3)),
            "V" => ("7343-20", Dim.Range(7.0, 7.6, 7.3), Dim.Range(4.0, 4.6, 4.3), Dim.Range(1.7, 2.0, 1.9), 2.4, Dim.Range(1.0, 1.6, 1.3)),
            _ => throw new ArgumentOutOfRangeException(nameof(code), code, "Not a standard moulded chip capacitor case code."),
        };
        return new MouldedCapacitor { Dielectric = dielectric, CaseCode = eia, L = l, W = w, H = h, F = f, S = s };
    }
}
