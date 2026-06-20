// Outline (hidden-line) rendering — clean 2D technical drawings
// ============================================================
// The outline renderer draws only *feature edges* — part boundaries, edges between B-rep faces,
// and smooth-surface silhouettes (a cylinder's profile) — and removes edges hidden behind the
// geometry. The result is a crisp line drawing, output as PNG (raster) or SVG (scalable vector).
// This is the workhorse for PCB / component documentation.
//
//   OriginalCircuit.Mech.STEP.Render — OutlineRenderer, OutlineOptions

using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Render;
using OriginalCircuit.Mech.STEP.Schema;
using OriginalCircuit.Mech.STEP.Tessellation;
using Path = System.IO.Path;

string model = args.Length > 0 ? args[0] : Path.Combine(SampleModelsDir(), "connector-molex-734150963.step");
string outDir = Path.Combine(Directory.GetCurrentDirectory(), "output");
Directory.CreateDirectory(outDir);

Console.WriteLine($"Outlining: {model}\n");
StepModel step = StepModel.Load(model);

// ---------------------------------------------------------------------------
// 1. The one-liner: top-down outline as PNG and SVG
// ---------------------------------------------------------------------------
// OutlineOptions defaults to an orthographic top-down view (the PCB documentation case) with
// hidden-line removal on and silhouettes included.
var topOpts = new OutlineOptions { Width = 1200, Height = 900 };
OutlineRenderer.RenderRasterModel(step, topOpts).SavePng(Path.Combine(outDir, "outline-top.png"));
File.WriteAllText(Path.Combine(outDir, "outline-top.svg"), OutlineRenderer.RenderSvgModel(step, topOpts));
Console.WriteLine("  outline-top.png / .svg   (orthographic top, hidden-line removal)");

// ---------------------------------------------------------------------------
// 2. An isometric outline (perspective) to exercise silhouettes
// ---------------------------------------------------------------------------
// OutlineOptions is a plain options class (init-only properties), so we build a fresh instance
// for each variant via this little factory rather than using a record `with` expression.
static OutlineOptions Iso(bool hiddenLineRemoval = true) => new()
{
    Width = 1200,
    Height = 900,
    Orthographic = false,
    ViewDirection = new Vec3(-1, -1, -0.6),
    Up = new Vec3(0, 0, 1),
    StrokeWidth = 1.6,
    HiddenLineRemoval = hiddenLineRemoval,
};

OutlineRenderer.RenderRasterModel(step, Iso()).SavePng(Path.Combine(outDir, "outline-iso.png"));
File.WriteAllText(Path.Combine(outDir, "outline-iso.svg"), OutlineRenderer.RenderSvgModel(step, Iso()));
Console.WriteLine("  outline-iso.png / .svg   (perspective 3/4 view with silhouettes)");

// ---------------------------------------------------------------------------
// 3. With vs. without hidden-line removal
// ---------------------------------------------------------------------------
// Tessellate once and reuse the scene for several outline passes.
SceneNode scene = new Tessellator(step).TessellateScene();

OutlineRenderer.RenderRaster(scene, Iso(hiddenLineRemoval: true))
    .SavePng(Path.Combine(outDir, "outline-hlr-on.png"));
OutlineRenderer.RenderRaster(scene, Iso(hiddenLineRemoval: false))
    .SavePng(Path.Combine(outDir, "outline-hlr-off.png"));
Console.WriteLine("  outline-hlr-on.png vs outline-hlr-off.png  (compare hidden-line removal)");

// ---------------------------------------------------------------------------
// 4. Styling: line colour, weight, and a transparent background
// ---------------------------------------------------------------------------
var styled = new OutlineOptions
{
    Width = 1200,
    Height = 900,
    Orthographic = false,
    ViewDirection = new Vec3(-1, -1, -0.6),
    Up = new Vec3(0, 0, 1),
    LineColor = new Rgba(0.0, 0.25, 0.55),     // ink blue
    Background = new Rgba(0, 0, 0, 0),          // transparent (alpha 0)
    StrokeWidth = 2.0,
    IncludeSilhouette = true,
};
OutlineRenderer.RenderRaster(scene, styled).SavePng(Path.Combine(outDir, "outline-styled.png"));
Console.WriteLine("  outline-styled.png       (blue ink, transparent background)");

Console.WriteLine($"\nDone. Files written to {outDir}");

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
