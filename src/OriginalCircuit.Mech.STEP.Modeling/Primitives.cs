using OriginalCircuit.Mech.STEP.Geometry;
using SMath = System.Math;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>
/// Directly constructed primitive solids. Each is exact and validated; faces carry lineage
/// (<see cref="FaceRole.StartCap"/>, <see cref="FaceRole.EndCap"/>, <see cref="FaceRole.Side"/>)
/// under the given feature name.
/// </summary>
public static class Primitives
{
    private static readonly Frame WorldFrame = new(Vec3.Zero, Vec3.UnitX, Vec3.UnitY, Vec3.UnitZ);

    /// <summary>An axis-aligned box between two corners.</summary>
    /// <exception cref="ArgumentException">The box has a non-positive extent.</exception>
    public static Solid Box(Vec3 min, Vec3 max, string name = "box", ModelingTolerance? tolerance = null)
    {
        Vec3 size = max - min;
        if (size.X <= 0 || size.Y <= 0 || size.Z <= 0)
        {
            throw new ArgumentException($"Box extents must be positive (got {size}).");
        }

        Vec2[] rect =
        [
            new(min.X, min.Y), new(max.X, min.Y), new(max.X, max.Y), new(min.X, max.Y),
        ];
        var frame = new Frame(new Vec3(0, 0, min.Z), Vec3.UnitX, Vec3.UnitY, Vec3.UnitZ);
        return Prism(rect, size.Z, frame, name, tolerance);
    }

    /// <summary>
    /// A straight prism: a simple polygon in the XY plane of <paramref name="frame"/> (world XY if
    /// null) extruded along the frame's +Z by <paramref name="height"/>. The polygon may be given
    /// in either winding; it must not self-intersect.
    /// </summary>
    /// <exception cref="ArgumentException">Fewer than three distinct points, zero area, or non-positive height.</exception>
    public static Solid Prism(IReadOnlyList<Vec2> polygon, double height, Frame? frame = null, string name = "prism", ModelingTolerance? tolerance = null)
    {
        ArgumentNullException.ThrowIfNull(polygon);
        if (height <= 0)
        {
            throw new ArgumentException("Prism height must be positive.", nameof(height));
        }

        Frame f = frame ?? WorldFrame;
        var b = new BrepBuilder(tolerance);
        List<Vec2> pts = Clean(polygon, b.Tolerance.Linear);
        if (pts.Count < 3)
        {
            throw new ArgumentException("A prism profile needs at least three distinct points.", nameof(polygon));
        }

        double area = SignedArea(pts);
        if (SMath.Abs(area) <= b.Tolerance.Linear * b.Tolerance.Linear)
        {
            throw new ArgumentException("A prism profile must enclose a non-zero area.", nameof(polygon));
        }

        if (area < 0)
        {
            pts.Reverse(); // work with a counter-clockwise profile
        }

        int n = pts.Count;
        Vertex[] bottom = [.. pts.Select(p => b.AddVertex(f.PointAt(p.X, p.Y, 0)))];
        Vertex[] top = [.. pts.Select(p => b.AddVertex(f.PointAt(p.X, p.Y, height)))];

        var bottomEdges = new Edge[n];
        var topEdges = new Edge[n];
        var verticals = new Edge[n];
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            bottomEdges[i] = b.AddLine(bottom[i], bottom[j]);
            topEdges[i] = b.AddLine(top[i], top[j]);
            verticals[i] = b.AddLine(bottom[i], top[i]);
        }

        // Bottom cap: outward normal −Z, so the loop runs clockwise in the frame's XY.
        var bottomPlane = new PlaneGeom(new Frame(f.Origin, f.X, -f.Y, -f.Z));
        b.AddFace(
            bottomPlane,
            true,
            Enumerable.Range(0, n).Reverse().Select(i => (bottomEdges[i], false)),
            lineage: new Lineage(name, FaceRole.StartCap));

        var topPlane = new PlaneGeom(new Frame(f.PointAt(0, 0, height), f.X, f.Y, f.Z));
        b.AddFace(
            topPlane,
            true,
            Enumerable.Range(0, n).Select(i => (topEdges[i], true)),
            lineage: new Lineage(name, FaceRole.EndCap));

