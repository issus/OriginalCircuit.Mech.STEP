// Assembly traversal and world transforms
// =======================================
// A STEP file often describes an *assembly*: a tree of components, where one component (say, a
// lead) is placed many times at different positions. The Assembly package resolves that tree and
// accumulates each occurrence's local→world transform for you.
//
//   OriginalCircuit.Mech.STEP.Assembly — AssemblyModel, AssemblyOccurrence
//   OriginalCircuit.Mech.STEP.Schema   — StepModel, ProductDefinition, Representation
//   OriginalCircuit.Mech.STEP.Geometry — Vec3, Matrix4

using OriginalCircuit.Mech.STEP.Assembly;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Schema;
using Path = System.IO.Path;

string modelPath = args.Length > 0 ? args[0] : Path.Combine(SampleModelsDir(), "dfn-assembly-ad-dfn12.step");
Console.WriteLine($"Inspecting assembly: {modelPath}\n");

StepModel model = StepModel.Load(modelPath);

// ---------------------------------------------------------------------------
// 1. Build the assembly model
// ---------------------------------------------------------------------------
// AssemblyModel.Build resolves NEXT_ASSEMBLY_USAGE_OCCURRENCE edges into a component tree and
// computes the world transform of every occurrence from the placement relationships.
AssemblyModel assembly = AssemblyModel.Build(model);

Console.WriteLine("== Summary ==");
Console.WriteLine($"  roots            : {assembly.Roots.Count}");
Console.WriteLine($"  total occurrences: {assembly.AllOccurrences.Count()}");
Console.WriteLine($"  leaf occurrences : {assembly.Leaves.Count()}  (placed parts with geometry)");
Console.WriteLine();

// ---------------------------------------------------------------------------
// 2. Print the occurrence tree with world positions
// ---------------------------------------------------------------------------
// The world position of a component is where its local origin lands after the accumulated
// transform: WorldTransform applied to (0,0,0).
Console.WriteLine("== Occurrence tree (component @ world position) ==");
foreach (AssemblyOccurrence occ in assembly.AllOccurrences)
{
    Vec3 worldOrigin = occ.WorldTransform.TransformPoint(Vec3.Zero);
    string indent = new(' ', occ.Depth * 3);
    string name = occ.Component.Id_ ?? $"#{occ.Component.Id}";
    bool hasShape = assembly.ShapeOf(occ.Component) is not null;
    string tag = occ.IsLeaf ? (hasShape ? "[part]" : "[empty]") : "[sub-assembly]";

    Console.WriteLine($"  {indent}{name} {tag}  @ ({worldOrigin.X:0.##}, {worldOrigin.Y:0.##}, {worldOrigin.Z:0.##})");
}

Console.WriteLine();

// ---------------------------------------------------------------------------
// 3. Find repeated components (the same part placed many times)
// ---------------------------------------------------------------------------
// Group leaf occurrences by their component's product id. A package's leads are the classic
// example: one geometry definition, many placements.
Console.WriteLine("== Repeated parts ==");
var byComponent = assembly.Leaves
    .GroupBy(o => o.Component.Id_ ?? $"#{o.Component.Id}")
    .OrderByDescending(g => g.Count());

foreach (var group in byComponent)
{
    Console.WriteLine($"  {group.Key}: placed {group.Count()} time(s)");
    foreach (AssemblyOccurrence occ in group.Take(4))
    {
        Vec3 p = occ.WorldTransform.TransformPoint(Vec3.Zero);
        Console.WriteLine($"      @ ({p.X:0.###}, {p.Y:0.###}, {p.Z:0.###})");
    }

    if (group.Count() > 4)
    {
        Console.WriteLine($"      ... and {group.Count() - 4} more");
    }
}

Console.WriteLine("\nDone. Each occurrence's WorldTransform also drives tessellation (example 06) and rendering (example 04).");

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
