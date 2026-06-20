using OriginalCircuit.Mech.STEP.Assembly;
using OriginalCircuit.Mech.STEP.Core;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Schema;
using OriginalCircuit.Mech.STEP.Topology;

namespace OriginalCircuit.Mech.STEP.Tessellation;

/// <summary>
/// Converts B-rep solids/shells into triangle meshes and the model's assembly into a scene
/// hierarchy. Analytic faces (plane, cylinder, cone, sphere, torus) are tessellated; faces on
/// surfaces not yet supported (e.g. B-spline) are skipped and counted in
/// <see cref="UnsupportedFaceCount"/>.
/// </summary>
public sealed class Tessellator
{
    private static readonly Rgba DefaultColor = new(0.75, 0.75, 0.78);

    private readonly StepModel _model;
    private readonly TessellationOptions _options;
    private readonly EdgeTessellator _edges;
    private readonly ColorResolver _colors;

    // rep id -> reps related to it by a plain (non-transform) SHAPE_REPRESENTATION_RELATIONSHIP.
    // These connect the part's shape rep to the rep that actually holds the solid, in the same
    // coordinate system. Assembly placement relationships are complex instances and excluded.
    private readonly Dictionary<long, List<Representation>> _repRelations = new();

    /// <summary>Creates a tessellator for a model.</summary>
    public Tessellator(StepModel model, TessellationOptions? options = null)
    {
        _model = model;
        _options = options ?? TessellationOptions.Default;
        _edges = new EdgeTessellator(model, _options);
        _colors = new ColorResolver(model);

        foreach (ShapeRepresentationRelationship rel in model.OfType<ShapeRepresentationRelationship>())
        {
            if (rel.Rep1 is { } r1 && rel.Rep2 is { } r2)
            {
                Link(r1.Id, r2);
                Link(r2.Id, r1);
            }
        }
    }

    private void Link(long from, Representation to)
    {
        if (!_repRelations.TryGetValue(from, out List<Representation>? list))
        {
            list = [];
            _repRelations[from] = list;
        }

        list.Add(to);
    }

    /// <summary>The number of faces skipped because their surface type is not yet supported.</summary>
    public int UnsupportedFaceCount { get; private set; }

    /// <summary>The number of faces successfully triangulated.</summary>
    public int TriangulatedFaceCount { get; private set; }

    /// <summary>Tessellates a single connected face set (e.g. a CLOSED_SHELL).</summary>
    public TriangleMesh TessellateShell(ConnectedFaceSet shell, Rgba? bodyColor = null)
    {
        var mb = new MeshBuilder();
        foreach (FaceTopology face in TopologyTraversal.Faces(shell, _edges))
        {
            TessellateFace(mb, face, bodyColor);
        }

        return mb.Build();
    }

    /// <summary>
    /// Tessellates every solid/shell found among a representation's items into one mesh
    /// (with per-face materials). Returns null if the representation contains no meshable geometry.
    /// </summary>
    public TriangleMesh? TessellateRepresentation(Representation representation)
    {
        var mb = new MeshBuilder();
        foreach ((ConnectedFaceSet shell, Rgba? bodyColor) in ShellsOf(representation))
        {
            foreach (FaceTopology face in TopologyTraversal.Faces(shell, _edges))
            {
                TessellateFace(mb, face, bodyColor);
            }
        }

        return mb.IsEmpty ? null : mb.Build();
    }

    /// <summary>
    /// Tessellates the whole model as a scene: one child node per placed component occurrence,
    /// each carrying its world transform and its (cached) mesh. This is the mesh + material +
    /// node-hierarchy output for the external glTF library.
    /// </summary>
    public SceneNode TessellateScene()
    {
        AssemblyModel asm = AssemblyModel.Build(_model);
        var meshCache = new Dictionary<long, TriangleMesh?>();
        var children = new List<SceneNode>();

        foreach (AssemblyOccurrence occ in asm.AllOccurrences)
        {
            Representation? rep = asm.ShapeOf(occ.Component);
            if (rep is null)
            {
                continue;
            }

            if (!meshCache.TryGetValue(rep.Id, out TriangleMesh? mesh))
            {
                mesh = TessellateRepresentation(rep);
                meshCache[rep.Id] = mesh;
            }

            if (mesh is not null)
            {
                children.Add(new SceneNode(occ.Component.Id_, occ.WorldTransform, mesh, []));
            }
        }

        return new SceneNode("root", Matrix4.Identity, null, children);
    }

