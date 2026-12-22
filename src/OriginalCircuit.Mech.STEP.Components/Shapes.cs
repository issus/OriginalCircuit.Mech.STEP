using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>A side of a package in IPC-7351 zero orientation (pin 1 at the top of the left side).</summary>
public enum PackageSide
{
    /// <summary>−X; pins counted downwards (−Y).</summary>
    Left,

    /// <summary>−Y; pins counted rightwards (+X).</summary>
    Bottom,

    /// <summary>+X; pins counted upwards (+Y).</summary>
    Right,

    /// <summary>+Y; pins counted leftwards (−X).</summary>
    Top,
}

/// <summary>A corner of a package's top view, in IPC-7351 zero orientation (pin 1 at the top left).</summary>
public enum PackageCorner
{
    /// <summary>The (−X, +Y) corner.</summary>
    TopLeft,

    /// <summary>The (−X, −Y) corner.</summary>
    BottomLeft,

    /// <summary>The (+X, −Y) corner.</summary>
    BottomRight,

    /// <summary>The (+X, +Y) corner.</summary>
    TopRight,
}

/// <summary>How a leaded package's leads are formed.</summary>
public enum LeadForm
{
    /// <summary>Leads leave the body's side, bend down and out to a foot on the seating plane.</summary>
    GullWing,

    /// <summary>Straight leads lying on the seating plane, coming out of the body's underside.</summary>
    Flat,

    /// <summary>Leads leave the body's end, run down it and fold back under the body (SMA/SMB, moulded tantalum).</summary>
    JBend,

    /// <summary>
    /// Straight leads running level out of the body's side at the exit height, in the air, as an
    /// unformed ceramic flatpack's are supplied (the user forms them to the board).
    /// </summary>
    Straight,

    /// <summary>
    /// Leads leave the body's side level, bend down outside it and bend in under the body to a
    /// flat foot on the seating plane (low-standoff TSOC): formed under, without a J's curl.
    /// </summary>
    FormedUnder,
}

/// <summary>How the pin-1 position is marked on the top.</summary>
public enum Pin1Mark
{
    /// <summary>No mark.</summary>
    None,

    /// <summary>A moulded spherical dimple.</summary>
    Dimple,

    /// <summary>A laser-marked dot.</summary>
    Dot,

    /// <summary>
    /// A laser-marked band across the whole top at the end over pin 1's terminal, as on
    /// two-terminal diodes. Only flat no-lead and dual-row packages draw it; the rest reject it.
    /// </summary>
    Band,

    /// <summary>A printed square, its side the mark's diameter.</summary>
    Square,
}

/// <summary>Where one lead or terminal is: its side, its offset along that side from the centre line, and optionally its own width.</summary>
/// <param name="Side">The side it leaves.</param>
/// <param name="Offset">Its centre's coordinate along the side (Y on the left and right, X on the top and bottom).</param>
/// <param name="Width">Its width, if it differs from the package's lead width.</param>
public sealed record LeadPlacement(PackageSide Side, double Offset, Dim? Width = null)
{
    /// <summary>
    /// Flat leads: how far this lead's tip stands out from the body's side (default (E − E1) / 2,
    /// its tip at E / 2). For leads that stand out unequally, as on TO-277.
    /// </summary>
    public Dim? StandOut { get; init; }

    /// <summary>Flat leads: this lead's L, how far it runs in under the body (default the package's L).</summary>
    public Dim? L { get; init; }
}

/// <summary>Shapes shared by the templates. Everything is built in the component frame.</summary>
internal static class Shapes
{
    /// <summary>
    /// A can's printed polarity mark: the segment of a top disc of radius <paramref name="radius"/>
    /// beyond a chord <paramref name="inset"/> from the axis, on the side at
    /// <paramref name="angleDegrees"/> from +X.
    /// </summary>
    public static Profile TopSegment(double radius, double inset, double angleDegrees)
    {
        double a = angleDegrees * Math.PI / 180, half = Math.Sqrt((radius * radius) - (inset * inset));
        Vec2 u = new(Math.Cos(a), Math.Sin(a)), v = new(-u.Y, u.X);
        return Profile.Begin((inset * u) - (half * v)).ArcTo((inset * u) + (half * v), Vec2.Zero).Close();
    }

    /// <summary>Whether a face lies wholly within a <see cref="TopSegment"/>: every vertex beyond its chord.</summary>
    public static bool InTopSegment(Face f, double inset, double angleDegrees)
    {
        double a = angleDegrees * Math.PI / 180;
        return f.Loops.SelectMany(l => l.Coedges).All(c => (c.StartVertex.Point.X * Math.Cos(a)) + (c.StartVertex.Point.Y * Math.Sin(a)) > inset - 1e-9);
    }

