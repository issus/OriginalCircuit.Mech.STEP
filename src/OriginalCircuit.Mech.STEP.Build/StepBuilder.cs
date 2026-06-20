using OriginalCircuit.Mech.STEP.Core;
using OriginalCircuit.Mech.STEP.Geometry;

namespace OriginalCircuit.Mech.STEP.Build;

/// <summary>
/// A fluent helper for constructing STEP geometry programmatically on top of a
/// <see cref="StepFile"/>. Each helper adds one entity and returns its id, so callers can wire
/// references together; <see cref="AddBox"/> shows a complete manifold solid.
/// </summary>
public sealed class StepBuilder
{
    private const string DefaultSchema = "AUTOMOTIVE_DESIGN { 1 0 10303 214 1 1 1 1 }";

    /// <summary>Wraps an existing file for further construction.</summary>
    public StepBuilder(StepFile file) => File = file ?? throw new ArgumentNullException(nameof(file));

    /// <summary>The file being built.</summary>
    public StepFile File { get; }

    /// <summary>Creates an empty, valid STEP file (header + empty DATA section) to build into.</summary>
    public static StepBuilder NewModel(string? name = null, string schemaIdentifier = DefaultSchema)
    {
        string n = (name ?? string.Empty).Replace("'", "''", StringComparison.Ordinal);
        string text =
            "ISO-10303-21;\r\n" +
            "HEADER;\r\n" +
            "FILE_DESCRIPTION((''),'2;1');\r\n" +
            $"FILE_NAME('{n}','',(''),(''),'OriginalCircuit.Mech.STEP','',''); \r\n" +
            $"FILE_SCHEMA(('{schemaIdentifier}'));\r\n" +
            "ENDSEC;\r\n" +
            "DATA;\r\n" +
            "ENDSEC;\r\n" +
            "END-ISO-10303-21;\r\n";
        return new StepBuilder(StepFile.Parse(text));
    }

    private long Add(string keyword, params StepValue[] parameters) => File.AddEntity(keyword, parameters).Id;

    /// <summary>Adds a CARTESIAN_POINT and returns its id.</summary>
    public long Point(Vec3 p) => Add("CARTESIAN_POINT", StepValue.Text(string.Empty),
        StepValue.List(StepValue.Real(p.X), StepValue.Real(p.Y), StepValue.Real(p.Z)));

    /// <summary>Adds a DIRECTION (normalised) and returns its id.</summary>
    public long Direction(Vec3 d)
    {
        Vec3 n = d.Normalized();
        return Add("DIRECTION", StepValue.Text(string.Empty),
            StepValue.List(StepValue.Real(n.X), StepValue.Real(n.Y), StepValue.Real(n.Z)));
    }

    /// <summary>Adds a VERTEX_POINT for a point id.</summary>
    public long Vertex(long pointId) => Add("VERTEX_POINT", StepValue.Text(string.Empty), StepValue.Ref(pointId));

    /// <summary>Adds an AXIS2_PLACEMENT_3D from an origin point and axis/reference directions.</summary>
    public long Axis2Placement(long originId, long axisId, long refId) =>
        Add("AXIS2_PLACEMENT_3D", StepValue.Text(string.Empty), StepValue.Ref(originId), StepValue.Ref(axisId), StepValue.Ref(refId));

    /// <summary>Adds a PLANE at the given placement.</summary>
    public long Plane(long placementId) => Add("PLANE", StepValue.Text(string.Empty), StepValue.Ref(placementId));

