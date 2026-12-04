namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>The role a face plays in the feature that created it.</summary>
public enum FaceRole
{
    /// <summary>The cap at the start of an extrusion (on the sketch plane).</summary>
    StartCap,

    /// <summary>The cap at the far end of an extrusion.</summary>
    EndCap,

    /// <summary>A side face swept from a profile segment.</summary>
    Side,

    /// <summary>A wall of a pocket or cut.</summary>
    Wall,

    /// <summary>The floor of a pocket.</summary>
    Floor,

    /// <summary>A face swept by revolving a profile segment.</summary>
    Revolved,

    /// <summary>A face swept along a path.</summary>
    Swept,

    /// <summary>A constant-radius blend along an edge.</summary>
    Fillet,

    /// <summary>A chamfer face along an edge.</summary>
    Chamfer,

    /// <summary>A vertex blend where several fillets meet.</summary>
    Blend,

    /// <summary>A face created by a cutting tool.</summary>
    CutFace,

    /// <summary>A region split off a face by an imprint.</summary>
    Imprint,
}

/// <summary>
/// Records how a face or edge was made: the feature that created it, its role in that feature,
/// and (for faces swept from a profile) which profile segment produced it. Selection works on
/// lineage rather than orientation, because draft tilts every "vertical" face.
/// </summary>
/// <param name="Feature">The name of the creating feature (e.g. "housing").</param>
/// <param name="Role">The face's role within that feature.</param>
/// <param name="Segment">The name of the profile segment that produced the face, if any.</param>
/// <param name="Index">An index distinguishing faces with the same feature and role (e.g. the profile segment number).</param>
public sealed record Lineage(string Feature, FaceRole Role, string? Segment = null, int Index = 0);
