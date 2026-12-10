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
    public void A_grid_of_holes_sharing_coordinates_triangulates()
    {
        // The underside of a pulled-back QFN: 24 terminal pockets round a chamfered pad, the
        // pockets' sides collinear with each other and level with the pad's. Many vertices share a
        // V (or U), which once defeated both the bridged ear clip and the CDT fallback.
        var verts = new List<(double, double)> { (-2, -2), (2, -2), (2, 2), (-2, 2) };
        var holes = new List<int[]>();
        void Hole(params (double, double)[] ring)
        {
            holes.Add([.. Enumerable.Range(verts.Count, ring.Length)]);
            verts.AddRange(ring);
        }

        double area = 16;
        for (int i = 0; i < 6; i++)
        {
            double o = (i - 2.5) * 0.5;
            Hole((-1.9, o - 0.125), (-1.9, o + 0.125), (-1.5, o + 0.125), (-1.5, o - 0.125));
            Hole((1.5, o - 0.125), (1.5, o + 0.125), (1.9, o + 0.125), (1.9, o - 0.125));
            Hole((o - 0.125, -1.9), (o - 0.125, -1.5), (o + 0.125, -1.5), (o + 0.125, -1.9));
            Hole((o - 0.125, 1.5), (o - 0.125, 1.9), (o + 0.125, 1.9), (o + 0.125, 1.5));
            area -= 4 * 0.1;
        }

        Hole((-1.3, -1.3), (-1.3, 1.0), (-1.0, 1.3), (1.3, 1.3), (1.3, -1.3));
        area -= (2.6 * 2.6) - 0.045;
        AssertValidTriangulation([.. verts], [0, 1, 2, 3], [.. holes], area);
        AssertValid([.. verts], ConstrainedDelaunay.Triangulate([.. verts], [0, 1, 2, 3], [.. holes.Select(h => (IReadOnlyList<int>)h)]), area);
    }

    [Fact]
    public void A_crack_along_collinear_vertices_is_not_a_valid_triangulation()
    {
        // A 2 × 1 rectangle with a vertex M in the middle of its top edge. Triangles (A, B, C) and
        // (A, C, D) cover its area exactly, but their edge C–D runs past M: the boundary edges
        // C–M and M–D are never used, so the welded mesh is open there.
        (double, double)[] verts = [(0, 0), (2, 0), (2, 1), (1, 1), (0, 1)];
        int[] outer = [0, 1, 2, 3, 4];
        Assert.False(Triangulator2D.IsValidTriangulation(verts, [0, 1, 2, 0, 2, 4], outer, []));
        Assert.True(Triangulator2D.IsValidTriangulation(verts, [0, 1, 2, 0, 2, 3, 0, 3, 4], outer, []));
    }

    [Fact]
    public void Zero_area_triangles_are_flipped_with_their_neighbour()
    {
        // The rectangle with a vertex M in its top edge, covered by (A, B, C), (A, C, D) and the
        // zero-area (C, M, D) along the top. A mesh emitter drops (C, M, D) as degenerate, which
        // would leave C–D unmatched; flipping it with (A, C, D) gives (C, M, A) and (M, D, A).
        (double, double)[] verts = [(0, 0), (2, 0), (2, 1), (1, 1), (0, 1)];
        List<int> tris = [0, 1, 2, 0, 2, 4, 2, 3, 4];
        Triangulator2D.RemoveDegenerate(verts, tris);
        AssertValid(verts, tris, 2.0);
        Assert.True(Triangulator2D.IsValidTriangulation(verts, tris, [0, 1, 2, 3, 4], []));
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

    [Fact]
    public void Inverted_triangles_cannot_pass_as_a_valid_cover()
    {
        // The same plate as the modeller hands it over, its coordinates carrying rounding noise:
        // that noise once left the bridged ear clip with no ear, so it clipped reflex corners into
        // inverted triangles whose negative area cancelled triangles laid over the pockets, and
        // the area check passed it.
        (double, double)[] verts =
        [
            (-4.164000000000001, 5.15), (-5.4, 3.9140000000000006), (-5.4, 0.44999999999999934), (-2.3, 0.44999999999999973), (-2.3, -0.4500000000000003),
            (-5.4, -0.4500000000000007), (-5.4, -3.9140000000000006), (-4.164000000000001, -5.15), (5.4, -5.15), (5.4, -0.45), (2.3, -0.45), (2.3, 0.45), (5.4, 0.45), (5.4, 5.15),
            (-4.32, 1.6), (-3.564, 1.6), (-3.564, 0.5999999999999999), (-4.32, 0.5999999999999999),
            (-4.32, -0.5999999999999999), (-3.564, -0.5999999999999999), (-3.564, -1.6), (-4.32, -1.6),
            (3.564, 1.6), (4.32, 1.6), (4.32, 0.5999999999999999), (3.564, 0.5999999999999999),
            (3.564, -0.5999999999999999), (4.32, -0.5999999999999999), (4.32, -1.6), (3.564, -1.6),
        ];
        int[] outer = [.. Enumerable.Range(0, 14)];
        int[][] holes = [[14, 15, 16, 17], [18, 19, 20, 21], [22, 23, 24, 25], [26, 27, 28, 29]];
        double area = (10.8 * 10.3) - (1.236 * 1.236) - (2 * 3.1 * 0.9) - (4 * 0.756 * 1.0);
        List<int> tris = Triangulator2D.Triangulate(verts, outer, holes.Select(h => (IReadOnlyList<int>)h).ToList());
        double sum = 0;
        for (int t = 0; t < tris.Count; t += 3)
        {
            double c = Cross(verts[tris[t]], verts[tris[t + 1]], verts[tris[t + 2]]);
            Assert.True(c > -1e-9, $"triangle {t / 3} is inverted ({c})");
            sum += c / 2;
        }

        Assert.Equal(area, sum, 6);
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
