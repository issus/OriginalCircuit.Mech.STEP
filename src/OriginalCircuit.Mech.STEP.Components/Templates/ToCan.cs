using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>
/// Metal-can transistor outlines (TO-18, TO-46, TO-5, TO-39 and the many-lead TO-99/TO-100): a
/// round header (the flange) with a key tab, the can welded to it by its rim, and round leads on a
/// circle running straight down through the board.
/// </summary>
/// <remarks>
/// <para>
/// The origin is the centre of the lead circle, Z = 0 on the top of the board. The header's
/// underside stands <see cref="A1"/> above it, and <see cref="A"/> is measured from there to the top
/// of the can. Seen from above, the leads are numbered counter-clockwise from pin 1 at
/// <see cref="Pin1Angle"/> (default 180°, on −X), each <see cref="LeadSpacing"/> on from the last. The
/// tab sticks out of the header at <see cref="TabAngle"/>, by default half a spacing clockwise from
/// pin 1 (at 135° for three leads).
/// </para>
/// <para>
/// Drawings usually show the leads in a bottom view, which mirrors them: a TO-46 drawn with pin 2
/// above pins 1 and 3 has it below them seen from above. Each terminal's seating contact is the
/// lead's cross-section where it passes through the seating plane.
/// </para>
/// </remarks>
public sealed record ToCan : PackageTemplate
{
    /// <summary>The family name ("TO-46", "TO-5", …) (default "TO").</summary>
    public string Kind { get; init; } = "TO";

    /// <inheritdoc/>
    public override string Family => Kind;

    /// <summary>The can's diameter (ØD on most drawings).</summary>
    public Dim CanDiameter { get; init; }

    /// <summary>A: the height from the header's underside to the top of the can.</summary>
    public Dim A { get; init; }

    /// <summary>A1: the header's underside above the board (default 0, resting on it).</summary>
    public Dim? A1 { get; init; }

    /// <summary>The header's (flange's) diameter (ØD1 on most drawings); at least the can's.</summary>
    public Dim FlangeDiameter { get; init; }

    /// <summary>The header's thickness (default min(0.76, 0.1 × its diameter)).</summary>
    public Dim? FlangeThickness { get; init; }

    /// <summary>
    /// The diameter of the can's rim, the lip welded to the header (default the can's diameter plus
    /// 80 % of the room to the header's edge). Between the can's and the header's diameters.
    /// </summary>
    public Dim? RimDiameter { get; init; }

    /// <summary>The rim's thickness (default min(0.2, half the header's thickness); 0 for none).</summary>
    public Dim? RimThickness { get; init; }

    /// <summary>The radius rounding the can's top edge (default min(0.4, 0.08 × its diameter)).</summary>
    public Dim? TopRound { get; init; }

    /// <summary>The key tab's width (default none: no tab).</summary>
    public Dim? TabWidth { get; init; }

    /// <summary>How far the key tab reaches out past the header's edge.</summary>
    public Dim? TabLength { get; init; }

    /// <summary>The tab's direction seen from above, degrees counter-clockwise from +X (default half a lead spacing clockwise from pin 1).</summary>
    public Dim? TabAngle { get; init; }

    /// <summary>The number of leads (default 3).</summary>
    public int Leads { get; init; } = 3;

    /// <summary>The diameter of the circle the leads' centres lie on.</summary>
    public Dim PinCircle { get; init; }

    /// <summary>The angle between neighbouring leads, degrees (default 90 for three leads, else 360 / leads).</summary>
    public Dim? LeadSpacing { get; init; }

    /// <summary>Pin 1's direction seen from above, degrees counter-clockwise from +X (default 180, on −X).</summary>
    public Dim? Pin1Angle { get; init; }

    /// <summary>b: the leads' diameter.</summary>
    public Dim LeadDiameter { get; init; }

