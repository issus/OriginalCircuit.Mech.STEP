using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>How a flange-mount (TO-220) package sits on the board.</summary>
public enum TabMount
{
    /// <summary>Standing up, its leads running down into the board.</summary>
    Vertical,

    /// <summary>Lying tab-down on the board, its leads bent 90° down into it.</summary>
    Horizontal,
}

/// <summary>
/// One row of a <see cref="To220"/>'s lead holes. A row's leads are formed alike; which places
/// belong to which row is <see cref="To220.PlaceRows"/>.
/// </summary>
public sealed record TabLeadRow
{
    /// <summary>
    /// Vertical: the row's hole line from the tab's back (default the leads' own line,
    /// <see cref="To220.LeadOffset"/>, so straight). Any other offset jogs the leads forward (more)
    /// or back (less) on the way down.
    /// </summary>
    public Dim? Offset { get; init; }

    /// <summary>Vertical: how far the jog drops, from where it leaves the leads' line to where the lead runs straight down again (default <see cref="To220.JogLength"/>).</summary>
    public Dim? JogLength { get; init; }

    /// <summary>Horizontal: from the body's lead end to the centre line of the leads' run down into the board.</summary>
    public Dim? BendDistance { get; init; }

    /// <summary>Vertical: this row's lead length below the body (default <see cref="To220.L"/>).</summary>
    public Dim? L { get; init; }
}

/// <summary>
/// Flange-mount through-hole packages, TO-220 and its many-lead kin (TI KV, NDH, NEB): a metal
/// tab with a mounting hole standing above a moulded body, and a row of flat leads out of the
/// body's bottom, straight, jogged into staggered rows, or bent over for horizontal mounting.
/// </summary>
/// <remarks>
/// <para>
/// The leads run along X, pin 1 at −X seen from the front (the moulding's face, the tab behind
/// it). The places are numbered 1 to <see cref="Places"/> left to right; an omitted place keeps
/// its number. Z = 0 is the board.
/// </para>
/// <para>
/// Vertical (the default), the tab's back faces +Y and the origin is the centre of the row on the
/// leads' own line at the board: the leads leave the body's bottom <see cref="LeadOffset"/> in
/// front of the tab's back. The body's bottom stands <see cref="BodyStandoff"/> above the board,
/// the moulding <see cref="D"/> − <see cref="H1"/> tall and the tab <see cref="D"/>. A row whose
/// hole line (<see cref="TabLeadRow.Offset"/>) is off the leads' line is jogged: each lead runs
/// straight down <see cref="JogStart"/>, crosses over to the hole line in an S of two bends of
/// <see cref="BendRadius"/> and a straight run, dropping <see cref="TabLeadRow.JogLength"/>, and
/// runs straight down again.
/// </para>
/// <para>
/// Horizontal, the part lies on the tab's back at Z = 0, its tab toward +Y and its leads toward
/// −Y, the origin the centre of the row at the body's lead end. Each lead runs level out of the
/// body <see cref="LeadOffset"/> above the board, bends down round <see cref="BendRadius"/> with
/// its centre line <see cref="TabLeadRow.BendDistance"/> from the body, and runs
/// <see cref="TailLength"/> below the board.
/// </para>
/// <para>
/// With a <see cref="ShoulderWidth"/>, each lead is that wide for <see cref="ShoulderLength"/>
/// below the body; a vertical part stands on the shoulders by default. Each terminal's seating
/// contact is its lead's section where it passes through the board.
/// </para>
/// </remarks>
public sealed record To220 : PackageTemplate
{
    /// <summary>The family name (default "TO-220").</summary>
    public string Kind { get; init; } = "TO-220";

    /// <inheritdoc/>
    public override string Family => Kind;

    /// <summary>Vertical or horizontal (default vertical).</summary>
    public TabMount Mount { get; init; }

    /// <summary>The number of lead places along the row (default 3).</summary>
    public int Places { get; init; } = 3;

    /// <summary>Places with no lead, numbered from 1 (default none); the others keep their numbers.</summary>
    public IReadOnlyList<int>? Omitted { get; init; }

    /// <summary>E: the body's and tab's width along the row (default 10.16).</summary>
    public Dim? E { get; init; }

    /// <summary>D: from the body's bottom to the tab's top (default 15.24).</summary>
    public Dim? D { get; init; }

