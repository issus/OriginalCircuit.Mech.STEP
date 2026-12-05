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
            // A boundary point where u is singular (a sphere pole or cone apex on the boundary, as
            // on a revolved face) has no meaningful u: the boundary jumps there from one meridian
            // to another. Unwrap only the regular points, then put the singular point in twice, at
            // the u of the regular points either side, so the pole becomes a segment of the UV
            // boundary; the two copies weld back together in 3D.
            var raw = new List<(double U, double V, Vec3 P, bool Singular)>(loop.Points.Count);
            double prevU = double.NaN, prevV = double.NaN;
            foreach (Vec3 p in loop.Points)
            {
                (double u, double v) = eval.ProjectToUv(p);
                bool singular = periodicU && IsSingularU(eval, u, v, p);
                if (periodicU && !singular)
                {
                    u = double.IsNaN(prevU) ? u : Unwrap(u, prevU, periodU);
                    prevU = u;
                }

                if (periodicV)
                {
                    v = double.IsNaN(prevV) ? v : Unwrap(v, prevV, periodV);
                    prevV = v;
                }

                raw.Add((u, v, p, singular));
            }

            var lu = new List<(double U, double V)>(raw.Count + 4);
            var lp = new List<Vec3>(raw.Count + 4);
            var ln = new List<Vec3>(raw.Count + 4);
            void Add(double u, double v, Vec3 p)
            {
                Vec3 n = eval.Normal(u, v);
                lu.Add((u, v));
                lp.Add(p);
                ln.Add(face.SameSense ? n : -n);
            }

            int count = raw.Count;
            for (int i = 0; i < count; i++)
            {
                if (!raw[i].Singular)
                {
                    Add(raw[i].U, raw[i].V, raw[i].P);
                    continue;
                }

                double before = double.NaN, after = double.NaN;
                for (int j = 1; j < count && (double.IsNaN(before) || double.IsNaN(after)); j++)
                {
                    if (double.IsNaN(before) && !raw[(i - j + count) % count].Singular)
                    {
                        before = raw[(i - j + count) % count].U;
                    }

                    if (double.IsNaN(after) && !raw[(i + j) % count].Singular)
                    {
                        after = raw[(i + j) % count].U;
                    }
                }

                if (double.IsNaN(before))
                {
                    Add(raw[i].U, raw[i].V, raw[i].P);
                    continue;
                }

                Add(before, raw[i].V, raw[i].P);
                if (System.Math.Abs(after - before) > 1e-12)
                {
                    Add(after, raw[i].V, raw[i].P);
                }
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

        // Doubly-curved faces (B-spline surfaces such as screw threads, and sphere / torus patches
        // such as fillets and lens domes) cannot be represented by a flat triangulation of their
        // boundary — that chords across the surface. Sample the interior on a UV grid and
        // triangulate boundary + interior together. Crucially, the triangulation runs in a UV
        // rescaled to the surface's 3D metric: a thread flank is narrow in u but wraps far in v, so
        // a plain (isotropic-UV) Delaunay would join UV-near points that are 3D-far, producing long
        // "chord" triangles straight across the part. Rescaling makes the 2D Delaunay criterion
        // match 3D distances. Developable analytic faces (plane, cylinder, cone) need no interior
        // points: their boundary samples already bound the chord error along the rulings.
        // Sphere and torus faces are smooth and analytic, so they take the cleaner route: the grid
        // (kept clear of the boundary) and the boundary go into one constrained Delaunay
        // triangulation in the metric-scaled UV. No boundary Steiner points are added, so shared
        // edges still weld to the neighbouring faces. Falls through to the split-and-flip path
        // below if the CDT degenerates.
        List<int> tris = [];
        if (eval is SphereSurface or TorusSurface)
        {
            (double su, double sv) = MetricScale(eval, uv, outerIndices);
            List<int> interior = InteriorGrid(eval, face.SameSense, uv, outerIndices, holeIndices, positions, normals, (su, sv));
            var tuv = new List<(double U, double V)>(uv.Count);
            foreach ((double u, double v) in uv)
            {
                tuv.Add((u * su, v * sv));
            }

            tris = ConstrainedDelaunay.Triangulate(tuv, outerIndices, holeIndices, interior);
            if (!Triangulator2D.IsValidTriangulation(tuv, tris, outerIndices, holeIndices))
            {
                tris = [];
            }

            if (tris.Count == 0)
            {
                // Drop the unused interior samples before the fallback re-samples them.
                int keep = interior.Count > 0 ? interior[0] : uv.Count;
                uv.RemoveRange(keep, uv.Count - keep);
                positions.RemoveRange(keep, positions.Count - keep);
                normals.RemoveRange(keep, normals.Count - keep);
            }
        }

        if (tris.Count > 0)
        {
            // Triangulated by the constrained Delaunay path above.
        }
        else if (eval is NurbsSurface or SphereSurface or TorusSurface)
        {
            List<int> interior = InteriorGrid(eval, face.SameSense, uv, outerIndices, holeIndices, positions, normals);
            (double su, double sv) = MetricScale(eval, uv, outerIndices);
            var tuv = new List<(double U, double V)>(uv.Count);
            foreach ((double u, double v) in uv)
            {
                tuv.Add((u * su, v * sv));
            }

            tris = Triangulator2D.Triangulate(tuv, outerIndices, holeIndices);
            if (interior.Count > 0)
            {
                SplitInterior(tris, tuv, interior);
                var boundaryEdges = new HashSet<(int, int)>();
                CollectRingEdges(boundaryEdges, outerIndices);
                foreach (List<int> hole in holeIndices)
                {
                    CollectRingEdges(boundaryEdges, hole);
                }

                DelaunayFlipInterior(tris, tuv, positions, boundaryEdges);
            }
        }
        else if (eval is CylinderSurface or ConeSurface)
        {
            // Ruled faces are flat only along their rulings, so a triangle must not span much of the
            // angular direction. An ear clip of a band whose sides carry interior points (the conic
            // corner edges of a drafted extrusion) fans one side vertex across the whole band,
            // chording through the solid. A Delaunay triangulation in metric-scaled UV joins each
            // boundary point to its near neighbours across the band instead: a strip along the
            // rulings. Where sparse side points still fan, RefineRuled adds interior points until
            // every triangle is within the chord tolerance. Falls back to the ear clip if the
            // Delaunay result is not a valid cover.
            tris = RefineRuled(eval, face.SameSense, uv, positions, normals, outerIndices, holeIndices);
            if (tris.Count == 0)
            {
                tris = Triangulator2D.Triangulate(uv, outerIndices, holeIndices);
            }
        }
        else
        {
            tris = Triangulator2D.Triangulate(uv, outerIndices, holeIndices);
        }

        if (tris.Count == 0)
        {
            FaceLog.Add(new FaceTessellationInfo(face.Face.Id, surfaceName, face.Loops.Count, outerPoints, 0, "zero-triangles"));
            return;
        }

        EmitWelded(mb, face, bodyColor, surfaceName, outerPoints, positions, normals, tris);
    }

    /// <summary>
    /// Triangulates a cylinder or cone face by constrained Delaunay in metric-scaled UV, then
    /// refines it: while a triangle's flat centroid lies further than the chord tolerance from
    /// the surface, the midpoint (in UV, evaluated on the surface) of its longest edge that is not
    /// a boundary segment is added as an interior Steiner point and the face is re-triangulated.
    /// Splitting the longest edge breaks up the fans that sparse boundary points leave across the
    /// angular direction. Boundary points are never added, so shared edges still weld to the
    /// neighbouring faces. Returns an empty list if the Delaunay triangulation is not a valid
    /// cover (the caller falls back to ear clipping), removing any points it added.
    /// </summary>
    /// <summary>
    /// How much the angular direction of a cylinder or cone is stretched in the triangulation
    /// metric. On a ruled surface a triangle's chord error comes only from its angular span
    /// (r·Δu²/8), never from its extent along the rulings, so a long thin triangle along a ruling
    /// is ideal; stretching u makes Delaunay judge it well-shaped instead of fanning a sparse
    /// boundary point across the band.
    /// </summary>
    private const double RuledStretch = 30;

    private List<int> RefineRuled(
        ISurfaceEvaluator surf, bool sameSense,
        List<(double U, double V)> uv, List<Vec3> positions, List<Vec3> normals,
        List<int> outer, List<List<int>> holes)
    {
        const int maxPasses = 12;
        (double su, double sv) = MetricScale(surf, uv, outer);
        su *= RuledStretch;
        int boundaryCount = uv.Count;
        int maxInterior = System.Math.Max(256, 8 * boundaryCount);
        var tuv = new List<(double U, double V)>(uv.Count);
        foreach ((double u, double v) in uv)
        {
            tuv.Add((u * su, v * sv));
        }

        var boundary = new HashSet<(int, int)>();
        CollectRingEdges(boundary, outer);
        foreach (List<int> hole in holes)
        {
            CollectRingEdges(boundary, hole);
        }

        var interior = new List<int>();
        List<int> tris = [];
        for (int pass = 0; pass <= maxPasses; pass++)
        {
            tris = ConstrainedDelaunay.Triangulate(tuv, outer, holes, interior);
            if (!Triangulator2D.IsValidTriangulation(tuv, tris, outer, holes))
            {
                uv.RemoveRange(boundaryCount, uv.Count - boundaryCount);
                positions.RemoveRange(boundaryCount, positions.Count - boundaryCount);
                normals.RemoveRange(boundaryCount, normals.Count - boundaryCount);
                return [];
            }

            if (pass == maxPasses || interior.Count >= maxInterior)
            {
                break;
            }

            int before = interior.Count;
            var split = new HashSet<(int, int)>();
            for (int t = 0; t < tris.Count && interior.Count < maxInterior; t += 3)
            {
                int a = tris[t], b = tris[t + 1], c = tris[t + 2];

                // The chord error is the flat centroid's distance from the surface (its projection).
                Vec3 flat = (positions[a] + positions[b] + positions[c]) / 3;
                (double pu, double pv) = surf.ProjectToUv(flat);
                if ((surf.Evaluate(pu, pv) - flat).Length <= _options.ChordTolerance)
                {
                    continue;
                }

                // The longest edge (in metric UV) that may be split.
                (int, int) best = (-1, -1);
                double bestLength = 0;
                foreach ((int i, int j) in new[] { (a, b), (b, c), (c, a) })
                {
                    (int, int) key = i < j ? (i, j) : (j, i);
                    if (boundary.Contains(key))
                    {
                        continue;
                    }

                    double du = tuv[i].U - tuv[j].U, dv = tuv[i].V - tuv[j].V;
                    double length = (du * du) + (dv * dv);
                    if (length > bestLength)
                    {
                        bestLength = length;
                        best = key;
                    }
                }

                if (best.Item1 < 0 || !split.Add(best))
                {
                    continue;
                }

                double mu = (uv[best.Item1].U + uv[best.Item2].U) / 2, mv = (uv[best.Item1].V + uv[best.Item2].V) / 2;
                interior.Add(uv.Count);
                uv.Add((mu, mv));
                tuv.Add((mu * su, mv * sv));
                positions.Add(surf.Evaluate(mu, mv));
                normals.Add(sameSense ? surf.Normal(mu, mv) : -surf.Normal(mu, mv));
            }

            if (interior.Count == before)
            {
                break;
            }
        }

        return tris;
    }

    /// <summary>
    /// True if moving u does not move the surface point at (u, v): a pole or apex, where the
    /// periodic parameter is undefined.
    /// </summary>
    private static bool IsSingularU(ISurfaceEvaluator surf, double u, double v, Vec3 p)
    {
        const double step = 1e-3;
        double moved = (surf.Evaluate(u + step, v) - surf.Evaluate(u, v)).Length;
        double scale = System.Math.Max(1, p.Length);
        return moved <= 1e-12 * scale;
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

    /// <summary>
    /// Samples the interior of a curved B-spline face on a UV grid sized to the surface's span
    /// count and the chord tolerance, keeping only points strictly inside the trim boundary. The
    /// sampled points (with evaluated position and normal) are appended to <paramref name="uv"/>,
    /// <paramref name="positions"/> and <paramref name="normals"/>; their new indices are returned
    /// for use as Steiner points in the triangulation. Returns an empty list for a flat patch.
    /// </summary>
    private List<int> InteriorGrid(
        ISurfaceEvaluator surf, bool sameSense,
        List<(double U, double V)> uv, List<int> outerRing, List<List<int>> holeRings,
        List<Vec3> positions, List<Vec3> normals,
        (double Su, double Sv)? clearance = null)
    {
        var added = new List<int>();

        double uMin = double.MaxValue, uMax = double.MinValue, vMin = double.MaxValue, vMax = double.MinValue;
        foreach (int i in outerRing)
        {
            (double u, double v) = uv[i];
            uMin = System.Math.Min(uMin, u);
            uMax = System.Math.Max(uMax, u);
            vMin = System.Math.Min(vMin, v);
            vMax = System.Math.Max(vMax, v);
        }

        if (uMax - uMin <= 1e-9 || vMax - vMin <= 1e-9)
        {
            return added;
        }

        (int stepsU, int stepsV) = GridResolution(surf, uMax - uMin, vMax - vMin);
        if (stepsU < 2 && stepsV < 2)
        {
            return added;
        }

        // With a clearance scale, a sample closer to the boundary than a third of a grid step (in
        // the metric-scaled UV) is dropped: it would only make slivers against the boundary, and a
        // point on a boundary segment would break constrained triangulation.
        double margin = 0;
        if (clearance is (double su, double sv))
        {
            margin = System.Math.Min((uMax - uMin) * su / stepsU, (vMax - vMin) * sv / stepsV) / 3;
        }

        for (int iu = 1; iu < stepsU; iu++)
        {
            double u = uMin + ((uMax - uMin) * iu / stepsU);
            for (int iv = 1; iv < stepsV; iv++)
            {
                double v = vMin + ((vMax - vMin) * iv / stepsV);
                if (!InsidePolygon(uv, outerRing, u, v))
                {
                    continue;
                }

                if (margin > 0 && clearance is (double cu, double cv)
                    && (NearRing(uv, outerRing, u, v, cu, cv, margin) || holeRings.Any(h => NearRing(uv, h, u, v, cu, cv, margin))))
                {
                    continue;
                }

                bool inHole = false;
                foreach (List<int> hole in holeRings)
                {
                    if (InsidePolygon(uv, hole, u, v))
                    {
                        inHole = true;
                        break;
                    }
                }

                if (inHole)
                {
                    continue;
                }

                added.Add(uv.Count);
                uv.Add((u, v));
                positions.Add(surf.Evaluate(u, v));
                normals.Add(sameSense ? surf.Normal(u, v) : -surf.Normal(u, v));
            }
        }

        return added;
    }

    /// <summary>
    /// True if (u, v) lies within <paramref name="margin"/> of a segment of <paramref name="ring"/>,
    /// measured in UV scaled by (su, sv).
    /// </summary>
    private static bool NearRing(List<(double U, double V)> uv, List<int> ring, double u, double v, double su, double sv, double margin)
    {
        double px = u * su, py = v * sv, m2 = margin * margin;
        for (int i = 0, j = ring.Count - 1; i < ring.Count; j = i++)
        {
            double ax = uv[ring[j]].U * su, ay = uv[ring[j]].V * sv;
            double bx = uv[ring[i]].U * su, by = uv[ring[i]].V * sv;
            double dx = bx - ax, dy = by - ay;
            double len2 = (dx * dx) + (dy * dy);
            double t = len2 <= 0 ? 0 : System.Math.Clamp((((px - ax) * dx) + ((py - ay) * dy)) / len2, 0, 1);
            double ex = ax + (t * dx) - px, ey = ay + (t * dy) - py;
            if ((ex * ex) + (ey * ey) < m2)
            {
                return true;
            }
        }

        return false;
    }

    private static int GridSteps(double rawSpans, int perSpan) =>
        System.Math.Clamp((int)System.Math.Ceiling(rawSpans * perSpan), 1, 300);

    /// <summary>
    /// Interior grid steps across a trimmed parameter range of <paramref name="uSpan"/> ×
    /// <paramref name="vSpan"/>. B-splines take a few samples per knot span covered (more spans =
    /// more curvature). Analytic surfaces step by the angle whose chord sagitta on the relevant
    /// radius ρ equals the chord tolerance: δ = 2·acos(1 − tol/ρ). A sphere curves with radius R in
    /// both directions; a torus with R + r around its axis and r around its tube.
    /// </summary>
    private (int StepsU, int StepsV) GridResolution(ISurfaceEvaluator surf, double uSpan, double vSpan)
    {
        switch (surf)
        {
            case NurbsSurface nurbs:
            {
                ((double duMin, double duMax), (double dvMin, double dvMax)) = nurbs.Domain;
                if (duMax - duMin <= 1e-12 || dvMax - dvMin <= 1e-12)
                {
                    return (1, 1);
                }

                (int spanU, int spanV) = nurbs.SpanCounts;
                int perSpan = System.Math.Clamp((int)System.Math.Ceiling(0.06 / System.Math.Max(_options.ChordTolerance, 1e-4)), 2, 6);
                return (GridSteps(spanU * uSpan / (duMax - duMin), perSpan), GridSteps(spanV * vSpan / (dvMax - dvMin), perSpan));
            }

            case SphereSurface sphere:
                return (AngularSteps(uSpan, sphere.Radius), AngularSteps(vSpan, sphere.Radius));

            case TorusSurface torus:
                return (AngularSteps(uSpan, torus.MajorRadius + torus.MinorRadius), AngularSteps(vSpan, torus.MinorRadius));

            default:
                return (1, 1);
        }
    }

    private int AngularSteps(double span, double radius)
    {
        if (radius <= 1e-12)
        {
            return 1;
        }

        double ratio = System.Math.Clamp(1 - (_options.ChordTolerance / radius), -1.0, 1.0);
        double step = System.Math.Max(2 * System.Math.Acos(ratio), 1e-3);
        return System.Math.Clamp((int)System.Math.Ceiling(span / step), 1, 300);
    }

    /// <summary>
    /// Relative per-direction scale factors (su, sv) that rescale the trim's UV box to the surface's
    /// 3D metric — i.e. roughly equal 3D length per scaled UV unit in u and v. Triangulating in the
    /// rescaled UV makes the 2D Delaunay/ear-clip criteria match 3D distances on anisotropic patches.
    /// </summary>
    private static (double Su, double Sv) MetricScale(ISurfaceEvaluator surf, List<(double U, double V)> uv, List<int> outerRing)
    {
        double uMin = double.MaxValue, uMax = double.MinValue, vMin = double.MaxValue, vMax = double.MinValue;
        foreach (int i in outerRing)
        {
            (double u, double v) = uv[i];
            uMin = System.Math.Min(uMin, u);
            uMax = System.Math.Max(uMax, u);
            vMin = System.Math.Min(vMin, v);
            vMax = System.Math.Max(vMax, v);
        }

        double uSpan = uMax - uMin, vSpan = vMax - vMin;
        if (uSpan <= 1e-12 || vSpan <= 1e-12)
        {
            return (1, 1);
        }

        double uMid = (uMin + uMax) / 2, vMid = (vMin + vMax) / 2;
        double arcU = ArcLength(t => surf.Evaluate(uMin + (uSpan * t), vMid));
        double arcV = ArcLength(t => surf.Evaluate(uMid, vMin + (vSpan * t)));

        // 3D length per UV unit in each direction.
        double su = arcU / uSpan, sv = arcV / vSpan;
        double small = System.Math.Min(su, sv);
        return small <= 1e-12 ? (1, 1) : (su / small, sv / small);
    }

    /// <summary>Approximate 3D arc length of a parametric curve over t in [0, 1] (chord sum).</summary>
    private static double ArcLength(Func<double, Vec3> curve)
    {
        const int n = 16;
        double length = 0;
        Vec3 prev = curve(0);
        for (int i = 1; i <= n; i++)
        {
            Vec3 cur = curve((double)i / n);
            length += (cur - prev).Length;
            prev = cur;
        }

        return length;
    }

    /// <summary>
    /// Refines a triangulation (indices into <paramref name="uv"/>) by splitting, for each interior
    /// sample point, the triangle that strictly contains it into three. Only the containing triangle
    /// is touched — never a shared edge — so a watertight input stays watertight. Triangle winding
    /// is normalised later in <see cref="EmitWelded"/>.
    /// </summary>
    private static void SplitInterior(List<int> tris, List<(double U, double V)> uv, List<int> interior)
    {
        foreach (int p in interior)
        {
            (double px, double py) = uv[p];
            for (int t = 0; t < tris.Count; t += 3)
            {
                int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                double d0 = Cross2(uv[a], uv[b], px, py);
                double d1 = Cross2(uv[b], uv[c], px, py);
                double d2 = Cross2(uv[c], uv[a], px, py);
                bool strictlyInside = (d0 > 1e-12 && d1 > 1e-12 && d2 > 1e-12)
                    || (d0 < -1e-12 && d1 < -1e-12 && d2 < -1e-12);
                if (!strictlyInside)
                {
                    continue;
                }

                tris[t + 2] = p; // (a, b, p)
                tris.Add(b);
                tris.Add(c);
                tris.Add(p); // (b, c, p)
                tris.Add(c);
                tris.Add(a);
                tris.Add(p); // (c, a, p)
                break;
            }
        }
    }

    private static double Cross2((double U, double V) a, (double U, double V) b, double px, double py) =>
        ((b.U - a.U) * (py - a.V)) - ((b.V - a.V) * (px - a.U));

    private static void CollectRingEdges(HashSet<(int, int)> edges, List<int> ring)
    {
        for (int i = 0; i < ring.Count; i++)
        {
            int a = ring[i], b = ring[(i + 1) % ring.Count];
            edges.Add(a < b ? (a, b) : (b, a));
        }
    }

    /// <summary>
    /// Refines a curved-face triangulation so it follows the surface instead of chording across it.
    /// Repeatedly flips the interior (non-boundary) diagonal whose replacement is most shorter in
    /// <em>3D</em> — the key over a plain 2D-Delaunay flip, which on an anisotropic patch (a thread
    /// flank that wraps the barrel) would judge a cross-barrel chord "optimal" and install it. The
    /// flip is taken only when the quad is convex in the planar substrate (<paramref name="planar"/>,
    /// the metric-rescaled UV), so the result is always a valid retiling of the same convex quad:
    /// no boundary edge is touched (watertightness preserved) and no triangle folds over.
    /// <para>
    /// Termination: a flip is taken only when its excess E(pq) = ∠r + ∠s − π &gt; 0. For any four
    /// points the two diagonals satisfy E(pq) + E(rs) ≤ 0 (a sign property of the six mutual
    /// distances — Cayley–Menger — that holds in 3D, not only in the plane), so once pq→rs is
    /// flipped the reverse flip has non-positive excess and is never taken: a diagonal is never
    /// undone. With finitely many triangulations of a fixed vertex set the monotone sweep cannot
    /// cycle; a guard counter bounds the worst case regardless.
    /// </para>
    /// </summary>
    private static void DelaunayFlipInterior(
        List<int> tris, List<(double U, double V)> planar, List<Vec3> pos, HashSet<(int, int)> boundary)
    {
        const double relEps = 1e-7; // angle excess (radians) above which a flip is worthwhile
        int guard = ((tris.Count / 3) * 60) + 128;
        while (guard-- > 0)
        {
            // Index every edge once (so we can reject a flip whose new diagonal already exists —
            // that would make r-s non-manifold) and collect the interior shared diagonals.
            var allEdges = new HashSet<(int, int)>(tris.Count);
            var edgeMap = new Dictionary<(int, int), (int Tri, int Opp)>(tris.Count);
            var shared = new List<(int P, int Q, int R, int S, int TriA, int TriB)>();
            for (int t = 0; t < tris.Count; t += 3)
            {
                for (int e = 0; e < 3; e++)
                {
                    int v0 = tris[t + e], v1 = tris[t + ((e + 1) % 3)], opp = tris[t + ((e + 2) % 3)];
                    (int, int) key = v0 < v1 ? (v0, v1) : (v1, v0);
                    allEdges.Add(key);
                    if (boundary.Contains(key))
                    {
                        continue;
                    }

                    if (!edgeMap.TryGetValue(key, out (int Tri, int Opp) first))
                    {
                        edgeMap[key] = (t, opp);
                    }
                    else
                    {
                        shared.Add((key.Item1, key.Item2, first.Opp, opp, first.Tri, t));
                    }
                }
            }

            int bestA = -1, bestB = -1, bp = 0, bq = 0, br = 0, bs = 0;
            double bestExcess = relEps;
            foreach ((int p, int q, int r, int s, int triA, int triB) in shared)
            {
                if (p == r || p == s || q == r || q == s || r == s)
                {
                    continue;
                }

                if (allEdges.Contains(r < s ? (r, s) : (s, r)))
                {
                    continue; // r-s already an edge: flipping here would make it non-manifold
                }

                if (!Convex(planar[p], planar[r], planar[q], planar[s]))
                {
                    continue;
                }

                // Surface-Delaunay (Lawson) test in 3D: the diagonal p-q is non-Delaunay when the
                // two angles opposite it (at r and s) sum to more than pi. Measuring the angles from
                // the real 3D positions makes it locally metric-exact — a cross-barrel chord has a
                // huge opposite-angle sum, so it is flipped out.
                double excess = OppositeAngle(pos[p], pos[q], pos[r]) + OppositeAngle(pos[p], pos[q], pos[s]) - System.Math.PI;
                if (excess > bestExcess)
                {
                    bestExcess = excess;
                    bestA = triA;
                    bestB = triB;
                    bp = p;
                    bq = q;
                    br = r;
                    bs = s;
                }
            }

            if (bestA < 0)
            {
                break; // no improving flip remains
            }

            tris[bestA] = br;
            tris[bestA + 1] = bq;
            tris[bestA + 2] = bs;
            tris[bestB] = br;
            tris[bestB + 1] = bs;
            tris[bestB + 2] = bp;
        }
    }

    /// <summary>The interior angle at vertex <paramref name="c"/> of triangle a-b-c, in 3D.</summary>
    private static double OppositeAngle(Vec3 a, Vec3 b, Vec3 c)
    {
        Vec3 ca = a - c, cb = b - c;
        double la = ca.Length, lb = cb.Length;
        if (la < 1e-12 || lb < 1e-12)
        {
            return 0;
        }

        return System.Math.Acos(System.Math.Clamp(ca.Dot(cb) / (la * lb), -1.0, 1.0));
    }

    /// <summary>True if quad p-r-q-s is convex (both diagonals p-q and r-s cross inside it).</summary>
    private static bool Convex((double U, double V) p, (double U, double V) r, (double U, double V) q, (double U, double V) s)
    {
        bool prq = Cross2(r, s, p.U, p.V) > 0;
        bool qrs = Cross2(r, s, q.U, q.V) > 0;
        bool rpq = Cross2(p, q, r.U, r.V) > 0;
        bool spq = Cross2(p, q, s.U, s.V) > 0;
        return (prq != qrs) && (rpq != spq);
    }

    /// <summary>Even-odd ray-cast point-in-polygon test for a ring of indices into <paramref name="uv"/>.</summary>
    private static bool InsidePolygon(List<(double U, double V)> uv, List<int> ring, double u, double v)
    {
        bool inside = false;
        int count = ring.Count;
        for (int i = 0, j = count - 1; i < count; j = i++)
        {
            (double xi, double yi) = uv[ring[i]];
            (double xj, double yj) = uv[ring[j]];
            if (((yi > v) != (yj > v)) && (u < ((xj - xi) * (v - yi) / (yj - yi)) + xi))
            {
                inside = !inside;
            }
        }

        return inside;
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
