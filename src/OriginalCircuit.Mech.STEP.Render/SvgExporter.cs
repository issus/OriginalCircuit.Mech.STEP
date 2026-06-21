using System.Globalization;
using System.Text;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Tessellation;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Render;

/// <summary>
/// Exports a tessellated scene to SVG: a shaded 2D vector view (painter's algorithm) and a
/// wireframe of projected triangle edges. Useful for top-down 2D drawings.
/// </summary>
public static class SvgExporter
{
    /// <summary>
    /// A shaded vector rendering: triangles projected with the options' camera, sorted back to
    /// front and filled with flat Lambert shading.
    /// </summary>
    public static string Render(SceneNode scene, RenderOptions? options = null)
    {
        options ??= new RenderOptions { Orthographic = true, ViewDirection = new Vec3(0, 0, -1), Up = new Vec3(0, 1, 0) };
        Camera camera = options.Camera ?? FitCamera(scene, options);
        Vec3 light = options.LightDirection.Normalized();
        int w = options.Width, h = options.Height;

        var faces = new List<(double Depth, string Points, Rgba Color)>();
        foreach ((TriangleMesh mesh, Matrix4 model) in Meshes(scene))
        {
            foreach (MeshPart part in mesh.Parts)
            {
                Rgba baseColor = part.Material?.Color ?? new Rgba(0.75, 0.75, 0.78);
                int end = part.IndexOffset + part.IndexCount;
                for (int t = part.IndexOffset; t + 2 < end; t += 3)
                {
                    Vec3 a = model.TransformPoint(mesh.Positions[mesh.Indices[t]]);
                    Vec3 b = model.TransformPoint(mesh.Positions[mesh.Indices[t + 1]]);
                    Vec3 c = model.TransformPoint(mesh.Positions[mesh.Indices[t + 2]]);

                    Vec3 geo = (b - a).Cross(c - a);
                    if (geo.LengthSquared < 1e-20)
                    {
                        continue; // degenerate sliver
                    }

                    Vec3 normal = geo.Normalized();

                    // Back-face culling. The tessellator winds triangles outward, so a triangle whose
                    // outward normal points away from the camera is on the far side of the solid.
                    // Dropping it leaves only the visible front shell and avoids painter's-algorithm
                    // overdraw (a back face sorting in front of a nearer face — the "holey" look).
                    Vec3 centroid = (a + b + c) / 3.0;
                    if (normal.Dot(camera.Eye - centroid) <= 0)
                    {
                        continue;
                    }

                    if (!camera.Project(a, w, h, out double ax, out double ay, out double ad) ||
                        !camera.Project(b, w, h, out double bx, out double by, out double bd) ||
                        !camera.Project(c, w, h, out double cx, out double cy, out double cd))
                    {
                        continue;
                    }

                    double intensity = SMath.Clamp(options.Ambient + ((1 - options.Ambient) * SMath.Abs(normal.Dot(light))), 0, 1);
                    Rgba shaded = new(baseColor.R * intensity, baseColor.G * intensity, baseColor.B * intensity);

                    // The painter's algorithm sorts each triangle by a single (average) depth, which
                    // is wrong for a large triangle: a small triangle behind one part of it can still
                    // sort "in front" and paint over it (e.g. solder balls bleeding through a BGA's
                    // big flat top). Subdividing large triangles into screen-small ones makes each
                    // piece's depth locally accurate, so nearer geometry occludes farther geometry.
                    Subdivide(faces, ax, ay, ad, bx, by, bd, cx, cy, cd, shaded, 0);
                }
            }
        }

        faces.Sort((x, y) => y.Depth.CompareTo(x.Depth)); // far first

        var sb = new StringBuilder();
        BeginSvg(sb, w, h, options.Background);

        // Stroke each polygon in its own fill colour so neighbouring triangles overlap by a hairline
        // instead of leaving an anti-aliased background gap along shared edges — otherwise every
        // triangle shows up as a faint seam line.
        sb.Append("<g stroke-linejoin=\"round\" stroke-width=\"0.75\">\n");
        foreach ((double _, string points, Rgba color) in faces)
        {
            string hex = Hex(color);
            sb.Append("<polygon points=\"").Append(points).Append("\" fill=\"").Append(hex)
              .Append("\" stroke=\"").Append(hex).Append("\" />\n");
        }

        sb.Append("</g>\n</svg>\n");
        return sb.ToString();
    }

    /// <summary>Largest screen-space extent (px) a triangle may have before it is subdivided.</summary>
    private const double SubdivideThresholdPx = 32.0;

    /// <summary>Recursion guard so a huge triangle can't subdivide without bound.</summary>
    private const int MaxSubdivideDepth = 7;