    /// <summary>H1: the bare tab above the moulding (default 6.35).</summary>
    public Dim? H1 { get; init; }

    /// <summary>A: the body's thickness from the tab's back to the moulding's face (default 4.57).</summary>
    public Dim? A { get; init; }

    /// <summary>F: the tab's thickness (default 1.27).</summary>
    public Dim? TabThickness { get; init; }

    /// <summary>ØP: the mounting hole's diameter (default 3.84; 0 for none).</summary>
    public Dim? HoleDiameter { get; init; }

    /// <summary>Q: the mounting hole's centre below the tab's top (default 2.79).</summary>
    public Dim? HoleOffset { get; init; }

    /// <summary>The chamfer along the moulding's top front edge (default min(0.6, a quarter of the moulding's thickness)).</summary>
    public Dim? TopChamfer { get; init; }

    /// <summary>e: the pitch between lead places (default 2.54).</summary>
    public Dim? Pitch { get; init; }

    /// <summary>b: the lead width, along the row (default 0.81).</summary>
    public Dim? LeadWidth { get; init; }

    /// <summary>c: the lead thickness (default 0.46).</summary>
    public Dim? LeadThickness { get; init; }

    /// <summary>b1: the leads' shoulder width just below the body (default none: as wide as the lead).</summary>
    public Dim? ShoulderWidth { get; init; }

    /// <summary>L1: the shoulders' length below the body (required with <see cref="ShoulderWidth"/>).</summary>
    public Dim? ShoulderLength { get; init; }

    /// <summary>From the tab's back to the leads' centre line where they leave the body (default 2.54).</summary>
    public Dim? LeadOffset { get; init; }

    /// <summary>Vertical: L, the leads' length below the body's bottom (default 13.5).</summary>
    public Dim? L { get; init; }

    /// <summary>Vertical: the body's bottom above the board (default on the shoulders, else the jogs' ends, else 0).</summary>
    public Dim? BodyStandoff { get; init; }

    /// <summary>Vertical: how far the leads run straight below the body before a jog (default 3.5).</summary>
    public Dim? JogStart { get; init; }

    /// <summary>Vertical: how far a jog drops (default 2.0).</summary>
    public Dim? JogLength { get; init; }

    /// <summary>The radius of every bend, at the lead's centre line (default twice the lead's thickness).</summary>
    public Dim? BendRadius { get; init; }

    /// <summary>Horizontal: the leads below the board (default 5.0).</summary>
    public Dim? TailLength { get; init; }

    /// <summary>The rows of lead holes (default one row: vertical, straight; horizontal, bent 3.0 from the body).</summary>
    public IReadOnlyList<TabLeadRow>? Rows { get; init; }

    /// <summary>
    /// Each place's row, as an index into <see cref="Rows"/>, place 1 first (omitted places
    /// included; default every place in row 0, or with two rows the odd places in row 0 and the
    /// even in row 1).
    /// </summary>
    public IReadOnlyList<int>? PlaceRows { get; init; }