    /// <summary>
    /// Builds an axis-aligned box solid with one corner at <paramref name="origin"/> and the given
    /// extents, and returns the MANIFOLD_SOLID_BREP entity. The box is a closed, watertight,
    /// outward-facing manifold.
    /// </summary>
    public StepEntity AddBox(double width, double height, double depth, Vec3 origin = default)
    {
        // 8 corners (bit 1 = +x, bit 2 = +y, bit 4 = +z).
        var corners = new Vec3[8];
        var vertices = new long[8];
        for (int i = 0; i < 8; i++)
        {
            corners[i] = origin + new Vec3(
                (i & 1) != 0 ? width : 0,
                (i & 2) != 0 ? height : 0,
                (i & 4) != 0 ? depth : 0);
            vertices[i] = Vertex(Point(corners[i]));
        }

        // 12 edges as (startVertexIndex, endVertexIndex).
        (int A, int B)[] edgeEnds =
        [
            (0, 1), (1, 3), (3, 2), (2, 0), // bottom (z=0): note vertex bit layout
            (4, 5), (5, 7), (7, 6), (6, 4), // top (z=d)
            (0, 4), (1, 5), (3, 7), (2, 6), // verticals
        ];
        var edges = new long[edgeEnds.Length];
        for (int i = 0; i < edgeEnds.Length; i++)
        {
            edges[i] = Edge(vertices[edgeEnds[i].A], vertices[edgeEnds[i].B], corners[edgeEnds[i].A], corners[edgeEnds[i].B]);
        }

        // 6 faces: an ordered vertex cycle, an outward normal, and a reference direction.
        var faces = new List<long>
        {
            Face([0, 1, 3, 2], new Vec3(0, 0, -1), new Vec3(1, 0, 0), corners[0], edgeEnds, edges),
            Face([4, 6, 7, 5], new Vec3(0, 0, 1), new Vec3(1, 0, 0), corners[4], edgeEnds, edges),
            Face([0, 4, 5, 1], new Vec3(0, -1, 0), new Vec3(1, 0, 0), corners[0], edgeEnds, edges),
            Face([1, 5, 7, 3], new Vec3(1, 0, 0), new Vec3(0, 1, 0), corners[1], edgeEnds, edges),
            Face([3, 7, 6, 2], new Vec3(0, 1, 0), new Vec3(-1, 0, 0), corners[3], edgeEnds, edges),
            Face([2, 6, 4, 0], new Vec3(-1, 0, 0), new Vec3(0, 1, 0), corners[2], edgeEnds, edges),
        };

        long shell = Add("CLOSED_SHELL", StepValue.Text(string.Empty), StepValue.List(faces.Select(StepValue.Ref)));
        return File.AddEntity("MANIFOLD_SOLID_BREP", StepValue.Text(string.Empty), StepValue.Ref(shell));
    }

    private long Edge(long startVertex, long endVertex, Vec3 start, Vec3 end)
    {
        long dir = Direction(end - start);
        long vector = Add("VECTOR", StepValue.Text(string.Empty), StepValue.Ref(dir), StepValue.Real((end - start).Length));
        long line = Add("LINE", StepValue.Text(string.Empty), StepValue.Ref(StartPointOf(start)), StepValue.Ref(vector));
        return Add("EDGE_CURVE", StepValue.Text(string.Empty), StepValue.Ref(startVertex), StepValue.Ref(endVertex), StepValue.Ref(line), StepValue.Enum("T"));
    }

    private long StartPointOf(Vec3 p) => Point(p);

    private long Face(int[] cycle, Vec3 normal, Vec3 refDir, Vec3 origin, (int A, int B)[] edgeEnds, long[] edges)
    {
        var orientedEdges = new List<long>(cycle.Length);
        for (int i = 0; i < cycle.Length; i++)
        {
            int va = cycle[i];
            int vb = cycle[(i + 1) % cycle.Length];
            (long edgeId, bool forward) = FindEdge(va, vb, edgeEnds, edges);
            orientedEdges.Add(Add("ORIENTED_EDGE", StepValue.Text(string.Empty),
                StepRedeclared.Instance, StepRedeclared.Instance, StepValue.Ref(edgeId), StepValue.Enum(forward ? "T" : "F")));
        }

        long loop = Add("EDGE_LOOP", StepValue.Text(string.Empty), StepValue.List(orientedEdges.Select(StepValue.Ref)));
        long bound = Add("FACE_OUTER_BOUND", StepValue.Text(string.Empty), StepValue.Ref(loop), StepValue.Enum("T"));

        long placement = Axis2Placement(Point(origin), Direction(normal), Direction(refDir));
        long plane = Plane(placement);
        return Add("ADVANCED_FACE", StepValue.Text(string.Empty), StepValue.List(StepValue.Ref(bound)), StepValue.Ref(plane), StepValue.Enum("T"));
    }

    private static (long EdgeId, bool Forward) FindEdge(int va, int vb, (int A, int B)[] edgeEnds, long[] edges)
    {
        for (int i = 0; i < edgeEnds.Length; i++)
        {
            if (edgeEnds[i].A == va && edgeEnds[i].B == vb)
            {
                return (edges[i], true);
            }

            if (edgeEnds[i].A == vb && edgeEnds[i].B == va)
            {
                return (edges[i], false);
            }
        }

        throw new InvalidOperationException($"No edge between box vertices {va} and {vb}.");
    }
}
