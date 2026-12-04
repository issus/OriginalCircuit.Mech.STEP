using OriginalCircuit.Mech.STEP.Geometry;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>
/// Constructive features: each turns a profile into an exact, validated solid. Faces carry
/// lineage (feature name, role, profile segment) so later steps can select them.
/// </summary>
public static class Feature
{
    /// <summary>
    /// Extrudes a profile from <paramref name="workplane"/> along its normal by
    /// <paramref name="distance"/> (negative extrudes the other way), with optional draft, parting
    /// line and rounds or bevels on the cap edges.
    /// </summary>
    /// <remarks>
    /// Faces: <see cref="FaceRole.StartCap"/> (on the workplane), <see cref="FaceRole.EndCap"/>,
    /// and per profile segment a <see cref="FaceRole.Side"/> face (two if a parting line splits the
    /// wall), plus <see cref="FaceRole.Fillet"/> / <see cref="FaceRole.Chamfer"/> faces at treated
    /// caps. A line segment makes planes and cylinders; an arc makes cylinders, cones and tori.
    /// </remarks>
    /// <exception cref="ArgumentException">A zero distance or a draft of 45° or more.</exception>
    /// <exception cref="ModelingException">Draft or treatments collapse the profile, or treatments overlap.</exception>
    /// <exception cref="UnsupportedGeometryException">A configuration that cannot be built exactly.</exception>
    public static Solid Extrude(Profile profile, Workplane workplane, double distance, ExtrudeOptions? options = null, ModelingTolerance? tolerance = null)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ExtrudeOptions o = options ?? ExtrudeOptions.Default;
        if (distance == 0 || !double.IsFinite(distance))
        {
            throw new ArgumentException("The extrusion distance must be non-zero and finite.", nameof(distance));
        }

        if (System.Math.Abs(o.Draft.Degrees) >= 45)
        {
            throw new ArgumentException($"A draft angle must be under 45° (got {o.Draft}).", nameof(options));
        }

        if (distance < 0)
        {
            // Extrude the other way: flip the plane and mirror the profile so it lands in the
            // same place; the neutral offset is measured along the flipped normal.
            workplane = workplane.Flipped();
            profile = profile.Mirrored(Vec2.Zero, Vec2.UnitX);
            distance = -distance;
            o = o with { NeutralOffset = -o.NeutralOffset };
        }

        return new Extruder(profile, workplane, distance, o, tolerance).Build();
    }
}
