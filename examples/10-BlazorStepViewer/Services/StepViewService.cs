using System.Text;
using OriginalCircuit.Mech.STEP.Core;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Render;
using OriginalCircuit.Mech.STEP.Schema;
using OriginalCircuit.Mech.STEP.Tessellation;
using OriginalCircuit.Mech.STEP.Topology;

namespace BlazorStepViewer.Services;

/// <summary>How to render each view.</summary>
public enum RenderStyle
{
    /// <summary>Clean hidden-line drawings (feature edges only).</summary>
    Outline,

    /// <summary>Shaded, "photo-realistic" surfaces (flat Lambert shading).</summary>
    Realistic,
}

/// <summary>
/// How finely curved surfaces are tessellated. Higher levels use a tighter chord tolerance and
/// more segments per curve, so cylinders/spheres look smoother (at the cost of more triangles).
/// </summary>
public enum DetailLevel
{
    Low,
    Medium,
    High,
    Ultra,
}

/// <summary>One named orthographic view direction (Z-up convention).</summary>
public readonly record struct ViewDef(string Name, Vec3 Direction, Vec3 Up);

/// <summary>A single rendered view: inline SVG markup plus a data URI for downloading it.</summary>
public sealed record StepView(string Name, string Svg, string DataUri);

/// <summary>The outcome of processing one uploaded STEP file.</summary>
public sealed record StepViewResult
{
    public bool Success { get; init; }
    public string? Error { get; init; }
    public RenderStyle Style { get; init; }
    public DetailLevel Detail { get; init; }
    public string? Schema { get; init; }
    public int EntityCount { get; init; }
    public int TriangulatedFaces { get; init; }
    public int UnsupportedFaces { get; init; }
    public int Triangles { get; init; }
    public Vec3 SizeMm { get; init; }
    public IReadOnlyList<StepView> Views { get; init; } = [];
}

/// <summary>
/// Converts STEP bytes into the four standard engineering views (front, top, right, isometric),
/// rendered as <b>SVG</b> in either style — outline (hidden-line) or realistic (shaded) — using
/// only the library's public Render API. All work is server-side and pure-managed: no GPU, no
/// native dependencies, and the output is always resolution-independent vector.
/// </summary>
public static class StepViewService
{
    private static readonly ViewDef[] Views =
    [
        new("Front", new Vec3(0, 1, 0), new Vec3(0, 0, 1)),
        new("Top", new Vec3(0, 0, -1), new Vec3(0, 1, 0)),
        new("Right", new Vec3(-1, 0, 0), new Vec3(0, 0, 1)),
        new("Isometric", new Vec3(-1, -1, -0.8), new Vec3(0, 0, 1)),
    ];

    /// <summary>Parses, tessellates, and renders the four views. Never throws — failures are reported in the result.</summary>
    public static StepViewResult Generate(
        byte[] stepBytes,
        RenderStyle style = RenderStyle.Outline,
        DetailLevel detail = DetailLevel.High,
        int width = 560,
        int height = 420)
    {
        try
        {
            StepFile file = StepFile.ParseBytes(stepBytes);
            var model = new StepModel(file);

            // The level-of-detail control drives the tessellation tolerance: tighter tolerance and
            // more curve segments => smoother cylinders/spheres (and more triangles).
            var tessellator = new Tessellator(model, TessellationFor(detail));
            SceneNode scene = tessellator.TessellateScene();

            (Vec3 min, Vec3 max) = Renderer.Bounds(scene);

            var views = new List<StepView>(Views.Length);
            foreach (ViewDef v in Views)
            {
                string svg = style == RenderStyle.Realistic
                    ? RenderRealistic(scene, v, width, height)
                    : RenderOutline(scene, v, width, height);
                views.Add(MakeView(v.Name, svg));
            }

            int triangles = 0;
            foreach (SceneNode node in Flatten(scene))
            {
                triangles += node.Mesh?.TriangleCount ?? 0;
            }

            return new StepViewResult
            {
                Success = true,
                Style = style,
                Detail = detail,
                Schema = file.Header.SchemaIdentifiers.Count > 0 ? file.Header.SchemaIdentifiers[0] : null,
                EntityCount = file.Entities.Count,
                TriangulatedFaces = tessellator.TriangulatedFaceCount,
                UnsupportedFaces = tessellator.UnsupportedFaceCount,
                Triangles = triangles,
                SizeMm = max - min,
                Views = views,
            };
        }
        catch (Exception ex)
        {
            return new StepViewResult { Success = false, Error = ex.Message, Style = style, Detail = detail };
        }
    }

    // Map a level-of-detail to tessellation options. ChordTolerance is the max chord deviation in
    // model units (mm); MinCurveSegments is the floor on segments for a full circle.
    private static TessellationOptions TessellationFor(DetailLevel detail) => detail switch
    {
        DetailLevel.Low => new TessellationOptions { ChordTolerance = 0.10, MinCurveSegments = 6 },
        DetailLevel.Medium => new TessellationOptions { ChordTolerance = 0.03, MinCurveSegments = 12 },
        DetailLevel.High => new TessellationOptions { ChordTolerance = 0.01, MinCurveSegments = 24 },
        DetailLevel.Ultra => new TessellationOptions { ChordTolerance = 0.003, MinCurveSegments = 48 },
        _ => TessellationOptions.Default,
    };

    // Outline: feature edges only, hidden-line removed, transparent background.
    private static string RenderOutline(SceneNode scene, ViewDef view, int width, int height) =>
        OutlineRenderer.RenderSvg(scene, new OutlineOptions
        {
            Width = width,
            Height = height,
            Orthographic = true,
            ViewDirection = view.Direction,
            Up = view.Up,
            HiddenLineRemoval = true,
            IncludeSilhouette = true,
            Background = new Rgba(0, 0, 0, 0),
            LineColor = new Rgba(0.1, 0.12, 0.15),
            StrokeWidth = 1.3,
        });

    // Realistic: shaded vector via the painter's algorithm (back-to-front filled triangles).
    // Perspective is used only for the isometric view; the orthographic trio stays parallel.
    private static string RenderRealistic(SceneNode scene, ViewDef view, int width, int height) =>
        SvgExporter.Render(scene, new RenderOptions
        {
            Width = width,
            Height = height,
            Orthographic = view.Name != "Isometric",
            ViewDirection = view.Direction,
            Up = view.Up,
            Background = new Rgba(0.96, 0.97, 0.98),
            Ambient = 0.35,
            LightDirection = new Vec3(-0.4, -0.5, -0.75),
        });

    private static StepView MakeView(string name, string svg)
    {
        string dataUri = "data:image/svg+xml;base64," + Convert.ToBase64String(Encoding.UTF8.GetBytes(svg));
        return new StepView(name, svg, dataUri);
    }

    private static IEnumerable<SceneNode> Flatten(SceneNode node)
    {
        yield return node;
        foreach (SceneNode child in node.Children)
        {
            foreach (SceneNode d in Flatten(child))
            {
                yield return d;
            }
        }
    }
}
