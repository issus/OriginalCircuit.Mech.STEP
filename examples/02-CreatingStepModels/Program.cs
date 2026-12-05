// Creating STEP models from scratch
// =================================
// This example builds valid STEP files programmatically. It starts with the modelling kernel —
// exact solids, coloured bodies, sketch-based features and a complete AP214 export — then shows the lower-level
// StepBuilder and the raw entity API. Everything is written to disk and reloaded to prove it
// parses back.
//
//   OriginalCircuit.Mech.STEP.Modeling — Primitives, Solid, Part, Appearance (exact B-rep kernel)
//   OriginalCircuit.Mech.STEP.Build    — StepExporter (Part → STEP), StepBuilder (low-level)
//   OriginalCircuit.Mech.STEP.Core     — StepFile, StepEntity, StepValue (raw entity API)
//   OriginalCircuit.Mech.STEP.Geometry — Vec3, Frame

using OriginalCircuit.Mech.STEP.Build;
using OriginalCircuit.Mech.STEP.Core;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;
using OriginalCircuit.Mech.STEP.Schema;
using Path = System.IO.Path;

string outDir = Path.Combine(Directory.GetCurrentDirectory(), "output");
Directory.CreateDirectory(outDir);

// ---------------------------------------------------------------------------
// 1. Modelling a component body: a 2835 LED
// ---------------------------------------------------------------------------
// The modelling kernel builds exact, validated solids. Coordinates follow the component
// convention: origin at the body centre, Z = 0 on the seating plane, +Z up, millimetres.
// A Part holds named bodies; each body (and any face) can carry its own colour, and faces keep
// lineage (feature name + role) so they can be selected later.
//
// The body is built from features and booleans: a base band with a drafted housing on top
// (Boss) with rounded top edges (Fillet), a drafted reflector cup (Cut) filled flush with
// phosphor, a stepped cathode marker, pockets for the lead frame (Subtract) and side notches
// that open down onto the leads.
{
    Appearance white = Appearance.FromHex("#F4F4F0", "housing white");
    Appearance phosphorYellow = Appearance.FromHex("#F2C14E", "phosphor");
    Appearance silver = Appearance.FromHex("#D9DBDE", "silver plating");
    const double height = 0.70, baseTop = 0.20, cupDepth = 0.40;

    // Housing: a 3.50 × 2.80 base band carrying a 3.30-long housing with 3° draft, whose top
    // edges are then rounded (the fillets meet in mitres at the corners). Edges are selected by
    // the lineage of the faces they separate.
    Solid housing = Feature.Extrude(Profile.Rect(3.50, 2.80), Workplane.XY, baseTop, new ExtrudeOptions(Name: "base"))
        .Boss(Profile.Rect(3.30, 2.80), Workplane.XY.Offset(baseTop), height - baseTop,
            new ExtrudeOptions(Draft: Angle.Deg(3), Name: "housing"))
        .Fillet(Edges.Between(Faces.Of("housing").Role(FaceRole.EndCap), Faces.Of("housing").Role(FaceRole.Side)).Exactly(4),
            0.10, "top round");

    // The reflector cup: a chamfered octagon, 2.85 × 2.33 at the top, walls drafted 20°. The
    // phosphor is the same drafted extrusion, so it fills the cup exactly.
    Profile cup = Profile.ChamferedRect(2.85, 2.33, 0.46);
    var cupOptions = new ExtrudeOptions(Draft: Angle.Deg(20), Name: "cup");
    housing = housing.Cut(cup, Workplane.XY.Offset(height), cupDepth, cupOptions);
    Solid phosphor = Feature.Extrude(cup, Workplane.XY.Offset(height - cupDepth), cupDepth,
        cupOptions with { NeutralOffset = cupDepth, Name = "phosphor" });

    // Cathode marker: a 0.2-deep step across the +X −Y corner.
    housing = housing.Cut(Profile.Polygon([new(0.90, -1.60), new(1.90, -1.60), new(1.90, -0.60)]),
        Workplane.XY.Offset(height), 0.20, new ExtrudeOptions(Name: "marker"));

    // Lead frame: cathode 2.02 wide, anode 0.96, both 1.90 deep, flush with the underside and
    // showing at the ends. Subtracting them leaves matching pockets in the housing.
    Solid cathode = Primitives.Box(new Vec3(-0.27, -0.95, 0), new Vec3(1.75, 0.95, baseTop), name: "cathode");
    Solid anode = Primitives.Box(new Vec3(-1.75, -0.95, 0), new Vec3(-0.79, 0.95, baseTop), name: "anode");
    housing = housing.Subtract(cathode).Subtract(anode);

    // Side notches at both ends, down to the leads.
    foreach (double x in (double[])[-1.65, 1.65])
    {
        foreach (double y in (double[])[-0.50, 0.50])
        {
            housing = housing.Cut(Profile.Rect(0.16, 0.30, new Vec2(x, y)), Workplane.XY.Offset(height),
                height - baseTop, new ExtrudeOptions(Name: "notch"));
        }
    }

    // Selectors find faces by lineage and assert how many they expect.
    Console.WriteLine($"  cup walls: {Faces.Of("cup").Role(FaceRole.Wall).Exactly(8).Select(housing).Count}, " +
        $"marker step at z = {Faces.Of("marker").Role(FaceRole.Floor).Single().Select(housing)[0].Surface.Evaluate(0, 0).Z:F2}");

    Part led = new Part("LED-2835")
        .Add("housing", housing, white)
        .Add("phosphor", phosphor, phosphorYellow)
        .Add("anode", anode, silver)
        .Add("cathode", cathode, silver);

    // Exact mass properties and bounds come straight from the B-rep, no meshing involved.
    foreach (PartBody body in led.Bodies)
    {
        MassProperties mp = body.Solid.MassProperties;
        Vec3 size = body.Solid.Bounds.Size;
        Console.WriteLine($"  {body.Name,-8} {size.X:F2} × {size.Y:F2} × {size.Z:F2} mm, volume {mp.Volume:F4} mm³, area {mp.SurfaceArea:F3} mm²");
    }

    // Export: AP214, one product with three bodies, colours written once per appearance.
    // Every body is validated (closed, manifold, outward, consistent geometry) before writing.
    StepFile file = StepExporter.Export(led, new StepExportOptions { Description = "2835 LED body" });
    string path = Path.Combine(outDir, "led-2835.step");
    file.Save(path);
    Console.WriteLine($"Wrote {path}");
}