    private protected override PackageBuild Construct(BuildContext ctx)
    {
        string kind = Kind;
        bool flat = Mount == TabMount.Horizontal;
        int n = Places;
        if (n < 1)
        {
            throw new ArgumentException($"{kind}: give at least one lead place ({n}).");
        }

        HashSet<int> omitted = [.. Omitted ?? []];
        if (omitted.Any(p => p < 1 || p > n) || omitted.Count >= n)
        {
            throw new ArgumentException($"{kind}: omitted places must lie in 1 to {n} and leave a lead.");
        }

        IReadOnlyList<TabLeadRow> rows = Rows is { Count: > 0 } given ? given : [new TabLeadRow()];
        int[] placeRow = PlaceRows is { } pr ? [.. pr] : [.. Enumerable.Range(0, n).Select(i => rows.Count == 2 ? i % 2 : 0)];
        if (placeRow.Length != n || placeRow.Any(r => r < 0 || r >= rows.Count) || (PlaceRows is null && rows.Count > 2))
        {
            throw new ArgumentException($"{kind}: give each of the {n} places a row from 0 to {rows.Count - 1} (PlaceRows; required with more than two rows).");
        }

        if (flat && (L is not null || BodyStandoff is not null || JogStart is not null || JogLength is not null || rows.Any(r => r.Offset is not null || r.JogLength is not null || r.L is not null)))
        {
            throw new ArgumentException($"{kind}: a horizontal part has no L, standoff or jogs; give its rows' bend distances and its tail length.");
        }

        if (!flat && (TailLength is not null || rows.Any(r => r.BendDistance is not null)))
        {
            throw new ArgumentException($"{kind}: a vertical part's leads run straight down: give its rows' hole offsets, not bend distances or a tail length.");
        }

        // The body.
        double e = ctx.Use("E", E, 10.16, "typical TO-220");
        double d = ctx.Use("D", D, 15.24, "typical TO-220");
        double h1 = ctx.Use("H1", H1, 6.35, "typical TO-220");
        double a = ctx.Use("A", A, 4.57, "typical TO-220");
        double f = ctx.Use("F", TabThickness, 1.27, "typical TO-220");
        double hole = ctx.Use("ØP", HoleDiameter, 3.84, "typical TO-220");
        double q = hole > 0 ? ctx.Use("Q", HoleOffset, 2.79, "typical TO-220") : 0;
        double mould = d - h1, front = a - f;
        double chamfer = ctx.Use("top chamfer", TopChamfer, Math.Min(0.6, front / 4), "a small chamfer");
        if (!(e > 0) || !(h1 > 0) || !(mould > 0) || !(f > 0) || !(front > 0) || chamfer < 0 || !(chamfer < Math.Min(front, mould) / 2)
            || hole < 0 || (hole > 0 && (!(q - (hole / 2) > 0) || !(q + (hole / 2) <= h1 + 1e-9))))
        {
            throw new ArgumentException($"{kind}: the tab ({f} thick, {h1} bare of {d}) must stand above a moulding thicker than itself (A {a}), the hole (ø{hole} at {q}) within its bare part, the chamfer ({chamfer}) small.");
        }

        // The leads.
        double pitch = ctx.Use("e", Pitch, 2.54, "0.1 in");
        double b = ctx.Use("b", LeadWidth, 0.81, "typical TO-220");
        double c = ctx.Use("c", LeadThickness, 0.46, "typical TO-220");
        double o = ctx.Use("lead offset", LeadOffset, 2.54, "typical TO-220");
        double b1 = ShoulderWidth is Dim sw ? ctx.Positive("b1", sw) : b;
        double l1 = 0;
        if (ShoulderWidth is not null)
        {
            l1 = ctx.Positive("L1", ShoulderLength ?? throw new ArgumentException($"{kind}: give the shoulders' length (L1) with their width."));
        }
        else if (ShoulderLength is not null)
        {
            throw new ArgumentException($"{kind}: give the shoulders' width (b1) with their length.");
        }

        double half = (n - 1) * pitch / 2;
        if (!(b < pitch) || !(b1 >= b) || !(b1 < pitch) || !(half + (b1 / 2) <= e / 2 + 1e-9) || !(o - (c / 2) > f) || !(o + (c / 2) < a))
        {
            throw new ArgumentException($"{kind}: the leads ({b} wide, shoulders {b1}, at {pitch}) must stand apart within the body's width ({e}), and leave it in front of the tab ({o} from its back, the tab {f} thick, the body {a}).");
        }

        double bend = ctx.Use("bend radius", BendRadius, Math.Round(2 * c, 3), "twice the lead's thickness");
        if (!(bend > c / 2))
        {
            throw new ArgumentException($"{kind}: the bends ({bend}) must be wider than half the lead ({c / 2}).");
        }

        double X(int place) => ((place - 1) * pitch) - half;

        // The body built in its own frame: the tab's back at y = o, the leads' line at y = 0, the
        // body's bottom at z = 0; placed on the board at the end.
        Solid moulding = Primitives.Box(new Vec3(-e / 2, o - a, 0), new Vec3(e / 2, o - f, mould), name: "body");
        if (chamfer > 0)
        {
            moulding = ctx.Cosmetic("top chamfer", moulding,
                s => s.Chamfer(Edges.Between(Faces.Of("body").Normal(-Vec3.UnitY), Faces.Of("body").Normal(Vec3.UnitZ)), chamfer, "top chamfer"));
        }

        Solid tab = Primitives.Box(new Vec3(-e / 2, o - f, 0), new Vec3(e / 2, o, d), name: "tab");
        if (hole > 0)
        {
            // The cylinder runs along its frame's Z: here Y, through the tab.
            var axis = new Frame(new Vec3(0, o - f - 0.1, d - q), Vec3.UnitZ, Vec3.UnitX, Vec3.UnitY);
            tab = tab.Subtract(Primitives.Cylinder(hole / 2, f + 0.2, axis, "mounting hole"));
        }

        // Each row's lead, built at x = 0, and where it passes through the board.
        double standoff = 0, tail = 0;
        var leads = new Solid[rows.Count];
        var through = new double[rows.Count];
        var length = new double[rows.Count];
        Solid Shouldered(Solid lead) => b1 > b + 1e-9 ? lead.Union(Primitives.Box(new Vec3(-b1 / 2, -c / 2, -l1), new Vec3(b1 / 2, c / 2, 0), name: "shoulder")) : lead;
        if (!flat)
        {
            double jogStart = 0, deepest = 0;
            var shift = new double[rows.Count];
            var jogs = new (LeadJoggle Joggle, double Drop)?[rows.Count];
            bool anyJog = false;
            for (int r = 0; r < rows.Count; r++)
            {
                string label = rows.Count > 1 ? $"row {r + 1} " : "";
                double offset = rows[r].Offset is Dim off ? ctx.Use($"{label}hole offset", off) : o;
                shift[r] = o - offset;
                length[r] = ctx.Use($"{label}L", rows[r].L ?? L, 13.5, "typical TO-220");
                if (Math.Abs(shift[r]) > 1e-9)
                {
                    if (!anyJog)
                    {
                        jogStart = ctx.Use("jog start", JogStart, 3.5, "typical formed TO-220");
                        anyJog = true;
                    }

                    double drop = ctx.Use($"{label}jog length", rows[r].JogLength ?? JogLength, 2.0, "typical formed TO-220");
                    LeadJoggle j = LeadJoggle.Within(shift[r], bend, drop)
                        ?? throw new ArgumentException($"{kind}: {label}jog of {Math.Abs(shift[r]):0.###} cannot drop as little as {drop} round bends of {bend}: lengthen the jog or tighten the bends.");
                    jogs[r] = (j, drop);
                    deepest = Math.Max(deepest, jogStart + drop);
                }
            }

            standoff = ctx.Use("body standoff", BodyStandoff, b1 > b + 1e-9 ? l1 : deepest,
                b1 > b + 1e-9 ? "on the shoulders" : anyJog ? "the board at the jogs' ends" : "on the board");
            if (standoff < 0 || (b1 > b + 1e-9 && (standoff < l1 - 1e-9 || (anyJog && l1 > jogStart + 1e-9))) || standoff < deepest - 1e-9)
            {
                throw new ArgumentException($"{kind}: the body ({standoff} up) must stand on or above its shoulders ({l1}) and the jogs' ends ({deepest:0.###}), the jogs below the shoulders ({jogStart}).");
            }

            for (int r = 0; r < rows.Count; r++)
            {
                if (!(length[r] > standoff))
                {
                    throw new ArgumentException($"{kind}: row {r + 1}'s leads ({length[r]}) must reach through the board ({standoff} below the body).");
                }

                PlanarPath path = PlanarPath.Begin(Workplane.YZ, new Vec2(0, 0), new Vec2(0, -1));
                if (jogs[r] is (LeadJoggle j, double drop))
                {
                    // Heading down, a counter-clockwise turn swings the lead toward +Y (back).
                    double toward = Math.Sign(shift[r]);
                    if (jogStart > 1e-9)
                    {
                        path = path.Line(jogStart);
                    }

                    path = path.Arc(bend, Angle.Rad(toward * j.Angle));
                    if (j.Run > 1e-9)
                    {
                        path = path.Line(j.Run);
                    }

                    path = path.Arc(bend, Angle.Rad(-toward * j.Angle)).Line(length[r] - jogStart - drop);
                }
                else
                {
                    path = path.Line(length[r]);
                }

                leads[r] = Shouldered(Feature.Sweep(Profile.Rect(c, b), path, "lead"));
                through[r] = shift[r];
            }
        }
        else
        {
            tail = ctx.Use("tail length", TailLength, 5.0, "typical horizontal TO-220");
            for (int r = 0; r < rows.Count; r++)
            {
                string label = rows.Count > 1 ? $"row {r + 1} " : "";
                double reach = rows[r].BendDistance is Dim bd ? ctx.Use($"{label}bend distance", bd) : ctx.Use($"{label}bend distance", null, 3.0, "typical horizontal TO-220");
                if (!(reach - bend >= l1 - 1e-9) || !(reach >= bend))
                {
                    throw new ArgumentException($"{kind}: {label}leads bend at {reach} from the body: past their bend ({bend}) and shoulders ({l1}).");
                }

                // Out of the body (down, in its own frame), round toward the tab's back (the board),
                // and on through it.
                PlanarPath path = PlanarPath.Begin(Workplane.YZ, new Vec2(0, 0), new Vec2(0, -1));
                if (reach - bend > 1e-9)
                {
                    path = path.Line(reach - bend);
                }

                path = path.Arc(bend, Angle.Deg(90)).Line(o + tail - bend);
                leads[r] = Shouldered(Feature.Sweep(Profile.Rect(c, b), path, "lead"));
                through[r] = -reach;
                length[r] = reach;
            }
        }

        // On the board: standing on the standoff, or turned onto the tab's back (its own −Y up, so
        // its leads run toward −Y and its tab toward +Y).
        Solid Place(Solid s) => flat ? s.Rotated(Vec3.Zero, Vec3.UnitX, Angle.Deg(-90)).Translated(new Vec3(0, 0, o)) : s.Translated(new Vec3(0, 0, standoff));

        int leadCount = n - omitted.Count;
        string name = Name ?? string.Create(CultureInfo.InvariantCulture, $"{kind}-{leadCount}{(flat ? "-H" : rows.Count > 1 || Math.Abs(through[0]) > 1e-9 ? "-F" : "")}");
        Part part = new Part(name).Add("body", Place(moulding), ctx.Palette.Epoxy).Add("tab", Place(tab), ctx.Palette.Tin);
        var terminals = new List<TerminalSpec>();
        for (int p = 1; p <= n; p++)
        {
            if (omitted.Contains(p))
            {
                continue;
            }

            int r = placeRow[p - 1];
            double x = X(p), y = through[r];
            string pin = p.ToString(CultureInfo.InvariantCulture);
            part = part.Add($"pin{pin}", Place(leads[r]).Translated(new Vec3(x, 0, 0)), ctx.Palette.Tin);

            // The lead's section at the board: b along the row, c across it.
            terminals.Add(new TerminalSpec(pin, $"pin{pin}", Contact:
                [new(x - (b / 2), y - (c / 2)), new(x + (b / 2), y - (c / 2)), new(x + (b / 2), y + (c / 2)), new(x - (b / 2), y + (c / 2))]));
        }

        double[] xs = [.. Enumerable.Range(1, n).Where(p => !omitted.Contains(p)).Select(X)];
        double halfX = Math.Max(e / 2, xs.Max(Math.Abs) + (b1 / 2));
        Box3 bounds;
        if (flat)
        {
            double far = Enumerable.Range(0, rows.Count).Where(r => placeRow.Select((row, i) => (row, i)).Any(t => t.row == r && !omitted.Contains(t.i + 1))).Max(r => length[r]);
            bounds = new Box3(new Vec3(-halfX, -far - (c / 2), -tail), new Vec3(halfX, d, a));
        }
        else
        {
            int[] used = [.. Enumerable.Range(0, rows.Count).Where(r => placeRow.Select((row, i) => (row, i)).Any(t => t.row == r && !omitted.Contains(t.i + 1)))];
            double yMin = Math.Min(o - a, used.Min(r => Math.Min(0, through[r])) - (c / 2));
            double yMax = Math.Max(o, used.Max(r => Math.Max(0, through[r])) + (c / 2));
            bounds = new Box3(new Vec3(-halfX, yMin, standoff - used.Max(r => length[r])), new Vec3(halfX, yMax, standoff + d));
        }

        return new PackageBuild(part, new Envelope(bounds), terminals);
    }

