using System.Text;
using OriginalCircuit.Mech.STEP.Core;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Render;
using OriginalCircuit.Mech.STEP.Schema;
using OriginalCircuit.Mech.STEP.Tessellation;

namespace BlazorStepViewer.Services;

/// <summary>How to render each view.</summary>
public enum RenderStyle
{
    /// <summary>Clean hidden-line drawings as vector SVG.</summary>
    Outline,

    /// <summary>Shaded, "photo-realistic" raster images (PNG).</summary>
    Realistic,
}

/// <summary>One named orthographic view direction (Z-up convention).</summary>
public readonly record struct ViewDef(string Name, Vec3 Direction, Vec3 Up);

/// <summary>
/// A single rendered view, ready for the page to display and offer as a download. Outline views
/// are inline SVG markup; realistic views are PNG data URIs shown via an <c>&lt;img&gt;</c>.
/// </summary>
public sealed record StepView(string Name, bool IsSvg, string? SvgMarkup, string DataUri, string FileExtension);

/// <summary>The outcome of processing one uploaded STEP file.</summary>
public sealed record StepViewResult
{
    public bool Success { get; init; }
    public string? Error { get; init; }
    public RenderStyle Style { get; init; }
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
/// rendered either as outline SVGs or as shaded PNGs, using only the library's public Render API.
/// All work is server-side and pure-managed — no GPU, no native dependencies.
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
    public static StepViewResult Generate(byte[] stepBytes, RenderStyle style = RenderStyle.Outline, int width = 560, int height = 420)
    {
        try
        {
            StepFile file = StepFile.ParseBytes(stepBytes);
            var model = new StepModel(file);

            var tessellator = new Tessellator(model);
            SceneNode scene = tessellator.TessellateScene();

            (Vec3 min, Vec3 max) = Renderer.Bounds(scene);

            var views = new List<StepView>(Views.Length);
            foreach (ViewDef v in Views)
            {
                views.Add(style == RenderStyle.Realistic
                    ? RenderRealistic(scene, v, width, height)
                    : RenderOutline(scene, v, width, height));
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
            return new StepViewResult { Success = false, Error = ex.Message, Style = style };
        }
    }

    private static StepView RenderOutline(SceneNode scene, ViewDef view, int width, int height)
    {
        var options = new OutlineOptions
        {
            Width = width,
            Height = height,
            Orthographic = true,
            ViewDirection = view.Direction,
            Up = view.Up,
            HiddenLineRemoval = true,
            IncludeSilhouette = true,
            Background = new Rgba(0, 0, 0, 0), // transparent so the page background shows through
            LineColor = new Rgba(0.1, 0.12, 0.15),
            StrokeWidth = 1.3,
        };

        string svg = OutlineRenderer.RenderSvg(scene, options);
        string dataUri = "data:image/svg+xml;base64," + Convert.ToBase64String(Encoding.UTF8.GetBytes(svg));
        return new StepView(view.Name, IsSvg: true, SvgMarkup: svg, DataUri: dataUri, FileExtension: "svg");
    }

    private static StepView RenderRealistic(SceneNode scene, ViewDef view, int width, int height)
    {
        bool isometric = view.Name == "Isometric";
        var options = new RenderOptions
        {
            // Render at 2× then let the browser downscale for a crisp, anti-aliased look.
            Width = width * 2,
            Height = height * 2,
            Orthographic = !isometric,          // perspective only for the isometric view
            ViewDirection = view.Direction,
            Up = view.Up,
            Background = new Rgba(0.97, 0.975, 0.98),
            Ambient = 0.35,
            LightDirection = new Vec3(-0.4, -0.5, -0.75),
        };

        Image image = Renderer.Render(scene, options);
        string dataUri = "data:image/png;base64," + Convert.ToBase64String(image.ToPng());
        return new StepView(view.Name, IsSvg: false, SvgMarkup: null, DataUri: dataUri, FileExtension: "png");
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
