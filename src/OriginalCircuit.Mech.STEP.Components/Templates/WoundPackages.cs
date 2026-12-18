using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>The safety vent stamped into the top of an aluminium electrolytic's can.</summary>
public enum VentShape
{
    /// <summary>A plain top.</summary>
    None,

    /// <summary>A cross: four arms at right angles.</summary>
    Cross,

    /// <summary>A Y: three arms 120° apart, one pointing along +Y.</summary>
    Y,

    /// <summary>A K: an upright stem on the left, with two arms from its middle to the right.</summary>
    K,
}

/// <summary>
/// Surface-mount aluminium electrolytic capacitors (V-chip): an aluminium can of diameter
/// <see cref="D"/> on a square plastic seat plate <see cref="A"/> wide, with two flat terminals
/// running out under the plate to an overall length <see cref="C"/>. Pin 1 (positive) is on the
/// left, where the plate's corners are chamfered; the can's top is printed dark over the
/// negative half. Names follow the Panasonic drawings, with <see cref="H"/> the overall height.
/// The anti-vibration (vibration-proof) form adds a holder, posts at the plate's corners that
/// clasp the can's foot, and four dummy terminals, one each side of each terminal.
/// </summary>
public sealed record AluminiumElectrolytic : PackageTemplate
{
    /// <inheritdoc/>
    public override string Family => "CAPAE";

    /// <summary>D: the can diameter.</summary>
    public Dim D { get; init; }

    /// <summary>H: the overall height above the seating plane.</summary>
    public Dim H { get; init; }

    /// <summary>A: the seat plate's width across the terminals (Y).</summary>
    public Dim A { get; init; }

    /// <summary>B: the seat plate's length along the terminals (X; default <see cref="A"/>, a square plate).</summary>
    public Dim? B { get; init; }

    /// <summary>C: the overall length over the terminals (X).</summary>
    public Dim C { get; init; }

    /// <summary>W: the terminal width.</summary>
    public Dim W { get; init; }

    /// <summary>P: the gap between the terminals' inner ends.</summary>
    public Dim P { get; init; }

    /// <summary>The terminal thickness.</summary>
    public Dim? TerminalThickness { get; init; }

    /// <summary>The seat plate's height.</summary>
    public Dim? PlateHeight { get; init; }

    /// <summary>The size of the chamfers on the seat plate's positive corners.</summary>
    public Dim? PlateChamfer { get; init; }

    /// <summary>The radius rounding the can's top edge.</summary>
    public Dim? TopRound { get; init; }

    /// <summary>The radius of the sealing groove rolled round the can near its foot (0 for none).</summary>
    public Dim? GrooveRadius { get; init; }

    /// <summary>The vent stamped into the can's top (default a cross for ϕD of 8 and more, else none).</summary>
    public VentShape? Vent { get; init; }

    /// <summary>The width of the vent's scored arms (default 0.03ϕD, 0.1 to 0.4).</summary>
    public Dim? VentWidth { get; init; }

    /// <summary>
    /// The distance of the top's polarity mark's chord from the can's axis (default 0.1 × the
    /// can's radius): the mark is the segment of the top beyond it, on the negative side.
    /// </summary>
    public Dim? TopMarkInset { get; init; }

    /// <summary>
    /// The anti-vibration (vibration-proof) form: a holder whose corner posts clasp the can's
    /// foot, and dummy terminals beside the two terminals, soldered but not connected.
    /// </summary>
    public bool AntiVibration { get; init; }

    /// <summary>Anti-vibration: the height of the holder's corner posts above the seating plane (default 0.4H).</summary>
    public Dim? HolderHeight { get; init; }

    /// <summary>
    /// Anti-vibration: a radius rounding the outer edges of the holder posts' tops (default none:
    /// square edges). The posts' vertical outer corners are rounded at three times it, so the top's
    /// round runs on round them.
    /// </summary>
    public Dim? HolderRound { get; init; }

    /// <summary>Anti-vibration: each dummy terminal's width across the terminals (Y; Panasonic T; default 0.13A).</summary>
    public Dim? DummyWidth { get; init; }

    /// <summary>Anti-vibration: each dummy terminal's length along the terminals (X; Panasonic R; default 0.07B, at least 0.5).</summary>
    public Dim? DummyLength { get; init; }

    /// <summary>
    /// Anti-vibration: J, the span across a terminal's pair of dummies, outer edge to outer edge
    /// (Y; KEMET J; default W + 0.3 + twice <see cref="DummyWidth"/>). Given without
    /// <see cref="DummyWidth"/>, the dummies fill it 0.15 clear of the terminal.
    /// </summary>
    public Dim? DummySpan { get; init; }

