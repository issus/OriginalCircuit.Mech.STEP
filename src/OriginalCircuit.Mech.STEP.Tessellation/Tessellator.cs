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

    /// <summary>Per-face outcome of the most recent shell/representation tessellation (diagnostics).</summary>
    public List<FaceTessellationInfo> FaceLog { get; } = [];

    /// <summary>The outcome of tessellating one face.</summary>
    public sealed record FaceTessellationInfo(long FaceId, string Surface, int Loops, int OuterPoints, int Triangles, string Status);

    /// <summary>Tessellates a single connected face set (e.g. a CLOSED_SHELL).</summary>
    public TriangleMesh TessellateShell(ConnectedFaceSet shell, Rgba? bodyColor = null)
    {
        FaceLog.Clear();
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
        string surfaceName = surfaceGeometry is StepComplexInstance cx
            ? "(" + string.Join("+", cx.Records.Select(r => r.Keyword)) + ")"
            : surfaceGeometry?.Keyword ?? "(none)";
        int outerPoints = face.Loops.FirstOrDefault(l => l.IsOuter)?.Points.Count
            ?? (face.Loops.Count > 0 ? face.Loops[0].Points.Count : 0);

        if (SurfaceEvaluators.Create(surfaceGeometry, _model) is not { } eval)
        {
            UnsupportedFaceCount++;
            FaceLog.Add(new FaceTessellationInfo(face.Face.Id, surfaceName, face.Loops.Count, outerPoints, 0, "unsupported"));
            return;
        }

        if (face.Loops.Count == 0)
        {
            FaceLog.Add(new FaceTessellationInfo(face.Face.Id, surfaceName, 0, 0, 0, "no-loops"));
            return;
        }

        // A sphere face that wraps the pole (a solder-ball cap) is singular in UV at the pole and
        // cannot be ear-clipped without folding over itself. Tessellate it as a structured polar
        // cap (latitude rings fanned to the pole) instead. Returns false for non-cap spheres.
        if (eval is SphereSurface sphere
            && TryBuildPolarCap(sphere, face, out List<Vec3> capPos, out List<Vec3> capNrm, out List<int> capTris))
        {
            EmitWelded(mb, face, bodyColor, surfaceName, outerPoints, capPos, capNrm, capTris);
            return;
        }

        bool periodicU = eval.IsPeriodicU(out double periodU);
        bool periodicV = eval.IsPeriodicV(out double periodV);
        bool periodic = periodicU || periodicV;

        // Project each loop to UV (continuity-unwrapped per loop on periodic surfaces) and keep
        // its absolute UV area. The outer loop is the largest-area one: some files (e.g. the DFN)
        // use only FACE_BOUND with no FACE_OUTER_BOUND flag, so we cannot rely on IsOuter alone.
        // A direction marked closed (e.g. the v-seam of a B-spline surface of revolution) is
        // unwrapped so the seam-crossing boundary runs continuously instead of folding back on
        // itself; the two seam edges then weld together in 3D, stitching the face into a tube.
        var loops = new List<(List<(double U, double V)> Uv, List<Vec3> Pos, List<Vec3> Nrm, bool IsOuter, double Area)>();
        foreach (BoundaryLoop loop in face.Loops)
        {
            var lu = new List<(double U, double V)>(loop.Points.Count);
            var lp = new List<Vec3>(loop.Points.Count);
            var ln = new List<Vec3>(loop.Points.Count);
            double prevU = double.NaN, prevV = double.NaN;
            foreach (Vec3 p in loop.Points)
            {
                (double u, double v) = eval.ProjectToUv(p);
                if (periodicU)
                {
                    u = double.IsNaN(prevU) ? u : Unwrap(u, prevU, periodU);
                    prevU = u;
                }

                if (periodicV)
                {
                    v = double.IsNaN(prevV) ? v : Unwrap(v, prevV, periodV);
                    prevV = v;
                }

                Vec3 n = eval.Normal(u, v);
                if (!face.SameSense)
                {
                    n = -n;
                }

                lu.Add((u, v));
                lp.Add(p);
                ln.Add(n);
            }

            loops.Add((lu, lp, ln, loop.IsOuter, System.Math.Abs(SignedArea(lu))));
        }

        int outerLoop = -1;
        for (int i = 0; i < loops.Count; i++)
        {
            if (loops[i].IsOuter && (outerLoop < 0 || loops[i].Area > loops[outerLoop].Area))
            {
                outerLoop = i;
            }
        }

        if (outerLoop < 0)
        {
            for (int i = 0; i < loops.Count; i++)
            {
                if (outerLoop < 0 || loops[i].Area > loops[outerLoop].Area)
                {
                    outerLoop = i;
                }
            }
        }

        // On periodic surfaces, shift each hole into the outer loop's period window (per closed
        // direction) so holes and outer share one continuous parameter range before triangulation.
        if (periodic && outerLoop >= 0)
        {
            double outerMeanU = Mean(loops[outerLoop].Uv, u: true);
            double outerMeanV = Mean(loops[outerLoop].Uv, u: false);
            for (int i = 0; i < loops.Count; i++)
            {
                if (i == outerLoop)
                {
                    continue;
                }

                double shiftU = periodicU ? System.Math.Round((outerMeanU - Mean(loops[i].Uv, u: true)) / periodU) * periodU : 0;
                double shiftV = periodicV ? System.Math.Round((outerMeanV - Mean(loops[i].Uv, u: false)) / periodV) * periodV : 0;
                if (shiftU != 0 || shiftV != 0)
                {
                    for (int k = 0; k < loops[i].Uv.Count; k++)
                    {
                        loops[i].Uv[k] = (loops[i].Uv[k].U + shiftU, loops[i].Uv[k].V + shiftV);
                    }
                }
            }
        }

        var uv = new List<(double U, double V)>();
        var positions = new List<Vec3>();
        var normals = new List<Vec3>();
        List<int> outerIndices = [];
        var holeIndices = new List<List<int>>();
        for (int i = 0; i < loops.Count; i++)
        {
            var ring = new List<int>(loops[i].Uv.Count);
            for (int k = 0; k < loops[i].Uv.Count; k++)
            {
                ring.Add(uv.Count);
                uv.Add(loops[i].Uv[k]);
                positions.Add(loops[i].Pos[k]);
                normals.Add(loops[i].Nrm[k]);
            }

            if (i == outerLoop)
            {
                outerIndices = ring;
            }
            else
            {
                holeIndices.Add(ring);
            }
        }

        List<int> tris = Triangulator2D.Triangulate(uv, outerIndices, holeIndices);
        if (tris.Count == 0)
        {
            FaceLog.Add(new FaceTessellationInfo(face.Face.Id, surfaceName, face.Loops.Count, outerPoints, 0, "zero-triangles"));
            return;
        }

        EmitWelded(mb, face, bodyColor, surfaceName, outerPoints, positions, normals, tris);
    }

    /// <summary>
    /// Welds a face's triangulation by 3D position (collapsing the parameter-space seam and any
    /// pole duplicates), orients each triangle outward by its surface normal, and appends it to
    /// the mesh as one material part.
    /// </summary>
    private void EmitWelded(
        MeshBuilder mb, FaceTopology face, Rgba? bodyColor, string surfaceName, int outerPoints,
        List<Vec3> positions, List<Vec3> normals, List<int> tris)
    {
        Rgba color = _colors.ColorFor(face.Face.Id) ?? bodyColor ?? DefaultColor;
        // Carry the presentation-colour name (e.g. "Gold Plating") so a PBR mapping can tell metal
        // from dielectric — the only such signal AP214 gives. Per-face colour wins over the body's.
        var material = new Material(color, _colors.NameFor(face.Face.Id));

        var weld = new int[positions.Count];
        var weldedPos = new List<Vec3>(positions.Count);
        var weldedNrm = new List<Vec3>(positions.Count);
        var lookup = new Dictionary<(long, long, long), int>();
        for (int i = 0; i < positions.Count; i++)
        {
            (long, long, long) key = Quantize(positions[i]);
            if (lookup.TryGetValue(key, out int existing))
            {
                weld[i] = existing;
            }
            else
            {
                weld[i] = weldedPos.Count;
                lookup[key] = weldedPos.Count;
                weldedPos.Add(positions[i]);
                weldedNrm.Add(normals[i]);
            }
        }

        int baseIndex = mb.VertexCount;
        for (int i = 0; i < weldedPos.Count; i++)
        {
            mb.AddVertex(weldedPos[i], weldedNrm[i]);
        }

        mb.BeginPart(material, face.Face.Id);
        int emitted = 0;
        for (int t = 0; t < tris.Count; t += 3)
        {
            int wa = weld[tris[t]];
            int wb = weld[tris[t + 1]];
            int wc = weld[tris[t + 2]];
            if (wa == wb || wb == wc || wc == wa)
            {
                continue; // collapsed to a sliver after welding
            }

            Vec3 geoNormal = (weldedPos[wb] - weldedPos[wa]).Cross(weldedPos[wc] - weldedPos[wa]);
            if (geoNormal.LengthSquared < 1e-20)
            {
                continue; // degenerate (e.g. at a pole)
            }

            int a = baseIndex + wa;
            int b = baseIndex + wb;
            int c = baseIndex + wc;

            // Orient the triangle so its geometric normal agrees with the vertex (surface) normal.
            if (geoNormal.Dot(weldedNrm[wa]) < 0)
            {
                (b, c) = (c, b);
            }

            mb.AddTriangle(a, b, c);
            emitted++;
        }

        mb.EndPart();
        TriangulatedFaceCount++;
        FaceLog.Add(new FaceTessellationInfo(face.Face.Id, surfaceName, face.Loops.Count, outerPoints, emitted, "ok"));
    }

    /// <summary>One projected boundary-ring vertex of a spherical cap: its UV and 3D position.</summary>
    private readonly record struct CapVertex(double U, double V, Vec3 Pos);

    /// <summary>
    /// Attempts to tessellate a spherical face that encircles one pole (a solder-ball cap) as a
    /// structured polar cap. The boundary loop is the latitude ring plus a degenerate meridian
    /// "slit" down to the pole and back; that slit is stripped to recover the clean ring, then
    /// latitude bands are generated from the ring to the pole. Returns false (so the caller falls
    /// back to ear-clipping) for spheres that are not a simple single-pole cap.
    /// </summary>
    private bool TryBuildPolarCap(
        SphereSurface sphere, FaceTopology face,
        out List<Vec3> positions, out List<Vec3> normals, out List<int> tris)
    {
        positions = [];
        normals = [];
        tris = [];

        // A cap is a single boundary loop; holes (a pierced cap) keep the ear-clipping path.
        if (face.Loops.Count != 1)
        {
            return false;
        }

        IReadOnlyList<Vec3> raw = face.Loops[0].Points;
        if (raw.Count < 4)
        {
            return false;
        }

        const double halfPi = System.Math.PI / 2;
        const double poleEps = 1e-3; // radians from ±π/2 that still counts as "at the pole"

        // Project the boundary to UV and find which pole (if any) it reaches.
        var ring = new List<CapVertex>(raw.Count);
        double minV = double.MaxValue, maxV = double.MinValue;
        foreach (Vec3 p in raw)
        {
            (double u, double v) = sphere.ProjectToUv(p);
            ring.Add(new CapVertex(u, v, p));
            minV = System.Math.Min(minV, v);
            maxV = System.Math.Max(maxV, v);
        }

        bool south = minV <= -halfPi + poleEps;
        bool north = maxV >= halfPi - poleEps;
        if (south == north)
        {
            return false; // reaches both poles or neither: not a simple cap
        }

        double vPole = south ? -halfPi : halfPi;

        // Collapse the meridian slit and the pole vertex, leaving the clean latitude ring.
        StripSpurs(ring);
        if (ring.Count < 3)
        {
            return false;
        }

        // The remaining ring must be a near-constant-latitude circle clear of the pole; anything
        // else (a tilted or irregular cut) is left to the general ear-clipping path.
        double rMinV = double.MaxValue, rMaxV = double.MinValue;
        foreach (CapVertex c in ring)
        {
            if (System.Math.Abs(System.Math.Abs(c.V) - halfPi) < poleEps)
            {
                return false; // a pole vertex survived: not a clean ring
            }

            rMinV = System.Math.Min(rMinV, c.V);
            rMaxV = System.Math.Max(rMaxV, c.V);
        }

        if (rMaxV - rMinV > 0.25)
        {
            return false; // not a latitude circle (≈14° of latitude spread)
        }

        double vRing = (rMinV + rMaxV) / 2;
        if (System.Math.Abs(vRing - vPole) < 0.2)
        {
            return false; // ring sits on the pole: nothing to cap
        }

        int k = ring.Count;
        int bands = System.Math.Max(1, _options.SegmentsForArc(sphere.Radius, System.Math.Abs(vPole - vRing)));

        // Ring 0 = the exact boundary points, so the shared edge stays watertight with the
        // neighbour face (both read the same cached edge polyline).
        foreach (CapVertex c in ring)
        {
            positions.Add(c.Pos);
            normals.Add(face.SameSense ? sphere.Normal(c.U, c.V) : -sphere.Normal(c.U, c.V));
        }

        // Interior rings 1..bands-1: same u columns, latitude stepped toward the pole.
        for (int j = 1; j < bands; j++)
        {
            double v = vRing + ((vPole - vRing) * j / bands);
            foreach (CapVertex c in ring)
            {
                positions.Add(sphere.Evaluate(c.U, v));
                normals.Add(face.SameSense ? sphere.Normal(c.U, v) : -sphere.Normal(c.U, v));
            }
        }

        int poleIndex = positions.Count;
        positions.Add(sphere.Evaluate(ring[0].U, vPole));
        normals.Add(face.SameSense ? sphere.Normal(ring[0].U, vPole) : -sphere.Normal(ring[0].U, vPole));

        // Quad bands between successive rings (winding is fixed later from the surface normal).
        for (int j = 0; j < bands - 1; j++)
        {
            int r0 = j * k;
            int r1 = (j + 1) * k;
            for (int i = 0; i < k; i++)
            {
                int i2 = (i + 1) % k;
                tris.Add(r0 + i);
                tris.Add(r0 + i2);
                tris.Add(r1 + i2);
                tris.Add(r0 + i);
                tris.Add(r1 + i2);
                tris.Add(r1 + i);
            }
        }

        // Final fan from the innermost ring to the pole vertex.
        int last = (bands - 1) * k;
        for (int i = 0; i < k; i++)
        {
            int i2 = (i + 1) % k;
            tris.Add(last + i);
            tris.Add(last + i2);
            tris.Add(poleIndex);
        }

        return true;
    }

    /// <summary>
    /// Removes the out-and-back meridian slit from a projected cap boundary by repeatedly dropping
    /// any vertex that duplicates its successor, or whose two ring-neighbours are the same 3D point
    /// (a spur tip). The slit and its pole vertex collapse, leaving the latitude ring.
    /// </summary>
    private static void StripSpurs(List<CapVertex> ring)
    {
        int guard = (ring.Count * 4) + 16;
        bool changed = true;
        while (changed && ring.Count >= 3 && guard-- > 0)
        {
            changed = false;
            int n = ring.Count;
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                if (ring[i].Pos.ApproximatelyEquals(ring[next].Pos, 1e-9))
                {
                    ring.RemoveAt(i); // consecutive duplicate
                    changed = true;
                    break;
                }

                int prev = (i - 1 + n) % n;
                if (ring[prev].Pos.ApproximatelyEquals(ring[next].Pos, 1e-9))
                {
                    ring.RemoveAt(i); // spur tip: neighbours coincide
                    changed = true;
                    break;
                }
            }
        }
    }

    private static (long, long, long) Quantize(Vec3 p)
    {
        // ~1e-6 model-unit grid: collapses exactly-coincident seam/pole vertices without merging
        // genuinely distinct points on these mm-scale parts.
        const double scale = 1e6;
        return (
            (long)System.Math.Round(p.X * scale),
            (long)System.Math.Round(p.Y * scale),
            (long)System.Math.Round(p.Z * scale));
    }

    private static double SignedArea(List<(double U, double V)> loop)
    {
        double area = 0;
        for (int i = 0; i < loop.Count; i++)
        {
            (double U, double V) a = loop[i];
            (double U, double V) b = loop[(i + 1) % loop.Count];
            area += (a.U * b.V) - (b.U * a.V);
        }

        return area * 0.5;
    }

    private static double Mean(List<(double U, double V)> loop, bool u)
    {
        if (loop.Count == 0)
        {
            return 0;
        }

        double sum = 0;
        foreach ((double pu, double pv) in loop)
        {
            sum += u ? pu : pv;
        }

        return sum / loop.Count;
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