    /// <summary>A plain TO-220 (JEDEC TO-220AB) with straight leads at 2.54 at typical sizes.</summary>
    public static To220 Standard(int leads = 3) => new() { Places = leads };

    /// <summary>
    /// TI's KV (4040209/E, R-PZFM-T5): five leads at 1.70, pins 1, 3 and 5 jogged forward to a row
    /// 7.90–8.50 from the tab's back and pins 2 and 4 to one 3.91–4.52 from it. The jogs start
    /// 3.6 below the body (15.75–16.56 below the hole's centre); the far row's drops 1.6 (to
    /// 17.07–18.44 below the hole), the near row's, undimensioned, about 1.2. The leads reach
    /// 21.34 (pins 1, 3, 5) and 22.10 (pins 2, 4) min below the hole's centre.
    /// </summary>
    public static To220 TiKv() => new()
    {
        Places = 5, E = Dim.Range(9.65, 10.67), D = Dim.Range(14.22, 16.51), H1 = Dim.Range(5.84, 6.86), A = Dim.Range(4.40, 4.70),
        TabThickness = Dim.Range(1.14, 1.40), HoleDiameter = Dim.Range(3.71, 3.96), HoleOffset = Dim.Range(2.54, 3.05),
        Pitch = 1.70, LeadWidth = Dim.Range(0.75, 1.02), LeadThickness = Dim.Range(0.36, 0.61), LeadOffset = Dim.Range(2.03, 2.92),
        JogStart = 3.6, BendRadius = 0.5,
        Rows = [new TabLeadRow { Offset = Dim.Range(7.90, 8.50), JogLength = 1.6, L = 8.77 }, new TabLeadRow { Offset = Dim.Range(3.91, 4.52), JogLength = 1.2, L = 9.53 }],
    };