    /// <summary>L: the leads' length below the header.</summary>
    public Dim L { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        double dc = ctx.Positive("can diameter", CanDiameter), a = ctx.Positive("A", A), df = ctx.Positive("flange diameter", FlangeDiameter);
        double a1 = ctx.Use("A1", A1, 0, "the header rests on the board");
        double pc = ctx.Positive("pin circle", PinCircle), b = ctx.Positive("b", LeadDiameter), l = ctx.Positive("L", L);
        double tf = ctx.Use("flange thickness", FlangeThickness, Math.Round(Math.Min(0.76, 0.1 * df) * 100) / 100, "typical header");
        double rimD = RimDiameter is Dim rd ? ctx.Positive("rim diameter", rd) : ctx.Use("rim diameter", null, Math.Round((dc + (0.8 * (df - dc))) * 100) / 100, "most of the way to the header's edge");
        double rimT = ctx.Use("rim thickness", RimThickness, Math.Round(Math.Min(0.2, tf / 2) * 100) / 100, "a thin welded lip");
        double round = ctx.Use("top round", TopRound, Math.Round(Math.Min(0.4, 0.08 * dc) * 100) / 100, "a pressed can's shoulder");
        if (Leads < 1)
        {
            throw new ArgumentException($"{Kind}: give at least one lead.");
        }

        if (!(dc <= df) || !(rimD >= dc - 1e-9) || !(rimD <= df + 1e-9) || a1 < 0 || !(tf > 0) || rimT < 0 || round < 0)
        {
            throw new ArgumentException($"{Kind}: the can (Ø{dc}) must fit on the header (Ø{df}), its rim (Ø{rimD}) between them, and the header's thickness, the rim's and the round must not be negative.");
        }

        double canH = a - tf - rimT;
        if (!(canH > 0) || !(round < Math.Min(dc / 2, canH)))
        {
            throw new ArgumentException($"{Kind}: the can must stand above the header and rim (A {a}, header {tf}, rim {rimT}), and its top round ({round}) be less than its radius and height.");
        }

        // The leads on the circle, counter-clockwise from pin 1 seen from above.
        double spacing = ctx.Use("lead spacing angle", LeadSpacing, Leads == 3 ? 90 : 360.0 / Leads, Leads == 3 ? "three leads a quarter turn apart" : "evenly round the circle", DimensionUnit.Degree);
        double pin1 = ctx.Use("pin 1 angle", Pin1Angle, 180, "pin 1 on −X", DimensionUnit.Degree);
        var places = new List<Vec2>();
        for (int i = 0; i < Leads; i++)
        {
            double t = (pin1 + (i * spacing)) * Math.PI / 180;
            places.Add(new Vec2(pc / 2 * Math.Cos(t), pc / 2 * Math.Sin(t)));
        }

        double closest = places.SelectMany((p, i) => places.Skip(i + 1).Select(q => (p - q).Length)).DefaultIfEmpty(double.MaxValue).Min();
        if (!(closest > b + 1e-9) || !((pc / 2) + (b / 2) < df / 2))
        {
            throw new ArgumentException($"{Kind}: the leads (Ø{b}) must lie apart (the nearest two {closest:0.###} apart) and under the header (on Ø{pc}, header Ø{df}).");
        }

        if (!(l > a1))
        {
            throw new ArgumentException($"{Kind}: the leads (L {l}) must reach below the board (A1 {a1}).");
        }

        // The header, with its key tab.
        Profile header = Profile.Circle(df / 2);
        Vec2[] tab = [];
        if (TabWidth is Dim tw)
        {
            double w = ctx.Positive("tab width", tw);
            double reach = TabLength is Dim tl ? ctx.Positive("tab length", tl) : throw new ArgumentException($"{Kind}: a tab width is given without its length.");
            double angle = ctx.Use("tab angle", TabAngle, pin1 - (spacing / 2), "half a lead spacing clockwise from pin 1", DimensionUnit.Degree) * Math.PI / 180;
            if (!(w < df / 2))
            {
                throw new ArgumentException($"{Kind}: the tab ({w} wide) must be narrower than the header's radius ({df / 2}).");
            }

            // From well inside the header out to its length past the edge.
            var u = new Vec2(Math.Cos(angle), Math.Sin(angle));
            var v = new Vec2(-u.Y, u.X);
            double r0 = (df / 2) - w, r1 = (df / 2) + reach;
            tab = [(u * r0) - (v * (w / 2)), (u * r1) - (v * (w / 2)), (u * r1) + (v * (w / 2)), (u * r0) + (v * (w / 2))];
            header = Profile.Boolean(header, Profile.Polygon(tab), ProfileBooleanOp.Union)[0];
        }
        else if (TabLength is not null || TabAngle is not null)
        {
            throw new ArgumentException($"{Kind}: a tab length or angle is given without its width.");
        }

        Solid flange = Feature.Extrude(header, Workplane.XY.Offset(a1), tf, new ExtrudeOptions(Name: "header"));

        // The can on its rim, its top edge rounded.
        Solid can = Feature.Extrude(Profile.Circle(dc / 2), Workplane.XY.Offset(a1 + tf + rimT), canH, new ExtrudeOptions(Name: "can"));
        can = Shapes.Round(ctx, can, Edges.Of(Faces.Of("can").Role(FaceRole.EndCap)), round, "top round");
        if (rimT > 0)
        {
            can = can.Union(Feature.Extrude(Profile.Circle(rimD / 2), Workplane.XY.Offset(a1 + tf), rimT, new ExtrudeOptions(Name: "rim")));
        }

        string name = Name ?? string.Create(CultureInfo.InvariantCulture, $"{Kind}-{Leads}");
        Part part = new Part(name).Add("header", flange, ctx.Palette.Lid).Add("can", can, ctx.Palette.Lid);
        var terminals = new List<TerminalSpec>();
        for (int i = 0; i < Leads; i++)
        {
            string pin = (i + 1).ToString(CultureInfo.InvariantCulture);
            Vec2 p = places[i];
            Solid lead = Feature.Extrude(Profile.Circle(b / 2, p), Workplane.XY.Offset(a1 - l), l, new ExtrudeOptions(Name: "lead"));
            part = part.Add($"pin{pin}", lead, ctx.Palette.Gold);
            terminals.Add(new TerminalSpec(pin, $"pin{pin}", Contact: [.. Enumerable.Range(0, 32).Select(k => new Vec2(p.X + (b / 2 * Math.Cos(k * Math.PI / 16)), p.Y + (b / 2 * Math.Sin(k * Math.PI / 16))))]));
        }

        double minX = -df / 2, maxX = df / 2, minY = -df / 2, maxY = df / 2;
        foreach (Vec2 c in tab)
        {
            (minX, maxX, minY, maxY) = (Math.Min(minX, c.X), Math.Max(maxX, c.X), Math.Min(minY, c.Y), Math.Max(maxY, c.Y));
        }

        return new PackageBuild(part, new Envelope(new Box3(new Vec3(minX, minY, a1 - l), new Vec3(maxX, maxY, a1 + a))), terminals);
    }

