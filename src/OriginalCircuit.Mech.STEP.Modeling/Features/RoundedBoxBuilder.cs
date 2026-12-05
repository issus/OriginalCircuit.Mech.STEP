using OriginalCircuit.Mech.STEP.Geometry;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>
/// Builds a box with every edge rounded to one radius: six flat faces, twelve quarter cylinders
/// and eight sphere octants, all tangent where they meet.
/// </summary>
/// <remarks>
/// Each corner (sx, sy, sz) ∈ {±1}³ has a ball centre K = c + s ⊙ (h − r), h the half size; the
/// corner's three vertices are K + r·sₐ·eₐ on the three flat faces. A flat face links the vertices
/// of its four corners with straight edges; each quarter cylinder runs between two flat faces
/// along a box edge and ends in the quarter circles it shares with the corner octants. Surfaces
/// are framed so that no pole or seam falls on a face: a cylinder's u = 0 points between its two
/// flat faces (its face spans u ∈ [−π/4, π/4]), and an octant's sphere has its axis perpendicular
/// to the corner diagonal and u = 0 along the diagonal, so the octant spans |u| &lt; π/2 well away
/// from the poles.
/// </remarks>
internal sealed class RoundedBoxBuilder
{
    private static readonly string[] AxisNames = ["X", "Y", "Z"];

    private readonly Vec3 _centre;
    private readonly Vec3 _half;
    private readonly double _r;
    private readonly string _name;
    private readonly BrepBuilder _b;

    // Vertex of corner (sx, sy, sz) on the flat face normal to axis a: [corner index, a].
    private readonly Vertex[,] _v = new Vertex[8, 3];

    public RoundedBoxBuilder(Vec3 size, double radius, Vec3 centre, string? name, ModelingTolerance? tolerance)
    {
        _centre = centre;
        _half = size * 0.5;
        _r = radius;
        _name = name ?? "roundedBox";
        _b = new BrepBuilder(tolerance);
    }

    public Solid Build()
    {
        for (int c = 0; c < 8; c++)
        {
            Vec3 k = BallCentre(c);
            for (int a = 0; a < 3; a++)
            {
                _v[c, a] = _b.AddVertex(k + (Axis(a) * (_r * Sign(c, a))));
            }
        }

        // Straight edges: on the flat face normal to a, between corners differing in axis b
        // (along b), at the vertices on face a. Each is shared with the cylinder along b.
        var lines = new Dictionary<(int C0, int C1, int Face), Edge>();
        // Quarter circles: at corner c, between its vertices on faces a and b (about the axis
        // along the third direction). Shared by the corner octant and the cylinder along that axis.
        var arcs = new Dictionary<(int C, int Axis), Edge>();
        for (int c = 0; c < 8; c++)
        {
            for (int along = 0; along < 3; along++)
            {
                (int a, int b) = Others(along);
                arcs[(c, along)] = _b.AddArc(_v[c, a], _v[c, b], BallCentre(c), Axis(along) * Orientation(c, a, b));
            }
        }

        Edge Line(int c0, int c1, int face)
        {
            (int lo, int hi) = c0 < c1 ? (c0, c1) : (c1, c0);
            if (!lines.TryGetValue((lo, hi, face), out Edge? e))
            {
                e = _b.AddLine(_v[lo, face], _v[hi, face]);
                lines[(lo, hi, face)] = e;
            }

            return e;
        }

        // Flat faces.
        for (int a = 0; a < 3; a++)
        {
            (int b, int d) = Others(a);
            for (int s = -1; s <= 1; s += 2)
            {
                // The four corners on this face, in a cycle: vary b, then d.
                int[] cycle = [Corner(a, s, b, -1, d, -1), Corner(a, s, b, 1, d, -1), Corner(a, s, b, 1, d, 1), Corner(a, s, b, -1, d, 1)];
                var edges = new List<Edge>(4);
                for (int i = 0; i < 4; i++)
                {
                    edges.Add(Line(cycle[i], cycle[(i + 1) % 4], a));
                }

                Vec3 normal = Axis(a) * s;
                Vec3 origin = _centre + (normal * Component(_half, a));
                AddOriented(new PlaneGeom(Placements.BuildFrame(origin, normal, Axis(b))), true, edges, normal,
                    new Lineage(_name, FaceRole.Side, (s > 0 ? "+" : "-") + AxisNames[a], (2 * a) + (s > 0 ? 1 : 0)));
            }
        }

        // Quarter cylinders along each box edge.
        int index = 0;
        for (int along = 0; along < 3; along++)
        {
            (int a, int b) = Others(along);
            for (int sa = -1; sa <= 1; sa += 2)
            {
                for (int sb = -1; sb <= 1; sb += 2)
                {
                    int c0 = Corner(along, -1, a, sa, b, sb), c1 = Corner(along, 1, a, sa, b, sb);
                    List<Edge> edges = [Line(c0, c1, a), arcs[(c1, along)], Line(c0, c1, b), arcs[(c0, along)]];
                    Vec3 mid = ((Axis(a) * sa) + (Axis(b) * sb)).Normalized();
                    Vec3 axisPoint = _centre + (Axis(a) * (sa * (Component(_half, a) - _r))) + (Axis(b) * (sb * (Component(_half, b) - _r)));
                    var cylinder = new CylinderGeom(Placements.BuildFrame(axisPoint, Axis(along), mid), _r);
                    AddOriented(cylinder, true, edges, mid, new Lineage(_name, FaceRole.Fillet, null, index++));
                }
            }
        }

        // Sphere octants.
        for (int c = 0; c < 8; c++)
        {
            List<Edge> edges = [arcs[(c, 0)], arcs[(c, 1)], arcs[(c, 2)]];
            Vec3 diagonal = new Vec3(Sign(c, 0), Sign(c, 1), Sign(c, 2)).Normalized();
            Vec3 pole = new Vec3(Sign(c, 0), -Sign(c, 1), 0).Normalized();
            var sphere = new SphereGeom(Placements.BuildFrame(BallCentre(c), pole, diagonal), _r);
            AddOriented(sphere, true, edges, diagonal, new Lineage(_name, FaceRole.Fillet, null, index++));
        }

        return _b.Build();
    }

