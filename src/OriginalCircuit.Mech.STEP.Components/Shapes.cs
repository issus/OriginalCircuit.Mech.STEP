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

/// <summary>How a leaded package's leads are formed.</summary>
public enum LeadForm
{
    /// <summary>Leads leave the body's side, bend down and out to a foot on the seating plane.</summary>
    GullWing,

    /// <summary>Straight leads lying on the seating plane, coming out of the body's underside.</summary>
    Flat,

    /// <summary>Leads leave the body's end, run down it and fold back under the body (SMA/SMB, moulded tantalum).</summary>
    JBend,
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
}

/// <summary>Where one lead or terminal is: its side, its offset along that side from the centre line, and optionally its own width.</summary>
/// <param name="Side">The side it leaves.</param>
/// <param name="Offset">Its centre's coordinate along the side (Y on the left and right, X on the top and bottom).</param>
/// <param name="Width">Its width, if it differs from the package's lead width.</param>
public sealed record LeadPlacement(PackageSide Side, double Offset, Dim? Width = null);

/// <summary>Shapes shared by the templates. Everything is built in the component frame.</summary>
internal static class Shapes
{
    /// <summary>
    /// A moulded body: <paramref name="outline"/> at the parting line, drafted both ways from it,
    /// from <paramref name="bottom"/> to <paramref name="top"/>; its top and bottom perimeters
    /// rounded as cosmetic features.
    /// </summary>
    public static Solid Moulded(BuildContext ctx, Profile outline, double bottom, double top, double parting, double draftDegrees,
        double topRound, double bottomRound, string name = "body")
    {
        if (!(top > bottom))
        {
            throw new ArgumentException($"The body's top ({top}) must be above its bottom ({bottom}).");
        }

        parting = Math.Clamp(parting, bottom, top);
        Solid s = Feature.Extrude(outline, Workplane.XY.Offset(bottom), top - bottom,
            new ExtrudeOptions(Draft: Angle.Deg(draftDegrees), NeutralOffset: parting - bottom, Name: name));
        s = Round(ctx, s, Edges.Of(Faces.Of(name).Role(FaceRole.EndCap)), topRound, "top round");
        return Round(ctx, s, Edges.Of(Faces.Of(name).Role(FaceRole.StartCap)), bottomRound, "bottom round");
    }

    /// <summary>Rounds <paramref name="edges"/> as a cosmetic feature: a fillet, else a chamfer, else nothing.</summary>
    public static Solid Round(BuildContext ctx, Solid s, EdgeQuery edges, double radius, string name) =>
        radius <= 0 ? s : ctx.Cosmetic(name, s, x => x.Fillet(edges, radius, name), x => x.Chamfer(edges, radius, name));

