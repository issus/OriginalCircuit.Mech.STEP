using System.Buffers.Binary;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Render;
using OriginalCircuit.Mech.STEP.Schema;
using OriginalCircuit.Mech.STEP.Tessellation;

namespace OriginalCircuit.Mech.STEP.Render.Tests;

public sealed class RenderTests
{
    private static string Path(string name) => System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", name);

    private static SceneNode OneTriangleFacingCamera()
    {
        // A large triangle in the z=0 plane facing +Z.
        Vec3[] pos = [new(-5, -5, 0), new(5, -5, 0), new(0, 5, 0)];
        Vec3[] nrm = [Vec3.UnitZ, Vec3.UnitZ, Vec3.UnitZ];
        int[] idx = [0, 1, 2];
        var parts = new[] { new MeshPart(0, 3, new Material(new Rgba(0.9, 0.2, 0.2)), 1) };
        var mesh = new TriangleMesh(pos, nrm, idx, parts);
        return new SceneNode("root", Matrix4.Identity, null, [new SceneNode("tri", Matrix4.Identity, mesh, [])]);
    }

    [Fact]
    public void Rasterizer_fills_a_triangle_facing_the_camera()
    {
        var opts = new RenderOptions
        {
            Width = 200,
            Height = 200,
            ViewDirection = new Vec3(0, 0, -1),
            Up = new Vec3(0, 1, 0),
            Background = new Rgba(0, 0, 0),
        };
        Image img = Renderer.Render(OneTriangleFacingCamera(), opts);

        int lit = 0;
        for (int i = 0; i < img.Pixels.Length; i += 4)
        {
            if (img.Pixels[i] > 0 || img.Pixels[i + 1] > 0 || img.Pixels[i + 2] > 0)
            {
                lit++;
            }
        }

        // A substantial portion of the frame is filled, but not all of it (triangle, not full rect).
        int total = img.Width * img.Height;
        Assert.InRange(lit, total / 10, total * 9 / 10);
    }

    [Fact]
    public void Png_has_valid_signature_and_dimensions()
    {
        var img = new Image(17, 11, new Rgba(0.2, 0.4, 0.6));
        byte[] png = img.ToPng();

        byte[] signature = [137, 80, 78, 71, 13, 10, 26, 10];
        Assert.True(png.AsSpan(0, 8).SequenceEqual(signature));

        // The IHDR chunk data starts at byte 16 (8 sig + 4 len + 4 type).
        int width = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16, 4));
        int height = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20, 4));
        Assert.Equal(17, width);
        Assert.Equal(11, height);

        // Ends with an IEND chunk.
        Assert.Equal("IEND", System.Text.Encoding.ASCII.GetString(png.AsSpan(png.Length - 8, 4)));
    }

    [Fact]
    public void Rendering_is_deterministic()
    {
        var model = StepModel.Load(Path("dfn-assembly-ad-dfn12.step"));
        var opts = new RenderOptions { Width = 320, Height = 240 };

        byte[] a = Renderer.RenderModel(model, opts).ToPng();
        byte[] b = Renderer.RenderModel(model, opts).ToPng();
        Assert.True(a.AsSpan().SequenceEqual(b));
    }

    [Theory]
    [InlineData("bga-micron-96ball.step")]
    [InlineData("connector-molex-734150963.step")]
    public void Model_render_has_lit_pixels(string fixture)
    {
        var model = StepModel.Load(Path(fixture));
        var opts = new RenderOptions { Width = 400, Height = 300, Background = new Rgba(0, 0, 0) };
        Image img = Renderer.RenderModel(model, opts);

        Assert.Equal(400, img.Width);
        Assert.Equal(300, img.Height);

        int lit = 0;
        for (int i = 0; i < img.Pixels.Length; i += 4)
        {
            if (img.Pixels[i] > 0 || img.Pixels[i + 1] > 0 || img.Pixels[i + 2] > 0)
            {
                lit++;
            }
        }

        Assert.True(lit > 1000, $"expected the part to cover many pixels, got {lit}");
    }

    [Fact]
    public void Svg_export_produces_polygons()
    {
        var model = StepModel.Load(Path("dfn-assembly-ad-dfn12.step"));
        SceneNode scene = new Tessellator(model).TessellateScene();
        string svg = SvgExporter.Render(scene, new RenderOptions { Width = 300, Height = 300, Orthographic = true });

        Assert.StartsWith("<svg", svg);
        Assert.Contains("<polygon", svg);
        Assert.EndsWith("</svg>\n", svg);
    }
}
