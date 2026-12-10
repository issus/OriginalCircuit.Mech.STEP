using System.Globalization;
using System.Text;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Schema;
using OriginalCircuit.Mech.STEP.Tessellation;
using OriginalCircuit.Mech.STEP.Topology;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Render;

/// <summary>Options for outline (edge / hidden-line) rendering.</summary>
public sealed class OutlineOptions
{
    /// <summary>Output width in pixels (raster) / SVG viewbox.</summary>
    public int Width { get; init; } = 1600;

    /// <summary>Output height in pixels (raster) / SVG viewbox.</summary>
    public int Height { get; init; } = 1200;

    /// <summary>An explicit camera. If null, one is fitted to the scene.</summary>
    public Camera? Camera { get; init; }

    /// <summary>Use orthographic projection when auto-fitting (the norm for technical drawings).</summary>
    public bool Orthographic { get; init; } = true;

    /// <summary>Direction from the eye toward the model when auto-fitting (default: straight down for a PCB top view).</summary>
    public Vec3 ViewDirection { get; init; } = new(0, 0, -1);

    /// <summary>The world up direction.</summary>
    public Vec3 Up { get; init; } = new(0, 1, 0);

    /// <summary>Line colour (default black).</summary>
    public Rgba LineColor { get; init; } = new(0, 0, 0);

    /// <summary>Raster background (default opaque white; set alpha 0 for transparent).</summary>
    public Rgba Background { get; init; } = new(1, 1, 1, 1);

    /// <summary>Stroke width in pixels.</summary>
    public double StrokeWidth { get; init; } = 1.4;

    /// <summary>Remove edges hidden behind geometry from this view (true = visible edges only).</summary>
    public bool HiddenLineRemoval { get; init; } = true;

    /// <summary>
    /// Include smooth-surface silhouette/outline edges (e.g. a cylinder's profile). On meshes
    /// with vertex normals the contour is traced through the triangles, where the normal turns
    /// edge-on to the view, so it stays smooth however the surface was triangulated.
    /// </summary>
    public bool IncludeSilhouette { get; init; } = true;

    /// <summary>
    /// Also draw within-face crease edges sharper than this angle (degrees). Off by default
    /// (0): real model edges are detected as edges between B-rep faces, so creases are rarely
    /// needed and a low value would draw curved-surface facets.
    /// </summary>
    public double CreaseAngleDegrees { get; init; }

    /// <summary>Depth bias (in normalised [0,1] depth) so on-surface edges are not self-occluded.</summary>
    public double DepthBias { get; init; } = 2e-3;
}

/// <summary>
/// Renders a tessellated scene as a clean line drawing: only feature edges (boundaries, edges
/// between B-rep faces, and smooth silhouettes), with hidden-line removal, as raster (PNG) or
/// vector (SVG). Designed for 2D documentation of PCBs and their components.
/// </summary>
public static class OutlineRenderer
{
    private readonly record struct Seg2(double X0, double Y0, double X1, double Y1);

    /// <summary>Renders the model's outline to a raster image.</summary>
    public static Image RenderRasterModel(StepModel model, OutlineOptions? options = null, TessellationOptions? tessellation = null)
        => RenderRaster(new Tessellator(model, tessellation).TessellateScene(), options);

    /// <summary>Renders the model's outline to an SVG string.</summary>
    public static string RenderSvgModel(StepModel model, OutlineOptions? options = null, TessellationOptions? tessellation = null)
        => RenderSvg(new Tessellator(model, tessellation).TessellateScene(), options);

    /// <summary>Renders a scene's outline to a raster image.</summary>
    public static Image RenderRaster(SceneNode scene, OutlineOptions? options = null)
    {
        options ??= new OutlineOptions();
        (List<Seg2> segments, int w, int h) = Compute(scene, options);

        var image = new Image(w, h, options.Background);
        double half = options.StrokeWidth / 2;
        foreach (Seg2 s in segments)
        {
            StampLine(image, s.X0, s.Y0, s.X1, s.Y1, options.LineColor, half);
        }

        return image;
    }

