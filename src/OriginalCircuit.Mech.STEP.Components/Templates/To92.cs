using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>
/// TO-92 (JEDEC TO-226) through-hole packages: a D-shaped moulded body, flat face to the front,
/// with two or three flat leads in a row coming out of its underside and running straight down
/// through the board, or formed out to a wider pitch on the way.
/// </summary>
/// <remarks>
/// <para>
/// Seen from above, the leads run along X with pin 1 at −X, and the flat face is toward −Y. The
/// origin is the body's plan centre (midway between the flat face and the back), Z = 0 on the
/// top of the board. The body stands <see cref="A1"/> above it.
/// </para>
/// <para>
/// In plan the body is a flat face <see cref="E1"/> wide along y = −D/2, sides running from its
/// ends to the round back's centre line at y = D/2 − E/2, and a half circle of diameter
/// <see cref="E"/> reaching y = +D/2. Each terminal's seating contact is the lead's
/// cross-section where it passes through the seating plane.
/// </para>
/// </remarks>
public sealed record To92 : PackageTemplate
{
    /// <summary>The family name ("TO-92", "TO-226AA", …).</summary>
    public string Kind { get; init; } = "TO-92";

    /// <inheritdoc/>
    public override string Family => Kind;

    /// <summary>E: the body width across the leads (X), the round back's diameter.</summary>
    public Dim E { get; init; }

    /// <summary>D: the body depth from the flat face to the back of the round (Y); more than E/2.</summary>
    public Dim D { get; init; }

    /// <summary>A: the body height.</summary>
    public Dim A { get; init; }

    /// <summary>A1: the body's underside above the board (default 0, resting on it; 3.0 with formed leads, room for the splay).</summary>
    public Dim? A1 { get; init; }

    /// <summary>E1: the width of the flat face (default E).</summary>
    public Dim? E1 { get; init; }

    /// <summary>D1: how far the row of leads lies in from the back of the round (default E/2, on the round's centre line).</summary>
    public Dim? D1 { get; init; }

    /// <summary>e: the pitch between neighbouring leads where they leave the body.</summary>
    public Dim Pitch { get; init; }

    /// <summary>
    /// e1: the pitch between neighbouring leads after forming, at the board (null: straight
    /// leads). The centre lead of three stays straight; the others splay out to it on the way down.
    /// </summary>
    public Dim? FormedPitch { get; init; }

    /// <summary>b: the lead width, along the row (X).</summary>
    public Dim LeadWidth { get; init; }

    /// <summary>c: the lead thickness, across the row (Y).</summary>
    public Dim LeadThickness { get; init; }

    /// <summary>L: how far the leads reach below the body's underside.</summary>
    public Dim L { get; init; }

    /// <summary>The number of leads: 2 or 3 (default 3).</summary>
    public int Leads { get; init; } = 3;

    /// <summary>Formed leads: the height above the board where the splay ends and the leads run straight down (default midway).</summary>
    public Dim? FormHeight { get; init; }

    /// <summary>Formed leads: how far the splay leans from vertical, degrees, up to 85 (default 45; less where the bends alone cover it).</summary>
    public Dim? SplayAngle { get; init; }

    /// <summary>Formed leads: the radius of the splay's bends, to the lead's centre line (default b).</summary>
    public Dim? BendRadius { get; init; }