    /// <summary>
    /// Anti-vibration: S, the distance between the inner ends of the dummies at the two ends
    /// (X; Panasonic S; default 0.8B less twice <see cref="DummyLength"/>).
    /// </summary>
    public Dim? DummyGap { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        double d = ctx.Positive("D", D), h = ctx.Positive("H", H), a = ctx.Positive("A", A), c = ctx.Positive("C", C);
        double b = B is Dim givenB ? ctx.Positive("B", givenB) : a;
        double w = ctx.Positive("W", W), p = ctx.Positive("P", P);
        double t = ctx.Use("terminal thickness", TerminalThickness, 0.15, "typical terminal strip");
        double plate = ctx.Use("plate height", PlateHeight, Math.Min(1.0, 0.12 * h), "12 % of the height, at most 1.0");
        double chamfer = ctx.Use("plate chamfer", PlateChamfer, 0.12 * a, "12 % of the plate");
        double r = d / 2, round = ctx.Use("top round", TopRound, Math.Min(0.4, 0.06 * d), "rolled can edge");
        double groove = ctx.Use("groove radius", GrooveRadius, Math.Min(0.25, 0.04 * d), "sealing groove");
        if (!(p / 2 < b / 2) || !(c / 2 > p / 2) || !(h > plate + (2 * round) + (4 * groove)) || !(w < a - (2 * chamfer)))
        {
            throw new ArgumentException("CAPAE: the terminals, plate and can do not fit together (check P < B < C, W and the height).");
        }

        string name = Name ?? string.Create(CultureInfo.InvariantCulture, $"CAPAE{Math.Round(a * 100):0}X{Math.Round(h * 100):0}{(AntiVibration ? "V" : "")}");

        // The seat plate, its positive (left) corners chamfered, with the terminals flush in its underside.
        double sx = b / 2, sy = a / 2;
        Profile outline = Profile.Polygon([new(-sx + chamfer, -sy), new(sx, -sy), new(sx, sy), new(-sx + chamfer, sy), new(-sx, sy - chamfer), new(-sx, -sy + chamfer)]);
        Solid seat = Feature.Extrude(outline, Workplane.XY, plate, new ExtrudeOptions(Name: "seat plate"));
        Solid terminal = Shapes.FlatLead(p / 2, c / 2, t, w, "terminal");
        Solid pin1 = Shapes.Place(terminal, PackageSide.Left, 0), pin2 = terminal;
        seat = seat.Subtract(pin1).Subtract(pin2);
        var terminals = new List<TerminalSpec> { new("1", "pin1", "+"), new("2", "pin2", "-") };
        var dummies = new List<(string Name, Solid Solid)>();
        if (!AntiVibration && HolderRound is not null)
        {
            throw new ArgumentException("CAPAE: a holder round needs the anti-vibration holder.");
        }

        if (AntiVibration)
        {
            // The holder: the plate's outline carried up to the posts' tops, less the can and a
            // slot across each middle, leaves four posts in the corners hugging the can's foot.
            double holder = ctx.Use("holder height", HolderHeight, 0.4 * h, "corner posts to 40 % of the height");
            double slot = 0.3 * Math.Min(a, b), r0 = d / 2;
            double thinnest = Math.Min(sx, sy) - Math.Sqrt(Math.Max(0, (r0 * r0) - (slot * slot / 4)));
            if (!(holder > plate) || !(holder < h - (2 * round)) || !(thinnest > 0.05))
            {
                throw new ArgumentException($"CAPAE: the holder's posts ({holder:0.###} high) must rise above the plate ({plate:0.###}), stop below the can's top, and have room beside the can.");
            }

            Solid ring = Feature.Extrude(outline, Workplane.XY.Offset(plate), holder - plate, new ExtrudeOptions(Name: "holder"))
                .Subtract(Feature.Extrude(Profile.Circle(r0), Workplane.XY.Offset(plate - 0.1), holder - plate + 0.2, new ExtrudeOptions(Name: "can")));
            Solid slots = Primitives.Box(new Vec3(-sx - 1, -slot / 2, plate - 0.1), new Vec3(sx + 1, slot / 2, holder + 0.1), "slot")
                .Union(Primitives.Box(new Vec3(-slot / 2, -sy - 1, plate - 0.1), new Vec3(slot / 2, sy + 1, holder + 0.1), "slot"));
            // Rounds on each post: its vertical outer corners first, at three times the radius, then
            // its top's outer edges, running on round the corner rounds. Round a corner of radius R,
            // the top's round sweeps a torus whose centre circle is R − r from the corner's axis; it
            // must stay more than r out (R > 2r), or the torus closes on itself.
            double holderRound = HolderRound is null ? 0 : ctx.Use("holder round", HolderRound, 0, "square edges");
            double cornerRound = 3 * holderRound, side = Math.Min(sx, sy) - (slot / 2) - chamfer;
            if (holderRound < 0 || !(holderRound < Math.Min(thinnest, holder - plate)) || (holderRound > 0 && !(cornerRound < Math.Min(chamfer, side))))
            {
                throw new ArgumentException($"CAPAE: the holder round ({holderRound}) must be under the posts' thinnest wall ({thinnest:0.###}) and their height above the plate ({holder - plate:0.###}), and three times it under the plate's chamfer ({chamfer:0.###}) and the posts' outer sides ({side:0.###}).");
            }

            FaceQuery outer = Faces.Of("holder").Role(FaceRole.Side);
            foreach (Solid post in Booleans.Subtract(ring, slots))
            {
                Solid shaped = post;
                if (holderRound > 0)
                {
                    shaped = Shapes.Round(ctx, shaped, Edges.Between(outer, outer), cornerRound, "holder corner round");
                    shaped = Shapes.Round(ctx, shaped, Edges.Between(Faces.Of("holder").Role(FaceRole.EndCap),
                        Faces.All.Where(f => (f.Lineage?.Feature == "holder" && f.Lineage.Role == FaceRole.Side) || f.Lineage?.Feature == "holder corner round", "outer sides")), holderRound, "holder round");
                }

                seat = seat.Union(shaped);
            }

            // The dummy terminals: one each side of each terminal, flush in the plate's underside.
            // Given the span alone, the dummies fill it 0.15 clear of the terminal.
            double dw, span;
            if (DummySpan is Dim givenSpan && DummyWidth is null)
            {
                span = ctx.Use("dummy span", givenSpan);
                dw = ctx.Derive("dummy width", (span - w - 0.3) / 2, "filling the span 0.15 clear of the terminal");
            }
            else
            {
                dw = ctx.Use("dummy width", DummyWidth, 0.13 * a, "13 % of the plate");
                span = ctx.Use("dummy span", DummySpan, w + 0.3 + (2 * dw), "0.15 clear of the terminal");
            }

            double dl = ctx.Use("dummy length", DummyLength, Math.Max(0.5, 0.07 * b), "7 % of the plate, at least 0.5");
            double inner = ctx.Use("dummy gap", DummyGap, (0.8 * b) - (2 * dl), "ending a tenth of the plate in from its ends");
            // The dummies may reach the plate's edges, but not into the chamfers on its positive corners.
            double reach = (inner / 2) + dl, edge = 1e-9;
            if (!(dw > 0) || !(dl > 0) || !(span / 2 - dw > w / 2) || !(span / 2 <= sy + edge) || !(inner / 2 >= 0) || !(reach <= sx + edge)
                || !((sx - reach) + (sy - (span / 2)) >= chamfer - edge))
            {
                throw new ArgumentException($"CAPAE: the dummy terminals ({dw:0.###} × {dl:0.###}, {span:0.###} across, {inner:0.###} apart) must clear the terminals and lie on the plate.");
            }

            int k = 0;
            foreach (double xs in (ReadOnlySpan<double>)[-1, 1])
            {
                foreach (double ys in (ReadOnlySpan<double>)[-1, 1])
                {
                    k++;
                    double xa = xs * inner / 2, xb = xs * Math.Min(reach, sx), ya = ys * ((span / 2) - dw), yb = ys * Math.Min(span / 2, sy);
                    Solid dummy = Primitives.Box(new Vec3(Math.Min(xa, xb), Math.Min(ya, yb), 0), new Vec3(Math.Max(xa, xb), Math.Max(ya, yb), t), "dummy terminal");
                    seat = seat.Subtract(dummy);
                    string body = $"dummy{k}";
                    dummies.Add((body, dummy));
                    terminals.Add(new TerminalSpec($"D{k}", body, "dummy"));
                }
            }
        }

        // The can: revolved from its meridian, with a rounded foot, the sealing groove and the rolled top.
        double foot = Math.Min(0.2, round), zg = plate + Math.Max(0.15 * (h - plate), (2 * groove) + foot + 0.05), top = h;
        ProfileBuilder m = Profile.Begin(new Vec2(0, plate)).LineTo(new Vec2(r - foot, plate))
            .ArcTo(new Vec2(r, plate + foot), new Vec2(r - foot, plate + foot));
        if (groove > 0)
        {
            m = m.LineTo(new Vec2(r, zg - groove)).ArcTo(new Vec2(r, zg + groove), new Vec2(r, zg), clockwise: true, name: "groove");
        }

        Profile meridian = m.LineTo(new Vec2(r, top - round)).ArcTo(new Vec2(r - round, top), new Vec2(r - round, top - round), name: "rim")
            .LineTo(new Vec2(0, top), "top").Close("axis");
        Solid can = Feature.Revolve(meridian, Workplane.XZ, Vec2.Zero, Vec2.UnitY, name: "can");

        // The negative half of the top printed dark: a segment of the top disc on the right.
        double rt = r - round - 0.05;
        double x0 = TopMarkInset is Dim inset ? ctx.Use("top mark inset", inset) : 0.1 * r;
        if (TopMarkInset is not null && (x0 < 0 || !(x0 < rt)))
        {
            throw new ArgumentException($"CAPAE: the top mark's chord ({x0} from the axis) must lie on the top's flat (radius {rt:0.###}).");
        }

        if (rt > x0)
        {
            Profile mark = Shapes.TopSegment(rt, x0, 0);
            can = ctx.Cosmetic("polarity mark", can, x => x.Imprint(mark, Workplane.XY.Offset(top), "polarity mark")
                .Paint(Faces.Of("polarity mark").Role(FaceRole.Imprint), ctx.Palette.PolarityMark ?? ctx.Palette.CanMarking));
        }

        // The vent: scored arms within the flat of the top, printed dark like the marking. Within
        // the polarity mark the print does not fill the score, so there it shows bare metal.
        VentShape vent = Vent ?? (d >= 8 - 1e-9 ? VentShape.Cross : VentShape.None);
        if (vent != VentShape.None)
        {
            double vw = ctx.Use("vent width", VentWidth, Math.Clamp(0.03 * d, 0.1, 0.4), "pressed score"), arm = 0.7 * (r - round);
            if (!(vw > 0) || !(vw < arm / 2))
            {
                throw new ArgumentException($"CAPAE: a vent {vw} wide does not fit on the top (ϕ{2 * (r - round):0.###} flat).");
            }

            Profile score = Shapes.VentOutline(vent, arm, vw);
            bool InMark(Face f) => rt > x0 && Shapes.InTopSegment(f, x0, 0);
            can = ctx.Cosmetic("vent", can, x => x.Imprint(score, Workplane.XY.Offset(top), "vent")
                .Paint(Faces.Of("vent").Role(FaceRole.Imprint).Where(f => !InMark(f), "outside the mark"), ctx.Palette.CanMarking)
                .Paint(Faces.Of("vent").Role(FaceRole.Imprint).Where(InMark, "within the mark"), ctx.Palette.Aluminium));
        }

        Part part = new Part(name).Add("can", can, ctx.Palette.Aluminium).Add("seat plate", seat, ctx.Palette.SeatPlate)
            .Add("pin1", pin1, ctx.Palette.Tin).Add("pin2", pin2, ctx.Palette.Tin);
        foreach ((string body, Solid dummy) in dummies)
        {
            part = part.Add(body, dummy, ctx.Palette.Tin);
        }

        double halfX = Math.Max(c, Math.Max(b, d)) / 2, halfY = Math.Max(a, d) / 2;
        return new PackageBuild(part, new Envelope(new Box3(new Vec3(-halfX, -halfY, 0), new Vec3(halfX, halfY, h))), terminals);
    }

