using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Render;
using OriginalCircuit.Mech.STEP.Schema;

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
