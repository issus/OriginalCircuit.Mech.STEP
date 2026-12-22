using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>How a pin header is fixed to the board.</summary>
public enum HeaderMount
{
    /// <summary>Tails through plated holes.</summary>
    ThroughHole,

    /// <summary>Feet soldered to pads on the board's surface.</summary>
    SurfaceMount,
}

/// <summary>Which way a pin header's mating pins point.</summary>
public enum HeaderStyle
{
    /// <summary>Straight up from the board.</summary>
    Vertical,

    /// <summary>Along the board, the tails bent down behind the body.</summary>
    RightAngle,
}

/// <summary>Which way a surface-mount row's feet run, in the pin header's frame.</summary>
public enum HeaderFootDirection
{
    /// <summary>Toward +Y: the first row's side, and a right-angle header's insulator.</summary>
    PositiveY,

    /// <summary>Toward −Y.</summary>
    NegativeY,

    /// <summary>Alternating column by column, the first column's toward +Y.</summary>
    Alternating,
}

/// <summary>
/// A locating peg moulded under a pin header's insulator, in its colour, going into a
/// non-plated hole in the board.
/// </summary>
/// <param name="X">The peg's centre along the rows, in the header's frame.</param>
/// <param name="Y">The peg's centre across the rows, in the header's frame.</param>
/// <param name="Diameter">The peg's diameter.</param>
/// <param name="Length">How far the peg reaches below the insulator's underside.</param>
/// <param name="TipChamfer">The chamfer round the peg's end (default none).</param>
public sealed record HeaderPeg(double X, double Y, Dim Diameter, Dim Length, Dim? TipChamfer = null);

/// <summary>How a pin header with several rows is numbered.</summary>
public enum HeaderNumbering
{
    /// <summary>Across the rows first: 1 and 2 in the first column, 3 and 4 in the next (the usual way).</summary>
    AcrossRows,

    /// <summary>Along each row in turn: the first row 1 to n, the next n + 1 to 2n.</summary>
    AlongRows,
}

/// <summary>
/// Male pin headers, the breakaway kind (Würth WR-PHD, Sullins, Samtec TSW/TSM): square posts in
/// rows through a plastic insulator, through-hole or surface mount, vertical or right angle, in
/// one row or several.
/// </summary>
/// <remarks>
/// <para>
/// Seen from above, the rows run along X; pin 1 is the top-left position, the first row at +Y and
/// the first column at −X. The origin is the centre of the pin grid on the board, Z = 0 the
/// board's top. Each column is <see cref="Pitch"/> apart and each row <see cref="RowPitch"/>.
/// </para>
/// <para>
/// A vertical header's insulator is <see cref="BodyLength"/> × <see cref="BodyWidth"/>, centred on
/// the grid, and <see cref="BodyHeight"/> tall from <see cref="BodyStandoff"/>. Its posts stand
/// <see cref="MatingLength"/> above it. Through-hole, the tails run <see cref="TailLength"/> below
/// the board. Surface mount, each post ends on the board in a foot running out from its centre
/// for <see cref="FootLength"/>: in one row the feet alternate, pin 1's toward +Y; in two rows
/// each row's feet run outward.
/// </para>
/// <para>
/// A right-angle header lies on its side behind the holes, at +Y: its insulator's
/// <see cref="BodyHeight"/> runs along Y from <see cref="TailOffset"/> behind the first row's
/// tails, and its <see cref="BodyWidth"/> stands up from <see cref="BodyStandoff"/>. The first
/// row's pins are lowest, their tails nearest the body; each pin runs level out of the body's
/// front for <see cref="MatingLength"/> and back out of its rear, where it bends down into its
/// tail.
/// </para>
/// <para>
/// The insulator has a V-shaped breakaway notch between columns on each long side. The posts'
/// ends are chamfered. A through-hole terminal's seating contact is its tail's section at the
/// board, the hole it takes; a surface-mount terminal's is its foot's underside.
/// </para>
/// </remarks>
public sealed record PinHeader : PackageTemplate
{
    /// <inheritdoc/>
    public override string Family => "HDR";

    /// <summary>Through-hole or surface mount (default through-hole).</summary>
    public HeaderMount Mount { get; init; }

    /// <summary>Vertical or right angle (default vertical).</summary>
    public HeaderStyle Style { get; init; }