    /// <summary>
    /// A moulded body: <paramref name="outline"/> at the parting line, drafted both ways from it,
    /// from <paramref name="bottom"/> to <paramref name="top"/>; its top and bottom perimeters
    /// rounded as cosmetic features. <paramref name="beforeRound"/>, if given, shapes the body
    /// before it is rounded, such as cutting a pin-1 notch whose edges are then rounded with the top.
    /// <paramref name="draftBelowDegrees"/>, if given, drafts the sides below the parting line by
    /// it, and <paramref name="draftDegrees"/> then those above.
    /// </summary>
    public static Solid Moulded(BuildContext ctx, Profile outline, double bottom, double top, double parting, double draftDegrees,
        double topRound, double bottomRound, string name = "body", Func<Solid, Solid>? beforeRound = null, double? draftBelowDegrees = null)
    {
        if (!(top > bottom))
        {
            throw new ArgumentException($"The body's top ({top}) must be above its bottom ({bottom}).");
        }

        parting = Math.Clamp(parting, bottom, top);
        Solid s;
        if (draftBelowDegrees is double below && below != draftDegrees && parting > bottom && parting < top)
        {
            // Drafted differently above and below the parting line: two blocks that share the
            // parting line's outline, each drafted away from it.
            Solid lower = Feature.Extrude(outline, Workplane.XY.Offset(bottom), parting - bottom,
                new ExtrudeOptions(Draft: Angle.Deg(below), NeutralOffset: parting - bottom, Name: name));
            Solid upper = Feature.Extrude(outline, Workplane.XY.Offset(parting), top - parting,
                new ExtrudeOptions(Draft: Angle.Deg(draftDegrees), NeutralOffset: 0, Name: name));
            s = lower.Union(upper);
        }
        else
        {
            s = Feature.Extrude(outline, Workplane.XY.Offset(bottom), top - bottom,
                new ExtrudeOptions(Draft: Angle.Deg(draftDegrees), NeutralOffset: parting - bottom, Name: name));
        }

        s = beforeRound is null ? s : beforeRound(s);
        s = Round(ctx, s, Edges.Of(Faces.Of(name).Role(FaceRole.EndCap)), topRound, "top round");
        return Round(ctx, s, Edges.Of(Faces.Of(name).Role(FaceRole.StartCap)), bottomRound, "bottom round");
    }

    /// <summary>Rounds <paramref name="edges"/> as a cosmetic feature: a fillet, else a chamfer, else nothing.</summary>
    public static Solid Round(BuildContext ctx, Solid s, EdgeQuery edges, double radius, string name) =>
        radius <= 0 ? s : ctx.Cosmetic(name, s, x => x.Fillet(edges, radius, name), x => x.Chamfer(edges, radius, name));

    /// <summary>The JEDEC gauge plane: L is measured from the lead tip to where the lead crosses this height.</summary>
    public const double GaugePlane = 0.25;

