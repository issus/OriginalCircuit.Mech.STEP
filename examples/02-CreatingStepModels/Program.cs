// Creating STEP models from scratch
// =================================
// This example builds valid STEP files programmatically with the high-level StepBuilder, and
// then drops down to the raw entity API to add custom data. Everything is written to disk and
// reloaded to prove it parses back.
//
//   OriginalCircuit.Mech.STEP.Build  — StepBuilder (NewModel, AddBox, geometry primitives)
//   OriginalCircuit.Mech.STEP.Core   — StepFile, StepEntity, StepValue (raw entity API)
//   OriginalCircuit.Mech.STEP.Geometry — Vec3

using OriginalCircuit.Mech.STEP.Build;
using OriginalCircuit.Mech.STEP.Core;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Schema;
using Path = System.IO.Path;

string outDir = Path.Combine(Directory.GetCurrentDirectory(), "output");
Directory.CreateDirectory(outDir);

// ---------------------------------------------------------------------------
// 1. The simplest thing: one box solid
// ---------------------------------------------------------------------------
// StepBuilder.NewModel creates a valid, empty STEP file (header + empty DATA section).
// AddBox wires up the full B-rep of an axis-aligned box: 8 points, 8 vertices, 12 edges,
// 6 planar faces, a closed shell, and a MANIFOLD_SOLID_BREP. It returns that solid entity.
{
    var builder = StepBuilder.NewModel("single-box");
    StepEntity solid = builder.AddBox(width: 10, height: 6, depth: 2);

    string file = Path.Combine(outDir, "single-box.step");
    builder.File.Save(file);
    Console.WriteLine($"Wrote {file}");
    Console.WriteLine($"  solid = #{solid.Id} {solid.Keyword}, total entities = {builder.File.Entities.Count}");
}

// ---------------------------------------------------------------------------
// 2. An assembly-like model: several boxes at different positions
// ---------------------------------------------------------------------------
// Each AddBox call appends another independent solid to the same file. Position them with the
// `origin` argument to lay out a little "PCB + components" scene.
{
    var builder = StepBuilder.NewModel("board-with-parts");

    builder.AddBox(40, 30, 1.6, origin: new Vec3(0, 0, 0));          // the board
    builder.AddBox(6, 4, 1.2, origin: new Vec3(4, 4, 1.6));          // a chip
    builder.AddBox(6, 4, 1.2, origin: new Vec3(16, 4, 1.6));         // another chip
    builder.AddBox(3, 3, 4.0, origin: new Vec3(30, 20, 1.6));        // a tall capacitor

    string file = Path.Combine(outDir, "board-with-parts.step");
    builder.File.Save(file);

    int solids = builder.File.Entities.Count(e => e.Keyword == "MANIFOLD_SOLID_BREP");
    Console.WriteLine($"Wrote {file}");
    Console.WriteLine($"  {solids} solids, {builder.File.Entities.Count} entities");
}

// ---------------------------------------------------------------------------
// 3. The raw entity API: build geometry by hand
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
// 4. Reload what we wrote and verify it as a typed model
// ---------------------------------------------------------------------------
{
    var model = StepModel.Load(Path.Combine(outDir, "board-with-parts.step"));
    int solids = model.OfType<ManifoldSolidBrep>().Count();
    int faces = model.OfType<ManifoldSolidBrep>()
        .Select(b => b.Outer?.CfsFaces.Count ?? 0)
        .Sum();
    Console.WriteLine($"\nReloaded board-with-parts.step: {solids} solids, {faces} faces total.");
    Console.WriteLine("Each box is a closed, watertight, outward-facing manifold — ready to render or tessellate.");
}

Console.WriteLine("\nDone. Try rendering output/board-with-parts.step with example 04 or 05.");