    /// <summary>Renders a scene's outline to an SVG string.</summary>
    public static string RenderSvg(SceneNode scene, OutlineOptions? options = null)
    {
        options ??= new OutlineOptions();
        (List<Seg2> segments, int w, int h) = Compute(scene, options);

        var sb = new StringBuilder();
        sb.Append(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{w}\" height=\"{h}\" viewBox=\"0 0 {w} {h}\">\n");
        if (options.Background.A > 0)
        {
            sb.Append("<rect width=\"100%\" height=\"100%\" fill=\"").Append(Hex(options.Background)).Append("\"/>\n");
        }

        sb.Append("<g stroke=\"").Append(Hex(options.LineColor)).Append("\" stroke-width=\"")
          .Append(options.StrokeWidth.ToString(CultureInfo.InvariantCulture))
          .Append("\" stroke-linecap=\"round\" fill=\"none\">\n");
        foreach (Seg2 s in segments)
        {
            sb.AppendFormat(CultureInfo.InvariantCulture, "<line x1=\"{0:0.##}\" y1=\"{1:0.##}\" x2=\"{2:0.##}\" y2=\"{3:0.##}\"/>\n", s.X0, s.Y0, s.X1, s.Y1);
        }

        sb.Append("</g>\n</svg>\n");
        return sb.ToString();
    }

    // ---- core --------------------------------------------------------------

    private static (List<Seg2> Segments, int W, int H) Compute(SceneNode scene, OutlineOptions opts)
    {
        int w = opts.Width, h = opts.Height;
        Camera camera = opts.Camera ?? FitCamera(scene, opts, w, h);

        List<(TriangleMesh Mesh, Matrix4 World)> meshes = Flatten(scene).ToList();

        // Depth buffer for hidden-line removal (the whole scene, so components occlude each other).
        var depth = new double[w * h];
        Array.Fill(depth, double.PositiveInfinity);
        if (opts.HiddenLineRemoval)
        {
            foreach ((TriangleMesh mesh, Matrix4 world) in meshes)
            {
                RasterizeDepth(mesh, world, camera, depth, w, h);
            }
        }

        // Weld all triangles (world space) into a shared vertex set, tagging each triangle with a
        // unique per-face key and front/back facing, then accumulate edges.
        var verts = new List<Vec3>();
        var weldMap = new Dictionary<(long, long, long), int>();
        var edges = new Dictionary<(int, int), List<(int FaceKey, Vec3 Normal, bool Front)>>();
        int faceKeyCounter = 0;
        var segments = new List<Seg2>();

        // Smooth surfaces carry vertex normals: their silhouette is traced through the triangles
        // where n·(towards the viewer) changes sign, interpolated along the edges, so it follows
        // the true contour instead of zig-zagging along whichever triangle edges flip facing.
        // Meshes without normals fall back to the facing-flip edges.
        var contour = new List<(Vec3 A, Vec3 B)>();

        foreach ((TriangleMesh mesh, Matrix4 world) in meshes)
        {
            // Triangle index -> face key (one key per mesh part occurrence).
            var triFaceKey = new int[mesh.Indices.Count / 3];
            foreach (MeshPart part in mesh.Parts)
            {
                int key = faceKeyCounter++;
                for (int i = part.IndexOffset; i + 2 < part.IndexOffset + part.IndexCount; i += 3)
                {
                    triFaceKey[i / 3] = key;
                }
            }

            bool smooth = opts.IncludeSilhouette && mesh.Normals.Count == mesh.Positions.Count;
            for (int t = 0; t + 2 < mesh.Indices.Count; t += 3)
            {
                if (smooth)
                {
                    TraceContour(contour, mesh, world, t, camera);
                }

                Vec3 p0 = world.TransformPoint(mesh.Positions[mesh.Indices[t]]);
                Vec3 p1 = world.TransformPoint(mesh.Positions[mesh.Indices[t + 1]]);
                Vec3 p2 = world.TransformPoint(mesh.Positions[mesh.Indices[t + 2]]);

                Vec3 normal = (p1 - p0).Cross(p2 - p0);
                if (normal.LengthSquared < 1e-20)
                {
                    continue;
                }

                normal = normal.Normalized();
                Vec3 centroid = (p0 + p1 + p2) / 3.0;
                bool front = normal.Dot(camera.Eye - centroid) > 0;
                int fk = triFaceKey[t / 3];

                int w0 = Weld(verts, weldMap, p0);
                int w1 = Weld(verts, weldMap, p1);
                int w2 = Weld(verts, weldMap, p2);
                AddEdge(edges, w0, w1, fk, normal, front, smooth);
                AddEdge(edges, w1, w2, fk, normal, front, smooth);
                AddEdge(edges, w2, w0, fk, normal, front, smooth);
            }
        }

        // cos(threshold): a within-face edge is a crease when normal·normal < creaseCos. Use -2
        // when disabled so the test never fires (dot is always >= -1).
        double creaseCos = opts.CreaseAngleDegrees > 0 ? SMath.Cos(opts.CreaseAngleDegrees * SMath.PI / 180) : -2;

        foreach ((Vec3 a, Vec3 b) in contour)
        {
            EmitVisible(segments, a, b, camera, depth, w, h, opts);
        }

        foreach (((int A, int B) key, List<(int FaceKey, Vec3 Normal, bool Front)> tris) in edges)
        {
            if (!IsFeatureEdge(tris, creaseCos, opts.IncludeSilhouette))
            {
                continue;
            }

            EmitVisible(segments, verts[key.A], verts[key.B], camera, depth, w, h, opts);
        }

        return (segments, w, h);
    }

