using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>Which end of a DO-218 part is the cathode, marked by a band on the top.</summary>
public enum Do218Band
{
    /// <summary>No band: a bidirectional part.</summary>
    None,

    /// <summary>The lead (right-hand) end is the cathode.</summary>
    Lead,

    /// <summary>The heat-sink (left-hand) end is the cathode.</summary>
    HeatSink,
}

/// <summary>
/// DO-218AB and DO-218AC power diodes and TVS diodes: a moulding E × D × A whose underside carries
/// a heat-sink plate (often wider than the moulding, its ears standing out of the long sides), and
/// one J-bend lead out of the right-hand end that folds back under the moulding.
/// </summary>
/// <remarks>
/// <para>
/// Seen from above, as the makers draw it: the origin is the moulding's centre, the heat sink on
/// the left and the lead on the right; Z = 0 is the seating plane. The heat sink is
/// <see cref="E2"/> long, its right-hand end <see cref="E3"/> from the moulding's left-hand end,
/// <see cref="D2"/> wide and <see cref="HeatSinkThickness"/> thick, its underside on the seating
/// plane. The moulding's underside is at <see cref="A1"/>, stepped up at the right-hand end to
/// clear the lead's foot.
/// </para>
/// <para>
/// The lead, <see cref="LeadWidth"/> wide and <see cref="LeadThickness"/> thick, leaves the
/// right-hand end with its top at <see cref="A2"/>, bends down in a half round whose outer face
/// (the tip) is <see cref="H"/> from the moulding's left-hand end, and runs back on the board for
/// <see cref="L"/> from the tip. The lead is terminal 1 and the heat sink terminal 2.
/// </para>
/// </remarks>
public sealed record Do218 : PackageTemplate
{
    /// <inheritdoc/>
    public override string Family => "DO218";

    /// <summary>E: the moulding's length along X.</summary>
    public Dim E { get; init; }

    /// <summary>D: the moulding's width along Y.</summary>
    public Dim D { get; init; }

    /// <summary>A: the height.</summary>
    public Dim A { get; init; }

    /// <summary>A1: the moulding's underside above the seating plane (default 0.1).</summary>
    public Dim? A1 { get; init; }

    /// <summary>H: the length from the moulding's left-hand end to the lead's tip.</summary>
    public Dim H { get; init; }

    /// <summary>E2: the heat sink's length along X.</summary>
    public Dim E2 { get; init; }

    /// <summary>E3: from the moulding's left-hand end to the heat sink's right-hand end.</summary>
    public Dim E3 { get; init; }

    /// <summary>D2: the heat sink's width along Y; wider than D, its ears stand out of the long sides.</summary>
    public Dim D2 { get; init; }

    /// <summary>c2: the heat sink's thickness (default 0.4 A).</summary>
    public Dim? HeatSinkThickness { get; init; }

    /// <summary>b: the lead's width.</summary>
    public Dim LeadWidth { get; init; }

    /// <summary>c: the lead's thickness (default 0.5).</summary>
    public Dim? LeadThickness { get; init; }

    /// <summary>A2: the height of the lead's top where it leaves the moulding.</summary>
    public Dim A2 { get; init; }

    /// <summary>L: the lead's foot on the board, from the tip inward.</summary>
    public Dim L { get; init; }

    /// <summary>The moulding's draft, degrees (default 5).</summary>
    public Dim? Draft { get; init; }

    /// <summary>The radius rounding the moulding's top edges (default min(0.3, 0.05 × the smallest of E, D and A)).</summary>
    public Dim? TopRound { get; init; }

    /// <summary>Which end is the cathode, marked by a band across the top (default none).</summary>
    public Do218Band Band { get; init; }

    /// <summary>The band's width along X (default 10 % of E).</summary>
    public Dim? BandWidth { get; init; }