    /// <summary>The number of rows (default 1).</summary>
    public int Rows { get; init; } = 1;

    /// <summary>The number of pins in each row.</summary>
    public int PinsPerRow { get; init; }

    /// <summary>The pitch along the rows (default 2.54).</summary>
    public Dim? Pitch { get; init; }

    /// <summary>The pitch between rows (default <see cref="Pitch"/>).</summary>
    public Dim? RowPitch { get; init; }

    /// <summary>The square posts' side (default 0.64).</summary>
    public Dim? PinSize { get; init; }

    /// <summary>The length of each post's chamfer at its ends (default 0.15).</summary>
    public Dim? TipChamfer { get; init; }

    /// <summary>L: the insulator's length along the rows (default PinsPerRow × Pitch).</summary>
    public Dim? BodyLength { get; init; }

    /// <summary>The insulator's width across the rows (default Rows × RowPitch); a right-angle header's height.</summary>
    public Dim? BodyWidth { get; init; }

    /// <summary>The insulator's thickness along the posts (default 2.54); a right-angle header's depth.</summary>
    public Dim? BodyHeight { get; init; }

    /// <summary>The insulator's underside above the board (default 0; surface mount, the feet's thickness).</summary>
    public Dim? BodyStandoff { get; init; }

    /// <summary>The posts beyond the insulator: above its top, or out of a right-angle header's front (default 6.0).</summary>
    public Dim? MatingLength { get; init; }

    /// <summary>Through-hole: the tails below the board (default 3.0).</summary>
    public Dim? TailLength { get; init; }

    /// <summary>Right angle: from the first row's tails to the insulator's rear (default 1.5).</summary>
    public Dim? TailOffset { get; init; }

    /// <summary>Right angle: the radius of each pin's bend at its centre line (default the post's side).</summary>
    public Dim? BendRadius { get; init; }

    /// <summary>Surface mount: each foot's length from the post's centre to its tip (default 1.0 past the insulator).</summary>
    public Dim? FootLength { get; init; }

    /// <summary>
    /// Surface mount: the radius, at the lead's centre line, where each post or right-angle leg
    /// turns into its foot (default none: a sharp corner). A vertical header's insulator then
    /// stands above the bends by default.
    /// </summary>
    public Dim? FootBendRadius { get; init; }

    /// <summary>The depth of the breakaway notches between columns (default 0.25; 0 for none).</summary>
    public Dim? NotchDepth { get; init; }

    /// <summary>How pins are numbered across several rows (default across the rows).</summary>
    public HeaderNumbering Numbering { get; init; }

    /// <summary>The posts' plating (default the palette's gold).</summary>
    public Appearance? PinColour { get; init; }

    /// <summary>
    /// The plating where the posts mate: above the insulator's top, or out of a right-angle header's
    /// front (default <see cref="PinColour"/>). Gold here with tin on the tails is the usual split.
    /// </summary>
    public Appearance? MatingColour { get; init; }

    /// <summary>
    /// The plating on the tails: below the insulator's underside (feet included), or behind a
    /// right-angle header's rear (bends, legs and feet included) (default <see cref="PinColour"/>).
    /// </summary>
    public Appearance? TailColour { get; init; }

    /// <summary>
    /// Each row's mount, first row first, in place of <see cref="Mount"/>: a mixed header with feet
    /// on some rows and tails on others (Samtec -MT, TSM -TM). Only the outer rows of a header
    /// with several may be surface mount.
    /// </summary>
    public IReadOnlyList<HeaderMount>? RowMounts { get; init; }

    /// <summary>
    /// Each row's foot direction, first row first (entries for through-hole rows are not used).
    /// By default one row of a vertical header alternates and one row of a right-angle header runs
    /// to −Y, away from its insulator; of several rows, the first runs to +Y and the last to −Y.
    /// </summary>
    public IReadOnlyList<HeaderFootDirection>? FootDirections { get; init; }

    /// <summary>Locating pegs under the insulator (default none).</summary>
    public IReadOnlyList<HeaderPeg>? Pegs { get; init; }

    /// <summary>A pick-and-place cap's length along the rows (vertical headers; with <see cref="CapWidth"/> and <see cref="CapHeight"/>).</summary>
    public Dim? CapLength { get; init; }

