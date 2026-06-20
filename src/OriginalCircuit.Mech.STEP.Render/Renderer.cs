using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Schema;
using OriginalCircuit.Mech.STEP.Tessellation;
using OriginalCircuit.Mech.STEP.Topology;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Render;

/// <summary>Options controlling a software render.</summary>
public sealed class RenderOptions
{
    /// <summary>Output width in pixels.</summary>
    public int Width { get; init; } = 1024;

    /// <summary>Output height in pixels.</summary>
    public int Height { get; init; } = 768;

    /// <summary>Background colour.</summary>
    public Rgba Background { get; init; } = new(0.11, 0.12, 0.14);

    /// <summary>An explicit camera. If null, one is fitted to the scene bounds.</summary>
    public Camera? Camera { get; init; }

    /// <summary>Use an orthographic projection when auto-fitting (otherwise perspective).</summary>
    public bool Orthographic { get; init; }

    /// <summary>Direction from the eye toward the model when auto-fitting.</summary>
    public Vec3 ViewDirection { get; init; } = new(-1, -1, -0.7);

    /// <summary>The world up direction.</summary>
    public Vec3 Up { get; init; } = new(0, 0, 1);

    /// <summary>The direction the light travels (from the light toward the model).</summary>
    public Vec3 LightDirection { get; init; } = new(-0.4, -0.5, -0.75);

    /// <summary>Ambient light fraction in [0, 1].</summary>
    public double Ambient { get; init; } = 0.25;
}

/// <summary>A pure-managed z-buffer software renderer for tessellated scenes.</summary>
public static class Renderer
{
    /// <summary>Tessellates a model and renders it to an image (convenience for the full pipeline).</summary>
    public static Image RenderModel(StepModel model, RenderOptions? options = null, TessellationOptions? tessellation = null)
    {
        SceneNode scene = new Tessellator(model, tessellation).TessellateScene();
        return Render(scene, options);
    }

    /// <summary>Renders a scene to an image.</summary>
    public static Image Render(SceneNode scene, RenderOptions? options = null)
    {
        options ??= new RenderOptions();
        int w = options.Width, h = options.Height;
        var image = new Image(w, h, options.Background);
        var depth = new double[w * h];
        Array.Fill(depth, double.PositiveInfinity);

        Camera camera = options.Camera ?? FitCamera(scene, options);
        Vec3 light = options.LightDirection.Normalized();

        foreach ((TriangleMesh mesh, Matrix4 transform) in Meshes(scene))
        {
            RenderMesh(image, depth, camera, mesh, transform, light, options.Ambient);
        }

        return image;
    }

    private static void RenderMesh(Image image, double[] depth, Camera camera, TriangleMesh mesh, Matrix4 model, Vec3 light, double ambient)
    {
        // Per-part materials: precompute the part each triangle belongs to.
        var indices = mesh.Indices;
        foreach (MeshPart part in mesh.Parts)
        {
            Rgba color = part.Material?.Color ?? new Rgba(0.75, 0.75, 0.78);
            int end = part.IndexOffset + part.IndexCount;
            for (int t = part.IndexOffset; t + 2 < end; t += 3)
            {
                Vec3 p0 = model.TransformPoint(mesh.Positions[indices[t]]);
                Vec3 p1 = model.TransformPoint(mesh.Positions[indices[t + 1]]);
                Vec3 p2 = model.TransformPoint(mesh.Positions[indices[t + 2]]);
                Vec3 n0 = model.TransformDirection(mesh.Normals[indices[t]]);
                Vec3 n1 = model.TransformDirection(mesh.Normals[indices[t + 1]]);
                Vec3 n2 = model.TransformDirection(mesh.Normals[indices[t + 2]]);

                RasterizeTriangle(image, depth, camera, p0, p1, p2, n0, n1, n2, color, light, ambient);
            }
        }
    }