    /// <summary>
    /// A gull-wing lead on the right (+X) at y = 0: it starts at x = <paramref name="x0"/> inside the
    /// body at height <paramref name="zExit"/> (its centre line), runs level, bends down, runs
    /// straight, bends back level and ends in a straight foot <paramref name="foot"/> long whose
    /// tip is at x = <paramref name="xTip"/> and whose underside is on Z = 0. The bends are 80°
    /// where there is room; where the body leaves too little (small SOTs) they steepen to 90°
    /// and tighten (to no less than the lead's half thickness inside), and only then is the foot
    /// shortened, with a warning.
    /// </summary>
    public static Solid GullWingLead(BuildContext ctx, double x0, double zExit, double xTip, double thickness, double width, double bendRadius, double foot)
    {
        double drop = zExit - (thickness / 2), room = xTip - x0;
        if (!(drop > 0))
        {
            throw new ArgumentException($"A gull-wing lead must leave the body above its own half thickness (exit height {zExit}, thickness {thickness}).");
        }

        double minRadius = 0.55 * thickness;
        double t = 0, r = 0, slope = 0, run = double.PositiveInfinity;
        foreach (double degrees in (ReadOnlySpan<double>)[80, 90])
        {
            t = degrees * Math.PI / 180;

            // The bends take 2r(1 − cos t) of the drop; the straight between them takes the rest.
            r = Math.Min(bendRadius, 0.45 * drop / (1 - Math.Cos(t)));
            if (degrees == 90)
            {
                r = Math.Max(Math.Min(r, (room - foot) / 2), Math.Min(minRadius, 0.45 * drop));
            }

            slope = (drop - (2 * r * (1 - Math.Cos(t)))) / Math.Sin(t);
            run = (2 * r * Math.Sin(t)) + (slope * Math.Cos(t));
            if (run + foot <= room + 1e-12)
            {
                break;
            }
        }

        double shoulder = room - run - foot;
        if (shoulder < -1e-12)
        {
            if (room - run < 0.5 * foot)
            {
                throw new ArgumentException($"The lead does not fit: from x = {x0:0.###} to the tip at {xTip:0.###} there is no room for the bend ({run:0.###}) and a {foot:0.###} foot.");
            }

            ctx.Warn($"The gull-wing foot is shortened from {foot:0.###} to {room - run:0.###} to fit between the body and the lead tip.");
            foot = room - run;
            shoulder = 0;
        }

        PlanarPath path = PlanarPath.Begin(Workplane.XZ, new Vec2(x0, zExit), Vec2.UnitX);
        if (shoulder > 1e-6)
        {
            path = path.Line(shoulder);
        }
        else
        {
            foot += shoulder;
        }

        double turn = t * 180 / Math.PI;
        path = path.Arc(r, Angle.Deg(-turn));
        if (slope > 1e-6)
        {
            path = path.Line(slope);
        }

        return Feature.Sweep(Profile.Rect(thickness, width), path.Arc(r, Angle.Deg(turn)).Line(foot), "lead");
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

    /// <summary>A flat lead on the right at y = 0: a strip on the seating plane from <paramref name="xInner"/> to <paramref name="xTip"/>.</summary>
    public static Solid FlatLead(double xInner, double xTip, double thickness, double width, string name = "lead") =>
        Primitives.Box(new Vec3(xInner, -width / 2, 0), new Vec3(xTip, width / 2, thickness), name: name);

    /// <summary>
    /// A no-lead terminal on the right: <paramref name="width"/> wide, from x = <paramref name="edge"/>
    /// inwards for <paramref name="length"/>, <paramref name="thickness"/> thick from the seating
    /// plane, its inner end square or a half circle.
    /// </summary>
    public static Solid NoLeadTerminal(double edge, double length, double width, double thickness, bool rounded)
    {
        double h = width / 2, inner = edge - length;
        Profile outline = rounded && length > h
            ? Profile.Begin(new Vec2(edge, h)).LineTo(new Vec2(inner + h, h))
                .ArcTo(new Vec2(inner + h, -h), new Vec2(inner + h, 0), name: "end").LineTo(new Vec2(edge, -h)).Close()
            : Profile.Rect(length, width, new Vec2(edge - (length / 2), 0));
        return Feature.Extrude(outline, Workplane.XY, thickness, new ExtrudeOptions(Name: "terminal"));
    }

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
    /// Marks pin 1 on a planar top at <paramref name="top"/>: a dimple or a laser dot, as a cosmetic
    /// feature, painted in the palette's <see cref="Palette.Marking"/> so it shows in renders.
    /// </summary>
    public static Solid MarkPin1(BuildContext ctx, Solid body, Pin1Mark mark, double top, Vec2 at, double diameter, double depth) => mark switch
    {
        Pin1Mark.Dimple => ctx.Cosmetic("pin-1 dimple", body,
            s => s.Dimple(Workplane.XY.Offset(top).MovedTo(at), diameter, depth, "pin1").Paint(Faces.Of("pin1"), ctx.Palette.Marking),
            s => Dot(ctx, s, top, at, diameter)),
        Pin1Mark.Dot => ctx.Cosmetic("pin-1 dot", body, s => Dot(ctx, s, top, at, diameter)),
        _ => body,
    };

    private static Solid Dot(BuildContext ctx, Solid s, double top, Vec2 at, double diameter) =>
        s.Imprint(Profile.Circle(diameter / 2, at), Workplane.XY.Offset(top), "pin1dot")
            .Paint(Faces.Of("pin1dot").Role(FaceRole.Imprint), ctx.Palette.Marking);

    /// <summary>A printed band on a planar top: the rectangle imprinted and painted, as a cosmetic feature.</summary>
    public static Solid Band(BuildContext ctx, Solid body, double top, Vec2 min, Vec2 max, Appearance colour, string name = "band") =>
        ctx.Cosmetic(name, body, s => s.Imprint(Profile.Rect(max.X - min.X, max.Y - min.Y, (min + max) * 0.5), Workplane.XY.Offset(top), name)
            .Paint(Faces.Of(name).Role(FaceRole.Imprint), colour));

    /// <summary>The half-size of a drafted top face: the parting-line half-size less the draft over the rise, less the top round.</summary>
    public static double TopHalf(double half, double rise, double draftDegrees, double round) =>
        half - (rise * Math.Tan(draftDegrees * Math.PI / 180)) - round;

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
}