    /// <summary>
    /// Adds a face whose boundary is the given edges in cyclic order, traversed so that it runs
    /// counter-clockwise about <paramref name="outward"/> (judged by the Newell normal of its
    /// vertex polygon, which for these faces points the same way as the face).
    /// </summary>
    private void AddOriented(SurfaceGeom surface, bool sameSense, List<Edge> edges, Vec3 outward, Lineage lineage)
    {
        // Chain the edges: each must start where the previous one ended.
        var loop = new List<(Edge Edge, bool SameSense)>(edges.Count);
        Vertex first = edges[0].Start;
        Edge next = edges[1];
        if (edges[0].End != next.Start && edges[0].End != next.End)
        {
            first = edges[0].End; // run the first edge backwards
        }

        Vertex at = first;
        var corners = new List<Vec3>(edges.Count);
        foreach (Edge e in edges)
        {
            bool forward = e.Start == at;
            corners.Add(at.Point);
            loop.Add((e, forward));
            at = forward ? e.End : e.Start;
        }

        Vec3 newell = Vec3.Zero;
        for (int i = 0; i < corners.Count; i++)
        {
            newell += corners[i].Cross(corners[(i + 1) % corners.Count]);
        }

        _b.AddFace(surface, sameSense, newell.Dot(outward) > 0 ? loop : Revolver.Reverse(loop), lineage: lineage);
    }

    private Vec3 BallCentre(int c) => _centre + new Vec3(
        Sign(c, 0) * (_half.X - _r), Sign(c, 1) * (_half.Y - _r), Sign(c, 2) * (_half.Z - _r));

    /// <summary>+1 or −1: the sign of corner <paramref name="c"/> along axis <paramref name="a"/> (bit a of c).</summary>
    private static int Sign(int c, int a) => ((c >> a) & 1) == 1 ? 1 : -1;

    /// <summary>The corner index with the given signs on three distinct axes.</summary>
    private static int Corner(int a0, int s0, int a1, int s1, int a2, int s2) =>
        Bit(a0, s0) | Bit(a1, s1) | Bit(a2, s2);

    private static int Bit(int a, int s) => s > 0 ? 1 << a : 0;

    /// <summary>The two axes other than <paramref name="a"/>, in cyclic order.</summary>
    private static (int, int) Others(int a) => ((a + 1) % 3, (a + 2) % 3);

    /// <summary>
    /// The sign that makes the quarter circle at corner c from its face-a vertex to its face-b
    /// vertex counter-clockwise about ±(the third axis): the turn from sₐ·eₐ to s_b·e_b.
    /// </summary>
    private static double Orientation(int c, int a, int b) => Sign(c, a) * Sign(c, b);

    private static Vec3 Axis(int a) => a switch { 0 => Vec3.UnitX, 1 => Vec3.UnitY, _ => Vec3.UnitZ };

    private static double Component(Vec3 v, int a) => a switch { 0 => v.X, 1 => v.Y, _ => v.Z };
}