    /// <summary>The gap from the edge of the top's flat at the cathode's end to the band (default min(0.5, 0.05 E)).</summary>
    public Dim? BandOffset { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        double e = ctx.Positive("E", E), d = ctx.Positive("D", D), a = ctx.Positive("A", A), h = ctx.Positive("H", H);
        double a1 = ctx.Use("A1", A1, 0.1, "typical DO-218 stand-off");
        double e2 = ctx.Positive("E2", E2), e3 = ctx.Positive("E3", E3), d2 = ctx.Positive("D2", D2);
        double c2 = ctx.Positive("heat sink thickness", HeatSinkThickness ?? Dim.Assumed(Math.Round(0.4 * a * 100) / 100, "40 % of the height"));
        double b = ctx.Positive("b", LeadWidth), c = ctx.Positive("c", LeadThickness ?? Dim.Assumed(0.5, "typical DO-218 lead"));
        double a2 = ctx.Positive("A2", A2), l = ctx.Positive("L", L);
        double draft = ctx.Use("draft", Draft, 5, "typical mould draft", DimensionUnit.Degree);
        double round = ctx.Use("top round", TopRound, Math.Round(Math.Min(0.3, 0.05 * Math.Min(Math.Min(e, d), a)) * 100) / 100, "proportional to the body");

        double half = e / 2, left = -half;
        double sink0 = left + e3 - e2, sink1 = left + e3;
        double tip = left + h, outer = a2 / 2, inner = outer - c, bend = tip - outer, foot = tip - l;
        if (!(h > e) || !(e2 <= e3) || !(e3 <= e) || !(b <= d))
        {
            throw new ArgumentException($"{Family}: the lead's tip (H {h}) must be beyond the moulding (E {e}), the heat sink (E2 {e2}) no longer than its reach (E3 {e3}) and that within E, and the lead (b {b}) no wider than D ({d}).");
        }

        if (!(a1 >= 0) || !(a1 < c2) || !(c2 < a2 - c) || !(a2 < a))
        {
            throw new ArgumentException($"{Family}: the heights must rise in order: the moulding's underside (A1 {a1}), the heat sink's top ({c2}), the lead's underside where it leaves the moulding (A2 − c {a2 - c}) and its top (A2 {a2}) under the height (A {a}).");
        }

        if (!(inner > 0) || !(l > outer) || !(foot > sink1))
        {
            throw new ArgumentException($"{Family}: the lead must bend in a half round (A2 {a2} more than twice c {c}), its foot (L {l}) must run on past the bend (radius {outer}), and the foot's inner end (H − L {h - l}) must stay clear of the heat sink (E3 {e3}).");
        }

        double offset = 0, width = 0;
        double flat = Shapes.TopHalf(half, a - c2, draft, round);
        if (Band != Do218Band.None)
        {
            width = ctx.Use("band width", BandWidth, Math.Round(0.1 * e * 100) / 100, "10 % of E");
            offset = ctx.Use("band offset", BandOffset, Math.Round(Math.Min(0.5, 0.05 * e) * 100) / 100, "just in from the end");
            if (!(width > 0) || offset < 0 || !(offset + width < flat))
            {
                throw new ArgumentException($"{Family}: a band {width} wide, {offset} in from the end of the top, must stay in that half of the top ({flat:0.###}).");
            }
        }
        else if (BandWidth is not null || BandOffset is not null)
        {
            throw new ArgumentException($"{Family}: a band width or offset is given, but no band.");
        }

        // The moulding, parted at the heat sink's top, with the heat sink set into its underside
        // and a step up at the right-hand end over the lead's foot.
        Solid body = Shapes.Moulded(ctx, Profile.Rect(e, d), a1, a, c2, draft, round, 0);
        Solid sink = Primitives.Box(new Vec3(sink0, -d2 / 2, 0), new Vec3(sink1, d2 / 2, c2), name: "heat sink");
        body = body.Subtract(sink);
        double stepTop = a2 - c - Math.Min(0.2, (a2 - (2 * c)) / 2);
        double step0 = Math.Max(sink1 + 0.1, Math.Min(foot, half - 0.1) - 0.2);
        if (stepTop > c && step0 < half)
        {
            body = body.Subtract(Primitives.Box(new Vec3(step0, -d, -1), new Vec3(half + 1, d, stepTop), name: "step"));
        }

        // The lead: in from the end, out and down round a half round, and back along the board.
        double x0 = Math.Max(half - Math.Min(1.0, e / 4), sink1 + 0.1);
        Profile section = Profile.Begin(new Vec2(x0, a2)).LineTo(new Vec2(bend, a2))
            .ArcThrough(new Vec2(tip, outer), new Vec2(bend, 0)).LineTo(new Vec2(foot, 0)).LineTo(new Vec2(foot, c)).LineTo(new Vec2(bend, c))
            .ArcThrough(new Vec2(bend + inner, outer), new Vec2(bend, a2 - c)).LineTo(new Vec2(x0, a2 - c)).Close();
        Solid lead = Feature.Extrude(section, Workplane.XZ, b, new ExtrudeOptions(Name: "lead")).Translated(new Vec3(0, b / 2, 0));
        body = body.Subtract(lead);

        if (Band != Do218Band.None)
        {
            double fy = Shapes.TopHalf(d / 2, a - c2, draft, round);
            (double bx0, double bx1) = Band == Do218Band.Lead ? (flat - offset - width, flat - offset) : (-flat + offset, -flat + offset + width);
            body = Shapes.Band(ctx, body, a, new Vec2(bx0, -fy), new Vec2(bx1, fy), ctx.Palette.Band, "cathode band");
        }

        (string? leadFunction, string? sinkFunction) = Band switch
        {
            Do218Band.Lead => ("K", "A"),
            Do218Band.HeatSink => ("A", "K"),
            _ => ((string?)null, (string?)null),
        };
        string name = Name ?? "DO-218";
        Part part = new Part(name).Add("body", body, ctx.Palette.Epoxy).Add("pin1", lead, ctx.Palette.Tin).Add("pin2", sink, ctx.Palette.Tin);
        double halfY = Math.Max(Math.Max(d, d2), b) / 2;
        var envelope = new Envelope(new Box3(new Vec3(left, -halfY, 0), new Vec3(tip, halfY, a)));
        return new PackageBuild(part, envelope, [new("1", "pin1", leadFunction), new("2", "pin2", sinkFunction)]);
    }
}