    /// <summary>
    /// A standard can size, diameter × height: 4 × 5.4, 5 × 5.4, 6.3 × 5.4, 6.3 × 7.7, 8 × 6.2,
    /// 8 × 10.2, 10 × 10.2 (typical Panasonic seat plates and terminals).
    /// </summary>
    public static AluminiumElectrolytic Can(double diameter, double height)
    {
        (double a, double c, double w, double p) = (diameter, height) switch
        {
            (4, 5.4) => (4.3, 5.1, 0.65, 1.0),
            (5, 5.4) => (5.3, 6.1, 0.65, 1.5),
            (6.3, 5.4) or (6.3, 7.7) => (6.6, 7.4, 0.65, 1.8),
            (8, 6.2) => (8.3, 9.0, 0.90, 2.2),
            (8, 10.2) => (8.3, 9.0, 0.90, 3.1),
            (10, 10.2) => (10.3, 11.0, 0.90, 4.6),
            _ => throw new ArgumentOutOfRangeException(nameof(diameter), $"{diameter} x {height}", "Not a standard V-chip can size."),
        };
        return new AluminiumElectrolytic
        {
            D = Dim.Range(diameter - 0.5, diameter + 0.5, diameter), H = Dim.Range(height - 0.3, height + 0.3, height),
            A = Dim.Range(a - 0.2, a + 0.2, a), C = Dim.Range(c - 0.2, c + 0.2, c), W = Dim.Range(w - 0.15, w + 0.15, w), P = p,
        };
    }
}