        // Side i spans profile segment i; for a counter-clockwise profile the outward normal is
        // the segment direction × Z (its right-hand side).
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            Vec3 along = (bottom[j].Point - bottom[i].Point).Normalized();
            Vec3 outward = along.Cross(f.Z).Normalized();
            var plane = new PlaneGeom(new Frame(bottom[i].Point, along, f.Z, outward));
            b.AddFace(
                plane,
                true,
                [(bottomEdges[i], true), (verticals[j], true), (topEdges[i], false), (verticals[i], false)],
                lineage: new Lineage(name, FaceRole.Side, Index: i));
        }

        return b.Build();
    }

    /// <summary>
    /// A right circular cylinder of the given radius whose base is centred on the origin of
    /// <paramref name="frame"/> (world origin if null) and whose axis runs along the frame's +Z.
    /// The curved side is split into two half-cylinder faces at the frame's ±X, so the solid has
    /// no seam edges.
    /// </summary>
    /// <exception cref="ArgumentException">Non-positive radius or height.</exception>
    public static Solid Cylinder(double radius, double height, Frame? frame = null, string name = "cylinder", ModelingTolerance? tolerance = null)
    {
        if (radius <= 0 || height <= 0)
        {
            throw new ArgumentException("Cylinder radius and height must be positive.");
        }

        Frame f = frame ?? WorldFrame;
        var b = new BrepBuilder(tolerance);
        Vec3 baseCentre = f.Origin;
        Vec3 topCentre = f.PointAt(0, 0, height);

        Vertex b0 = b.AddVertex(f.PointAt(radius, 0, 0));
        Vertex bPi = b.AddVertex(f.PointAt(-radius, 0, 0));
        Vertex t0 = b.AddVertex(f.PointAt(radius, 0, height));
        Vertex tPi = b.AddVertex(f.PointAt(-radius, 0, height));

        // Arcs run counter-clockwise about +Z: 0 → π then π → 2π.
        Edge bottom1 = b.AddArc(b0, bPi, baseCentre, f.Z);
        Edge bottom2 = b.AddArc(bPi, b0, baseCentre, f.Z);
        Edge top1 = b.AddArc(t0, tPi, topCentre, f.Z);
        Edge top2 = b.AddArc(tPi, t0, topCentre, f.Z);
        Edge line0 = b.AddLine(b0, t0);
        Edge linePi = b.AddLine(bPi, tPi);

        var surface = new CylinderGeom(f, radius);

        // Half u ∈ [0, π]: counter-clockwise in (u, v) is bottom arc, +v line, top arc back, −v line.
        b.AddFace(surface, true, [(bottom1, true), (linePi, true), (top1, false), (line0, false)],
            lineage: new Lineage(name, FaceRole.Side, Index: 0));
        b.AddFace(surface, true, [(bottom2, true), (line0, true), (top2, false), (linePi, false)],
            lineage: new Lineage(name, FaceRole.Side, Index: 1));

        b.AddFace(new PlaneGeom(new Frame(baseCentre, f.X, -f.Y, -f.Z)), true, [(bottom2, false), (bottom1, false)],
            lineage: new Lineage(name, FaceRole.StartCap));
        b.AddFace(new PlaneGeom(new Frame(topCentre, f.X, f.Y, f.Z)), true, [(top1, true), (top2, true)],
            lineage: new Lineage(name, FaceRole.EndCap));

        return b.Build();
    }

    private static List<Vec2> Clean(IReadOnlyList<Vec2> polygon, double tol)
    {
        var pts = new List<Vec2>(polygon.Count);
        foreach (Vec2 p in polygon)
        {
            if (pts.Count == 0 || pts[^1].DistanceTo(p) > tol)
            {
                pts.Add(p);
            }
        }

        while (pts.Count > 1 && pts[0].DistanceTo(pts[^1]) <= tol)
        {
            pts.RemoveAt(pts.Count - 1);
        }

        return pts;
    }

    private static double SignedArea(List<Vec2> pts)
    {
        double a = 0;
        for (int i = 0; i < pts.Count; i++)
        {
            a += pts[i].Cross(pts[(i + 1) % pts.Count]);
        }

        return a / 2;
    }
}