// ---------------------------------------------------------------------------
// 1b. Component bodies from features: SOIC-8, axial resistor, BGA
// ---------------------------------------------------------------------------
// Features build exact solids from 2D profiles: Extrude (with draft and a rounded or bevelled
// top), Revolve, Sweep along a path of lines and bends, plus Mirror and Pattern to place copies.
// Major dimensions land exactly where the package drawing puts them.
{
    Appearance epoxy = Appearance.FromHex("#1C1C1C", "black epoxy");
    Appearance tin = Appearance.FromHex("#C8CACC", "matte tin");

    // SOIC-8: a moulded body with 5° draft both ways from the parting line (z = 0.70), rounded
    // corners and a filleted top edge; eight gull-wing leads at 1.27 pitch, tips spanning 6.00.
    Solid body = Feature.Extrude(Profile.RoundedRect(3.90, 4.90, 0.30), Workplane.XY.Offset(0.10), 1.45,
        new ExtrudeOptions(Draft: Angle.Deg(5), NeutralOffset: 0.60, EndEdges: EdgeTreatment.Fillet(0.10), Name: "body"));

    // A lead is a 0.20 × 0.41 section swept along its bent centreline: shoulder, bend down 80°,
    // straight, bend level, foot. The straight and foot lengths make the foot land on Z = 0
    // with its tip at x = 3.00.
    const double exitZ = 0.70, bendR = 0.20, thick = 0.20, shoulder = 0.25, x0 = 1.90, tip = 3.00;
    Angle bend = Angle.Deg(80);
    double slope = (exitZ - (thick / 2) - (2 * bendR * (1 - Math.Cos(bend.Radians)))) / Math.Sin(bend.Radians);
    double foot = tip - x0 - shoulder - (2 * bendR * Math.Sin(bend.Radians)) - (slope * Math.Cos(bend.Radians));
    PlanarPath leadPath = PlanarPath.Begin(Workplane.XZ, new Vec2(x0, exitZ), Vec2.UnitX)
        .Line(shoulder).Arc(bendR, -bend).Line(slope).Arc(bendR, bend).Line(foot);
    Solid lead = Feature.Sweep(Profile.Rect(thick, 0.41), leadPath, "lead");

    // Four leads down the right side; their mirror images in x = 0 are pins 1–4 on the left.
    IReadOnlyList<Solid> right = Pattern.Linear(lead.Translated(new Vec3(0, 1.905, 0)), new Vec3(0, -1.27, 0), 4);
    Part soic = new Part("SOIC-8").Add("body", body, epoxy);
    for (int i = 0; i < 4; i++)
    {
        soic = soic.Add($"pin{i + 1}", right[i].Mirrored(Vec3.Zero, Vec3.UnitX), tin);
    }

    for (int i = 0; i < 4; i++)
    {
        soic = soic.Add($"pin{8 - i}", right[i], tin);
    }

    // Axial resistor: the body is a revolved profile whose waist is split into named segments;
    // each band's faces carry that name in their lineage, so they can be painted.
    Profile meridian = Profile.Begin(new Vec2(3.15, 0))
        .LineTo(new Vec2(3.15, 0.95))
        .ArcTo(new Vec2(2.85, 1.25), new Vec2(2.85, 0.95))
        .LineTo(new Vec2(2.20, 1.25)).LineTo(new Vec2(2.00, 1.15))
        .LineTo(new Vec2(1.40, 1.15)).LineTo(new Vec2(1.00, 1.15), "band4")
        .LineTo(new Vec2(0.10, 1.15)).LineTo(new Vec2(-0.30, 1.15), "band3")
        .LineTo(new Vec2(-0.60, 1.15)).LineTo(new Vec2(-1.00, 1.15), "band2")
        .LineTo(new Vec2(-1.30, 1.15)).LineTo(new Vec2(-1.70, 1.15), "band1")
        .LineTo(new Vec2(-2.00, 1.15)).LineTo(new Vec2(-2.20, 1.25)).LineTo(new Vec2(-2.85, 1.25))
        .ArcTo(new Vec2(-3.15, 0.95), new Vec2(-2.85, 0.95))
        .LineTo(new Vec2(-3.15, 0))
        .Close();
    Solid resistorBody = Feature.Revolve(meridian, Workplane.XZ.Translated(new Vec3(0, 0, 1.25)), Vec2.Zero, Vec2.UnitX, name: "body");
    foreach ((string band, string hex, string colour) in new[] { ("band1", "#7A4A1E", "brown"), ("band2", "#141414", "black"), ("band3", "#C62828", "red"), ("band4", "#C9A13B", "gold") })
    {
        resistorBody = resistorBody.Paint(f => f.Lineage?.Segment == band, Appearance.FromHex(hex, colour));
    }

    Solid wire = Feature.Sweep(Profile.Circle(0.30),
        PlanarPath.Begin(Workplane.XZ, new Vec2(3.15, 1.25), Vec2.UnitX).Line(1.13).Arc(0.80, Angle.Deg(-90)).Line(3.95), "lead");
    Part resistor = new Part("R-axial-0207")
        .Add("body", resistorBody, Appearance.FromHex("#D8C49A", "film body"))
        .Add("lead1", wire.Mirrored(Vec3.Zero, Vec3.UnitX), tin)
        .Add("lead2", wire, tin);

    // BGA-64: substrate, drafted mould cap, and an 8 × 8 grid of balls. A ball is a revolved
    // spherical cap: radius 0.225, standing 0.35 tall, cut flat where it meets the substrate.
    double pad = Math.Sqrt((0.225 * 0.225) - (0.125 * 0.125));
    Solid ball = Feature.Revolve(Profile.Begin(Vec2.Zero).ArcTo(new Vec2(pad, 0.35), new Vec2(0, 0.225)).LineTo(new Vec2(0, 0.35)).Close(),
        Workplane.XZ, Vec2.Zero, Vec2.UnitY, name: "ball");
    Part bga = new Part("BGA-64")
        .Add("substrate", Primitives.Box(new Vec3(-3.5, -3.5, 0.35), new Vec3(3.5, 3.5, 0.71), name: "substrate"), Appearance.FromHex("#3E5B3A", "BT substrate"))
        .Add("cap", Feature.Extrude(Profile.Rect(6.6, 6.6), Workplane.XY.Offset(0.71), 0.49,
            new ExtrudeOptions(Draft: Angle.Deg(5), EndEdges: EdgeTreatment.Fillet(0.1), Name: "cap")), epoxy);
    IReadOnlyList<Solid> balls = Pattern.Grid(ball.Translated(new Vec3(-2.8, 2.8, 0)), new Vec3(0.8, 0, 0), 8, new Vec3(0, -0.8, 0), 8);
    for (int i = 0; i < balls.Count; i++)
    {
        bga = bga.Add($"{(char)('A' + (i / 8))}{(i % 8) + 1}", balls[i], tin);
    }

    foreach ((Part part, string fileName) in new[] { (soic, "soic-8.step"), (resistor, "resistor-axial.step"), (bga, "bga-64.step") })
    {
        string path = Path.Combine(outDir, fileName);
        StepExporter.Export(part).Save(path);
        Vec3 size = part.Bodies.Aggregate(Box3.Empty, (box, b) => box.Union(b.Solid.Bounds)).Size;
        Console.WriteLine($"Wrote {path}: {part.Bodies.Count} bodies, {size.X:F2} × {size.Y:F2} × {size.Z:F2} mm");
    }
}