/// <summary>Which of a semi-shielded drum's flanges carry corner notches.</summary>
public enum CornerNotchFlanges
{
    /// <summary>Both flanges.</summary>
    Both,

    /// <summary>The bottom flange only.</summary>
    Bottom,

    /// <summary>The top flange only.</summary>
    Top,
}

/// <summary>How a wire-wound power inductor is built.</summary>
public enum InductorStyle
{
    /// <summary>A shielded inductor: a ferrite block (corners chamfered) with L-shaped terminals at its ends.</summary>
    Shielded,

    /// <summary>An unshielded drum core: a square base plate, the copper winding, and a round top flange.</summary>
    Unshielded,

    /// <summary>
    /// A semi-shielded drum core (Bourns SRN and its like): two ferrite flanges, L × W with their
    /// corners rounded off, the waist between them filled with magnetic resin, and flat terminals
    /// on the underside only.
    /// </summary>
    SemiShielded,
}

/// <summary>
/// SMD wire-wound power inductors, L × W × H, with a terminal under each end (pin 1 on the
/// left): shielded (a ferrite block whose terminals run up its end faces), unshielded (a drum
/// core: square base plate, exposed copper winding, round top flange) or semi-shielded (a drum
/// core whose waist is filled with magnetic resin, flat terminals underneath).
/// </summary>
public sealed record WireWoundInductor : PackageTemplate
{
    /// <summary>Shielded, unshielded or semi-shielded.</summary>
    public InductorStyle Style { get; init; } = InductorStyle.Shielded;

    /// <inheritdoc/>
    public override string Family => "INDM";

    /// <summary>L: the length over the terminals (X).</summary>
    public Dim L { get; init; }

    /// <summary>W: the width (Y).</summary>
    public Dim W { get; init; }

    /// <summary>H: the height.</summary>
    public Dim H { get; init; }

    /// <summary>The terminal width (Y).</summary>
    public Dim TerminalWidth { get; init; }

    /// <summary>The terminal's contact length under the body, from the end.</summary>
    public Dim TerminalLength { get; init; }