    /// <summary>
    /// TO-46 (JEDEC; TI NDV0003H): a low can Ø4.55–4.95 on a Ø5.32–5.56 header, A 2.67 maximum, three
    /// Ø0.407–0.483 leads on a Ø2.54 circle, the tab 0.92–1.16 wide reaching 0.72–1.22 past the header.
    /// </summary>
    public static ToCan To46() => new()
    {
        Kind = "TO-46",
        CanDiameter = Dim.Range(4.55, 4.95), FlangeDiameter = Dim.Range(5.32, 5.56), A = Dim.Range(2.41, 2.67, 2.54),
        PinCircle = 2.54, LeadDiameter = Dim.Range(0.407, 0.483), L = Dim.Range(12.7, 14.0, 12.7),
        TabWidth = Dim.Range(0.92, 1.16), TabLength = Dim.Range(0.72, 1.22),
    };

    /// <summary>TO-18: the TO-46 header and leads under a taller can, A 4.32–5.33.</summary>
    public static ToCan To18() => To46() with { Kind = "TO-18", A = Dim.Range(4.32, 5.33) };

    /// <summary>
    /// TO-39 (JEDEC): a can Ø8.01–8.51 on a Ø8.51–9.40 header, A 6.10–6.60, three Ø0.41–0.53 leads
    /// 12.7 long on a Ø5.08 circle, the tab 0.71–0.86 wide reaching 0.74–1.14 past the header.
    /// </summary>
    public static ToCan To39() => new()
    {
        Kind = "TO-39",
        CanDiameter = Dim.Range(8.01, 8.51), FlangeDiameter = Dim.Range(8.51, 9.40), A = Dim.Range(6.10, 6.60),
        PinCircle = 5.08, LeadDiameter = Dim.Range(0.41, 0.53), L = Dim.Range(12.7, 14.0, 12.7),
        TabWidth = Dim.Range(0.71, 0.86), TabLength = Dim.Range(0.74, 1.14),
    };

    /// <summary>TO-5: the TO-39 can and header with long leads (38.1).</summary>
    public static ToCan To5() => To39() with { Kind = "TO-5", L = Dim.Range(38.1, 44.5, 38.1) };
}