    private static bool IsFeatureEdge(List<(int FaceKey, Vec3 Normal, bool Front)> tris, double creaseCos, bool includeSilhouette)
    {
        if (tris.Count != 2)
        {
            return true; // boundary (1) or non-manifold (>2): always an outline edge
        }

        (int FaceKey, Vec3 Normal, bool Front) a = tris[0];
        (int FaceKey, Vec3 Normal, bool Front) b = tris[1];

        if (a.FaceKey != b.FaceKey)
        {
            return true; // edge between two B-rep faces = a real model edge
        }

        if (includeSilhouette && a.Front != b.Front && a.FaceKey >= 0)
        {
            return true; // silhouette of a mesh without normals (front/back transition)
        }

        return a.Normal.Dot(b.Normal) < creaseCos; // optional sharp crease within a face
    }

    private static void EmitVisible(List<Seg2> segments, Vec3 a, Vec3 b, Camera camera, double[] depth, int w, int h, OutlineOptions opts)
    {
        if (!camera.Project(a, w, h, out double ax, out double ay, out double ad) ||
            !camera.Project(b, w, h, out double bx, out double by, out double bd))
        {
            return; // a vertex behind the camera
        }

        if (!opts.HiddenLineRemoval)
        {
            segments.Add(new Seg2(ax, ay, bx, by));
            return;
        }

        double pixelLen = SMath.Sqrt(((bx - ax) * (bx - ax)) + ((by - ay) * (by - ay)));
        int samples = SMath.Max(2, (int)SMath.Ceiling(pixelLen));

        bool inRun = false;
        double runX = 0, runY = 0, prevX = 0, prevY = 0;
        for (int i = 0; i <= samples; i++)
        {
            double t = (double)i / samples;
            double sx = ax + ((bx - ax) * t);
            double sy = ay + ((by - ay) * t);
            double sd = ad + ((bd - ad) * t);

            bool visible = IsVisible(sx, sy, sd, depth, w, h, opts.DepthBias);
            if (visible && !inRun)
            {
                inRun = true;
                runX = sx;
                runY = sy;
            }
            else if (!visible && inRun)
            {
                inRun = false;
                segments.Add(new Seg2(runX, runY, prevX, prevY));
            }

            prevX = sx;
            prevY = sy;
        }

        if (inRun)
        {
            segments.Add(new Seg2(runX, runY, prevX, prevY));
        }
    }

    private static bool IsVisible(double sx, double sy, double sd, double[] depth, int w, int h, double bias)
    {
        int cx = (int)SMath.Round(sx);
        int cy = (int)SMath.Round(sy);
        if ((uint)cx >= (uint)w || (uint)cy >= (uint)h)
        {
            return false; // the sample point itself is off-screen
        }

        // Compare against the farthest depth in a 3x3 neighbourhood (out-of-bounds = background).
        // A feature edge lies on the boundary of the surface it belongs to, so on a steeply
        // foreshortened (grazing) face the single pixel under the edge can hold a slightly nearer
        // interior sample and wrongly occlude it — which broke silhouette edges into fragments.
        // A genuine boundary always has a farther/background neighbour, so it stays intact, while
        // an edge truly behind nearer geometry has only nearer neighbours and is still hidden.
        double farthest = double.NegativeInfinity;
        for (int dy = -1; dy <= 1; dy++)
        {
            int y = cy + dy;
            for (int dx = -1; dx <= 1; dx++)
            {
                int x = cx + dx;
                double d = (uint)x >= (uint)w || (uint)y >= (uint)h ? double.PositiveInfinity : depth[(y * w) + x];
                if (d > farthest)
                {
                    farthest = d;
                }
            }
        }

        return sd <= farthest + bias;
    }