    /// <summary>The terminal thickness.</summary>
    public Dim? TerminalThickness { get; init; }

    /// <summary>How far a shielded inductor's terminals run up its end faces.</summary>
    public Dim? TerminalHeight { get; init; }

    /// <summary>The chamfer on the body's (or base plate's) vertical corners.</summary>
    public Dim? CornerChamfer { get; init; }

    /// <summary>An unshielded inductor's base plate height, or a semi-shielded one's bottom flange height.</summary>
    public Dim? BaseHeight { get; init; }

    /// <summary>A semi-shielded inductor's top flange height (default 0.22 H).</summary>
    public Dim? TopFlangeHeight { get; init; }

    /// <summary>
    /// A semi-shielded inductor: the radius of the circle about the centre that rounds off the
    /// flanges' corners (between half the longer side and half the diagonal; default 0.8 of half
    /// the diagonal, at least 1.05 × half the longer side).
    /// </summary>
    public Dim? FlangeRadius { get; init; }

    /// <summary>A semi-shielded inductor: how far the resin-filled waist is inset from the flanges' edges (default 0.06 × the smaller side).</summary>
    public Dim? WaistInset { get; init; }

    /// <summary>A semi-shielded inductor: the width of the slot in the middle of each terminal side, through both flanges, where the wire leaves (default none).</summary>
    public Dim? WireNotchWidth { get; init; }

    /// <summary>A semi-shielded inductor: the slot's depth in from the side (with <see cref="WireNotchWidth"/>; default min(0.3, 0.4 × half its width)).</summary>
    public Dim? WireNotchDepth { get; init; }

    /// <summary>
    /// A semi-shielded inductor: the width along X of the square notch cut into each flange
    /// corner, in from the corner of the flange's rectangle, where the wire leaves (default none).
    /// </summary>
    public Dim? CornerNotchWidth { get; init; }

    /// <summary>A semi-shielded inductor: the corner notch's depth along Y, in from the corner (default <see cref="CornerNotchWidth"/>).</summary>
    public Dim? CornerNotchDepth { get; init; }

    /// <summary>A semi-shielded inductor: which flanges carry the corner notches (default both).</summary>
    public CornerNotchFlanges CornerNotchFlanges { get; init; }

    /// <summary>A semi-shielded inductor: the top flange's length along X (default <see cref="L"/>; at most L).</summary>
    public Dim? TopFlangeLength { get; init; }

    /// <summary>A semi-shielded inductor: the top flange's width along Y (default <see cref="W"/>; at most W).</summary>
    public Dim? TopFlangeWidth { get; init; }

    /// <summary>
    /// A semi-shielded inductor: the radius of the circle rounding the top flange's corners
    /// (default <see cref="FlangeRadius"/> scaled by the ratio of the flanges' diagonals).
    /// </summary>
    public Dim? TopFlangeRadius { get; init; }

    /// <summary>An unshielded inductor's top flange diameter.</summary>
    public Dim? FlangeDiameter { get; init; }

    /// <summary>An unshielded inductor's winding diameter.</summary>
    public Dim? WindingDiameter { get; init; }