    /// <summary>
    /// A gull-wing lead on the right (+X) at y = 0. It starts at x = <paramref name="x0"/> inside the
    /// body at height <paramref name="zExit"/> (its centre line), runs level out of the body's side
    /// at x = <paramref name="xEdge"/>, and only once clear of it (by half the lead thickness, at least 0.05)
    /// bends down, runs straight, bends back level and ends in a straight foot whose tip is at
    /// x = <paramref name="xTip"/> and whose underside is on Z = 0.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <paramref name="footLength"/> is JEDEC's L: measured from the tip to where the lead's underside
    /// crosses the gauge plane (<see cref="GaugePlane"/>, or half the shoulder's underside height on very low
    /// leads), so it includes the part of the lower bend below that plane. The straight foot is L
    /// less that reach, and the shoulder between the body and the first bend takes up what is left
    /// of E − E1. This is why a drawing's E, E1 and L fit together without the bend having to start
    /// inside the moulding.
    /// </para>
    /// <para>
    /// The bends are 80° where there is room; where the body leaves too little (small SOTs) they
    /// steepen to 90° and tighten (to no less than the lead's half thickness inside), then the
    /// clearance narrows, down to the bend starting at the body's side, and only then is the foot
    /// shortened, with a warning.
    /// </para>
    /// </remarks>
    public static Solid GullWingLead(BuildContext ctx, double x0, double xEdge, double zExit, double xTip, double thickness, double width,
        double bendRadius, double footLength, double? shoulderWidth = null, double? bendDegrees = null)
    {
        double c = thickness, drop = zExit - (c / 2);
        if (!(drop > 0))
        {
            throw new ArgumentException($"A gull-wing lead must leave the body above its own half thickness (exit height {zExit}, thickness {c}).");
        }

        double clearance = Math.Max(c / 2, 0.05), room = xTip - xEdge - clearance;
        double gauge = Math.Min(GaugePlane, drop / 2), minRadius = Math.Min(0.55 * c, 0.45 * drop);

        // Candidate bends, gentlest first: 80° at the requested radius, then 90° tightening in steps.
        // A given angle is kept, its bends only tightening.
        var candidates = new List<(double Degrees, double Radius)>();
        if (bendDegrees is double given)
        {
            double rGiven = Math.Min(bendRadius, 0.45 * drop / (1 - Math.Cos(given * Math.PI / 180)));
            for (int i = 0; i <= 8; i++)
            {
                candidates.Add((given, Math.Max(rGiven - ((rGiven - minRadius) * i / 8), minRadius)));
            }
        }
        else
        {
            double r80 = Math.Min(bendRadius, 0.45 * drop / (1 - Math.Cos(80 * Math.PI / 180)));
            double r90 = Math.Min(bendRadius, 0.45 * drop);
            candidates.Add((80, Math.Max(r80, minRadius)));
            for (int i = 0; i <= 8; i++)
            {
                candidates.Add((90, Math.Max(r90 - ((r90 - minRadius) * i / 8), minRadius)));
            }
        }

        double t = 0, r = 0, slope = 0, run = 0, foot = 0;
        bool fits = false;
        foreach ((double degrees, double radius) in candidates)
        {
            t = degrees * Math.PI / 180;
            r = radius;

            // The bends take 2r(1 − cos t) of the drop; the straight between them takes the rest.
            slope = (drop - (2 * r * (1 - Math.Cos(t)))) / Math.Sin(t);
            run = (2 * r * Math.Sin(t)) + (slope * Math.Cos(t));
            foot = Math.Max(footLength - GaugeReach(t, r, slope, c, zExit, run, gauge), Math.Min(footLength, c / 2));
            if (run + foot <= room + 1e-12)
            {
                fits = true;
                break;
            }
        }

        // At the tightest bend, a lead too long for the body takes the slack from the clearance, down
        // to bending right at the body's side, before the foot is shortened: the bend's inner face
        // (radius r − c/2 ≥ 0 about a centre r outside the side) never comes back into the body.
        double slack = clearance;
        if (!fits && run + foot <= room + slack + 1e-12)
        {
            fits = true;
        }

        if (!fits)
        {
            if (room - run < 0.5 * foot)
            {
                throw new ArgumentException($"The lead does not fit: from the body's side at x = {xEdge:0.###} to the tip at {xTip:0.###} there is no room for the bend ({run:0.###}) and the foot ({foot:0.###}){(bendDegrees is double g ? $"; at {g}° the drop runs out {run:0.###}: steepen the lead angle, lower the exit height or widen E" : "")}.");
            }

            ctx.Warn($"The gull-wing foot is shortened from {foot:0.###} to {room + slack - run:0.###} to fit between the body and the lead tip: even bent at {t * 180 / Math.PI:0}° and radius {r:0.###} right at the body's side, the bends take {run:0.###} of the {room + slack:0.###} from the body to the tip.");
            foot = room + slack - run;
        }

        // The level run from inside the body to the first bend: through the side, then the clearance and any slack.
        double shoulder = xTip - foot - run - x0;
        PlanarPath path = PlanarPath.Begin(Workplane.XZ, new Vec2(x0, zExit), Vec2.UnitX).Line(shoulder);
        double turn = t * 180 / Math.PI;
        path = path.Arc(r, Angle.Deg(-turn));
        if (slope > 1e-6)
        {
            path = path.Line(slope);
        }

        if (shoulderWidth is double wide && wide > width)
        {
            // Wide from the body through the upper bend and down the drop, narrow round the lower
            // bend and along the foot: two sweeps meeting where the lower bend starts, at
            // (x0 + shoulder + r sin t, zExit − r (1 − cos t)) plus the straight along (cos t, −sin t).
            var down = new Vec2(Math.Cos(t), -Math.Sin(t));
            double straight = slope > 1e-6 ? slope : 0;
            var at = new Vec2(x0 + shoulder + (r * Math.Sin(t)) + (straight * down.X), zExit - (r * (1 - Math.Cos(t))) + (straight * down.Y));
            Solid upper = Feature.Sweep(Profile.Rect(c, wide), path, "shoulder");
            Solid lower = Feature.Sweep(Profile.Rect(c, width), PlanarPath.Begin(Workplane.XZ, at, down).Arc(r, Angle.Deg(turn)).Line(foot), "lead");
            return upper.Union(lower);
        }

        return Feature.Sweep(Profile.Rect(c, width), path.Arc(r, Angle.Deg(turn)).Line(foot), "lead");
    }

    /// <summary>
    /// How far back from the start of a gull-wing's straight foot its underside rises through
    /// <paramref name="gauge"/>. With the centre line descending at angle θ (from 0 to −t and back),
    /// the underside lies c/2 to the right of travel: U = P + (c/2)(sin θ, −cos θ). Round the lower
    /// bend that is a circle of radius r + c/2 about a centre r + c/2 up, so its height is
    /// (r + c/2)(1 − cos θ); along the straight it rises by sin t per unit; round the upper bend it
    /// is a circle of radius r − c/2 about a centre r below the exit height.
    /// </summary>
    private static double GaugeReach(double t, double r, double slope, double c, double zExit, double run, double gauge)
    {
        double outer = r + (c / 2), inner = r - (c / 2);
        double lowerTop = outer * (1 - Math.Cos(t));
        if (gauge <= lowerTop)
        {
            return outer * Math.Sin(Math.Acos(1 - (gauge / outer)));
        }

        double straightTop = lowerTop + (slope * Math.Sin(t));
        if (gauge <= straightTop)
        {
            return (outer * Math.Sin(t)) + ((gauge - lowerTop) / Math.Sin(t) * Math.Cos(t));
        }

        // Round the upper bend, at angle α from its start: height zExit − r + inner·cos α, x = inner·sin α.
        if (inner <= 1e-9)
        {
            return run;
        }

        double cosA = Math.Clamp((gauge - zExit + r) / inner, -1, 1);
        return run - (inner * Math.Sin(Math.Acos(cosA)));
    }

    /// <summary>
    /// A J-bend (C-bend) lead on the right (+X) at y = 0: it starts at x = <paramref name="x0"/>
    /// inside the body at height <paramref name="zExit"/>, runs out of the end, turns down with its
    /// outer face at x = <paramref name="xOuter"/>, and folds back under the body, its underside on
    /// Z = 0 for <paramref name="contact"/> from the outer face inwards.
    /// </summary>
    public static Solid JBendLead(double x0, double zExit, double xOuter, double thickness, double width, double contact)
    {
        double r = thickness;
        double run = xOuter - (thickness / 2) - r - x0;
        double drop = zExit - (thickness / 2) - (2 * r);
        double foot = contact - r - (thickness / 2);
        if (run < -1e-9 || drop < -1e-9 || !(foot > 0))
        {
            throw new ArgumentException($"The J-bend lead does not fit (run {run:0.###}, drop {drop:0.###}, foot {foot:0.###}): check the exit height, lead thickness and contact length.");
        }

        PlanarPath path = PlanarPath.Begin(Workplane.XZ, new Vec2(x0, zExit), Vec2.UnitX);
        if (run > 1e-6)
        {
            path = path.Line(run);
        }

        path = path.Arc(r, Angle.Deg(-90));
        if (drop > 1e-6)
        {
            path = path.Line(drop);
        }

        return Feature.Sweep(Profile.Rect(thickness, width), path.Arc(r, Angle.Deg(-90)).Line(foot), "lead");
    }

    /// <summary>
    /// A formed-under lead on the right (+X) at y = 0: from x = <paramref name="x0"/> inside the
    /// body at height <paramref name="zExit"/> (its centre line), level out of the side at
    /// <paramref name="xEdge"/>, bent down (radius <paramref name="bendRadius"/> on the centre line,
    /// tightened to start outside the side) with its outer face at <paramref name="xOuter"/>, down
    /// the outside, and bent in under the body (the same radius) to a flat foot on Z = 0 that
    /// reaches <paramref name="foot"/> in from the outer face.
    /// </summary>
    public static Solid FormedUnderLead(string family, double x0, double xEdge, double zExit, double xOuter, double thickness, double width,
        double bendRadius, double foot)
    {
        // Centre lines: the outer leg at xOuter − c/2; the upper bend ends heading down at
        // zExit − r, the lower one starts at c/2 + r and ends level at c/2, where the foot runs in
        // to xOuter − foot.
        double c = thickness, outerLeg = xOuter - (c / 2);
        double r = Math.Min(bendRadius, outerLeg - xEdge);
        double drop = zExit - (2 * r) - (c / 2), run = foot - (c / 2) - r;
        if (!(r >= 0.55 * c) || !(drop >= -1e-9))
        {
            throw new ArgumentException($"{family}: the formed-under leads do not fit: they bend down {outerLeg - xEdge:0.###} outside the body (at least {0.55 * c:0.###} needed) and drop {drop:0.###} between their bends from the exit height ({zExit}).");
        }

        if (!(run > 1e-6))
        {
            throw new ArgumentException($"{family}: the formed-under foot (L {foot}) must reach further in than the lower bend ({(c / 2) + r:0.###} from the outer face).");
        }

        PlanarPath path = PlanarPath.Begin(Workplane.XZ, new Vec2(x0, zExit), Vec2.UnitX).Line(outerLeg - r - x0).Arc(r, Angle.Deg(-90));
        if (drop > 1e-6)
        {
            path = path.Line(drop);
        }

        return Feature.Sweep(Profile.Rect(c, width), path.Arc(r, Angle.Deg(-90)).Line(run), "lead");
    }

    /// <summary>
    /// An SOJ's J lead on the right (+X) at y = 0: from x = <paramref name="x0"/> inside the body at
    /// height <paramref name="zExit"/>, level out of the side at <paramref name="xEdge"/>, bent down
    /// (radius <paramref name="bendRadius"/>, tightened to start outside the side) with its outer face
    /// at <paramref name="xOuter"/>, down to the board and curled in, half a turn of radius
    /// <paramref name="curlRadius"/> (centre lines) sitting on Z = 0, then up as the inner leg to
    /// 0.05 below the body's underside at <paramref name="bodyBottom"/>. A wider
    /// <paramref name="shoulderWidth"/> runs from the body down the outer leg to the body's underside.
    /// </summary>
    public static Solid SojLead(string family, double x0, double xEdge, double zExit, double xOuter, double thickness, double width,
        double bendRadius, double curlRadius, double bodyBottom, double? shoulderWidth = null)
    {
        double c = thickness, rj = curlRadius, outerLeg = xOuter - (c / 2), curlZ = (c / 2) + rj;
        double r = Math.Min(bendRadius, outerLeg - xEdge);
        double drop = zExit - r - curlZ, inner = bodyBottom - 0.05 - curlZ;
        if (!(r >= 0.55 * c) || !(drop >= -1e-9))
        {
            throw new ArgumentException($"{family}: the J leads do not fit: they bend down {outerLeg - xEdge:0.###} outside the body (at least {0.55 * c:0.###} needed) and drop {drop:0.###} from the exit height ({zExit}) to the curl.");
        }

        if (!(inner >= -1e-9))
        {
            throw new ArgumentException($"{family}: the J curl ({curlZ + (c / 2):0.###} high) must stay below the body's underside (A1 {bodyBottom}) by 0.05.");
        }

        // The upper part, wide when a shoulder is given, down to where it narrows; the rest narrow.
        double zNarrow = shoulderWidth is double ? Math.Clamp(bodyBottom, curlZ, zExit - r) : zExit - r;
        PlanarPath upper = PlanarPath.Begin(Workplane.XZ, new Vec2(x0, zExit), Vec2.UnitX).Line(outerLeg - r - x0).Arc(r, Angle.Deg(-90));
        if (zExit - r - zNarrow > 1e-6)
        {
            upper = upper.Line(zExit - r - zNarrow);
        }

        PlanarPath lower = PlanarPath.Begin(Workplane.XZ, new Vec2(outerLeg, zNarrow), -Vec2.UnitY);
        if (zNarrow - curlZ > 1e-6)
        {
            lower = lower.Line(zNarrow - curlZ);
        }

        lower = lower.Arc(rj, Angle.Deg(-180));
        if (inner > 1e-6)
        {
            lower = lower.Line(inner);
        }

        Solid top = Feature.Sweep(Profile.Rect(c, shoulderWidth is double w && w > width ? w : width), upper, "shoulder");
        return top.Union(Feature.Sweep(Profile.Rect(c, width), lower, "lead"));
    }

    /// <summary>A flat lead on the right at y = 0: a strip on the seating plane from <paramref name="xInner"/> to <paramref name="xTip"/>.</summary>
    public static Solid FlatLead(double xInner, double xTip, double thickness, double width, string name = "lead") =>
        Primitives.Box(new Vec3(xInner, -width / 2, 0), new Vec3(xTip, width / 2, thickness), name: name);

    /// <summary>
    /// A no-lead terminal on the right: <paramref name="width"/> wide, from x = <paramref name="edge"/>
    /// inwards for <paramref name="length"/>, <paramref name="thickness"/> thick from the seating
    /// plane, its inner end square or a half circle.
    /// </summary>
    public static Solid NoLeadTerminal(double edge, double length, double width, double thickness, bool rounded) =>
        Feature.Extrude(NoLeadOutline(edge, length, width, rounded), Workplane.XY, thickness, new ExtrudeOptions(Name: "terminal"));

    /// <summary>The outline of <see cref="NoLeadTerminal"/>, seen from above.</summary>
    public static Profile NoLeadOutline(double edge, double length, double width, bool rounded)
    {
        double h = width / 2, inner = edge - length;
        return rounded && length > h
            ? Profile.Begin(new Vec2(edge, h)).LineTo(new Vec2(inner + h, h))
                .ArcTo(new Vec2(inner + h, -h), new Vec2(inner + h, 0), name: "end").LineTo(new Vec2(edge, -h)).Close()
            : Profile.Rect(length, width, new Vec2(edge - (length / 2), 0));
    }

    /// <summary>A right-side outline (built at y = 0) moved to <paramref name="side"/> at <paramref name="offset"/> along it, as <see cref="Place(Solid, PackageSide, double)"/> moves a solid.</summary>
    public static Profile Place(Profile right, PackageSide side, double offset) => side switch
    {
        PackageSide.Right => right.Translated(new Vec2(0, offset)),
        PackageSide.Left => right.Rotated(Angle.Deg(180)).Translated(new Vec2(0, offset)),
        PackageSide.Bottom => right.Rotated(Angle.Deg(-90)).Translated(new Vec2(offset, 0)),
        _ => right.Rotated(Angle.Deg(90)).Translated(new Vec2(offset, 0)),
    };

    /// <summary>A right-side shape (built at y = 0) moved to <paramref name="side"/> at <paramref name="offset"/> along it.</summary>
    public static Solid Place(Solid right, PackageSide side, double offset) => side switch
    {
        PackageSide.Right => right.Translated(new Vec3(0, offset, 0)),
        PackageSide.Left => right.Rotated(Vec3.Zero, Vec3.UnitZ, Angle.Deg(180)).Translated(new Vec3(0, offset, 0)),
        PackageSide.Bottom => right.Rotated(Vec3.Zero, Vec3.UnitZ, Angle.Deg(-90)).Translated(new Vec3(offset, 0, 0)),
        _ => right.Rotated(Vec3.Zero, Vec3.UnitZ, Angle.Deg(90)).Translated(new Vec3(offset, 0, 0)),
    };

    /// <summary>The offsets of <paramref name="count"/> places at <paramref name="pitch"/> along <paramref name="side"/>, in pin order.</summary>
    public static IEnumerable<double> Offsets(PackageSide side, int count, double pitch)
    {
        for (int j = 0; j < count; j++)
        {
            double up = (j - ((count - 1) / 2.0)) * pitch;
            yield return side is PackageSide.Left or PackageSide.Top ? -up : up;
        }
    }

    /// <summary>Places in IPC order for pins on the left and right: down the left, up the right.</summary>
    public static List<(PackageSide Side, double Offset)> DualPlaces(int perSide, double pitch) =>
        [.. Offsets(PackageSide.Left, perSide, pitch).Select(o => (PackageSide.Left, o)),
         .. Offsets(PackageSide.Right, perSide, pitch).Select(o => (PackageSide.Right, o))];

    /// <summary>Places in IPC order round four sides: down the left, along the bottom, up the right, back along the top.</summary>
    public static List<(PackageSide Side, double Offset)> QuadPlaces(int perLeftRight, int perTopBottom, double pitch) =>
        [.. Offsets(PackageSide.Left, perLeftRight, pitch).Select(o => (PackageSide.Left, o)),
         .. Offsets(PackageSide.Bottom, perTopBottom, pitch).Select(o => (PackageSide.Bottom, o)),
         .. Offsets(PackageSide.Right, perLeftRight, pitch).Select(o => (PackageSide.Right, o)),
         .. Offsets(PackageSide.Top, perTopBottom, pitch).Select(o => (PackageSide.Top, o))];

    /// <summary>The half-extent of the body along a side's normal (X for left/right, Y for top/bottom).</summary>
    public static double HalfAcross(PackageSide side, double halfX, double halfY) => side is PackageSide.Left or PackageSide.Right ? halfX : halfY;

    /// <summary>
    /// Marks pin 1 on a planar top at <paramref name="top"/>: a dimple, a laser dot or a printed square, as a cosmetic
    /// feature, painted in <paramref name="colour"/> (default the palette's <see cref="Palette.Marking"/>)
    /// so it shows in renders.
    /// </summary>
    public static Solid MarkPin1(BuildContext ctx, Solid body, Pin1Mark mark, double top, Vec2 at, double diameter, double depth, Appearance? colour = null)
    {
        if (mark == Pin1Mark.Band)
        {
            throw new ArgumentException("A pin-1 band is drawn by the flat no-lead and dual-row templates only; mark this package with a dot or a dimple.");
        }

        Appearance paint = colour ?? ctx.Palette.Marking;
        return mark switch
        {
            Pin1Mark.Dimple => ctx.Cosmetic("pin-1 dimple", body,
                s => s.Dimple(Workplane.XY.Offset(top).MovedTo(at), diameter, depth, "pin1").Paint(Faces.Of("pin1"), paint),
                s => Dot(s, top, at, diameter, paint)),
            Pin1Mark.Dot => ctx.Cosmetic("pin-1 dot", body, s => Dot(s, top, at, diameter, paint)),
            Pin1Mark.Square => ctx.Cosmetic("pin-1 square", body,
                s => s.Imprint(Profile.Rect(diameter, diameter, at), Workplane.XY.Offset(top), "pin1square").Paint(Faces.Of("pin1square").Role(FaceRole.Imprint), paint)),
            _ => body,
        };
    }

    /// <summary>
    /// Where a pin-1 dot, dimple or square goes: at <paramref name="given"/> if set, else in the
    /// corner over pin 1, (<paramref name="min"/>.X, <paramref name="max"/>.Y). The mark's centre
    /// must lie from <paramref name="min"/> to <paramref name="max"/>, the region in which the
    /// corner mark's inset from the top's edges is kept.
    /// </summary>
    public static Vec2 Pin1Centre(string family, Pin1Mark mark, Vec2? given, Vec2 min, Vec2 max)
    {
        if (given is not Vec2 at)
        {
            return new Vec2(min.X, max.Y);
        }

        if (mark is Pin1Mark.None or Pin1Mark.Band)
        {
            throw new ArgumentException($"{family}: a pin-1 mark position is given, but pin 1 is marked {(mark == Pin1Mark.None ? "with nothing" : "with a band")}.");
        }

        const double tol = 1e-9;
        if (!(at.X >= min.X - tol) || !(at.X <= max.X + tol) || !(at.Y >= min.Y - tol) || !(at.Y <= max.Y + tol))
        {
            throw new ArgumentException(string.Create(System.Globalization.CultureInfo.InvariantCulture,
                $"{family}: the pin-1 mark at ({at.X}, {at.Y}) must lie on the top, as far in from its edges as the corner mark: its centre from ({min.X:0.###}, {min.Y:0.###}) to ({max.X:0.###}, {max.Y:0.###})."));
        }

        return at;
    }

    private static Solid Dot(Solid s, double top, Vec2 at, double diameter, Appearance colour) =>
        s.Imprint(Profile.Circle(diameter / 2, at), Workplane.XY.Offset(top), "pin1dot")
            .Paint(Faces.Of("pin1dot").Role(FaceRole.Imprint), colour);

    /// <summary>
    /// The pin-1 band on a flat top ±<paramref name="halfX"/> × ±<paramref name="halfY"/>: across
    /// the whole top at the end on <paramref name="side"/>, <paramref name="inset"/> in from that
    /// end and <paramref name="width"/> wide. It must stay in pin 1's half of the top.
    /// </summary>
    public static (Vec2 Min, Vec2 Max) Pin1BandRect(string family, PackageSide side, double halfX, double halfY, double width, double inset)
    {
        double along = side is PackageSide.Left or PackageSide.Right ? halfX : halfY;
        if (!(width > 0) || inset < 0 || !(inset + width <= along + 1e-9))
        {
            throw new ArgumentException($"{family}: a pin-1 band {width} wide, {inset:0.###} in from the end, must stay in pin 1's half of the top ({along:0.###}).");
        }

        double near = along - inset, far = along - inset - width;
        return side switch
        {
            PackageSide.Left => (new Vec2(-near, -halfY), new Vec2(-far, halfY)),
            PackageSide.Right => (new Vec2(far, -halfY), new Vec2(near, halfY)),
            PackageSide.Bottom => (new Vec2(-halfX, -near), new Vec2(halfX, -far)),
            _ => (new Vec2(-halfX, far), new Vec2(halfX, near)),
        };
    }

    /// <summary>A printed band on a planar top: the rectangle imprinted and painted, as a cosmetic feature.</summary>
    public static Solid Band(BuildContext ctx, Solid body, double top, Vec2 min, Vec2 max, Appearance colour, string name = "band") =>
        ctx.Cosmetic(name, body, s => s.Imprint(Profile.Rect(max.X - min.X, max.Y - min.Y, (min + max) * 0.5), Workplane.XY.Offset(top), name)
            .Paint(Faces.Of(name).Role(FaceRole.Imprint), colour));

    /// <summary>The half-size of a drafted top face: the parting-line half-size less the draft over the rise, less the top round.</summary>
    public static double TopHalf(double half, double rise, double draftDegrees, double round) =>
        half - (rise * Math.Tan(draftDegrees * Math.PI / 180)) - round;

    /// <summary>The row letters of grid arrays: JEDEC leaves out I, O, Q, S, X and Z.</summary>
    private const string GridLetters = "ABCDEFGHJKLMNPRTUVWY";

    /// <summary>The JEDEC name of the place in grid row <paramref name="row"/> and column <paramref name="column"/> (both from 0): A1, B1, …, Y1, AA1, ….</summary>
    public static string GridName(int row, int column)
    {
        string r = row < GridLetters.Length ? GridLetters[row].ToString() : $"{GridLetters[(row / GridLetters.Length) - 1]}{GridLetters[row % GridLetters.Length]}";
        return string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{r}{column + 1}");
    }

    /// <summary>The grid row and column (from 0) of a JEDEC name such as "A1" or "AB12"; false if it is not one.</summary>
    public static bool TryParseGridName(string name, out int row, out int column)
    {
        row = column = -1;
        int letters = 0;
        while (letters < name.Length && char.IsAsciiLetter(name[letters]))
        {
            letters++;
        }

        if (letters is < 1 or > 2 || !int.TryParse(name.AsSpan(letters), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int number) || number < 1)
        {
            return false;
        }

        int last = GridLetters.IndexOf(char.ToUpperInvariant(name[letters - 1]), StringComparison.Ordinal);
        int first = letters == 2 ? GridLetters.IndexOf(char.ToUpperInvariant(name[0]), StringComparison.Ordinal) : -1;
        if (last < 0 || (letters == 2 && first < 0))
        {
            return false;
        }

        row = letters == 2 ? ((first + 1) * GridLetters.Length) + last : last;
        column = number - 1;
        return true;
    }

    /// <summary>Adds bodies named pin1, pin2, … and returns their terminal specs.</summary>
    public static Part AddPins(Part part, IReadOnlyList<Solid> pins, Appearance appearance, List<TerminalSpec> terminals, Func<int, string?>? function = null)
    {
        for (int i = 0; i < pins.Count; i++)
        {
            string name = (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
            part = part.Add($"pin{name}", pins[i], appearance);
            terminals.Add(new TerminalSpec(name, $"pin{name}", function?.Invoke(i + 1)));
        }

        return part;
    }

    /// <summary>
    /// A vent's outline, centred on the top: arms <paramref name="arm"/> long from the centre
    /// (the K's strokes reach as far) and <paramref name="width"/> wide.
    /// </summary>
    public static Profile VentOutline(VentShape shape, double arm, double width)
    {
        double h = width / 2;
        if (shape == VentShape.K)
        {
            // An upright stem left of centre and two arms from its middle out to the right, each
            // a bar whose corners sit half the width either side of its centreline.
            static Profile Bar(Vec2 from, Vec2 to, double half)
            {
                Vec2 along = to - from, across = new Vec2(-along.Y, along.X) * (half / along.Length);
                return Profile.Polygon([from - across, to - across, to + across, from + across]);
            }

            double x0 = -0.4 * arm, y = 0.9 * arm;
            var junction = new Vec2(x0, 0);
            return Profile.Rect(width, 2 * y, junction)
                .Union(Bar(junction, new Vec2(0.5 * arm, y), h))
                .Union(Bar(junction, new Vec2(0.5 * arm, -y), h));
        }

        if (shape == VentShape.Cross)
        {
            return Profile.Polygon([new(-arm, -h), new(-h, -h), new(-h, -arm), new(h, -arm), new(h, -h), new(arm, -h),
                new(arm, h), new(h, h), new(h, arm), new(-h, arm), new(-h, h), new(-arm, h)]);
        }

        // A Y: arms up (+Y) and down-left and down-right, 120° apart. Each arm gives its two tip
        // corners, then the corner where its edge meets the next arm's, on the bisector
        // h / sin 60° out. Unit vectors written exactly, so the points carry no rounding noise.
        double c = Math.Sqrt(3) / 2, inner = h / c;
        Vec2[] arms = [new(0, 1), new(-c, -0.5), new(c, -0.5)];
        Vec2[] between = [new(-c, 0.5), new(0, -1), new(c, 0.5)];
        var points = new List<Vec2>();
        for (int i = 0; i < 3; i++)
        {
            Vec2 u = arms[i], across = new(-u.Y, u.X);
            points.Add((u * arm) - (across * h));
            points.Add((u * arm) + (across * h));
            points.Add(between[i] * inner);
        }

        return Profile.Polygon(points);
    }
}
