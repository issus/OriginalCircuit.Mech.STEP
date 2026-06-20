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
}