// ---------------------------------------------------------------------------
// 1c. Packages from outline drawings: booleans with curved faces
// ---------------------------------------------------------------------------
// Booleans work on cylinders, cones, spheres and tori as well as planes. Two packages from
// manufacturers' drawings use them: a TSSOP-20 (TI PW0020A) with a spherical pin-1 dimple in its
// drafted, filleted top, and a VSON-10 (TI DRC0010K) whose round-ended terminals and exposed pad
// are cut flush into the sawn plastic. Pin 1 is top left (IPC-7351 orientation).
{
    Appearance epoxy = Appearance.FromHex("#1C1C1C", "black epoxy");
    Appearance tin = Appearance.FromHex("#C8CACC", "matte tin");

    // TSSOP-20: a 4.40 × 6.50 body 1.00 thick on a 0.10 standoff, 12° draft both ways from the
    // parting line at z = 0.55, and a Ø0.80 dimple 0.05 deep. Dimple removes a spherical cap.
    Solid body = Feature.Extrude(Profile.Rect(4.40, 6.50), Workplane.XY.Offset(0.10), 1.00,
            new ExtrudeOptions(Draft: Angle.Deg(12), NeutralOffset: 0.45, EndEdges: EdgeTreatment.Fillet(0.08), Name: "body"))
        .Dimple(Workplane.XY.Offset(1.10).MovedTo(new Vec2(-1.35, 2.35)), 0.80, 0.05, "pin1");

    // Leads 0.245 × 0.15 at 0.65 pitch, tips spanning 6.40, built as in 1b and turned half a
    // turn for the left side (pins 1–10 down the left, 11–20 up the right).
    const double exitZ = 0.55, bendR = 0.12, thick = 0.15, shoulder = 0.25, x0 = 2.10, tip = 3.20;
    Angle bend = Angle.Deg(80);
    double slope = (exitZ - (thick / 2) - (2 * bendR * (1 - Math.Cos(bend.Radians)))) / Math.Sin(bend.Radians);
    double foot = tip - x0 - shoulder - (2 * bendR * Math.Sin(bend.Radians)) - (slope * Math.Cos(bend.Radians));
    Solid lead = Feature.Sweep(Profile.Rect(thick, 0.245),
        PlanarPath.Begin(Workplane.XZ, new Vec2(x0, exitZ), Vec2.UnitX).Line(shoulder).Arc(bendR, -bend).Line(slope).Arc(bendR, bend).Line(foot), "lead");
    Part tssop = new Part("TSSOP-20").Add("body", body, epoxy);
    for (int i = 0; i < 20; i++)
    {
        double y = (i < 10 ? 4.5 - i : i - 14.5) * 0.65;
        Solid pin = lead.Translated(new Vec3(0, i < 10 ? -y : y, 0));
        tssop = tssop.Add($"pin{i + 1}", i < 10 ? pin.Rotated(Vec3.Zero, Vec3.UnitZ, Angle.Deg(180)) : pin, tin);
    }

    // VSON-10: a 3.00 × 3.00 block 0.90 tall with the plastic 0.02 above the seating plane.
    // Each terminal (0.25 × 0.40, 0.20 thick) ends in a half circle; subtracting it from the
    // block leaves a cylindrical wall, and the terminal sits exactly flush in the pocket.
    Profile terminalOutline = Profile.Begin(new Vec2(1.5, 0.125)).LineTo(new Vec2(1.225, 0.125))
        .ArcTo(new Vec2(1.225, -0.125), new Vec2(1.225, 0)).LineTo(new Vec2(1.5, -0.125)).Close();
    Solid terminal = Feature.Extrude(terminalOutline, Workplane.XY, 0.20, new ExtrudeOptions(Name: "terminal"));
    Solid pad = Feature.Extrude(Profile.Polygon([new(-0.825, -1.20), new(0.825, -1.20), new(0.825, 1.20), new(-0.575, 1.20), new(-0.825, 0.95)]),
        Workplane.XY, 0.20, new ExtrudeOptions(Name: "pad"));
    Solid block = Primitives.Box(new Vec3(-1.5, -1.5, 0.02), new Vec3(1.5, 1.5, 0.90), name: "body").Subtract(pad);
    var terminals = new List<Solid>();
    for (int i = 0; i < 10; i++)
    {
        double y = (i < 5 ? 2 - i : i - 7) * 0.5;
        Solid t = terminal.Translated(new Vec3(0, i < 5 ? -y : y, 0));
        terminals.Add(i < 5 ? t.Rotated(Vec3.Zero, Vec3.UnitZ, Angle.Deg(180)) : t);
        block = block.Subtract(terminals[^1]);
    }

    Part vson = new Part("VSON-10").Add("body", block, epoxy).Add("pad", pad, tin);
    for (int i = 0; i < 10; i++)
    {
        vson = vson.Add($"pin{i + 1}", terminals[i], tin);
    }

    foreach ((Part part, string fileName) in new[] { (tssop, "tssop-20.step"), (vson, "vson-10.step") })
    {
        string path = Path.Combine(outDir, fileName);
        StepExporter.Export(part).Save(path);
        Vec3 size = part.Bodies.Aggregate(Box3.Empty, (box, b) => box.Union(b.Solid.Bounds)).Size;
        Console.WriteLine($"Wrote {path}: {part.Bodies.Count} bodies, {size.X:F2} × {size.Y:F2} × {size.Z:F2} mm");
    }
}