    /// <summary>The radius rounding the top edges.</summary>
    public Dim? TopRound { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        double l = ctx.Positive("L", L), w = ctx.Positive("W", W), h = ctx.Positive("H", H);
        double b = ctx.Positive("terminal width", TerminalWidth), tl = ctx.Positive("terminal length", TerminalLength);
        double t = ctx.Use("terminal thickness", TerminalThickness, 0.10, "typical terminal strip");
        string name = Name ?? string.Create(CultureInfo.InvariantCulture, $"INDM{Math.Round(l * 100):0}X{Math.Round(w * 100):0}X{Math.Round(h * 100):0}");
        if (Style == InductorStyle.SemiShielded)
        {
            return SemiShielded(ctx, name, l, w, h, b, tl, t);
        }

        double k = ctx.Use("corner chamfer", CornerChamfer, 0.1 * Math.Min(l, w), "10 % of the smaller side");
        if (!(b < w - (2 * k)) || !(tl < l / 2))
        {
            throw new ArgumentException("INDM: the terminals must fit within the body's flat end faces and less than half its length.");
        }

        Profile outline = Profile.ChamferedRect(l, w, k);
        double rise = Style == InductorStyle.Shielded ? ctx.Use("terminal height", TerminalHeight, 0.35 * h, "a third of the way up the ends") : 0;
        double base_ = Style == InductorStyle.Unshielded ? ctx.Use("base height", BaseHeight, 0.2 * h, "a fifth of the height") : h;

        // The right terminal: a pad under the end, and (shielded) a strip up the end face.
        double x = l / 2;
        List<Vec2> section = rise > t
            ? [new(x - tl, 0), new(x, 0), new(x, rise), new(x - t, rise), new(x - t, t), new(x - tl, t)]
            : [new(x - tl, 0), new(x, 0), new(x, t), new(x - tl, t)];
        Solid pin2 = Feature.Extrude(Profile.Polygon(section), Workplane.XZ, b, new ExtrudeOptions(Name: "terminal")).Translated(new Vec3(0, b / 2, 0));
        Solid pin1 = Shapes.Place(pin2, PackageSide.Left, 0);

        Solid core = Feature.Extrude(outline, Workplane.XY, Math.Min(base_, h), new ExtrudeOptions(Name: "core"));
        core = core.Subtract(pin1).Subtract(pin2);
        double round = ctx.Use("top round", TopRound, Math.Min(0.2, 0.04 * Math.Min(Math.Min(l, w), h)), "proportional to the body");
        Part part = new Part(name);
        if (Style == InductorStyle.Shielded)
        {
            core = Shapes.Round(ctx, core, Edges.Of(Faces.Of("core").Role(FaceRole.EndCap)), round, "top round");
            part = part.Add("body", core, ctx.Palette.Ferrite);
        }
        else
        {
            double flange = ctx.Use("flange diameter", FlangeDiameter, 0.95 * Math.Min(l, w), "just inside the base plate");
            double winding = ctx.Use("winding diameter", WindingDiameter, 0.82 * flange, "most of the flange");
            double cap = 0.2 * h;
            if (!(base_ + cap < h) || !(winding < flange))
            {
                throw new ArgumentException("INDM: the base plate, winding and flange do not fit the height or each other.");
            }

            Solid Disc(double diameter, double z0, double z1, string feature) =>
                Feature.Extrude(Profile.Circle(diameter / 2), Workplane.XY.Offset(z0), z1 - z0, new ExtrudeOptions(Name: feature));
            Solid top = Disc(flange, h - cap, h, "flange");
            top = Shapes.Round(ctx, top, Edges.Of(Faces.Of("flange").Role(FaceRole.EndCap)), round, "top round");
            part = part.Add("base", core, ctx.Palette.Ferrite).Add("winding", Disc(winding, base_, h - cap, "winding"), ctx.Palette.Copper)
                .Add("flange", top, ctx.Palette.Ferrite);
        }

        part = part.Add("pin1", pin1, ctx.Palette.Tin).Add("pin2", pin2, ctx.Palette.Tin);
        return new PackageBuild(part, Envelope.Centred(l, w, h), [new("1", "pin1"), new("2", "pin2")]);
    }

