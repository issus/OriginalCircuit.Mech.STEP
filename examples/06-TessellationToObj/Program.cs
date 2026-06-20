// Tessellation and the public mesh contract
// =========================================
// Tessellation turns B-rep solids into triangle meshes. The output types — TriangleMesh,
// MeshPart, Material, Rgba, SceneNode — are the *public contract* the external glTF library
// (OriginalCircuit.Mech.GLTF) consumes. This example walks that contract and exports it to a
// Wavefront OBJ + MTL file (a format every 3D tool reads) using nothing but the public API.
//
//   OriginalCircuit.Mech.STEP.Tessellation — Tessellator, TriangleMesh, MeshPart, Material, SceneNode
//   OriginalCircuit.Mech.STEP.Geometry     — Vec3, Matrix4
//   OriginalCircuit.Mech.STEP.Topology     — TessellationOptions

using System.Globalization;
using System.Text;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Schema;
using OriginalCircuit.Mech.STEP.Tessellation;
using OriginalCircuit.Mech.STEP.Topology;
using Path = System.IO.Path;

string modelPath = args.Length > 0 ? args[0] : Path.Combine(SampleModelsDir(), "bga-micron-96ball.step");
string outDir = Path.Combine(Directory.GetCurrentDirectory(), "output");
Directory.CreateDirectory(outDir);

Console.WriteLine($"Tessellating: {modelPath}\n");
StepModel model = StepModel.Load(modelPath);

// ---------------------------------------------------------------------------
// 1. Tessellate the whole model into a scene hierarchy
// ---------------------------------------------------------------------------
// TessellationOptions controls how finely curves/surfaces are sampled (chord tolerance, in mm).
var options = new TessellationOptions { ChordTolerance = 0.02 };
var tessellator = new Tessellator(model, options);
SceneNode scene = tessellator.TessellateScene();

Console.WriteLine("== Tessellation report ==");
Console.WriteLine($"  faces triangulated      : {tessellator.TriangulatedFaceCount}");
Console.WriteLine($"  faces unsupported       : {tessellator.UnsupportedFaceCount}  (e.g. B-spline surfaces)");

// ---------------------------------------------------------------------------
// 2. Walk the mesh contract
// ---------------------------------------------------------------------------
// Flatten the node tree to (mesh, worldTransform) pairs. A mesh has parallel Positions/Normals,
// a triangle index buffer, and Parts — each Part is a run of triangles sharing one Material and
// remembering the STEP face it came from.
var meshes = Flatten(scene, Matrix4.Identity).ToList();

int totalTris = 0, totalVerts = 0, totalParts = 0;
foreach ((TriangleMesh mesh, Matrix4 _) in meshes)
{
    totalTris += mesh.TriangleCount;
    totalVerts += mesh.Positions.Count;
    totalParts += mesh.Parts.Count;
}

Console.WriteLine($"  scene nodes with a mesh : {meshes.Count}");
Console.WriteLine($"  vertices / triangles    : {totalVerts:N0} / {totalTris:N0}");
Console.WriteLine($"  material parts          : {totalParts:N0}");

if (meshes.Count > 0)
{
    TriangleMesh m = meshes[0].Mesh;
    Console.WriteLine("\n  First mesh, first part:");
    MeshPart p = m.Parts[0];
    Console.WriteLine($"    material colour : {p.Material?.Color}");
    Console.WriteLine($"    from STEP face  : #{p.SourceFaceId}");
    Console.WriteLine($"    triangles       : {p.IndexCount / 3}");
    Console.WriteLine($"    vertex[0]       : pos {m.Positions[0]}  normal {m.Normals[0]}");
}

// ---------------------------------------------------------------------------
// 3. Export to Wavefront OBJ + MTL using only the public contract
// ---------------------------------------------------------------------------
string baseName = Path.GetFileNameWithoutExtension(modelPath);
string objPath = Path.Combine(outDir, baseName + ".obj");
string mtlPath = Path.Combine(outDir, baseName + ".mtl");