// ---------------------------------------------------------------------------
// 1d. Edge treatments on a finished body: an 0805 MLCC
// ---------------------------------------------------------------------------
// Fillet and Chamfer work on the edges of any finished body. Rounding every edge of a block
// closes each corner with a sphere patch; edges along cylinders, three- and four-edge corners
// and corners where the treated edges are unequal are handled too, and selecting one edge of a
// smooth chain treats the whole chain (pass followTangents: false to stop at the edge). A
// radius the body cannot take throws UnsupportedGeometryException rather than building a bad
// solid. Here the rounded block of a Yageo 0805 capacitor (2.00 × 1.25, 1.25 thick, 0.50
// bands) is split by CutPlane into the ceramic and two tin terminations that tile it exactly.
{
    Appearance ceramic = Appearance.FromHex("#B9A47E", "X7R ceramic");
    Appearance tin = Appearance.FromHex("#C8CACC", "matte tin");
    Solid chip = Primitives.Box(new Vec3(-1.0, -0.625, 0), new Vec3(1.0, 0.625, 1.25), name: "block")
        .Fillet(Edges.All, 0.08, "round");
    Solid dielectric = chip.CutPlane(new Vec3(0.5, 0, 0), Vec3.UnitX).CutPlane(new Vec3(-0.5, 0, 0), -Vec3.UnitX);
    Part mlcc = new Part("MLCC-0805")
        .Add("body", dielectric, ceramic)
        .Add("pin1", chip.CutPlane(new Vec3(-0.5, 0, 0), Vec3.UnitX), tin)
        .Add("pin2", chip.CutPlane(new Vec3(0.5, 0, 0), -Vec3.UnitX), tin);

    string path = Path.Combine(outDir, "mlcc-0805.step");
    StepExporter.Export(mlcc).Save(path);
    Console.WriteLine($"Wrote {path}: {mlcc.Bodies.Count} bodies, {chip.Faces.Count} faces on the rounded block, volume {chip.MassProperties.Volume:F4} mm³");
}