    /// <summary>
    /// Recursively splits a projected triangle into four (by edge midpoints) until every piece fits
    /// within <see cref="SubdivideThresholdPx"/>, then records each piece with its own average depth.
    /// Working in screen space is exact for the orthographic views and a close approximation for the
    /// mild-perspective isometric one — enough to make the depth sort occlude correctly.
    /// </summary>
    private static void Subdivide(
        List<(double Depth, string Points, Rgba Color)> faces,
        double ax, double ay, double ad,
        double bx, double by, double bd,
        double cx, double cy, double cd,
        Rgba color, int depth)
    {
        double extent = SMath.Max(
            SMath.Max(ax, SMath.Max(bx, cx)) - SMath.Min(ax, SMath.Min(bx, cx)),
            SMath.Max(ay, SMath.Max(by, cy)) - SMath.Min(ay, SMath.Min(by, cy)));

        if (depth >= MaxSubdivideDepth || extent <= SubdivideThresholdPx)
        {
            string pts = string.Format(CultureInfo.InvariantCulture, "{0:0.##},{1:0.##} {2:0.##},{3:0.##} {4:0.##},{5:0.##}", ax, ay, bx, by, cx, cy);
            faces.Add(((ad + bd + cd) / 3, pts, color));
            return;
        }

        double mabx = (ax + bx) / 2, maby = (ay + by) / 2, mabd = (ad + bd) / 2;
        double mbcx = (bx + cx) / 2, mbcy = (by + cy) / 2, mbcd = (bd + cd) / 2;
        double mcax = (cx + ax) / 2, mcay = (cy + ay) / 2, mcad = (cd + ad) / 2;

        Subdivide(faces, ax, ay, ad, mabx, maby, mabd, mcax, mcay, mcad, color, depth + 1);
        Subdivide(faces, mabx, maby, mabd, bx, by, bd, mbcx, mbcy, mbcd, color, depth + 1);
        Subdivide(faces, mcax, mcay, mcad, mbcx, mbcy, mbcd, cx, cy, cd, color, depth + 1);
        Subdivide(faces, mabx, maby, mabd, mbcx, mbcy, mbcd, mcax, mcay, mcad, color, depth + 1);
    }

    /// <summary>A wireframe of all projected triangle edges.</summary>
    public static string Wireframe(SceneNode scene, RenderOptions? options = null, string stroke = "#202830", double strokeWidth = 0.5)
    {
        options ??= new RenderOptions { Orthographic = true, ViewDirection = new Vec3(0, 0, -1), Up = new Vec3(0, 1, 0) };
        Camera camera = options.Camera ?? FitCamera(scene, options);
        int w = options.Width, h = options.Height;

        var sb = new StringBuilder();
        BeginSvg(sb, w, h, options.Background);
        sb.Append("<g stroke=\"").Append(stroke).Append("\" stroke-width=\"")
          .Append(strokeWidth.ToString(CultureInfo.InvariantCulture)).Append("\" fill=\"none\">\n");

        var seen = new HashSet<(long, long)>();
        foreach ((TriangleMesh mesh, Matrix4 model) in Meshes(scene))
        {
            for (int t = 0; t + 2 < mesh.Indices.Count; t += 3)
            {
                int[] tri = [mesh.Indices[t], mesh.Indices[t + 1], mesh.Indices[t + 2]];
                for (int e = 0; e < 3; e++)
                {
                    int i0 = tri[e], i1 = tri[(e + 1) % 3];
                    long key = i0 < i1 ? ((long)i0 << 32) | (uint)i1 : ((long)i1 << 32) | (uint)i0;
                    if (!seen.Add((key, 0)))
                    {
                        continue;
                    }

                    Vec3 p0 = model.TransformPoint(mesh.Positions[i0]);
                    Vec3 p1 = model.TransformPoint(mesh.Positions[i1]);
                    if (camera.Project(p0, w, h, out double x0, out double y0, out _) &&
                        camera.Project(p1, w, h, out double x1, out double y1, out _))
                    {
                        sb.AppendFormat(CultureInfo.InvariantCulture, "<line x1=\"{0:0.##}\" y1=\"{1:0.##}\" x2=\"{2:0.##}\" y2=\"{3:0.##}\" />\n", x0, y0, x1, y1);
                    }
                }
            }
        }

        sb.Append("</g>\n</svg>\n");
        return sb.ToString();
    }

    private static void BeginSvg(StringBuilder sb, int w, int h, Rgba background)
    {
        sb.Append(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{w}\" height=\"{h}\" viewBox=\"0 0 {w} {h}\">\n");
        sb.Append("<rect width=\"100%\" height=\"100%\" fill=\"").Append(Hex(background)).Append("\" />\n");
    }

    private static string Hex(Rgba c)
    {
        static int B(double v) => System.Math.Clamp((int)System.Math.Round(v * 255), 0, 255);
        return $"#{B(c.R):x2}{B(c.G):x2}{B(c.B):x2}";
    }

    private static Camera FitCamera(SceneNode scene, RenderOptions options)
    {
        (Vec3 min, Vec3 max) = Renderer.Bounds(scene);
        double aspect = (double)options.Width / options.Height;
        return options.Orthographic
            ? Camera.FitOrthographic(min, max, options.ViewDirection, options.Up, aspect)
            : Camera.FitPerspective(min, max, options.ViewDirection, options.Up, aspect);
    }

    private static IEnumerable<(TriangleMesh Mesh, Matrix4 Transform)> Meshes(SceneNode scene) => Flatten(scene, Matrix4.Identity);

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
}