    /// <summary>
    /// TI's NDH0005D (TO-220-5, LM2596T): five leads at 1.70 leaving the body 2.67 from the tab's
    /// back, pins 1, 3 and 5 jogged forward to 8.24–8.70 and pins 2 and 4 to 4.47; both jogs
    /// start 3.60 below the body (15.80 below the hole's centre) and drop 2.08 (to 17.88), the leads
    /// running 3.40 on to their ends.
    /// </summary>
    public static To220 TiNdh() => new()
    {
        Places = 5, E = Dim.Range(10.03, 10.54, 10.16), D = 14.99, H1 = Dim.Range(6.10, 6.60), A = Dim.Range(4.44, 4.70),
        TabThickness = Dim.Range(1.22, 1.32), HoleDiameter = Dim.Range(3.79, 3.89), HoleOffset = Dim.Range(2.54, 3.04),
        Pitch = Dim.Range(1.57, 1.83, 1.70), LeadWidth = Dim.Range(0.76, 1.02), LeadThickness = Dim.Range(0.33, 0.63, 0.38), LeadOffset = 2.67,
        JogStart = 3.60, JogLength = 2.08, L = 9.08,
        Rows = [new TabLeadRow { Offset = Dim.Range(8.24, 8.70) }, new TabLeadRow { Offset = Dim.Range(4.24, 4.70) }],
    };