    private static int Weld(List<Vec3> verts, Dictionary<(long, long, long), int> map, Vec3 p)
    {
        (long, long, long) key = (
            (long)SMath.Round(p.X * 1e5),
            (long)SMath.Round(p.Y * 1e5),
            (long)SMath.Round(p.Z * 1e5));
        if (map.TryGetValue(key, out int idx))
        {
            return idx;
        }

        idx = verts.Count;
        map[key] = idx;
        verts.Add(p);
        return idx;
    }

    /// <summary>
    /// The piece of the smooth silhouette inside triangle <paramref name="t"/>, if it has one: with
    /// g = n·v at each corner (n the vertex normal, v towards the viewer), the contour crosses each
    /// edge whose corners differ in sign at the linearly interpolated zero of g.
    /// </summary>
    private static void TraceContour(List<(Vec3 A, Vec3 B)> contour, TriangleMesh mesh, Matrix4 world, int t, Camera camera)
    {
        Span<Vec3> p = stackalloc Vec3[3];
        Span<Vec3> n = stackalloc Vec3[3];
        Span<double> g = stackalloc double[3];
        for (int k = 0; k < 3; k++)
        {
            int i = mesh.Indices[t + k];
            p[k] = world.TransformPoint(mesh.Positions[i]);
            n[k] = world.TransformDirection(mesh.Normals[i]);
        }

        // A flat triangle (all its normals alike) has no contour of its own inside it.
        if (n[0].Dot(n[1]) > (1 - 1e-12) * n[0].Length * n[1].Length && n[0].Dot(n[2]) > (1 - 1e-12) * n[0].Length * n[2].Length)
        {
            return;
        }

        for (int k = 0; k < 3; k++)
        {
            g[k] = n[k].Dot(camera.TowardViewer(p[k]).Normalized());
        }

        Vec3? first = null;
        for (int k = 0; k < 3; k++)
        {
            int j = (k + 1) % 3;
            if ((g[k] > 0) != (g[j] > 0))
            {
                Vec3 x = p[k] + ((p[j] - p[k]) * (g[k] / (g[k] - g[j])));
                if (first is Vec3 a)
                {
                    contour.Add((a, x));
                    return;
                }

                first = x;
            }
        }
    }

    private static void AddEdge(Dictionary<(int, int), List<(int, Vec3, bool)>> edges, int a, int b, int faceKey, Vec3 n, bool front, bool smooth)
    {
        // An edge of a mesh with normals takes no part in the facing-flip silhouette: its
        // contour is traced through the triangles. Its face key is stored negated (minus one) to
        // say so, which still keeps faces apart.
        faceKey = smooth ? -faceKey - 1 : faceKey;
        (int, int) key = a < b ? (a, b) : (b, a);
        if (!edges.TryGetValue(key, out List<(int, Vec3, bool)>? list))
        {
            list = [];
            edges[key] = list;
        }

        list.Add((faceKey, n, front));
    }

    // ---- depth rasteriser (z only) ----------------------------------------

