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

    /// <summary>The depth of the breakaway notches between columns (default 0.25; 0 for none).</summary>
    public Dim? NotchDepth { get; init; }

    /// <summary>How pins are numbered across several rows (default across the rows).</summary>
    public HeaderNumbering Numbering { get; init; }

    /// <summary>The posts' plating (default the palette's gold).</summary>
    public Appearance? PinColour { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        string kind = Family;
        int rows = Rows, cols = PinsPerRow;
        bool smt = Mount == HeaderMount.SurfaceMount, angled = Style == HeaderStyle.RightAngle;
        if (rows < 1 || cols < 1)
        {
            throw new ArgumentException($"{kind}: give at least one row ({rows}) of at least one pin ({cols}).");
        }

        if (smt && (angled || rows > 2))
        {
            throw new ArgumentException($"{kind}: surface-mount headers are made vertical, in one or two rows.");
        }

        double pitch = ctx.Use("pitch", Pitch, 2.54, "0.1 in");
        double rowPitch = rows > 1 ? ctx.Use("row pitch", RowPitch, pitch, "the pitch") : pitch;
        double s = ctx.Use("pin size", PinSize, 0.64, "0.025 in square post");
        double chamfer = ctx.Use("tip chamfer", TipChamfer, 0.15, "typical post lead-in");
        double length = ctx.Use("body length", BodyLength, ChipLed.Round2(cols * pitch), "one pitch per pin");
        double width = ctx.Use("body width", BodyWidth, ChipLed.Round2(rows * rowPitch), "one row pitch per row");
        double height = ctx.Use("body height", BodyHeight, 2.54, "typical insulator");
        double standoff = ctx.Use("body standoff", BodyStandoff, smt ? s : 0, smt ? "on the feet" : "on the board");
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
        if (smt)
        {
            if (TailLength is not null || TailOffset is not null || BendRadius is not null)
            {
                throw new ArgumentException($"{kind}: a surface-mount header has no tails or bends.");
            }

            if (standoff < s - 1e-9)
            {
                throw new ArgumentException($"{kind}: a surface-mount header's insulator ({standoff} up) must clear its feet ({s} thick).");
            }

            double edge = (width / 2) - (rows == 1 ? 0 : rowPitch / 2);
            foot = ctx.Use("foot length", FootLength, ChipLed.Round2(edge + 1.0), "1.0 past the insulator");
            if (!(foot > edge) || !(foot > s / 2))
            {
                throw new ArgumentException($"{kind}: the feet ({foot} from the posts' centres) must run out past the insulator ({edge:0.###}).");
            }
        }
        else
        {
            if (FootLength is not null)
            {
                throw new ArgumentException($"{kind}: a through-hole header has no feet.");
            }

            tail = ctx.Use("tail length", TailLength, 3.0, "typical tail");
            if (!(tail > chamfer))
            {
                throw new ArgumentException($"{kind}: the tails ({tail}) must run below the board past their chamfer ({chamfer}).");
            }

            if (angled)
            {
                offset = ctx.Use("tail offset", TailOffset, 1.5, "typical right-angle header");
                bend = ctx.Use("bend radius", BendRadius, s, "the post's side");
                if (!(bend > s / 2) || !(bend <= offset - (s / 2) + 1e-9) || (rows > 1 && !(bend < rowPitch - (s / 2))))
                {
                    throw new ArgumentException($"{kind}: the bends ({bend}) must be wider than half the post ({s / 2}), clear of the insulator ({offset} behind the tails) and of the next row.");
                }
            }
            else if (TailOffset is not null || BendRadius is not null)
            {
                throw new ArgumentException($"{kind}: only a right-angle header has a tail offset or bend radius.");
            }
        }

        // The grid: column c at x, row r at y (row 0 at +Y).
        double X(int c) => (c - ((cols - 1) / 2.0)) * pitch;
        double Y(int r) => (((rows - 1) / 2.0) - r) * rowPitch;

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

        var tip = EdgeTreatment.Chamfer(chamfer);
        Solid body;
        var rowPins = new Solid[rows];
        double yBack = 0, yFront = 0, top;
        if (!angled)
        {
            top = standoff + height;
            body = Feature.Extrude(Insulator(0, Y), Workplane.XY.Offset(standoff), height, new ExtrudeOptions(Name: "body"));
            for (int r = 0; r < rows; r++)
            {
                if (!smt)
                {
                    rowPins[r] = Feature.Extrude(Profile.Rect(s, s), Workplane.XY.Offset(-tail), tail + top + mating,
                        new ExtrudeOptions(StartEdges: chamfer > 0 ? tip : null, EndEdges: chamfer > 0 ? tip : null, Name: "pin"));
                    continue;
                }

                // A post down to the foot, the foot running out from under it.
                double dir = rows == 1 ? 1 : (r == 0 ? 1 : -1);
                Solid post = Feature.Extrude(Profile.Rect(s, s), Workplane.XY.Offset(s), top + mating - s,
                    new ExtrudeOptions(EndEdges: chamfer > 0 ? tip : null, Name: "pin"));
                double y0 = dir > 0 ? -s / 2 : -foot, y1 = dir > 0 ? foot : s / 2;
                rowPins[r] = post.Union(Primitives.Box(new Vec3(-s / 2, y0, 0), new Vec3(s / 2, y1, s), name: "foot"));
            }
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
                // From the mating tip back level, round the bend and down into the tail; built at x = 0.
                double h = Height(r), yt = Y(r);
                PlanarPath path = PlanarPath.Begin(Workplane.YZ, new Vec2(yFront + mating, h), new Vec2(-1, 0))
                    .Line(yFront + mating - (yt + bend)).Arc(bend, Angle.Deg(90)).Line(h - bend + tail);
                Solid pin = Feature.Sweep(Profile.Rect(s, s), path, "pin");
                if (chamfer > 0)
                {
                    pin = ctx.Cosmetic("tip chamfer", pin,
                        x => x.Chamfer(Edges.Of(Faces.Of("pin").Role(FaceRole.StartCap)), chamfer, "tip chamfer")
                              .Chamfer(Edges.Of(Faces.Of("pin").Role(FaceRole.EndCap)), chamfer, "tip chamfer"));
                }

                rowPins[r] = pin;
                top = Math.Max(top, h + (s / 2));
            }
        }

        // Number the places and put a pin in each.
        string name = Name ?? string.Create(CultureInfo.InvariantCulture,
            $"{kind}{rows}X{cols:00}P{Math.Round(pitch * 100):0}{(angled ? "R" : "V")}{(smt ? "-SMD" : "")}");
        var part = new Part(name).Add("body", body, ctx.Palette.Epoxy);
        var pins = new List<(int Number, Solid Solid, TerminalSpec Spec)>();
        Appearance plating = PinColour ?? ctx.Palette.Gold;
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                int number = Numbering == HeaderNumbering.AlongRows ? (r * cols) + c + 1 : (c * rows) + r + 1;
                string pin = number.ToString(CultureInfo.InvariantCulture);
                double x = X(c), y = Y(r);
                Solid solid = rowPins[r];
                if (smt && rows == 1 && c % 2 == 1)
                {
                    solid = solid.Mirrored(Vec3.Zero, Vec3.UnitY);
                }

                // A right-angle pin is built at its row; the others at the origin.
                solid = solid.Translated(new Vec3(x, angled ? 0 : y, 0));
                IReadOnlyList<Vec2>? contact = smt ? null : [new(x - (s / 2), y - (s / 2)), new(x + (s / 2), y - (s / 2)), new(x + (s / 2), y + (s / 2)), new(x - (s / 2), y + (s / 2))];
                pins.Add((number, solid, new TerminalSpec(pin, $"pin{pin}", Contact: contact)));
            }
        }

        var terminals = new List<TerminalSpec>();
        foreach ((_, Solid solid, TerminalSpec spec) in pins.OrderBy(p => p.Number))
        {
            part = part.Add(spec.Body, solid, plating);
            terminals.Add(spec);
        }

        double halfX = Math.Max(length, spanX) / 2;
        double yMin, yMax, zMax;
        if (angled)
        {
            (yMin, yMax, zMax) = (Y(rows - 1) - (s / 2), yFront + mating, top);
        }
        else
        {
            double halfY = Math.Max(width, spanY) / 2;
            if (smt)
            {
                halfY = Math.Max(halfY, (rows == 1 ? 0 : rowPitch / 2) + foot);
            }

            (yMin, yMax, zMax) = (-halfY, halfY, top + mating);
        }

        return new PackageBuild(part, new Envelope(new Box3(new Vec3(-halfX, yMin, -tail), new Vec3(halfX, yMax, zMax))), terminals);
    }
}