// ---------------------------------------------------------------------------
// 2. StepBuilder: one box solid
// ---------------------------------------------------------------------------
// StepBuilder is the low-level route: it appends entities to a STEP file you control, with no
// product structure. NewModel creates a valid, empty file (header + empty DATA section).
// AddBox builds the box with the modelling kernel and appends its MANIFOLD_SOLID_BREP (8
// vertices, 12 edges, 6 planar faces, a closed shell); AddSolid appends any kernel solid.
{
    var builder = StepBuilder.NewModel("single-box");
    StepEntity solid = builder.AddBox(width: 10, height: 6, depth: 2);

    string file = Path.Combine(outDir, "single-box.step");
    builder.File.Save(file);
    Console.WriteLine($"Wrote {file}");
    Console.WriteLine($"  solid = #{solid.Id} {solid.Keyword}, total entities = {builder.File.Entities.Count}");
}

// ---------------------------------------------------------------------------
// 3. An assembly-like model: several boxes at different positions
// ---------------------------------------------------------------------------
// Each AddBox call appends another independent solid to the same file. Position them with the
// `origin` argument to lay out a little "PCB + components" scene. AddSolid appends any solid
// from the modelling kernel — here a cylinder, whose curved side is two seam-free half faces.
{
    var builder = StepBuilder.NewModel("board-with-parts");

    builder.AddBox(40, 30, 1.6, origin: new Vec3(0, 0, 0));          // the board
    builder.AddBox(6, 4, 1.2, origin: new Vec3(4, 4, 1.6));          // a chip
    builder.AddBox(6, 4, 1.2, origin: new Vec3(16, 4, 1.6));         // another chip
    var capFrame = new Frame(new Vec3(31.5, 21.5, 1.6), Vec3.UnitX, Vec3.UnitY, Vec3.UnitZ);
    builder.AddSolid(Primitives.Cylinder(radius: 1.5, height: 4.0, capFrame), "capacitor");

    string file = Path.Combine(outDir, "board-with-parts.step");
    builder.File.Save(file);

    int solids = builder.File.Entities.Count(e => e.Keyword == "MANIFOLD_SOLID_BREP");
    Console.WriteLine($"Wrote {file}");
    Console.WriteLine($"  {solids} solids, {builder.File.Entities.Count} entities");
}