    /// <summary>The cap's width across the rows.</summary>
    public Dim? CapWidth { get; init; }

    /// <summary>The cap's top above the insulator's top.</summary>
    public Dim? CapHeight { get; init; }

    /// <summary>The thickness of the cap's flat plate (default resting on the posts' tips; with a stem, 1.0).</summary>
    public Dim? CapThickness { get; init; }

    /// <summary>The width of a stem under the plate, across the rows, standing on the insulator (a T section; default none).</summary>
    public Dim? CapStemWidth { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        string kind = Family;
        int rows = Rows, cols = PinsPerRow;
        bool angled = Style == HeaderStyle.RightAngle;
        if (rows < 1 || cols < 1)
        {
            throw new ArgumentException($"{kind}: give at least one row ({rows}) of at least one pin ({cols}).");
        }

        if (RowMounts is not null && RowMounts.Count != rows)
        {
            throw new ArgumentException($"{kind}: give a mount for each of the {rows} rows ({RowMounts.Count} given).");
        }

        bool[] smtRow = [.. Enumerable.Range(0, rows).Select(r => (RowMounts?[r] ?? Mount) == HeaderMount.SurfaceMount)];
        bool anySmt = smtRow.Any(x => x), anyTh = smtRow.Any(x => !x);
        if (rows > 1 && smtRow.Skip(1).Take(rows - 2).Any(x => x))
        {
            throw new ArgumentException($"{kind}: only the outer rows can be surface mount, their feet running outward.");
        }

        if (FootDirections is not null && (!anySmt || FootDirections.Count != rows))
        {
            throw new ArgumentException($"{kind}: give a foot direction for each of the {rows} rows of a surface-mount header ({FootDirections.Count} given).");
        }

        // A surface-mount row's feet. One row of a vertical header alternates (pin 1's toward +Y);
        // one row of a right-angle header runs away from the body. Of several rows the first runs
        // toward +Y and the last toward −Y.
        HeaderFootDirection FootWay(int r) => FootDirections?[r]
            ?? (rows == 1 ? (angled ? HeaderFootDirection.NegativeY : HeaderFootDirection.Alternating) : r == 0 ? HeaderFootDirection.PositiveY : HeaderFootDirection.NegativeY);

        // The foot of row r, column c: +1 toward +Y, −1 toward −Y.
        int FootDir(int r, int c) => FootWay(r) switch
        {
            HeaderFootDirection.PositiveY => 1,
            HeaderFootDirection.NegativeY => -1,
            _ => c % 2 == 0 ? 1 : -1,
        };

        double pitch = ctx.Use("pitch", Pitch, 2.54, "0.1 in");
        double rowPitch = rows > 1 ? ctx.Use("row pitch", RowPitch, pitch, "the pitch") : pitch;
        double s = ctx.Use("pin size", PinSize, 0.64, "0.025 in square post");
        double chamfer = ctx.Use("tip chamfer", TipChamfer, 0.15, "typical post lead-in");
        double length = ctx.Use("body length", BodyLength, ChipLed.Round2(cols * pitch), "one pitch per pin");
        double width = ctx.Use("body width", BodyWidth, ChipLed.Round2(rows * rowPitch), "one row pitch per row");
        double height = ctx.Use("body height", BodyHeight, 2.54, "typical insulator");
        bool onFeet = anySmt && !angled;
        if (FootBendRadius is not null && !anySmt)
        {
            throw new ArgumentException($"{kind}: only surface-mount feet have a bend radius.");
        }

        // With a bend into the foot, the lead's centre line comes down to s / 2 + the radius
        // before turning; a sharp foot is a box the post stands on.
        double footBend = FootBendRadius is Dim fb ? ctx.Positive("foot bend radius", fb) : 0;
        double legEnd = footBend > 0 ? (s / 2) + footBend : s;
        double standoff = ctx.Use("body standoff", BodyStandoff, onFeet ? legEnd : 0, onFeet ? (footBend > 0 ? "above the feet's bends" : "on the feet") : "on the board");
        double mating = ctx.Use("mating length", MatingLength, 6.0, "typical mating post");
        double notch = ctx.Use("notch depth", NotchDepth, 0.25, "typical breakaway notch");
        if (!(s > 0) || !(s < pitch) || (rows > 1 && !(s < rowPitch)) || chamfer < 0 || !(chamfer < s / 2))
        {
            throw new ArgumentException($"{kind}: posts {s} square must be narrower than the pitch ({pitch}, rows {rowPitch}), their chamfer ({chamfer}) under half their side.");
        }

        double spanX = ((cols - 1) * pitch) + s, spanY = ((rows - 1) * rowPitch) + s;
        if (!(length >= spanX - 1e-9) || !(width >= spanY - 1e-9) || !(height > 0) || standoff < 0 || !(mating > chamfer))
        {
            throw new ArgumentException($"{kind}: the insulator ({length} × {width} × {height}) must take every post ({spanX:0.###} × {spanY:0.###}), stand on or above the board, and the posts reach out of it ({mating}).");
        }

        // A notch spans 2 × its depth at the surface (a right-angled V): kept within the gap between
        // two columns' posts, it cannot reach one.
        if (notch < 0 || (notch > 0 && cols > 1 && (!(notch < (pitch - s) / 2) || !(notch < width / 2))))
        {
            throw new ArgumentException($"{kind}: breakaway notches {notch} deep must stay clear of the posts.");
        }

        double tail = 0, offset = 0, bend = 0, foot = 0;
        if (!anyTh && TailLength is not null)
        {
            throw new ArgumentException($"{kind}: a surface-mount header has no tails.");
        }

        if (!anySmt && FootLength is not null)
        {
            throw new ArgumentException($"{kind}: a through-hole header has no feet.");
        }

        if (anyTh)
        {
            tail = ctx.Use("tail length", TailLength, 3.0, "typical tail");
            if (!(tail > chamfer))
            {
                throw new ArgumentException($"{kind}: the tails ({tail}) must run below the board past their chamfer ({chamfer}).");
            }
        }

        if (angled)
        {
            offset = ctx.Use("tail offset", TailOffset, 1.5, "typical right-angle header");

            // A surface-mount row's leg comes down onto its foot: the bend must leave room above it.
            double low = Enumerable.Range(0, rows).Where(r => smtRow[r]).Select(r => standoff + (width / 2) - ((((rows - 1) / 2.0) - r) * rowPitch)).DefaultIfEmpty(double.PositiveInfinity).Min();
            bend = low - legEnd < s
                ? ctx.Use("bend radius", BendRadius, low - legEnd, "turning down onto the feet")
                : ctx.Use("bend radius", BendRadius, s, "the post's side");
            if (!(bend > s / 2) || !(bend <= offset - (s / 2) + 1e-9) || (rows > 1 && !(bend < rowPitch - (s / 2))))
            {
                throw new ArgumentException($"{kind}: the bends ({bend}) must be wider than half the post ({s / 2}), clear of the insulator ({offset} behind the tails) and of the next row.");
            }
        }
        else if (TailOffset is not null || BendRadius is not null)
        {
            throw new ArgumentException($"{kind}: only a right-angle header has a tail offset or bend radius.");
        }

        if (anySmt)
        {
            // Vertical, the feet run out from under the insulator; right angle, from each leg.
            double edge = (width / 2) - ((rows - 1) * rowPitch / 2);
            foot = angled ? ctx.Use("foot length", FootLength, 1.0, "1.0 from the leg")
                : ctx.Use("foot length", FootLength, ChipLed.Round2(edge + 1.0), "1.0 past the insulator");
            if (!(foot > s / 2) || (!angled && !(foot > edge)))
            {
                throw new ArgumentException($"{kind}: the feet ({foot} from the posts' centres) must run out past the posts{(angled ? "" : $" and the insulator ({edge:0.###})")}.");
            }

            if (footBend > 0 && (!(footBend > s / 2) || !(footBend < foot) || (!angled && standoff < legEnd - 1e-9)))
            {
                throw new ArgumentException($"{kind}: the feet's bends ({footBend}) must be wider than half the post ({s / 2}), turn before the feet's ends ({foot}){(angled ? "" : $", and stay under the insulator (raise it to {legEnd:0.###})")}.");
            }

            if (!angled && standoff < s - 1e-9)
            {
                throw new ArgumentException($"{kind}: a surface-mount header's insulator ({standoff} up) must clear its feet ({s} thick).");
            }

        }

        // The grid: column c at x, row r at y (row 0 at +Y).
        double X(int c) => (c - ((cols - 1) / 2.0)) * pitch;
        double Y(int r) => (((rows - 1) / 2.0) - r) * rowPitch;

        // Each row's reach across Y on the board: its feet, or its posts' section.
        (double Lo, double Hi) Reach(int r) => !smtRow[r] ? (Y(r) - (s / 2), Y(r) + (s / 2)) : FootWay(r) switch
        {
            HeaderFootDirection.PositiveY => (Y(r) - (s / 2), Y(r) + foot),
            HeaderFootDirection.NegativeY => (Y(r) - foot, Y(r) + (s / 2)),
            _ => cols > 1 ? (Y(r) - foot, Y(r) + foot) : (Y(r) - (s / 2), Y(r) + foot),
        };

        for (int r = 0; r + 1 < rows; r++)
        {
            if (!(Reach(r + 1).Hi < Reach(r).Lo))
            {
                throw new ArgumentException($"{kind}: row {r + 1}'s and row {r + 2}'s feet or posts meet on the board: turn the feet apart or shorten them ({foot}).");
            }
        }

        for (int r = 0; r < rows; r++)
        {
            if (angled && smtRow[r] && FootWay(r) != HeaderFootDirection.NegativeY && standoff < s - 1e-9 && !(Reach(r).Hi + (s / 2) <= Y(0) + offset + 1e-9))
            {
                throw new ArgumentException($"{kind}: row {r + 1}'s feet ({foot}) run toward the body, and must stop short of it ({offset} behind the first row's legs) or run under it raised on them.");
            }
        }

        // The insulator: its outline across the posts with a hole for each and the notches between
        // columns on both long sides. Built in (u, v): u along the rows, v across them.
        Profile Insulator(double vCentre, Func<int, double> rowV)
        {
            Profile outline = Profile.Rect(length, width, new Vec2(0, vCentre));
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    outline = outline.Subtract(Profile.Rect(s, s, new Vec2(X(c), rowV(r))));
                }
            }

            if (notch > 0)
            {
                const double over = 0.01;
                for (int c = 0; c + 1 < cols; c++)
                {
                    double xb = (X(c) + X(c + 1)) / 2, w = notch + over;
                    foreach (double side in new[] { 1.0, -1.0 })
                    {
                        double edge = vCentre + (side * width / 2);
                        outline = outline.Subtract(Profile.Polygon(
                            [new(xb - w, edge + (side * over)), new(xb + w, edge + (side * over)), new(xb, edge - (side * notch))]));
                    }
                }
            }

            return outline;
        }

        // A foot on the board under a post or leg at (0, yc), running out along dir.
        Solid Foot(double yc, int dir) => Primitives.Box(
            new Vec3(-s / 2, dir > 0 ? yc - (s / 2) : yc - foot, 0), new Vec3(s / 2, dir > 0 ? yc + foot : yc + (s / 2), s), name: "foot");

        var tip = EdgeTreatment.Chamfer(chamfer);
        Solid body;
        // A swept pin with its mating tip chamfered, and its tail's end too where it has one.
        Solid TipChamfered(Solid pin, bool tailEnd) => chamfer <= 0 ? pin : tailEnd
            ? ctx.Cosmetic("tip chamfer", pin,
                x => x.Chamfer(Edges.Of(Faces.Of("pin").Role(FaceRole.StartCap)), chamfer, "tip chamfer")
                      .Chamfer(Edges.Of(Faces.Of("pin").Role(FaceRole.EndCap)), chamfer, "tip chamfer"))
            : ctx.Cosmetic("tip chamfer", pin, x => x.Chamfer(Edges.Of(Faces.Of("pin").Role(FaceRole.StartCap)), chamfer, "tip chamfer"));

        // With bent feet, row r's whole pin swept from its tip round into a foot along dir.
        Func<int, int, Solid>? bentLead = null;
        Angle Turn(int dir) => Angle.Deg(dir > 0 ? 90 : -90);

        // Each row's pin without its foot: built at the origin, a right-angle one at its row.
        var rowPins = new Solid[rows];
        double yBack = 0, yFront = 0, top;
        if (!angled)
        {
            top = standoff + height;
            body = Feature.Extrude(Insulator(0, Y), Workplane.XY.Offset(standoff), height, new ExtrudeOptions(Name: "body"));
            for (int r = 0; r < rows; r++)
            {
                if (!smtRow[r])
                {
                    rowPins[r] = Feature.Extrude(Profile.Rect(s, s), Workplane.XY.Offset(-tail), tail + top + mating,
                        new ExtrudeOptions(StartEdges: chamfer > 0 ? tip : null, EndEdges: chamfer > 0 ? tip : null, Name: "pin"));
                    continue;
                }

                // A post down to the foot; the foot is added for each direction it runs.
                rowPins[r] = Feature.Extrude(Profile.Rect(s, s), Workplane.XY.Offset(s), top + mating - s,
                    new ExtrudeOptions(EndEdges: chamfer > 0 ? tip : null, Name: "pin"));
            }

            double tipZ = top + mating;
            bentLead = (r, dir) => TipChamfered(Feature.Sweep(Profile.Rect(s, s),
                PlanarPath.Begin(Workplane.YZ, new Vec2(0, tipZ), new Vec2(0, -1)).Line(tipZ - legEnd).Arc(footBend, Turn(dir)).Line(foot - footBend), "pin"), false);
        }
        else
        {
            // Lying on its side behind the holes: the rows stacked up, the first lowest.
            yBack = Y(0) + offset;
            yFront = yBack + height;
            top = standoff + width;
            double vCentre = standoff + (width / 2);
            double Height(int r) => vCentre - Y(r);
            body = Feature.Extrude(Insulator(vCentre, Height), Workplane.XZ.Offset(-yFront), height, new ExtrudeOptions(Name: "body"));
            for (int r = 0; r < rows; r++)
            {
                double h = Height(r);
                if (smtRow[r] && h - bend - legEnd < -1e-9)
                {
                    throw new ArgumentException($"{kind}: row {r + 1}'s bend ({bend}) must turn down above its foot ({h:0.###} up, the foot {s} thick{(footBend > 0 ? $", bent {footBend}" : "")}): raise the body or tighten the bends.");
                }

                rowPins[r] = TipChamfered(Feature.Sweep(Profile.Rect(s, s), RaPath(r), "pin"), !smtRow[r]);
                top = Math.Max(top, h + (s / 2));
            }

            // From the mating tip back level, round the bend and down into the tail, or down to
            // the foot (or its bend) on the board; built at x = 0.
            PlanarPath RaPath(int r)
            {
                double h = Height(r), yt = Y(r), down = smtRow[r] ? h - bend - legEnd : h - bend + tail;
                PlanarPath path = PlanarPath.Begin(Workplane.YZ, new Vec2(yFront + mating, h), new Vec2(-1, 0))
                    .Line(yFront + mating - (yt + bend)).Arc(bend, Angle.Deg(90));
                return down > 1e-9 ? path.Line(down) : path;
            }

            bentLead = (r, dir) => TipChamfered(Feature.Sweep(Profile.Rect(s, s), RaPath(r).Arc(footBend, Turn(dir)).Line(foot - footBend), "pin"), false);
        }

        // The locating pegs: cylinders down from the insulator's underside, within its outline and
        // clear in plan of every post, leg and foot.
        double pegBottom = 0;
        for (int i = 0; i < (Pegs?.Count ?? 0); i++)
        {
            HeaderPeg peg = Pegs![i];
            string label = $"peg {i + 1}";
            double d = ctx.Positive($"{label} diameter", peg.Diameter), len = ctx.Positive($"{label} length", peg.Length);
            double pc = peg.TipChamfer is Dim tc ? ctx.Use($"{label} tip chamfer", tc, DimensionUnit.Millimetre) : 0;
            (double x0, double x1, double y0, double y1) = angled ? (-length / 2, length / 2, yBack, yFront) : (-length / 2, length / 2, -width / 2, width / 2);
            if (pc < 0 || !(pc < Math.Min(d / 2, len)) || peg.X - (d / 2) < x0 - 1e-9 || peg.X + (d / 2) > x1 + 1e-9 || peg.Y - (d / 2) < y0 - 1e-9 || peg.Y + (d / 2) > y1 + 1e-9)
            {
                throw new ArgumentException($"{kind}: {label} (ø{d} at {peg.X}, {peg.Y}) must lie under the insulator, its chamfer ({pc}) under its radius and length.");
            }

            // The distance in plan from the peg's centre to a rectangle.
            double Clearance(double ax, double ay, double bx, double by)
            {
                double dx = Math.Max(Math.Max(ax - peg.X, peg.X - bx), 0), dy = Math.Max(Math.Max(ay - peg.Y, peg.Y - by), 0);
                return Math.Sqrt((dx * dx) + (dy * dy));
            }

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    double px = X(c), py = Y(r), near = Clearance(px - (s / 2), py - (s / 2), px + (s / 2), py + (s / 2));
                    if (smtRow[r])
                    {
                        int dir = FootDir(r, c);
                        near = Math.Min(near, Clearance(px - (s / 2), dir > 0 ? py - (s / 2) : py - foot, px + (s / 2), dir > 0 ? py + foot : py + (s / 2)));
                    }

                    if (!(near > d / 2))
                    {
                        throw new ArgumentException($"{kind}: {label} (ø{d} at {peg.X}, {peg.Y}) runs into the pin at column {c + 1}, row {r + 1}.");
                    }
                }
            }

            Solid pegSolid = Feature.Extrude(Profile.Circle(d / 2, new Vec2(peg.X, peg.Y)), Workplane.XY.Offset(standoff - len), len,
                new ExtrudeOptions(StartEdges: pc > 0 ? EdgeTreatment.Chamfer(pc) : null, Name: "peg"));
            body = body.Union(pegSolid);
            pegBottom = Math.Min(pegBottom, standoff - len);
        }

        // The pick-and-place cap: a flat plate over the posts, on a stem or resting on their tips.
        Solid? cap = null;
        double capTop = 0, capHalfX = 0, capHalfY = 0;
        if (CapLength is not null || CapWidth is not null || CapHeight is not null || CapThickness is not null || CapStemWidth is not null)
        {
            if (angled || CapLength is null || CapWidth is null || CapHeight is null)
            {
                throw new ArgumentException($"{kind}: a pick-and-place cap goes on a vertical header, with its length, width and height.");
            }

            double cl = ctx.Positive("cap length", CapLength.Value), cw = ctx.Positive("cap width", CapWidth.Value), ch = ctx.Positive("cap height", CapHeight.Value);
            double tips = mating;
            capTop = top + ch;
            double? stem = CapStemWidth is Dim sw ? ctx.Positive("cap stem width", sw) : null;
            double ct = stem is null
                ? ctx.Use("cap thickness", CapThickness, ch - mating, "resting on the posts' tips")
                : ctx.Use("cap thickness", CapThickness, 1.0, "typical cap plate");
            if (!(ct > 0) || !(ct < ch) || !(ch > tips) || (stem is null && !(ch - ct <= tips + 1e-9)) || (stem is double st && !(st <= cw + 1e-9)))
            {
                throw new ArgumentException($"{kind}: the cap ({ch} up, {ct} thick) must stand above the posts' tips ({tips}) and rest on them or on a stem no wider than itself.");
            }

            Profile Holed(double w)
            {
                Profile outline = Profile.Rect(cl, w);
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        if (Math.Abs(X(c)) + (s / 2) < cl / 2 && Math.Abs(Y(r)) + (s / 2) < w / 2)
                        {
                            outline = outline.Subtract(Profile.Rect(s, s, new Vec2(X(c), Y(r))));
                        }
                    }
                }

                return outline;
            }

            // The plate, with the posts' ends in it where they reach it; the stem, holed for them.
            double plateBottom = capTop - ct, tipZ = top + mating;
            double holedTo = Math.Max(plateBottom, tipZ);
            cap = Primitives.Box(new Vec3(-cl / 2, -cw / 2, holedTo), new Vec3(cl / 2, cw / 2, capTop), name: "cap");
            if (holedTo > plateBottom + 1e-9)
            {
                cap = Feature.Extrude(Holed(cw), Workplane.XY.Offset(plateBottom), holedTo - plateBottom, new ExtrudeOptions(Name: "cap")).Union(cap);
            }

            if (stem is double stw)
            {
                cap = cap.Union(Feature.Extrude(Holed(stw), Workplane.XY.Offset(top), plateBottom - top, new ExtrudeOptions(Name: "cap stem")));
            }

            capHalfX = cl / 2;
            capHalfY = cw / 2;
        }

        // Number the places and put a pin in each.
        string suffix = !anySmt ? "" : anyTh ? "-MIX" : "-SMD";
        string name = Name ?? string.Create(CultureInfo.InvariantCulture,
            $"{kind}{rows}X{cols:00}P{Math.Round(pitch * 100):0}{(angled ? "R" : "V")}{suffix}");
        var part = new Part(name).Add("body", body, ctx.Palette.Epoxy);
        if (cap is not null)
        {
            part = part.Add("cap", cap, ctx.Palette.Epoxy);
        }

        var pins = new List<(int Number, Solid Solid, TerminalSpec Spec)>();
        Appearance plating = PinColour ?? ctx.Palette.Gold;

        // Two finishes: each pin cut where it leaves the insulator, the pieces painted and joined
        // again. CutPlane keeps the side away from the normal.
        Solid Finish(Solid whole)
        {
            if (MatingColour is null && TailColour is null)
            {
                return whole;
            }

            (Vec3 Out, Vec3 Back, Vec3 Along) cuts = angled
                ? (new Vec3(0, yFront, 0), new Vec3(0, yBack, 0), Vec3.UnitY)
                : (new Vec3(0, 0, top), new Vec3(0, 0, standoff), Vec3.UnitZ);
            Solid matingPart = whole.CutPlane(cuts.Out, -cuts.Along).Paint(Faces.All, MatingColour ?? plating);
            Solid inside = whole.CutPlane(cuts.Out, cuts.Along);
            Solid tailPart = inside.CutPlane(cuts.Back, cuts.Along).Paint(Faces.All, TailColour ?? plating);
            Solid held = inside.CutPlane(cuts.Back, -cuts.Along).Paint(Faces.All, plating);
            return held.Union(matingPart).Union(tailPart);
        }

        // Row r's whole pin with its foot running along dir (0 for a through-hole row), finished;
        // made once for each row and direction.
        var leads = new Dictionary<(int Row, int Dir), Solid>();
        Solid Lead(int r, int dir)
        {
            if (!leads.TryGetValue((r, dir), out Solid? lead))
            {
                lead = Finish(!smtRow[r] ? rowPins[r] : footBend > 0 ? bentLead!(r, dir) : rowPins[r].Union(Foot(angled ? Y(r) : 0, dir)));
                leads[(r, dir)] = lead;
            }

            return lead;
        }

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                int number = Numbering == HeaderNumbering.AlongRows ? (r * cols) + c + 1 : (c * rows) + r + 1;
                string pin = number.ToString(CultureInfo.InvariantCulture);
                double x = X(c), y = Y(r);

                // A right-angle pin is built at its row; the others at the origin.
                Solid solid = Lead(r, smtRow[r] ? FootDir(r, c) : 0).Translated(new Vec3(x, angled ? 0 : y, 0));
                IReadOnlyList<Vec2>? contact = smtRow[r] ? null : [new(x - (s / 2), y - (s / 2)), new(x + (s / 2), y - (s / 2)), new(x + (s / 2), y + (s / 2)), new(x - (s / 2), y + (s / 2))];
                pins.Add((number, solid, new TerminalSpec(pin, $"pin{pin}", Contact: contact)));
            }
        }

        var terminals = new List<TerminalSpec>();
        foreach ((_, Solid solid, TerminalSpec spec) in pins.OrderBy(p => p.Number))
        {
            part = part.Add(spec.Body, solid, plating);
            terminals.Add(spec);
        }

        double halfX = Math.Max(Math.Max(length, spanX) / 2, capHalfX);
        double yMin, yMax, zMax;
        double reachLo = Enumerable.Range(0, rows).Min(r => Reach(r).Lo), reachHi = Enumerable.Range(0, rows).Max(r => Reach(r).Hi);
        if (angled)
        {
            (yMin, yMax, zMax) = (reachLo, Math.Max(yFront + mating, reachHi), top);
        }
        else
        {
            double halfY = Math.Max(Math.Max(width, spanY) / 2, capHalfY);
            (yMin, yMax, zMax) = (Math.Min(-halfY, reachLo), Math.Max(halfY, reachHi), Math.Max(top + mating, capTop));
        }

        return new PackageBuild(part, new Envelope(new Box3(new Vec3(-halfX, yMin, Math.Min(-tail, pegBottom)), new Vec3(halfX, yMax, zMax))), terminals);
    }
}