    private void TessellateFace(MeshBuilder mb, FaceTopology face, Rgba? bodyColor)
    {
        // Resolve raw face geometry so complex (rational B-spline) surfaces are seen too.
        StepInstance? surfaceGeometry = face.Face.Entity.Parameters.Count > 2 && face.Face.Entity.Parameters[2] is StepReference sr
            ? _model.Resolve(sr.Id)
            : face.Surface;
        if (SurfaceEvaluators.Create(surfaceGeometry, _model) is not { } eval)
        {
            UnsupportedFaceCount++;
            return;
        }

        if (face.Loops.Count == 0)
        {
            return;
        }

        bool periodic = eval.IsPeriodicU(out double period);

        var uv = new List<(double U, double V)>();
        var positions = new List<Vec3>();
        var normals = new List<Vec3>();
        var outerIndices = new List<int>();
        var holeIndices = new List<List<int>>();

        // Outer first so holes can be aligned to its parameter range.
        IEnumerable<BoundaryLoop> ordered = face.Loops
            .OrderByDescending(l => l.IsOuter)
            .ThenByDescending(l => l.Points.Count);
        double outerAnchorU = double.NaN;
        bool outerAssigned = false;

        foreach (BoundaryLoop loop in ordered)
        {
            var ring = new List<int>(loop.Points.Count);
            double prevU = outerAssigned ? outerAnchorU : double.NaN;

            foreach (Vec3 p in loop.Points)
            {
                (double u, double v) = eval.ProjectToUv(p);
                if (periodic)
                {
                    if (double.IsNaN(prevU))
                    {
                        prevU = u; // anchor the first point
                    }
                    else
                    {
                        u = Unwrap(u, prevU, period);
                        prevU = u;
                    }
                }

                Vec3 n = eval.Normal(u, v);
                if (!face.SameSense)
                {
                    n = -n;
                }

                ring.Add(uv.Count);
                uv.Add((u, v));
                positions.Add(p);
                normals.Add(n);
            }

            if (!outerAssigned)
            {
                outerIndices = ring;
                outerAnchorU = ring.Count > 0 ? uv[ring[0]].U : 0;
                outerAssigned = true;
            }
            else
            {
                holeIndices.Add(ring);
            }
        }

        List<int> tris = Triangulator2D.Triangulate(uv, outerIndices, holeIndices);
        if (tris.Count == 0)
        {
            return;
        }

        Rgba color = _colors.ColorFor(face.Face.Id) ?? bodyColor ?? DefaultColor;
        var material = new Material(color);

        int baseIndex = mb.VertexCount;
        for (int i = 0; i < positions.Count; i++)
        {
            mb.AddVertex(positions[i], normals[i]);
        }

        mb.BeginPart(material, face.Face.Id);
        for (int t = 0; t < tris.Count; t += 3)
        {
            int a = baseIndex + tris[t];
            int b = baseIndex + tris[t + 1];
            int c = baseIndex + tris[t + 2];

            // Orient the triangle so its geometric normal agrees with the vertex (surface) normal.
            Vec3 geoNormal = (positions[tris[t + 1]] - positions[tris[t]]).Cross(positions[tris[t + 2]] - positions[tris[t]]);
            if (geoNormal.Dot(normals[tris[t]]) < 0)
            {
                (b, c) = (c, b);
            }

            mb.AddTriangle(a, b, c);
        }

        mb.EndPart();
        TriangulatedFaceCount++;
    }

    private static double Unwrap(double u, double reference, double period)
    {
        double half = period / 2;
        while (u - reference > half)
        {
            u -= period;
        }

        while (u - reference < -half)
        {
            u += period;
        }

        return u;
    }

    /// <summary>
    /// Yields the connected face sets reachable from a representation (its own items plus those
    /// of representations linked by a plain same-coordinate relationship), each with its body
    /// colour.
    /// </summary>
    private IEnumerable<(ConnectedFaceSet Shell, Rgba? BodyColor)> ShellsOf(Representation representation)
    {
        var visited = new HashSet<long>();
        return Collect(representation, visited);

        IEnumerable<(ConnectedFaceSet, Rgba?)> Collect(Representation rep, HashSet<long> seen)
        {
            if (!seen.Add(rep.Id))
            {
                yield break;
            }

            foreach ((ConnectedFaceSet shell, Rgba? color) in ItemsOf(rep))
            {
                yield return (shell, color);
            }

            if (_repRelations.TryGetValue(rep.Id, out List<Representation>? related))
            {
                foreach (Representation other in related)
                {
                    foreach ((ConnectedFaceSet, Rgba?) s in Collect(other, seen))
                    {
                        yield return s;
                    }
                }
            }
        }
    }

    private IEnumerable<(ConnectedFaceSet Shell, Rgba? BodyColor)> ItemsOf(Representation representation)
    {
        foreach (RepresentationItem item in representation.Items)
        {
            switch (item)
            {
                case ManifoldSolidBrep brep when brep.Outer is { } outer:
                    yield return (outer, _colors.ColorFor(brep.Id));
                    break;

                case ShellBasedSurfaceModel sbsm:
                {
                    Rgba? color = _colors.ColorFor(sbsm.Id);
                    foreach (StepValue boundary in sbsm.SbsmBoundary)
                    {
                        if (boundary is StepReference r && _model.Resolve(r.Id) is ConnectedFaceSet shell)
                        {
                            yield return (shell, color);
                        }
                    }

                    break;
                }

                case ConnectedFaceSet shell: // a bare CLOSED_SHELL/OPEN_SHELL item
                    yield return (shell, _colors.ColorFor(shell.Id));
                    break;
            }
        }
    }

    /// <summary>Accumulates mesh vertices, indices and material parts.</summary>
    private sealed class MeshBuilder
    {
        private readonly List<Vec3> _positions = [];
        private readonly List<Vec3> _normals = [];
        private readonly List<int> _indices = [];
        private readonly List<MeshPart> _parts = [];
        private int _partStart;
        private Material? _partMaterial;
        private long _partFace;

        public int VertexCount => _positions.Count;

        public bool IsEmpty => _indices.Count == 0;

        public void AddVertex(Vec3 position, Vec3 normal)
        {
            _positions.Add(position);
            _normals.Add(normal);
        }

        public void BeginPart(Material material, long faceId)
        {
            _partStart = _indices.Count;
            _partMaterial = material;
            _partFace = faceId;
        }

        public void AddTriangle(int a, int b, int c)
        {
            _indices.Add(a);
            _indices.Add(b);
            _indices.Add(c);
        }

        public void EndPart()
        {
            if (_indices.Count > _partStart)
            {
                _parts.Add(new MeshPart(_partStart, _indices.Count - _partStart, _partMaterial, _partFace));
            }
        }

        public TriangleMesh Build() => new(_positions, _normals, _indices, _parts);
    }
}
