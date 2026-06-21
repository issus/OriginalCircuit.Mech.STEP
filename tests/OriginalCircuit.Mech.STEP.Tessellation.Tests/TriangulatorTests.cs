using OriginalCircuit.Mech.STEP.Tessellation;

namespace OriginalCircuit.Mech.STEP.Tessellation.Tests;

public sealed class TriangulatorTests
{
    private static double Cross((double U, double V) a, (double U, double V) b, (double U, double V) c) =>
        ((b.U - a.U) * (c.V - a.V)) - ((b.V - a.V) * (c.U - a.U));

    private static (int Triangles, double Area, bool AllCcw) Run(
        (double, double)[] verts, int[] outer, int[][] holes)
    {
        List<int> tris = Triangulator2D.Triangulate(verts, outer, holes.Select(h => (IReadOnlyList<int>)h).ToList());
        double area = 0;
        bool allCcw = true;
        for (int t = 0; t < tris.Count; t += 3)
        {
            double c = Cross(verts[tris[t]], verts[tris[t + 1]], verts[tris[t + 2]]);
            area += c / 2;
            if (c <= 0)
            {
                allCcw = false;
            }
        }

        return (tris.Count / 3, area, allCcw);
    }

    [Fact]
    public void Square_makes_two_ccw_triangles()
    {
        var (count, area, ccw) = Run([(0, 0), (1, 0), (1, 1), (0, 1)], [0, 1, 2, 3], []);
        Assert.Equal(2, count);
        Assert.Equal(1.0, area, 9);
        Assert.True(ccw);
    }

    [Fact]
    public void Square_with_square_hole_conserves_area()
    {
        // 4x4 outer (CCW), 2x2 hole (CW). Net area = 16 - 4 = 12.
        (double, double)[] verts =
        [
            (0, 0), (4, 0), (4, 4), (0, 4),  // outer
            (1, 1), (1, 3), (3, 3), (3, 1),  // hole (CW)
        ];
        var (count, area, ccw) = Run(verts, [0, 1, 2, 3], [[4, 5, 6, 7]]);

        Assert.Equal(12.0, area, 6);
        Assert.True(ccw);
        Assert.True(count >= 6, $"expected several triangles, got {count}");
    }

    [Fact]
    public void Concave_l_shape_conserves_area()
    {
        // L-shape (CCW), area = 3.
        (double, double)[] verts = [(0, 0), (2, 0), (2, 1), (1, 1), (1, 2), (0, 2)];
        var (count, area, ccw) = Run(verts, [0, 1, 2, 3, 4, 5], []);

        Assert.Equal(3.0, area, 9);
        Assert.True(ccw);
        Assert.Equal(4, count); // 6-vertex simple polygon -> 4 triangles
    }

    [Fact]
    public void Many_holes_triangulate_without_overlap_or_gap()
    {
        // A row of square holes hugging the bottom edge defeats bridged ear-clipping (bridges
        // collide, producing overlapping triangles); the constrained-Delaunay fallback must
        // recover a valid mesh. Net area = 100 - 5*(0.5*0.5) = 98.75.
        var verts = new List<(double, double)> { (0, 0), (10, 0), (10, 10), (0, 10) };
        var holes = new List<int[]>();
        for (int i = 0; i < 5; i++)
        {
            double x0 = 1 + (i * 1.8);
            int b = verts.Count;
            verts.Add((x0, 0.25));
            verts.Add((x0, 0.75));
            verts.Add((x0 + 0.5, 0.75));
            verts.Add((x0 + 0.5, 0.25));
            holes.Add([b, b + 1, b + 2, b + 3]); // CW
        }

        AssertValidTriangulation(verts.ToArray(), [0, 1, 2, 3], holes.ToArray(), 98.75);
    }

    [Fact]
    public void Constrained_delaunay_directly_triangulates_a_square_with_a_hole()
    {
        // Exercises the fallback path in isolation. 4x4 outer, 2x2 hole -> net area 12.
        (double, double)[] verts =
        [
            (0, 0), (4, 0), (4, 4), (0, 4),
            (1, 1), (1, 3), (3, 3), (3, 1),
        ];
        List<int> tris = ConstrainedDelaunay.Triangulate(verts, [0, 1, 2, 3], [(IReadOnlyList<int>)[4, 5, 6, 7]]);
        AssertValid(verts, tris, 12.0);
    }

    private static void AssertValidTriangulation((double, double)[] verts, int[] outer, int[][] holes, double expectedArea)
    {
        List<int> tris = Triangulator2D.Triangulate(verts, outer, holes.Select(h => (IReadOnlyList<int>)h).ToList());
        AssertValid(verts, tris, expectedArea);
    }

    /// <summary>Asserts the triangulation is a valid partition: every triangle CCW, net area as
    /// expected, and no directed edge repeated (which would mean overlapping/duplicate triangles).</summary>
    private static void AssertValid((double, double)[] verts, List<int> tris, double expectedArea)
    {
        Assert.True(tris.Count > 0, "no triangles produced");

        var directed = new HashSet<((double, double), (double, double))>();
        double area = 0;
        for (int t = 0; t < tris.Count; t += 3)
        {
            (double, double) a = verts[tris[t]], b = verts[tris[t + 1]], c = verts[tris[t + 2]];
            Assert.True(Cross(a, b, c) > 0, "triangle is not CCW");
            area += Cross(a, b, c) / 2;
            Assert.True(directed.Add((a, b)) && directed.Add((b, c)) && directed.Add((c, a)),
                "a directed edge repeated -> overlapping or duplicate triangle");
        }

        Assert.Equal(expectedArea, area, 6);
    }
}
