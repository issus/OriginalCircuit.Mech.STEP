// Multi-view SVG generator (headless)
// ===================================
// Generate the four standard engineering views — front, top, right, and isometric — of any STEP
// model as outline (hidden-line) SVGs, plus a single combined 2×2 sheet. This is the headless,
// command-line sibling of the Blazor viewer (example 10): same idea, no browser.
//
//   OriginalCircuit.Mech.STEP.Render      — OutlineRenderer (used by MultiViewRenderer)
//   OriginalCircuit.Mech.STEP.Tessellation — Tessellator, SceneNode

using MultiViewSvg;
using OriginalCircuit.Mech.STEP.Schema;
using OriginalCircuit.Mech.STEP.Tessellation;
using Path = System.IO.Path;

string modelPath = args.Length > 0 ? args[0] : Path.Combine(SampleModelsDir(), "dfn-assembly-ad-dfn12.step");
string outDir = Path.Combine(Directory.GetCurrentDirectory(), "output");
Directory.CreateDirectory(outDir);

Console.WriteLine($"Generating views for: {modelPath}\n");

// Tessellate once; all four views reuse the same scene.
StepModel model = StepModel.Load(modelPath);
SceneNode scene = new Tessellator(model).TessellateScene();

string baseName = Path.GetFileNameWithoutExtension(modelPath);

// 1. Four standalone SVGs.
Dictionary<string, string> views = MultiViewRenderer.RenderAll(scene, width: 600, height: 450);
foreach ((string name, string svg) in views)
{
    string file = Path.Combine(outDir, $"{baseName}-{name}.svg");
    File.WriteAllText(file, svg);
    Console.WriteLine($"  {name,-6} -> {Path.GetFileName(file)}  ({svg.Length:N0} chars)");
}

// 2. One combined sheet.
string sheet = MultiViewRenderer.RenderSheet(scene, cellWidth: 600, cellHeight: 450, title: baseName);
string sheetFile = Path.Combine(outDir, $"{baseName}-views.svg");
File.WriteAllText(sheetFile, sheet);
Console.WriteLine($"\n  sheet  -> {Path.GetFileName(sheetFile)}  ({sheet.Length:N0} chars)");

Console.WriteLine("\nDone. Open the .svg files in any browser or vector editor.");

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
