using OriginalCircuit.Mech.STEP.Core;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Render;
using OriginalCircuit.Mech.STEP.Schema;
using OriginalCircuit.Mech.STEP.Tessellation;

namespace BlazorStepViewer.Services;

/// <summary>One named orthographic view direction (Z-up convention).</summary>
public readonly record struct ViewDef(string Name, Vec3 Direction, Vec3 Up);

/// <summary>The outcome of processing one uploaded STEP file.</summary>
public sealed record StepViewResult
{
    public bool Success { get; init; }
    public string? Error { get; init; }
    public string? Schema { get; init; }
    public int EntityCount { get; init; }
    public int TriangulatedFaces { get; init; }
    public int UnsupportedFaces { get; init; }
    public int Triangles { get; init; }
    public Vec3 SizeMm { get; init; }

    /// <summary>Ordered view name → SVG markup.</summary>
    public IReadOnlyList<(string Name, string Svg)> Views { get; init; } = [];
}

/// <summary>
/// Converts STEP bytes into the four standard engineering views (front, top, right, isometric) as
/// outline SVGs, using only the library's public Render API. All work is server-side and
/// pure-managed — no GPU, no native dependencies.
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
    public static StepViewResult Generate(byte[] stepBytes, int width = 520, int height = 400)
    {
        try
        {
            StepFile file = StepFile.ParseBytes(stepBytes);
            var model = new StepModel(file);

            var tessellator = new Tessellator(model);
            SceneNode scene = tessellator.TessellateScene();

            (Vec3 min, Vec3 max) = Renderer.Bounds(scene);

            var svgs = new List<(string, string)>(Views.Length);
            int triangles = 0;
            foreach (ViewDef v in Views)
            {
                svgs.Add((v.Name, RenderOutline(scene, v, width, height)));
            }

            foreach (SceneNode node in Flatten(scene))
            {
                triangles += node.Mesh?.TriangleCount ?? 0;
            }

            return new StepViewResult
            {
                Success = svgs.Count > 0,
                Schema = file.Header.SchemaIdentifiers.Count > 0 ? file.Header.SchemaIdentifiers[0] : null,
                EntityCount = file.Entities.Count,
                TriangulatedFaces = tessellator.TriangulatedFaceCount,
                UnsupportedFaces = tessellator.UnsupportedFaceCount,
                Triangles = triangles,
                SizeMm = max - min,
                Views = svgs,
            };
        }
        catch (Exception ex)
        {
            return new StepViewResult { Success = false, Error = ex.Message };
        }
    }

    private static string RenderOutline(SceneNode scene, ViewDef view, int width, int height)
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

        return OutlineRenderer.RenderSvg(scene, options);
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
