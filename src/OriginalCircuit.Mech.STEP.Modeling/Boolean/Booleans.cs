using OriginalCircuit.Mech.STEP.Modeling.Boolean;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>What colour the faces a subtraction's tool leaves behind take.</summary>
public enum ToolFaces
{
    /// <summary>The target body's colour (a pocket's walls are the housing's material).</summary>
    InheritTarget,

    /// <summary>The tool's own colour (a paint-filled marker).</summary>
    KeepTool,
}

/// <summary>
/// Boolean operations that may produce any number of separate pieces. The instance methods on
/// <see cref="Solid"/> (<see cref="Solid.Union"/>, <see cref="Solid.Subtract"/>,
/// <see cref="Solid.Intersect"/>) require exactly one.
/// </summary>
/// <remarks>
/// <para>
/// Faces are planes, cylinders, cones, spheres and tori, but in this version intersections are
/// computed between planar faces only: curved faces may take part as long as no face of the other
/// body crosses them (they are classified whole). A configuration outside that throws
/// <see cref="UnsupportedGeometryException"/> naming the faces.
/// </para>
/// <para>
/// Coincident faces, shared edges and touching vertices are handled as ordinary cases: flush
/// faces fuse, faces of the same plane, appearance and lineage merge, and pieces that touch along
/// an edge or at a vertex come out as separate valid solids.
/// </para>
/// <para>
/// Face colours: a union or intersection keeps each face's source colour; a subtraction gives the
/// tool's faces the target's colour unless <see cref="ToolFaces.KeepTool"/> is asked for. Faces
/// keep their lineage; faces a subtraction's tool leaves behind take role
/// <see cref="FaceRole.CutFace"/>.
/// </para>
/// </remarks>
public static class Booleans
{
    /// <summary>The union of two solids, as separate pieces (two if they do not touch).</summary>
    /// <exception cref="UnsupportedGeometryException">A face pair the kernel cannot intersect, or a result with an internal void.</exception>
    public static IReadOnlyList<Solid> Union(Solid a, Solid b) => Run(a, b, BooleanKind.Union, ToolFaces.InheritTarget);

    /// <summary>A minus B, as separate pieces (none if B covers A).</summary>
    /// <exception cref="UnsupportedGeometryException">A face pair the kernel cannot intersect, or a result with an internal void.</exception>
    public static IReadOnlyList<Solid> Subtract(Solid a, Solid b, ToolFaces toolFaces = ToolFaces.InheritTarget) =>
        Run(a, b, BooleanKind.Subtract, toolFaces);

    /// <summary>The common part of two solids, as separate pieces (none if they do not overlap).</summary>
    /// <exception cref="UnsupportedGeometryException">A face pair the kernel cannot intersect.</exception>
    public static IReadOnlyList<Solid> Intersect(Solid a, Solid b) => Run(a, b, BooleanKind.Intersect, ToolFaces.InheritTarget);

    private static List<Solid> Run(Solid a, Solid b, BooleanKind kind, ToolFaces toolFaces)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        return BooleanOperation.Run(a, b, kind, toolFaces);
    }

    /// <summary>Exactly one piece, or a clear error.</summary>
    internal static Solid Single(IReadOnlyList<Solid> pieces, string operation) => pieces.Count switch
    {
        1 => pieces[0],
        0 => throw new ModelingException($"{operation} left nothing: the result is empty."),
        _ => throw new ModelingException(
            $"{operation} produced {pieces.Count} separate pieces; use {nameof(Booleans)}.{operation} to get them all."),
    };
}
