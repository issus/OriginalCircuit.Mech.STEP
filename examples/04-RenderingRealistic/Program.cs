// Realistic (shaded) rendering to PNG
// ===================================
// The Render package is a pure-managed software rasterizer: it tessellates the model, projects
// triangles through a camera, z-buffers them, and shades them with a simple Lambert light. No
// GPU, no native image library — the PNG is even encoded by hand. That makes it perfect for
// servers, CI, and batch thumbnailing.
//
//   OriginalCircuit.Mech.STEP.Render — Renderer, RenderOptions, Camera, Image
//   (Tessellation, Geometry, Schema, … come in transitively)

using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Render;
using OriginalCircuit.Mech.STEP.Schema;
using OriginalCircuit.Mech.STEP.Tessellation; // Rgba, Material, TriangleMesh, SceneNode, Tessellator
using Path = System.IO.Path;

// Default to the Molex connector: it carries real per-face colours (metal + dielectric) so the
// Lambert shading is easy to see. Pass any .step file as args[0] to render your own.
string model = args.Length > 0 ? args[0] : Path.Combine(SampleModelsDir(), "connector-molex-734150963.step");
string outDir = Path.Combine(Directory.GetCurrentDirectory(), "output");
Directory.CreateDirectory(outDir);

Console.WriteLine($"Rendering: {model}\n");
StepModel step = StepModel.Load(model);

// ---------------------------------------------------------------------------
// 1. The one-liner: tessellate + render with sensible defaults
// ---------------------------------------------------------------------------
// Renderer.RenderModel does the whole pipeline. With no camera, it auto-fits one to the model
// bounds along RenderOptions.ViewDirection.
Save(Renderer.RenderModel(step, new RenderOptions
{
    Width = 1200,
    Height = 900,
    ViewDirection = new Vec3(-1, -1, -0.6), // a 3/4 "isometric-ish" perspective view
    Up = new Vec3(0, 0, 1),
}), "realistic-iso.png");

// ---------------------------------------------------------------------------
// 2. Orthographic engineering views (top / front / right)
// ---------------------------------------------------------------------------
// Orthographic = true removes perspective foreshortening — parallel edges stay parallel.
(string name, Vec3 dir, Vec3 up)[] views =
[
    ("realistic-top.png",   new Vec3(0, 0, -1), new Vec3(0, 1, 0)),  // looking down  -Z
    ("realistic-front.png", new Vec3(0, 1, 0),  new Vec3(0, 0, 1)),  // looking along +Y
    ("realistic-right.png", new Vec3(-1, 0, 0), new Vec3(0, 0, 1)),  // looking along -X
];

foreach ((string name, Vec3 dir, Vec3 up) in views)
{
    Save(Renderer.RenderModel(step, new RenderOptions
    {
        Width = 900,
        Height = 900,
        Orthographic = true,
        ViewDirection = dir,
        Up = up,
    }), name);
}

// ---------------------------------------------------------------------------
// 3. Art direction: background, lighting and ambient
// ---------------------------------------------------------------------------
// Render onto a light "studio" background with softer ambient and a different key light.
Save(Renderer.RenderModel(step, new RenderOptions
{
    Width = 1200,
    Height = 900,
    Background = new Rgba(0.96, 0.96, 0.97),
    Ambient = 0.45,
    LightDirection = new Vec3(-0.3, -0.6, -0.8),
    ViewDirection = new Vec3(-1, -1, -0.5),
    Up = new Vec3(0, 0, 1),
}), "realistic-studio.png");

// ---------------------------------------------------------------------------
// 4. Drive the Camera directly for full control
// ---------------------------------------------------------------------------
// Auto-fit cameras (FitPerspective / FitOrthographic) frame the bounding box for you. You can
// also build any Camera from explicit LookAt + projection matrices.
SceneNode scene = new Tessellator(step).TessellateScene();
(Vec3 min, Vec3 max) = Renderer.Bounds(scene);
Vec3 center = (min + max) * 0.5;
double radius = (max - min).Length * 0.5;

var camera = new Camera(
    Camera.LookAt(eye: center + new Vec3(radius * 2, -radius * 2.5, radius * 1.8), target: center, up: new Vec3(0, 0, 1)),
    Camera.Perspective(fovYRadians: 0.5, aspect: 1200.0 / 900.0, near: radius * 0.1, far: radius * 8));

Save(Renderer.Render(scene, new RenderOptions { Width = 1200, Height = 900, Camera = camera }), "realistic-custom-camera.png");

Console.WriteLine($"\nDone. {views.Length + 3} PNGs written to {outDir}");

void Save(Image img, string name)
{
    string file = Path.Combine(outDir, name);
    img.SavePng(file);
    Console.WriteLine($"  {name,-30} {img.Width}x{img.Height}  {new FileInfo(file).Length,8:N0} bytes");
}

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
