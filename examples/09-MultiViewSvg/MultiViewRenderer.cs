using System.Globalization;
using System.Text;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Render;
using OriginalCircuit.Mech.STEP.Tessellation;

namespace MultiViewSvg;

/// <summary>
/// Generates the four standard engineering views — front, top, right, and isometric — of a
/// tessellated scene as outline (hidden-line) SVGs, plus a combined 2×2 sheet.
/// <para>
/// This is deliberately a small, self-contained helper built only on the public Render API so it
/// can be copied into your own project. The Blazor viewer (example 10) uses an equivalent class.
/// </para>
/// </summary>
public static class MultiViewRenderer
{
    /// <summary>A named orthographic view: the direction the eye looks and which way is up.</summary>
    public readonly record struct View(string Name, Vec3 Direction, Vec3 Up);

    /// <summary>
    /// Front (looking +Y), top (looking −Z), right (looking −X), and a 3/4 isometric. All use a
    /// Z-up convention, matching most mechanical STEP data.
    /// </summary>
    public static readonly IReadOnlyList<View> StandardViews =
    [
        new("front", new Vec3(0, 1, 0), new Vec3(0, 0, 1)),
        new("top", new Vec3(0, 0, -1), new Vec3(0, 1, 0)),
        new("right", new Vec3(-1, 0, 0), new Vec3(0, 0, 1)),
        new("iso", new Vec3(-1, -1, -0.8), new Vec3(0, 0, 1)),
    ];

    /// <summary>Renders one view as a standalone outline SVG.</summary>
    public static string RenderView(SceneNode scene, View view, int width, int height, bool transparent = false)
    {
        var options = new OutlineOptions
        {
            Width = width,
            Height = height,
            Orthographic = true, // parallel projection — true engineering views
            ViewDirection = view.Direction,
            Up = view.Up,
            HiddenLineRemoval = true,
            IncludeSilhouette = true,
            Background = transparent ? new Rgba(0, 0, 0, 0) : new Rgba(1, 1, 1, 1),
        };

        return OutlineRenderer.RenderSvg(scene, options);
    }

    /// <summary>Renders all <see cref="StandardViews"/> as a name → SVG map.</summary>
    public static Dictionary<string, string> RenderAll(SceneNode scene, int width, int height)
    {
        var result = new Dictionary<string, string>(StandardViews.Count, StringComparer.Ordinal);
        foreach (View view in StandardViews)
        {
            result[view.Name] = RenderView(scene, view, width, height);
        }

        return result;
    }

    /// <summary>
    /// Composes the four views into a single labelled 2×2 SVG sheet. Each cell embeds a
    /// transparent view as a nested <c>&lt;svg&gt;</c> positioned with x/y, with a border and a
    /// title above it.
    /// </summary>
    public static string RenderSheet(SceneNode scene, int cellWidth, int cellHeight, string? title = null)
    {
        const int pad = 16;
        const int header = 28;     // space for the sheet title
        const int cellHeader = 22; // space for each cell's label

        int sheetW = (cellWidth * 2) + (pad * 3);
        int sheetH = (cellHeight * 2) + (cellHeader * 2) + (pad * 3) + header;

        var sb = new StringBuilder();
        sb.Append(CultureInfo.InvariantCulture,
            $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{sheetW}\" height=\"{sheetH}\" viewBox=\"0 0 {sheetW} {sheetH}\" font-family=\"sans-serif\">\n");
        sb.Append(CultureInfo.InvariantCulture, $"<rect width=\"100%\" height=\"100%\" fill=\"#ffffff\"/>\n");

        if (!string.IsNullOrEmpty(title))
        {
            sb.Append(CultureInfo.InvariantCulture,
                $"<text x=\"{pad}\" y=\"{header - 8}\" font-size=\"16\" font-weight=\"bold\" fill=\"#111\">{Escape(title)}</text>\n");
        }

        for (int i = 0; i < StandardViews.Count; i++)
        {
            View view = StandardViews[i];
            int col = i % 2;
            int row = i / 2;
            int x = pad + (col * (cellWidth + pad));
            int y = header + pad + (row * (cellHeight + cellHeader + pad));

            // Cell label and border.
            sb.Append(CultureInfo.InvariantCulture,
                $"<text x=\"{x}\" y=\"{y + 15}\" font-size=\"13\" fill=\"#333\">{Escape(view.Name.ToUpperInvariant())}</text>\n");
            sb.Append(CultureInfo.InvariantCulture,
                $"<rect x=\"{x}\" y=\"{y + cellHeader}\" width=\"{cellWidth}\" height=\"{cellHeight}\" fill=\"none\" stroke=\"#ccc\"/>\n");

            // Embed the view as a nested <svg> at (x, y+cellHeader) by injecting x/y attributes.
            string inner = RenderView(scene, view, cellWidth, cellHeight, transparent: true);
            inner = inner.Replace(
                "<svg xmlns=\"http://www.w3.org/2000/svg\"",
                $"<svg x=\"{x.ToString(CultureInfo.InvariantCulture)}\" y=\"{(y + cellHeader).ToString(CultureInfo.InvariantCulture)}\" xmlns=\"http://www.w3.org/2000/svg\"",
                StringComparison.Ordinal);
            sb.Append(inner);
        }

        sb.Append("</svg>\n");
        return sb.ToString();
    }

    private static string Escape(string s) =>
        s.Replace("&", "&amp;", StringComparison.Ordinal)
         .Replace("<", "&lt;", StringComparison.Ordinal)
         .Replace(">", "&gt;", StringComparison.Ordinal);
}