    /// <summary>
    /// A semi-shielded drum: two ferrite flanges, their corners rounded off by a circle about the
    /// centre and (optionally) slotted where the wire leaves, joined by a hidden core; the waist
    /// between them filled with resin, inset from their edges; and a flat terminal under each end,
    /// <paramref name="tl"/> in from it and <paramref name="b"/> wide, set flush into the bottom flange.
    /// </summary>
    private PackageBuild SemiShielded(BuildContext ctx, string name, double l, double w, double h, double b, double tl, double t)
    {
        double hx = l / 2, hy = w / 2, diagonal = Math.Sqrt((hx * hx) + (hy * hy));
        double bottom = ctx.Use("base height", BaseHeight, 0.30 * h, "the bottom flange 30 % of the height");
        double topH = ctx.Use("top flange height", TopFlangeHeight, 0.22 * h, "the top flange 22 % of the height");
        double radius = ctx.Use("flange radius", FlangeRadius, Math.Max(0.8 * diagonal, 1.05 * Math.Max(hx, hy)), "corners well rounded");
        double inset = ctx.Use("waist inset", WaistInset, 0.06 * Math.Min(l, w), "the resin just inside the flanges");
        double round = ctx.Use("top round", TopRound, Math.Min(0.2, 0.04 * Math.Min(Math.Min(l, w), h)), "proportional to the body");
        if (!(bottom > t) || !(topH > 0) || !(bottom + topH < h) || !(radius > Math.Max(hx, hy)) || !(radius < diagonal))
        {
            throw new ArgumentException($"INDM: the flanges ({bottom} and {topH}) must leave a waist in the height ({h}), the bottom one thicker than the terminals ({t}), and the corner radius ({radius}) must lie between half the longer side ({Math.Max(hx, hy)}) and half the diagonal ({diagonal:0.###}).");
        }

        if (!(inset >= 0) || !(inset < Math.Min(hx, hy) / 2) || !(b <= w) || !(tl < hx) || round < 0 || !(round < topH))
        {
            throw new ArgumentException($"INDM: the waist inset ({inset}) must be under a quarter of the smaller side, the terminals ({b} × {tl}) no wider than the body and shorter than half of it, and the top round ({round}) under the top flange.");
        }

        // The flanges: each a rectangle with its corners cut by a circle, notched where the wire
        // leaves. The top one may be smaller than the bottom.
        double thx = ctx.Use("top flange length", TopFlangeLength, l, "the same as L") / 2, thy = ctx.Use("top flange width", TopFlangeWidth, w, "the same as W") / 2;
        double topDiagonal = Math.Sqrt((thx * thx) + (thy * thy));
        double topRadius = ctx.Use("top flange radius", TopFlangeRadius, radius * topDiagonal / diagonal, "the bottom flange's, scaled");
        if (!(thx > 0) || !(thy > 0) || thx > hx + 1e-9 || thy > hy + 1e-9)
        {
            throw new ArgumentException($"INDM: the top flange ({2 * thx} × {2 * thy}) must be no larger than the bottom one ({l} × {w}).");
        }

        if (!(topRadius > Math.Max(thx, thy)) || !(topRadius < topDiagonal))
        {
            throw new ArgumentException($"INDM: the top flange's corner radius ({topRadius:0.###}) must lie between half its longer side ({Math.Max(thx, thy)}) and half its diagonal ({topDiagonal:0.###}).");
        }

        if (!(inset < Math.Min(thx, thy) / 2))
        {
            throw new ArgumentException($"INDM: the waist inset ({inset}) must be under a quarter of the top flange's smaller side ({2 * Math.Min(thx, thy)}).");
        }

        static double Leg(double r, double a) => Math.Sqrt((r * r) - (a * a));
        Profile Rounded(double ax, double ay, double r) => Profile.Begin(new Vec2(ax, -Leg(r, ax)))
            .LineTo(new Vec2(ax, Leg(r, ax))).ArcTo(new Vec2(Leg(r, ay), ay), Vec2.Zero)
            .LineTo(new Vec2(-Leg(r, ay), ay)).ArcTo(new Vec2(-ax, Leg(r, ax)), Vec2.Zero)
            .LineTo(new Vec2(-ax, -Leg(r, ax))).ArcTo(new Vec2(-Leg(r, ay), -ay), Vec2.Zero)
            .LineTo(new Vec2(Leg(r, ay), -ay)).ArcTo(new Vec2(ax, -Leg(r, ax)), Vec2.Zero).Close();

        // The waist follows the smaller (top) flange in by the inset, unless that leaves its corners square.
        double wx = thx - inset, wy = thy - inset, wr = topRadius - inset;
        Profile flange = Rounded(hx, hy, radius), topFlange = Rounded(thx, thy, topRadius);
        Profile waist = wr * wr < (wx * wx) + (wy * wy) ? Rounded(wx, wy, wr) : Profile.Rect(2 * wx, 2 * wy);
        const double Over = 0.1;
        if (WireNotchWidth is Dim notchWidth)
        {
            // A slot square into the middle of each terminal side, half the width each way of the centre line.
            double half = ctx.Positive("wire notch width", notchWidth) / 2;
            double depth = WireNotchDepth is Dim nd ? ctx.Positive("wire notch depth", nd) : ctx.Use("wire notch depth", null, Math.Min(0.3, 0.4 * half), "a shallow notch");
            if (!(half < Leg(radius, hx)) || !(half < Leg(topRadius, thx)) || !(depth < tl) || !(depth < thx / 2))
            {
                throw new ArgumentException($"INDM: the wire notch ({2 * half} wide, {depth} deep) must lie within the flat of each flange's terminal side ({2 * Leg(topRadius, thx):0.###} on top) and be shallower than the terminals ({tl}).");
            }

            Profile[] Slots(double ax) =>
                [Profile.Rect(depth + Over, 2 * half, new Vec2(ax - ((depth - Over) / 2), 0)), Profile.Rect(depth + Over, 2 * half, new Vec2(-(ax - ((depth - Over) / 2)), 0))];
            flange = Slots(hx).Aggregate(flange, (x, cut) => x.Subtract(cut));
            topFlange = Slots(thx).Aggregate(topFlange, (x, cut) => x.Subtract(cut));
            if (depth > inset)
            {
                waist = Slots(thx).Aggregate(waist, (x, cut) => x.Subtract(cut));
            }
        }
        else if (WireNotchDepth is not null)
        {
            throw new ArgumentException("INDM: give the wire notch's width with its depth.");
        }

        if (CornerNotchWidth is Dim cornerWidth)
        {
            // A rectangle in from each corner of the flange's rectangle, cut from its rounded outline.
            double nw = ctx.Positive("corner notch width", cornerWidth);
            double nd = CornerNotchDepth is Dim cd ? ctx.Positive("corner notch depth", cd) : ctx.Use("corner notch depth", null, nw, "the same as the width");
            Profile[] Corners(double ax, double ay) =>
                [.. new[] { (1, 1), (-1, 1), (-1, -1), (1, -1) }.Select(q => Profile.Rect(nw + Over, nd + Over, new Vec2(q.Item1 * (ax - ((nw - Over) / 2)), q.Item2 * (ay - ((nd - Over) / 2)))))];
            Profile Notched(Profile outline, string which, double ax, double ay, double r)
            {
                if (!(nw < ax) || !(nd < ay))
                {
                    throw new ArgumentException($"INDM: a corner notch {nw} × {nd} must stay short of the middle of the {which} flange's sides ({2 * ax} × {2 * ay}).");
                }

                if (((ax - nw) * (ax - nw)) + ((ay - nd) * (ay - nd)) >= r * r)
                {
                    throw new ArgumentException($"INDM: a corner notch {nw} × {nd} lies wholly in the corner the {which} flange's rounding ({r:0.###}) already takes off.");
                }

                return Corners(ax, ay).Aggregate(outline, (x, cut) => x.Subtract(cut));
            }

            bool onBottom = CornerNotchFlanges != CornerNotchFlanges.Top, onTop = CornerNotchFlanges != CornerNotchFlanges.Bottom;
            if (onBottom && hy - nd < b / 2)
            {
                throw new ArgumentException($"INDM: a corner notch {nd} deep reaches the terminals ({b} wide) on the bottom flange.");
            }

            var cuts = new List<Profile>();
            if (onBottom)
            {
                flange = Notched(flange, "bottom", hx, hy, radius);
                cuts.AddRange(Corners(hx, hy));
            }

            if (onTop)
            {
                topFlange = Notched(topFlange, "top", thx, thy, topRadius);
                cuts.AddRange(Corners(thx, thy));
            }

            // The waist follows the cut where a notch reaches into it.
            foreach (Profile cut in cuts)
            {
                if (Profile.Boolean(waist, cut, ProfileBooleanOp.Intersect).Count > 0)
                {
                    waist = waist.Subtract(cut);
                }
            }
        }
        else if (CornerNotchDepth is not null)
        {
            throw new ArgumentException("INDM: give the corner notch's width with its depth.");
        }

        double waistH = h - topH - bottom;
        Solid lower = Feature.Extrude(flange, Workplane.XY, bottom, new ExtrudeOptions(Name: "bottom flange"));
        Solid upper = Feature.Extrude(topFlange, Workplane.XY.Offset(h - topH), topH, new ExtrudeOptions(Name: "top flange"));
        upper = Shapes.Round(ctx, upper, Edges.Of(Faces.Of("top flange").Role(FaceRole.EndCap)), round, "top round");

        // The terminals: the flange's underside from each end in by tl, b wide, set flush into it.
        // They are cut from the plain bottom flange before it is joined to the rest, which keeps
        // the cuts cheap.
        Profile right = Profile.Rect(tl, b, new Vec2(hx - (tl / 2), 0)).Intersect(flange);
        Solid pin2 = Feature.Extrude(right, Workplane.XY, t, new ExtrudeOptions(Name: "terminal"));
        Solid pin1 = Shapes.Place(pin2, PackageSide.Left, 0);
        lower = lower.Subtract(pin1).Subtract(pin2);

        // The drum's core joins the flanges inside the resin, so the ferrite is one piece.
        double coreR = 0.5 * (Math.Min(thx, thy) - inset);
        Profile coreCircle = Profile.Circle(coreR);
        Solid core = lower.Union(Feature.Extrude(coreCircle, Workplane.XY.Offset(bottom), waistH, new ExtrudeOptions(Name: "core"))).Union(upper);

        Solid resin = Feature.Extrude(waist.Subtract(coreCircle), Workplane.XY.Offset(bottom), waistH, new ExtrudeOptions(Name: "resin"));

        Part part = new Part(name).Add("core", core, ctx.Palette.Ferrite).Add("resin", resin, ctx.Palette.Epoxy)
            .Add("pin1", pin1, ctx.Palette.Tin).Add("pin2", pin2, ctx.Palette.Tin);
        return new PackageBuild(part, Envelope.Centred(l, w, h), [new("1", "pin1"), new("2", "pin2")]);
    }