// Collect distinct materials (by colour) so each gets one named MTL entry.
var materialNames = new Dictionary<(double, double, double, double), string>();
string MaterialName(Material? mat)
{
    Rgba c = mat?.Color ?? new Rgba(0.75, 0.75, 0.78);
    var key = (c.R, c.G, c.B, c.A);
    if (!materialNames.TryGetValue(key, out string? name))
    {
        name = $"mat_{materialNames.Count}";
        materialNames[key] = name;
    }

    return name;
}

var obj = new StringBuilder();
obj.Append("# Exported by OriginalCircuit.Mech.STEP example 06\n");
obj.Append(CultureInfo.InvariantCulture, $"mtllib {Path.GetFileName(mtlPath)}\n");

int vertexBase = 0;
foreach ((TriangleMesh mesh, Matrix4 world) in meshes)
{
    // Emit world-space positions and normals for this mesh.
    foreach (Vec3 pos in mesh.Positions)
    {
        Vec3 w = world.TransformPoint(pos);
        obj.AppendFormat(CultureInfo.InvariantCulture, "v {0:0.#####} {1:0.#####} {2:0.#####}\n", w.X, w.Y, w.Z);
    }

    foreach (Vec3 n in mesh.Normals)
    {
        Vec3 wn = world.TransformDirection(n).Normalized();
        obj.AppendFormat(CultureInfo.InvariantCulture, "vn {0:0.####} {1:0.####} {2:0.####}\n", wn.X, wn.Y, wn.Z);
    }

    // Emit triangles grouped by material part (OBJ indices are 1-based and global).
    foreach (MeshPart part in mesh.Parts)
    {
        obj.Append(CultureInfo.InvariantCulture, $"usemtl {MaterialName(part.Material)}\n");
        int end = part.IndexOffset + part.IndexCount;
        for (int i = part.IndexOffset; i + 2 < end; i += 3)
        {
            int a = vertexBase + mesh.Indices[i] + 1;
            int b = vertexBase + mesh.Indices[i + 1] + 1;
            int c = vertexBase + mesh.Indices[i + 2] + 1;
            obj.AppendFormat(CultureInfo.InvariantCulture, "f {0}//{0} {1}//{1} {2}//{2}\n", a, b, c);
        }
    }

    vertexBase += mesh.Positions.Count;
}

var mtl = new StringBuilder();
mtl.Append("# Materials for ").Append(baseName).Append('\n');
foreach (((double r, double g, double b, double a), string name) in materialNames)
{
    mtl.Append(CultureInfo.InvariantCulture, $"newmtl {name}\n");
    mtl.Append(CultureInfo.InvariantCulture, $"Kd {r:0.####} {g:0.####} {b:0.####}\n");
    if (a < 1.0)
    {
        mtl.Append(CultureInfo.InvariantCulture, $"d {a:0.####}\n"); // dissolve = opacity
    }

    mtl.Append('\n');
}

File.WriteAllText(objPath, obj.ToString());
File.WriteAllText(mtlPath, mtl.ToString());

Console.WriteLine($"\nWrote {objPath}");
Console.WriteLine($"Wrote {mtlPath}  ({materialNames.Count} distinct materials)");
Console.WriteLine("Open the .obj in any 3D viewer (Blender, Windows 3D Viewer, MeshLab, ...).");

// Depth-first flatten of the scene into (mesh, worldTransform) pairs.
static IEnumerable<(TriangleMesh Mesh, Matrix4 World)> Flatten(SceneNode node, Matrix4 parent)
{
    Matrix4 world = parent * node.Transform;
    if (node.Mesh is { } mesh)
    {
        yield return (mesh, world);
    }

    foreach (SceneNode child in node.Children)
    {
        foreach ((TriangleMesh, Matrix4) t in Flatten(child, world))
        {
            yield return t;
        }
    }
}

static string SampleModelsDir()
{
    for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
    {
        string candidate = Path.Combine(dir.FullName, "SampleModels");
        if (Directory.Exists(candidate) && Directory.GetFiles(candidate, "*.step").Length > 0)
        {
            return candidate;
        }
    }

    throw new DirectoryNotFoundException(
        "Could not find the examples/SampleModels folder. Pass a .step file path as the first argument.");
}