    /// <summary>
    /// TI's NEB0005E (TO-220-5, horizontal): lying on the tab, five leads at 1.70 leaving the body
    /// 2.67 above the board, pins 1, 3 and 5 bent down 14.30–14.81 from the hole's centre (2.36
    /// from the body) and pins 2 and 4 18.42–18.92 (6.48), 4.70–5.46 through the board. The far
    /// leads' 17–27° slope before their bend is drawn level here.
    /// </summary>
    public static To220 TiNebE() => new()
    {
        Mount = TabMount.Horizontal, Places = 5, E = Dim.Range(10.03, 10.54, 10.16), D = 14.99, H1 = Dim.Range(6.10, 6.60), A = Dim.Range(4.45, 4.70),
        TabThickness = Dim.Range(1.22, 1.32), HoleDiameter = Dim.Range(3.78, 3.89), HoleOffset = Dim.Range(2.54, 3.05),
        Pitch = Dim.Range(1.45, 1.96, 1.70), LeadWidth = Dim.Range(0.76, 1.02), LeadThickness = Dim.Range(0.35, 0.56, 0.38), LeadOffset = Dim.Range(2.29, 2.92, 2.67),
        BendRadius = Dim.Range(0.76, 1.27, 1.0), TailLength = Dim.Range(4.70, 5.46),
        Rows = [new TabLeadRow { BendDistance = 2.36 }, new TabLeadRow { BendDistance = 6.48 }],
    };

    /// <summary>TI's NEB0005B: <see cref="TiNebE"/> with the rows the other way round, pins 2 and 4 bent nearer the body.</summary>
    public static To220 TiNebB() => TiNebE() with { PlaceRows = [1, 0, 1, 0, 1] };
}
