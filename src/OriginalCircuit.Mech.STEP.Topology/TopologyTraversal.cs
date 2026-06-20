using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Schema;

namespace OriginalCircuit.Mech.STEP.Topology;

/// <summary>One oriented boundary loop of a face, as a closed sequence of 3D points.</summary>
public sealed class BoundaryLoop(IReadOnlyList<Vec3> points, bool isOuter)
{
    /// <summary>The loop points, in order, with no repeated closing point.</summary>
    public IReadOnlyList<Vec3> Points { get; } = points;

    /// <summary>True for the outer bound (<c>FACE_OUTER_BOUND</c>); false for an inner hole.</summary>
    public bool IsOuter { get; } = isOuter;
}

/// <summary>A face with its surface, sense, and resolved 3D boundary loops, ready to mesh.</summary>
public sealed class FaceTopology(FaceSurface face, IReadOnlyList<BoundaryLoop> loops)
{
    /// <summary>The underlying face entity.</summary>
    public FaceSurface Face { get; } = face;

    /// <summary>The face's geometric surface (null if absent/unsupported).</summary>
    public Surface? Surface => Face.FaceGeometry;

    /// <summary>Whether the face's outward normal agrees with the surface normal.</summary>
    public bool SameSense => Face.SameSense;

    /// <summary>The boundary loops (one outer, zero or more inner holes).</summary>
    public IReadOnlyList<BoundaryLoop> Loops { get; } = loops;
}

/// <summary>Walks a B-rep shell into per-face oriented boundary loops.</summary>
public static class TopologyTraversal
{
    /// <summary>
    /// Resolves all faces of a connected face set (e.g. a <c>CLOSED_SHELL</c>) into
    /// <see cref="FaceTopology"/> records, applying every orientation flag.
    /// </summary>
    public static IReadOnlyList<FaceTopology> Faces(ConnectedFaceSet shell, EdgeTessellator edges)
    {
        ArgumentNullException.ThrowIfNull(shell);
        ArgumentNullException.ThrowIfNull(edges);

        var result = new List<FaceTopology>();
        foreach (Face face in shell.CfsFaces)
        {
            if (face is not FaceSurface fs)
            {
                continue;
            }

            var loops = new List<BoundaryLoop>();
            foreach (FaceBound bound in fs.Bounds)
            {
                IReadOnlyList<Vec3> points = BuildLoop(bound, edges);
                if (points.Count >= 3)
                {
                    loops.Add(new BoundaryLoop(points, bound is FaceOuterBound));
                }
            }

            result.Add(new FaceTopology(fs, loops));
        }

        return result;
    }

    private static IReadOnlyList<Vec3> BuildLoop(FaceBound bound, EdgeTessellator edges)
    {
        var pts = new List<Vec3>();

        if (bound.Bound is EdgeLoop edgeLoop)
        {
            foreach (OrientedEdge oriented in edgeLoop.EdgeList)
            {
                if (oriented.EdgeElement is not EdgeCurve edge)
                {
                    continue;
                }

                IReadOnlyList<Vec3> poly = edges.CanonicalPolyline(edge);
                IEnumerable<Vec3> directed = oriented.Orientation ? poly : Reversed(poly);

                foreach (Vec3 p in directed)
                {
                    // Skip the vertex shared with the previous edge to avoid duplicates.
                    if (pts.Count == 0 || !pts[^1].ApproximatelyEquals(p, 1e-9))
                    {
                        pts.Add(p);
                    }
                }
            }
        }

        // The face_bound orientation flag flips the whole loop relative to the face.
        if (!bound.Orientation)
        {
            pts.Reverse();
        }

        // Drop a duplicated closing vertex if present.
        if (pts.Count > 1 && pts[0].ApproximatelyEquals(pts[^1], 1e-9))
        {
            pts.RemoveAt(pts.Count - 1);
        }

        return pts;
    }

    private static IEnumerable<Vec3> Reversed(IReadOnlyList<Vec3> list)
    {
        for (int i = list.Count - 1; i >= 0; i--)
        {
            yield return list[i];
        }
    }
}