    /// <summary>The radius rounding the body's top edge (default min(0.2, 0.05E)).</summary>
    public Dim? TopRound { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        double e = ctx.Positive("E", E), d = ctx.Positive("D", D), a = ctx.Positive("A", A);
        double pitch = ctx.Positive("e", Pitch), b = ctx.Positive("b", LeadWidth), c = ctx.Positive("c", LeadThickness), l = ctx.Positive("L", L);
        if (Leads is not (2 or 3))
        {
            throw new ArgumentException($"{Kind}: the leads number 2 or 3, not {Leads}.");
        }

        double? formed = FormedPitch is Dim fp ? ctx.Positive("e1", fp) : null;
        double a1 = formed is null ? ctx.Use("A1", A1, 0, "the body rests on the board") : ctx.Use("A1", A1, 3.0, "room for the leads' splay");
        double e1 = E1 is Dim flat ? ctx.Positive("E1", flat) : ctx.Derive("E1", e, "the flat face as wide as the body");
        double d1 = D1 is Dim back ? ctx.Positive("D1", back) : ctx.Derive("D1", e / 2, "the leads on the round's centre line");
        double topRound = ctx.Use("top round", TopRound, Math.Min(0.2, 0.05 * e), "a small round on the top edge");
        if (!(d > e / 2) || !(e1 <= e) || !(d1 < d) || a1 < 0 || topRound < 0 || !(topRound < Math.Min(a, e1) / 2))
        {
            throw new ArgumentException($"{Kind}: the body must be deeper than half its width (D {d} > E/2 {e / 2}), its flat face no wider than it (E1 {e1} ≤ E {e}), the leads' row inside it (D1 {d1} < D), and its top round ({topRound}) small.");
        }

        if (!(l > a1) || !(b < pitch) || (formed is double f && !(f >= pitch)))
        {
            throw new ArgumentException($"{Kind}: the leads ({b} wide at pitch {pitch}{(formed is null ? "" : $", formed to {formed}")}) must be apart, formed out (not in), and reach below the board (L {l} > A1 {a1}).");
        }

        // The body in plan: the flat face, the sides to the round's centre line, and the half-round back.
        double hd = d / 2, yc = hd - (e / 2), he = e / 2, hf = e1 / 2;
        ProfileBuilder plan = Profile.Begin(new Vec2(-hf, -hd)).LineTo(new Vec2(hf, -hd), "face").LineTo(new Vec2(he, yc), "side");
        Profile outline = plan.ArcTo(new Vec2(0, hd), new Vec2(0, yc), name: "back").ArcTo(new Vec2(-he, yc), new Vec2(0, yc), name: "back")
            .LineTo(new Vec2(-hf, -hd), "side").Close();
        Solid body = Feature.Extrude(outline, Workplane.XY.Offset(a1), a, new ExtrudeOptions(Name: "body"));
        body = Shapes.Round(ctx, body, Edges.Of(Faces.Of("body").Role(FaceRole.EndCap)), topRound, "top round");

        // The leads leave the underside in a row D1 in from the back, at the pitch, and must fit inside it.
        double yl = hd - d1;
        double[] places = [.. Enumerable.Range(0, Leads).Select(i => i - ((Leads - 1) / 2.0))];
        foreach (double k in places)
        {
            if (Profile.Boolean(Profile.Rect(b, c, new Vec2(k * pitch, yl)), outline, ProfileBooleanOp.Subtract).Count > 0)
            {
                throw new ArgumentException($"{Kind}: {Leads} leads {b} × {c} at pitch {pitch}, {d1} in from the back, do not fit inside the body's underside.");
            }
        }

        // Formed leads: the outer ones splay out to the formed pitch between the body and the board.
        double bendR = 0, formHeight = 0, lean = 0;
        if (formed is double ff && ff > pitch)
        {
            bendR = ctx.Use("bend radius", BendRadius, b, "the lead width");
            lean = ctx.Use("splay angle", SplayAngle, 45, "a 45° splay", DimensionUnit.Degree);
            if (!(bendR > b / 2) || !(lean > 0) || !(lean <= 85))
            {
                throw new ArgumentException($"{Kind}: the splay's bends (radius {bendR}) must be wider than half the lead ({b / 2}), and it must lean more than 0° and at most 85° ({lean}°).");
            }

            // The widest splay drops furthest; all of them end at the form height.
            double drop = LeadJoggle.Across(places[^1] * (ff - pitch), bendR, lean).Drop;
            formHeight = FormHeight is Dim fh ? ctx.Use("form height", fh) : ctx.Derive("form height", (a1 - drop) / 2, "the splay midway between the body and the board");
            if (!(formHeight >= 0) || !(formHeight + drop <= a1 + 1e-9))
            {
                throw new ArgumentException($"{Kind}: the leads' splay from pitch {pitch} to {ff} drops {drop:0.###} at {lean}°; it must end at or above the board ({formHeight:0.###}) and start at or below the body ({a1}).");
            }
        }

        var terminals = new List<TerminalSpec>();
        string name = Name ?? string.Create(CultureInfo.InvariantCulture, $"{Kind}-{Leads}{(formed is double fn && fn > pitch ? $"-F{Math.Round(fn * 100):0}" : "")}");
        Part part = new Part(name).Add("body", body, ctx.Palette.Epoxy);
        double atBoard = formed ?? pitch;
        for (int i = 0; i < Leads; i++)
        {
            double x0 = places[i] * pitch, x1 = places[i] * atBoard, shift = x1 - x0;
            Solid lead;
            if (Math.Abs(shift) < 1e-12)
            {
                lead = Primitives.Box(new Vec3(x0 - (b / 2), yl - (c / 2), a1 - l), new Vec3(x0 + (b / 2), yl + (c / 2), a1), name: "lead");
            }
            else
            {
                LeadJoggle j = LeadJoggle.Across(shift, bendR, lean);
                PlanarPath path = PlanarPath.Begin(Workplane.XZ, new Vec2(x0, a1), new Vec2(0, -1));
                double above = a1 - formHeight - j.Drop;
                if (above > 1e-9)
                {
                    path = path.Line(above);
                }

                // Heading down, a left (counter-clockwise) turn swings the lead towards +X.
                double outwards = Math.Sign(shift);
                path = path.Arc(bendR, Angle.Rad(outwards * j.Angle));
                if (j.Run > 1e-9)
                {
                    path = path.Line(j.Run);
                }

                path = path.Arc(bendR, Angle.Rad(-outwards * j.Angle)).Line(formHeight - (a1 - l));
                lead = Feature.Sweep(Profile.Rect(b, c), path, "lead").Translated(new Vec3(0, yl, 0));
            }

            string pin = (i + 1).ToString(CultureInfo.InvariantCulture);
            part = part.Add($"pin{pin}", lead, ctx.Palette.Tin);
            terminals.Add(new TerminalSpec(pin, $"pin{pin}", Contact:
                [new(x1 - (b / 2), yl - (c / 2)), new(x1 + (b / 2), yl - (c / 2)), new(x1 + (b / 2), yl + (c / 2)), new(x1 - (b / 2), yl + (c / 2))]));
        }

        double halfX = Math.Max(he, (places[^1] * Math.Max(pitch, atBoard)) + (b / 2));
        return new PackageBuild(part, new Envelope(new Box3(new Vec3(-halfX, -hd, a1 - l), new Vec3(halfX, hd, a1 + a))), terminals);
    }

    /// <summary>
    /// A TO-92 at the nominal sizes of TI's LP drawing (the UA78L, LM317L and TL431 package):
    /// 4.83 wide, 3.68 deep, 4.83 tall, the leads 1.27 apart, 0.46 × 0.39, 12.7 long, 2.35 in
    /// from the back. With two leads they are 1.27 apart about the centre.
    /// </summary>
    public static To92 Standard(int leads = 3) => new()
    {
        Leads = leads,
        E = Dim.Range(4.44, 5.21), D = Dim.Range(3.17, 4.19), A = Dim.Range(4.32, 5.34), D1 = Dim.Range(2.03, 2.67),
        Pitch = Dim.Range(1.14, 1.40, 1.27), LeadWidth = Dim.Range(0.38, 0.55), LeadThickness = Dim.Range(0.35, 0.43), L = 12.70,
    };
}