    private static void RasterizeTriangle(
        Image image, double[] depth, Camera camera,
        Vec3 p0, Vec3 p1, Vec3 p2, Vec3 n0, Vec3 n1, Vec3 n2,
        Rgba color, Vec3 light, double ambient)
    {
        int w = image.Width, h = image.Height;
        if (!camera.Project(p0, w, h, out double x0, out double y0, out double d0) ||
            !camera.Project(p1, w, h, out double x1, out double y1, out double d1) ||
            !camera.Project(p2, w, h, out double x2, out double y2, out double d2))
        {
            return; // a vertex behind the camera; skip (no near-plane clipping yet)
        }

        double area = ((x1 - x0) * (y2 - y0)) - ((x2 - x0) * (y1 - y0));
        if (SMath.Abs(area) < 1e-9)
        {
            return; // degenerate
        }

        int minX = SMath.Max(0, (int)SMath.Floor(Min3(x0, x1, x2)));
        int maxX = SMath.Min(w - 1, (int)SMath.Ceiling(Max3(x0, x1, x2)));
        int minY = SMath.Max(0, (int)SMath.Floor(Min3(y0, y1, y2)));
        int maxY = SMath.Min(h - 1, (int)SMath.Ceiling(Max3(y0, y1, y2)));
        double invArea = 1.0 / area;

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                double px = x + 0.5, py = y + 0.5;
                double w0 = (((x1 - px) * (y2 - py)) - ((x2 - px) * (y1 - py))) * invArea;
                double w1 = (((x2 - px) * (y0 - py)) - ((x0 - px) * (y2 - py))) * invArea;
                double w2 = 1 - w0 - w1;
                if (w0 < 0 || w1 < 0 || w2 < 0)
                {
                    continue;
                }

                double dpth = (w0 * d0) + (w1 * d1) + (w2 * d2);
                int idx = (y * w) + x;
                if (dpth >= depth[idx])
                {
                    continue;
                }

                Vec3 normal = ((n0 * w0) + (n1 * w1) + (n2 * w2)).Normalized();
                double ndl = SMath.Abs(normal.Dot(light)); // two-sided
                double intensity = SMath.Clamp(ambient + ((1 - ambient) * ndl), 0, 1);

                depth[idx] = dpth;
                image.SetPixel(x, y, color.R * intensity, color.G * intensity, color.B * intensity, 1.0);
            }
        }
    }

    /// <summary>Enumerates every mesh in the scene paired with its world transform.</summary>
    private static IEnumerable<(TriangleMesh Mesh, Matrix4 Transform)> Meshes(SceneNode scene)
    {
        foreach ((Matrix4 world, TriangleMesh? mesh) in Flatten(scene, Matrix4.Identity))
        {
            if (mesh is { } m)
            {
                yield return (m, world);
            }
        }
    }

    private static IEnumerable<(Matrix4 World, TriangleMesh? Mesh)> Flatten(SceneNode node, Matrix4 parent)
    {
        Matrix4 world = parent * node.Transform;
        yield return (world, node.Mesh);
        foreach (SceneNode child in node.Children)
        {
            foreach ((Matrix4, TriangleMesh?) t in Flatten(child, world))
            {
                yield return t;
            }
        }
    }

    private static Camera FitCamera(SceneNode scene, RenderOptions options)
    {
        (Vec3 min, Vec3 max) = Bounds(scene);
        double aspect = (double)options.Width / options.Height;
        return options.Orthographic
            ? Camera.FitOrthographic(min, max, options.ViewDirection, options.Up, aspect)
            : Camera.FitPerspective(min, max, options.ViewDirection, options.Up, aspect);
    }

    /// <summary>The world-space bounding box of all geometry in the scene.</summary>
    public static (Vec3 Min, Vec3 Max) Bounds(SceneNode scene)
    {
        double minX = double.MaxValue, minY = double.MaxValue, minZ = double.MaxValue;
        double maxX = double.MinValue, maxY = double.MinValue, maxZ = double.MinValue;
        bool any = false;

        foreach ((Matrix4 world, TriangleMesh? mesh) in Flatten(scene, Matrix4.Identity))
        {
            if (mesh is null)
            {
                continue;
            }

            foreach (Vec3 local in mesh.Positions)
            {
                Vec3 p = world.TransformPoint(local);
                any = true;
                minX = SMath.Min(minX, p.X); minY = SMath.Min(minY, p.Y); minZ = SMath.Min(minZ, p.Z);
                maxX = SMath.Max(maxX, p.X); maxY = SMath.Max(maxY, p.Y); maxZ = SMath.Max(maxZ, p.Z);
            }
        }

        return any
            ? (new Vec3(minX, minY, minZ), new Vec3(maxX, maxY, maxZ))
            : (new Vec3(-1, -1, -1), new Vec3(1, 1, 1));
    }

    private static double Min3(double a, double b, double c) => SMath.Min(a, SMath.Min(b, c));

    private static double Max3(double a, double b, double c) => SMath.Max(a, SMath.Max(b, c));
}
