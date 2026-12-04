using OriginalCircuit.Mech.STEP.Geometry;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>Options for <see cref="Feature.Extrude"/>.</summary>
/// <param name="Draft">
/// The draft angle of the side walls. Positive narrows the section away from the neutral plane
/// (a moulded body's taper); negative widens it. Must be under 45°.
/// </param>
/// <param name="NeutralOffset">
/// The height, along the extrusion, of the neutral plane: where the section is exactly the
/// profile. 0 (the default) keeps the base exact, the extrusion distance keeps the top exact,
/// and a value in between is a parting line with draft both ways.
/// </param>
/// <param name="StartEdges">A round or bevel on every edge of the start cap (the base).</param>
/// <param name="EndEdges">A round or bevel on every edge of the end cap (the top).</param>
/// <param name="Name">The feature name recorded in the faces' lineage. Defaults to "extrude".</param>
public sealed record ExtrudeOptions(
    Angle Draft = default,
    double NeutralOffset = 0,
    EdgeTreatment? StartEdges = null,
    EdgeTreatment? EndEdges = null,
    string? Name = null)
{
    /// <summary>The default options: straight walls, exact base, sharp edges.</summary>
    public static ExtrudeOptions Default { get; } = new();
}
