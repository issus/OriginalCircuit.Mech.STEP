using OriginalCircuit.Mech.STEP.Geometry;

namespace OriginalCircuit.Mech.STEP.Tessellation;

/// <summary>
/// A linear RGBA colour, components in [0, 1]. This is part of the public tessellation
/// contract consumed by the external glTF library.
/// </summary>
public readonly struct Rgba(double r, double g, double b, double a = 1.0) : IEquatable<Rgba>
{
    /// <summary>Red, 0–1.</summary>
    public double R { get; } = r;

    /// <summary>Green, 0–1.</summary>
    public double G { get; } = g;

    /// <summary>Blue, 0–1.</summary>
    public double B { get; } = b;

    /// <summary>Alpha, 0–1.</summary>
    public double A { get; } = a;

    /// <summary>Opaque white.</summary>
    public static Rgba White => new(1, 1, 1);

    /// <inheritdoc/>
    public bool Equals(Rgba other) => R == other.R && G == other.G && B == other.B && A == other.A;

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is Rgba c && Equals(c);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(R, G, B, A);

    /// <inheritdoc/>
    public override string ToString() => $"rgba({R:0.###}, {G:0.###}, {B:0.###}, {A:0.###})";
}

/// <summary>A surface material. Currently a colour; extensible for metalness/roughness later.</summary>
public sealed class Material(Rgba color, string? name = null)
{
    /// <summary>The base colour.</summary>
    public Rgba Color { get; } = color;

    /// <summary>An optional material name (often the STEP colour/style name).</summary>
    public string? Name { get; } = name;
}

/// <summary>
/// A contiguous run of triangles in a <see cref="TriangleMesh"/> sharing one material (a
/// submesh). Maps back to the originating face for traceability.
/// </summary>
public sealed class MeshPart(int indexOffset, int indexCount, Material? material, long sourceFaceId)
{
    /// <summary>Offset into <see cref="TriangleMesh.Indices"/> where this part begins.</summary>
    public int IndexOffset { get; } = indexOffset;

    /// <summary>Number of indices in this part (a multiple of 3).</summary>
    public int IndexCount { get; } = indexCount;

    /// <summary>The material for this part, or null if none was resolved.</summary>
    public Material? Material { get; } = material;

    /// <summary>The id of the STEP face this part was tessellated from.</summary>
    public long SourceFaceId { get; } = sourceFaceId;
}

/// <summary>
/// A triangle mesh: parallel position/normal arrays, a triangle index buffer, and material
/// parts. This is the public contract the external glTF library consumes — keep it stable.
/// </summary>
public sealed class TriangleMesh(
    IReadOnlyList<Vec3> positions,
    IReadOnlyList<Vec3> normals,
    IReadOnlyList<int> indices,
    IReadOnlyList<MeshPart> parts)
{
    /// <summary>Vertex positions (model space).</summary>
    public IReadOnlyList<Vec3> Positions { get; } = positions;

    /// <summary>Per-vertex normals, parallel to <see cref="Positions"/>.</summary>
    public IReadOnlyList<Vec3> Normals { get; } = normals;

    /// <summary>Triangle indices (three per triangle) into the vertex arrays.</summary>
    public IReadOnlyList<int> Indices { get; } = indices;

    /// <summary>Material parts partitioning <see cref="Indices"/>.</summary>
    public IReadOnlyList<MeshPart> Parts { get; } = parts;

    /// <summary>The number of triangles.</summary>
    public int TriangleCount => Indices.Count / 3;
}

/// <summary>
/// A node in the tessellated scene hierarchy: a transform, an optional mesh, and children.
/// Together with <see cref="TriangleMesh"/> and <see cref="Material"/> this is the
/// mesh/material/node output the external glTF library builds on.
/// </summary>
public sealed class SceneNode(string? name, Matrix4 transform, TriangleMesh? mesh, IReadOnlyList<SceneNode> children)
{
    /// <summary>An optional node name (often the product name).</summary>
    public string? Name { get; } = name;

    /// <summary>The node's local transform relative to its parent.</summary>
    public Matrix4 Transform { get; } = transform;

    /// <summary>The mesh attached to this node, if any.</summary>
    public TriangleMesh? Mesh { get; } = mesh;

    /// <summary>Child nodes.</summary>
    public IReadOnlyList<SceneNode> Children { get; } = children;
}
