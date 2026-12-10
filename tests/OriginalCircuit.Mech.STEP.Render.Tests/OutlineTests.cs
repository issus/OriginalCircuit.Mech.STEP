using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Render;
using OriginalCircuit.Mech.STEP.Schema;
using OriginalCircuit.Mech.STEP.Tessellation;
using System.Globalization;
using System.Text.RegularExpressions;

namespace OriginalCircuit.Mech.STEP.Render.Tests;

public sealed class OutlineTests
{
    private static string Path(string name) => System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", name);

    private static int BlackPixels(Image img)
    {
        int n = 0;
        for (int i = 0; i < img.Pixels.Length; i += 4)
        {
            if (img.Pixels[i] < 128 && img.Pixels[i + 1] < 128 && img.Pixels[i + 2] < 128)
            {
                n++;
            }
        }

        return n;
    }

    [Fact]
    public void Outline_is_sparse_black_lines_on_white()
    {
        var model = StepModel.Load(Path("dfn-assembly-ad-dfn12.step"));
        var opts = new OutlineOptions { Width = 600, Height = 600, Orthographic = true, ViewDirection = new Vec3(0, 0, -1), Up = new Vec3(0, 1, 0) };
        Image img = OutlineRenderer.RenderRasterModel(model, opts);

        int total = img.Width * img.Height;
        int black = BlackPixels(img);

        Assert.True(black > 50, $"expected drawn edges, got {black} black pixels");
        Assert.True(black < total / 5, $"outline should be sparse, got {black}/{total} black");

        // Background (a corner) is white.
        Assert.True(img.Pixels[0] > 200 && img.Pixels[1] > 200 && img.Pixels[2] > 200);
    }

    [Fact]
    public void Outline_rendering_is_deterministic()
    {
        var model = StepModel.Load(Path("connector-molex-734150963.step"));
        var opts = new OutlineOptions { Width = 400, Height = 300 };
        byte[] a = OutlineRenderer.RenderRasterModel(model, opts).ToPng();
        byte[] b = OutlineRenderer.RenderRasterModel(model, opts).ToPng();
        Assert.True(a.AsSpan().SequenceEqual(b));
    }

    [Fact]
    public void Svg_outline_contains_line_elements()
    {
        var model = StepModel.Load(Path("bga-micron-96ball.step"));
        string svg = OutlineRenderer.RenderSvgModel(model, new OutlineOptions { Width = 500, Height = 400, Orthographic = true });

        Assert.StartsWith("<svg", svg);
        Assert.Contains("<line", svg);
        Assert.EndsWith("</svg>\n", svg);
    }

    [Fact]
    public void Hidden_line_removal_drops_edges()
    {
        // With HLR, edges occluded from this view are removed, so fewer line segments than without.
        var model = StepModel.Load(Path("connector-molex-734150963.step"));
        var view = new OutlineOptions { Width = 800, Height = 600, Orthographic = false, ViewDirection = new Vec3(-1, -1, -0.6), Up = new Vec3(0, 0, 1), HiddenLineRemoval = true };
        var noHlr = new OutlineOptions { Width = 800, Height = 600, Orthographic = false, ViewDirection = new Vec3(-1, -1, -0.6), Up = new Vec3(0, 0, 1), HiddenLineRemoval = false };

        int visible = LineCount(OutlineRenderer.RenderSvgModel(model, view));
        int all = LineCount(OutlineRenderer.RenderSvgModel(model, noHlr));

        Assert.True(all > 0);
        Assert.True(visible < all, $"HLR should remove hidden edges: visible {visible} vs all {all}");
    }

    [Fact]
    public void A_smooth_silhouette_follows_the_true_contour_not_the_triangle_edges()
    {
        // A coarse UV sphere (16 bands, 24 sectors) seen obliquely: its contour crosses the
        // triangles. Traced through them from the vertex normals, every point of the outline lies
        // on the sphere's true outline circle to within the facets' sag; drawn along the triangle
        // edges whose facing flips, it zig-zags in by up to a band.
        const double r = 1;
        const int bands = 16, sectors = 24;
        var positions = new List<Vec3>();
        var indices = new List<int>();
        for (int i = 0; i <= bands; i++)
        {
            double phi = Math.PI * i / bands;
            for (int j = 0; j <= sectors; j++)
            {
                double theta = 2 * Math.PI * j / sectors;
                positions.Add(new Vec3(r * Math.Sin(phi) * Math.Cos(theta), r * Math.Sin(phi) * Math.Sin(theta), r * Math.Cos(phi)));
            }
        }

        for (int i = 0; i < bands; i++)
        {
            for (int j = 0; j < sectors; j++)
            {
                int a = (i * (sectors + 1)) + j, b = a + sectors + 1;
                indices.AddRange([a, b, a + 1, a + 1, b, b + 1]);
            }
        }

        var mesh = new TriangleMesh(positions, [.. positions.Select(p => p.Normalized())], indices, [new MeshPart(0, indices.Count, null, 1)]);
        var scene = new SceneNode("sphere", Matrix4.Identity, mesh, []);
        Vec3 view = new Vec3(1, 0.7, -0.4).Normalized();
        Camera camera = Camera.FitOrthographic(new Vec3(-1.2, -1.2, -1.2), new Vec3(1.2, 1.2, 1.2), view, Vec3.UnitZ, 1);
        string svg = OutlineRenderer.RenderSvg(scene, new OutlineOptions { Width = 800, Height = 800, Camera = camera, HiddenLineRemoval = false });

        Assert.True(camera.Project(Vec3.Zero, 800, 800, out double cx, out double cy, out _));
        Vec3 side = view.Cross(Vec3.UnitZ).Normalized();
        Assert.True(camera.Project(side * r, 800, 800, out double sx, out double sy, out _));
        double radius = Math.Sqrt(((sx - cx) * (sx - cx)) + ((sy - cy) * (sy - cy)));

        // The facets sag by r(1 − cos(π/16)) ≈ 0.019r at most; allow that and a pixel.
        double sag = radius * (1 - Math.Cos(Math.PI / bands)) + 1;
        MatchCollection lines = Regex.Matches(svg, "x1=\"([-\\d.]+)\" y1=\"([-\\d.]+)\" x2=\"([-\\d.]+)\" y2=\"([-\\d.]+)\"");
        Assert.True(lines.Count > 20, $"expected a traced outline, got {lines.Count} lines");
        foreach (Match line in lines)
        {
            for (int k = 1; k <= 3; k += 2)
            {
                double x = double.Parse(line.Groups[k].Value, CultureInfo.InvariantCulture), y = double.Parse(line.Groups[k + 1].Value, CultureInfo.InvariantCulture);
                double d = Math.Sqrt(((x - cx) * (x - cx)) + ((y - cy) * (y - cy)));
                Assert.True(d > radius - sag && d < radius + 1, $"outline point {d:0.##} px from the centre; the sphere's outline is {radius:0.##}");
            }
        }
    }

    private static int LineCount(string svg)
    {
        int count = 0, i = 0;
        while ((i = svg.IndexOf("<line", i, StringComparison.Ordinal)) >= 0)
        {
            count++;
            i += 5;
        }

        return count;
    }
}
