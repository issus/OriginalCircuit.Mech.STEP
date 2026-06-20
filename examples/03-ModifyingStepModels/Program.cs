// Modifying and saving STEP models
// ================================
// The Core layer edits a file *in place* while preserving the exact bytes of everything you
// don't touch. This "byte-stable mutation" is what makes the library safe for round-tripping
// large CAD files: a one-line edit produces a one-line diff, not a wholesale re-serialization.
//
//   OriginalCircuit.Mech.STEP.Core — StepFile, StepEntity.SetParameters, AddEntity, RemoveEntity

using OriginalCircuit.Mech.STEP.Core;
using Path = System.IO.Path;

string source = args.Length > 0 ? args[0] : Path.Combine(SampleModelsDir(), "dfn-assembly-ad-dfn12.step");
string outDir = Path.Combine(Directory.GetCurrentDirectory(), "output");
Directory.CreateDirectory(outDir);

Console.WriteLine($"Editing: {source}\n");

StepFile file = StepFile.Load(source);
string originalText = file.ToText();

// ---------------------------------------------------------------------------
// 1. Edit one entity's parameters
// ---------------------------------------------------------------------------
// Find the first 3D CARTESIAN_POINT and translate it by +100 in X. Parameter 0 is its name;
// parameter 1 is the (x, y, z) coordinate list.
StepEntity point = file.Entities.First(e =>
    e.Keyword == "CARTESIAN_POINT" &&
    e.Parameters.Count > 1 &&
    e.Parameters[1] is StepList { Items.Count: 3 });

Console.WriteLine("== Before ==");
Console.WriteLine("  " + point.RawText.Trim());
Console.WriteLine($"  IsDirty = {point.IsDirty}");

var coords = (StepList)point.Parameters[1];
double x = ((StepReal)coords.Items[0]).Value;
double y = ((StepReal)coords.Items[1]).Value;
double z = ((StepReal)coords.Items[2]).Value;

point.SetParameters(new[]
{
    point.Parameters[0], // keep the original name
    StepValue.List(StepValue.Real(x + 100), StepValue.Real(y), StepValue.Real(z)),
});

Console.WriteLine("\n== After ==");
Console.WriteLine("  " + point.RawText.Trim());
Console.WriteLine($"  IsDirty = {point.IsDirty}   (only dirty entities are re-serialized)");

// ---------------------------------------------------------------------------
// 2. Add and remove entities
// ---------------------------------------------------------------------------
// AddEntity allocates a fresh id and appends after the existing DATA instances.
StepEntity note = file.AddEntity("DESCRIPTIVE_REPRESENTATION_ITEM",
    StepValue.Text("edited-by"),
    StepValue.Text("OriginalCircuit.Mech.STEP example 03"));
Console.WriteLine($"\nAdded   #{note.Id} {note.Keyword}");

// RemoveEntity drops an instance by id (here, the note we just added — round-tripping the count).
long removedId = note.Id;
bool removed = file.RemoveEntity(removedId);
Console.WriteLine($"Removed #{removedId}: {removed}");

// Re-add a permanent note so the saved file actually records the edit.
file.AddEntity("DESCRIPTIVE_REPRESENTATION_ITEM",
    StepValue.Text("edited-by"),
    StepValue.Text("OriginalCircuit.Mech.STEP example 03"));

// ---------------------------------------------------------------------------
// 3. Save and prove the edit was surgical
// ---------------------------------------------------------------------------
string outFile = Path.Combine(outDir, "dfn-edited.step");
file.Save(outFile);
Console.WriteLine($"\nWrote {outFile}");

// Compare the original text with the edited text, line by line. Everything except the touched
// point and the appended note is byte-for-byte unchanged.
string[] before = originalText.Replace("\r\n", "\n").Split('\n');
string[] after = file.ToText().Replace("\r\n", "\n").Split('\n');

int changed = 0, added = Math.Max(0, after.Length - before.Length);
Console.WriteLine("\n== Line-level diff ==");
for (int i = 0; i < Math.Min(before.Length, after.Length); i++)
{
    if (before[i] != after[i])
    {
        changed++;
        Console.WriteLine($"  line {i + 1}:");
        Console.WriteLine($"    - {before[i].Trim()}");
        Console.WriteLine($"    + {after[i].Trim()}");
    }
}

Console.WriteLine($"\n  {changed} line(s) changed, {added} line(s) appended, out of {before.Length}.");
Console.WriteLine("  Every other byte is identical to the source — that is byte-stable editing.");

Console.WriteLine("\nDone.");

static string SampleModelsDir()
{
    for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
    {
        string candidate = Path.Combine(dir.FullName, "SampleModels");
        if (Directory.Exists(candidate) && Directory.GetFiles(candidate, "*.step").Length > 0)
        {
            return candidate;
        }
    }

    throw new DirectoryNotFoundException(
        "Could not find the examples/SampleModels folder. Pass a .step file path as the first argument.");
}