// ---------------------------------------------------------------------------
// 4. The raw entity API: build geometry by hand
// ---------------------------------------------------------------------------
// StepBuilder also exposes the building blocks (Point, Direction, Axis2Placement, ...) plus
// the underlying StepFile, so you can add any entity yourself. Here we add a single placed
// circle, wiring references together explicitly.
{
    var builder = StepBuilder.NewModel("hand-built");
    StepFile file = builder.File;

    long origin = builder.Point(new Vec3(0, 0, 0));
    long zAxis = builder.Direction(new Vec3(0, 0, 1));
    long xAxis = builder.Direction(new Vec3(1, 0, 0));
    long placement = builder.Axis2Placement(origin, zAxis, xAxis);

    // AddEntity allocates the next free id, appends the instance, and returns it. StepValue
    // factories build the typed parameters; StepValue.Ref(id) makes a '#id' reference.
    StepEntity circle = file.AddEntity(
        "CIRCLE",
        StepValue.Text("guide-circle"),
        StepValue.Ref(placement),
        StepValue.Real(12.5));

    // You can also add a custom property/annotation entity — unknown types still round-trip.
    file.AddEntity("DESCRIPTIVE_REPRESENTATION_ITEM",
        StepValue.Text("note"),
        StepValue.Text("Created with OriginalCircuit.Mech.STEP"));

    string outFile = Path.Combine(outDir, "hand-built.step");
    file.Save(outFile);
    Console.WriteLine($"Wrote {outFile}");
    Console.WriteLine($"  circle = #{circle.Id}, radius 12.5 at placement #{placement}");

    // Show the generated DATA section so you can see exactly what was emitted.
    Console.WriteLine("\n  --- generated entity text ---");
    foreach (StepEntity e in file.Entities)
    {
        Console.WriteLine("  " + e.RawText.Trim());
    }
}

// ---------------------------------------------------------------------------
// 5. Reload what we wrote and verify it as a typed model
// ---------------------------------------------------------------------------
{
    var model = StepModel.Load(Path.Combine(outDir, "board-with-parts.step"));
    int solids = model.OfType<ManifoldSolidBrep>().Count();
    int faces = model.OfType<ManifoldSolidBrep>()
        .Select(b => b.Outer?.CfsFaces.Count ?? 0)
        .Sum();
    Console.WriteLine($"\nReloaded board-with-parts.step: {solids} solids, {faces} faces total.");
    Console.WriteLine("Each box is a closed, watertight, outward-facing manifold — ready to render or tessellate.");

    StepModel ledModel = StepModel.Load(Path.Combine(outDir, "led-2835.step"));
    string names = string.Join(", ", ledModel.OfType<ManifoldSolidBrep>().Select(b => b.Name));
    Console.WriteLine($"Reloaded led-2835.step: product '{ledModel.OfType<Product>().Single().Name}', bodies {names}.");
}

Console.WriteLine("\nDone. Try rendering output/led-2835.step with example 04 or 05.");