    private static void RasterizeDepth(TriangleMesh mesh, Matrix4 model, Camera camera, double[] depth, int w, int h)
    {
        for (int t = 0; t + 2 < mesh.Indices.Count; t += 3)
        {
            Vec3 p0 = model.TransformPoint(mesh.Positions[mesh.Indices[t]]);
            Vec3 p1 = model.TransformPoint(mesh.Positions[mesh.Indices[t + 1]]);
            Vec3 p2 = model.TransformPoint(mesh.Positions[mesh.Indices[t + 2]]);

            if (!camera.Project(p0, w, h, out double x0, out double y0, out double d0) ||
                !camera.Project(p1, w, h, out double x1, out double y1, out double d1) ||
                !camera.Project(p2, w, h, out double x2, out double y2, out double d2))
            {
                continue;
            }

            double area = ((x1 - x0) * (y2 - y0)) - ((x2 - x0) * (y1 - y0));
            if (SMath.Abs(area) < 1e-9)
            {
                continue;
            }

            double invArea = 1.0 / area;
            int minX = SMath.Max(0, (int)SMath.Floor(Min3(x0, x1, x2)));
            int maxX = SMath.Min(w - 1, (int)SMath.Ceiling(Max3(x0, x1, x2)));
            int minY = SMath.Max(0, (int)SMath.Floor(Min3(y0, y1, y2)));
            int maxY = SMath.Min(h - 1, (int)SMath.Ceiling(Max3(y0, y1, y2)));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    double px = x + 0.5, py = y + 0.5;
                    double l0 = (((x1 - px) * (y2 - py)) - ((x2 - px) * (y1 - py))) * invArea;
                    double l1 = (((x2 - px) * (y0 - py)) - ((x0 - px) * (y2 - py))) * invArea;
                    double l2 = 1 - l0 - l1;
                    if (l0 < 0 || l1 < 0 || l2 < 0)
                    {
                        continue;
                    }

                    double dpth = (l0 * d0) + (l1 * d1) + (l2 * d2);
                    int idx = (y * w) + x;
                    if (dpth < depth[idx])
                    {
                        depth[idx] = dpth;
                    }
                }
            }
        }
    }

    // ---- anti-aliased thick line ------------------------------------------

    private static void StampLine(Image image, double x0, double y0, double x1, double y1, Rgba color, double halfWidth)
    {
        double pad = halfWidth + 1;
        int minX = SMath.Max(0, (int)SMath.Floor(SMath.Min(x0, x1) - pad));
        int maxX = SMath.Min(image.Width - 1, (int)SMath.Ceiling(SMath.Max(x0, x1) + pad));
        int minY = SMath.Max(0, (int)SMath.Floor(SMath.Min(y0, y1) - pad));
        int maxY = SMath.Min(image.Height - 1, (int)SMath.Ceiling(SMath.Max(y0, y1) + pad));

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                double d = DistanceToSegment(x + 0.5, y + 0.5, x0, y0, x1, y1);
                double cov = SMath.Clamp(halfWidth + 0.5 - d, 0, 1);
                if (cov > 0)
                {
                    Blend(image, x, y, color, cov);
                }
            }
        }
    }

    private static void Blend(Image image, int x, int y, Rgba c, double cov)
    {
        int i = ((y * image.Width) + x) * 4;
        byte[] px = image.Pixels;
        px[i] = Mix(px[i], c.R, cov);
        px[i + 1] = Mix(px[i + 1], c.G, cov);
        px[i + 2] = Mix(px[i + 2], c.B, cov);
        px[i + 3] = (byte)SMath.Clamp((int)SMath.Round((px[i + 3] / 255.0 * (1 - cov) + cov) * 255), 0, 255);
    }

    private static byte Mix(byte dst, double srcUnit, double cov)
    {
        double v = ((dst / 255.0) * (1 - cov)) + (srcUnit * cov);
        return (byte)SMath.Clamp((int)SMath.Round(v * 255), 0, 255);
    }

    private static double DistanceToSegment(double px, double py, double ax, double ay, double bx, double by)
    {
        double dx = bx - ax, dy = by - ay;
        double len2 = (dx * dx) + (dy * dy);
        if (len2 < 1e-12)
        {
            double ex = px - ax, ey = py - ay;
            return SMath.Sqrt((ex * ex) + (ey * ey));
        }

        double t = SMath.Clamp((((px - ax) * dx) + ((py - ay) * dy)) / len2, 0, 1);
        double cx = ax + (t * dx), cy = ay + (t * dy);
        double ddx = px - cx, ddy = py - cy;
        return SMath.Sqrt((ddx * ddx) + (ddy * ddy));
    }

    // ---- shared helpers ----------------------------------------------------

    private static Camera FitCamera(SceneNode scene, OutlineOptions opts, int w, int h)
    {
        (Vec3 min, Vec3 max) = Renderer.Bounds(scene);
        double aspect = (double)w / h;
        return opts.Orthographic
            ? Camera.FitOrthographic(min, max, opts.ViewDirection, opts.Up, aspect)
            : Camera.FitPerspective(min, max, opts.ViewDirection, opts.Up, aspect);
    }

    private static IEnumerable<(TriangleMesh, Matrix4)> Flatten(SceneNode node) => Flatten(node, Matrix4.Identity);

    private static IEnumerable<(TriangleMesh, Matrix4)> Flatten(SceneNode node, Matrix4 parent)
    {
        Matrix4 world = parent * node.Transform;
        if (node.Mesh is { } mesh)
        {
            yield return (mesh, world);
        }

        foreach (SceneNode child in node.Children)
        {
            foreach ((TriangleMesh, Matrix4) t in Flatten(child, world))
            {
                yield return t;
            }
        }
    }

    private static string Hex(Rgba c)
    {
        static int B(double v) => SMath.Clamp((int)SMath.Round(v * 255), 0, 255);
        return $"#{B(c.R):x2}{B(c.G):x2}{B(c.B):x2}";
    }

    private static double Min3(double a, double b, double c) => SMath.Min(a, SMath.Min(b, c));

    private static double Max3(double a, double b, double c) => SMath.Max(a, SMath.Max(b, c));
}