    /// <summary>
    /// A semi-shielded drum-core inductor <paramref name="size"/> square and <paramref name="height"/>
    /// tall (Bourns SRN6045: 6.0 × 4.5), terminals 0.4 × the size wide and 0.25 × it long.
    /// </summary>
    public static WireWoundInductor SemiShieldedDrum(double size, double height) => new()
    {
        Style = InductorStyle.SemiShielded,
        L = Dim.Range(size - 0.2, size + 0.2, size), W = Dim.Range(size - 0.2, size + 0.2, size), H = Dim.Range(height - 0.3, height, height - 0.1),
        TerminalWidth = Dim.Assumed(Math.Round(0.4 * size, 2), "proportional to the body"), TerminalLength = Dim.Assumed(Math.Round(0.25 * size, 2), "proportional to the body"),
    };

    /// <summary>A shielded inductor <paramref name="size"/> square and <paramref name="height"/> tall, with proportional terminals.</summary>
    public static WireWoundInductor Shielded(double size, double height) => new()
    {
        Style = InductorStyle.Shielded,
        L = Dim.Range(size - 0.2, size + 0.2, size), W = Dim.Range(size - 0.2, size + 0.2, size), H = Dim.Range(height - 0.2, height, height - 0.1),
        TerminalWidth = Dim.Assumed(Math.Round(0.4 * size, 2), "proportional to the body"), TerminalLength = Dim.Assumed(Math.Round(0.22 * size, 2), "proportional to the body"),
    };

    /// <summary>An unshielded drum-core inductor <paramref name="length"/> × <paramref name="width"/> and <paramref name="height"/> tall (CD54: 5.8 × 5.2 × 4.5).</summary>
    public static WireWoundInductor Unshielded(double length, double width, double height) => new()
    {
        Style = InductorStyle.Unshielded,
        L = Dim.Range(length - 0.3, length + 0.3, length), W = Dim.Range(width - 0.3, width + 0.3, width), H = Dim.Range(height - 0.3, height, height - 0.15),
        TerminalWidth = Dim.Assumed(Math.Round(0.4 * width, 2), "proportional to the body"), TerminalLength = Dim.Assumed(Math.Round(0.25 * length, 2), "proportional to the body"),
    };
}
