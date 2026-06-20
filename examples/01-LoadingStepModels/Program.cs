// Loading STEP models
// ===================
// This example shows how to read a STEP (ISO 10303-21) file and inspect it at two levels:
//
//   1. The *lossless* layer  (OriginalCircuit.Mech.STEP.Core)   — StepFile / StepEntity
//   2. The *typed* layer      (OriginalCircuit.Mech.STEP.Schema) — StepModel / typed entities
//
// It finishes by proving the library's headline guarantee: parse -> write reproduces the
// original bytes exactly.

using System.Globalization;
using OriginalCircuit.Mech.STEP.Core;
using OriginalCircuit.Mech.STEP.Schema;

// The STEP schema has an entity called PATH, so `OriginalCircuit.Mech.STEP.Schema.Path`
// collides with System.IO.Path. Alias the one we mean for file paths.
using Path = System.IO.Path;

// Pick a model: the first command-line argument, or a default from examples/SampleModels.
string path = args.Length > 0 ? args[0] : Path.Combine(SampleModelsDir(), "bga-micron-96ball.step");
Console.WriteLine($"Loading: {path}\n");

// ---------------------------------------------------------------------------
// 1. The lossless layer: StepFile
// ---------------------------------------------------------------------------
// StepFile.Load reads the bytes and parses them into an ordered, ID-keyed table of entity
// instances. Nothing is interpreted yet — every instance, even types the library does not
// understand, is preserved verbatim.
StepFile file = StepFile.Load(path);

Console.WriteLine("== Header ==");
Console.WriteLine($"  Name            : {file.Header.Name}");
Console.WriteLine($"  Time stamp      : {file.Header.TimeStamp}");
Console.WriteLine($"  Author          : {string.Join(", ", file.Header.Author)}");
Console.WriteLine($"  Organization    : {string.Join(", ", file.Header.Organization)}");
Console.WriteLine($"  Originating sys : {file.Header.OriginatingSystem}");
Console.WriteLine($"  Schema          : {(file.Header.SchemaIdentifiers.Count > 0 ? file.Header.SchemaIdentifiers[0] : "(none)")}");
Console.WriteLine($"  DATA entities   : {file.Entities.Count}");
Console.WriteLine();

// O(1) lookup by id. The id is the integer after '#' in the file.
StepEntity? first = file.Entities.Count > 0 ? file.Entities[0] : null;
if (first is not null)
{
    Console.WriteLine($"  First instance  : #{first.Id} = {first.Keyword} ({first.Parameters.Count} parameters)");
    StepEntity? again = file.GetEntity(first.Id);
    Console.WriteLine($"  GetEntity(#{first.Id}) round-trips: {ReferenceEquals(first, again)}");
    Console.WriteLine();
}

// A quick histogram of the most common entity types — a good feel for what a file contains.
Console.WriteLine("== Top entity types ==");
var histogram = new Dictionary<string, int>(StringComparer.Ordinal);
foreach (StepEntity e in file.Entities)
{
    histogram[e.Keyword] = histogram.GetValueOrDefault(e.Keyword) + 1;
}

foreach ((string keyword, int count) in histogram.OrderByDescending(kv => kv.Value).Take(12))
{
    Console.WriteLine($"  {count,6}  {keyword}");
}

Console.WriteLine();

// ---------------------------------------------------------------------------
// 2. The typed layer: StepModel
// ---------------------------------------------------------------------------
// StepModel wraps the StepFile and resolves '#id' references to typed objects on demand.
// It is a read-only *view*: the StepFile underneath still owns serialization.
var model = new StepModel(file);

// OfType<T>() materializes only the instances assignable to T.
var points = model.OfType<CartesianPoint>().ToList();
Console.WriteLine("== Typed query ==");
Console.WriteLine($"  CARTESIAN_POINTs : {points.Count}");
foreach (CartesianPoint p in points.Take(3))
{
    Console.WriteLine($"    #{p.Id} ({string.Join(", ", p.Coordinates.Select(v => v.ToString("0.###", CultureInfo.InvariantCulture)))})");
}

// Walk a solid's topology through typed references.
var solids = model.OfType<ManifoldSolidBrep>().ToList();
Console.WriteLine($"  Solids (MANIFOLD_SOLID_BREP): {solids.Count}");
if (solids.Count > 0 && solids[0].Outer is { } shell)
{
    var faces = shell.CfsFaces;
    Console.WriteLine($"    First solid #{solids[0].Id} outer shell has {faces.Count} faces.");
    Console.WriteLine($"    Face types: {string.Join(", ", faces.Take(5).Select(f => f.Keyword))} ...");
}

Console.WriteLine();

// ---------------------------------------------------------------------------
// 3. Lossless round-trip — the defining guarantee
// ---------------------------------------------------------------------------
// Serializing a file we only *read* reproduces the original bytes exactly.
byte[] original = File.ReadAllBytes(path);
byte[] written = file.ToBytes();
bool identical = original.AsSpan().SequenceEqual(written);

Console.WriteLine("== Round-trip fidelity ==");
Console.WriteLine($"  bytes in / out : {original.Length} / {written.Length}");
Console.WriteLine($"  byte-identical : {(identical ? "YES — lossless" : "NO")}");

if (!identical)
{
    int min = Math.Min(original.Length, written.Length);
    int diff = 0;
    while (diff < min && original[diff] == written[diff])
    {
        diff++;
    }

    Console.WriteLine($"  first difference at byte {diff}");
}

Console.WriteLine("\nDone.");

// ---------------------------------------------------------------------------
// Helper: locate the shared examples/SampleModels folder by walking up from the binary.
// ---------------------------------------------------------------------------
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
