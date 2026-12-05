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

    /// <summary>
    /// Revolves a profile about an axis in its workplane: a full turn by default, or by
    /// <paramref name="angle"/> (right-handed about <paramref name="axisDirection"/>; negative turns
    /// the other way) with planar end caps.
    /// </summary>
    /// <remarks>
    /// The profile must lie on one side of the axis; it may touch it, and segments lying on the
    /// axis are allowed. Line segments make planes, cylinders and cones; arcs make spheres (centre
    /// on the axis) and tori. Faces: <see cref="FaceRole.Revolved"/> per profile segment (two
    /// halves on a full turn, or a sweep over π), plus <see cref="FaceRole.StartCap"/> (the
    /// profile in place) and <see cref="FaceRole.EndCap"/> for a partial turn.
    /// </remarks>
    /// <param name="profile">The profile to revolve.</param>
    /// <param name="workplane">The plane of the profile and the axis.</param>
    /// <param name="axisPoint">A point on the axis, in workplane coordinates.</param>
    /// <param name="axisDirection">The axis direction, in workplane coordinates.</param>
    /// <param name="angle">The sweep, up to a full turn; null for a full turn.</param>
    /// <param name="name">The feature name recorded in the faces' lineage. Defaults to "revolve".</param>
    /// <param name="tolerance">The modelling tolerance.</param>
    /// <exception cref="ArgumentException">A zero axis direction or a zero or over-full sweep.</exception>
    /// <exception cref="ModelingException">The profile crosses the axis.</exception>
    /// <exception cref="UnsupportedGeometryException">An arc that would sweep a self-intersecting torus.</exception>
    public static Solid Revolve(Profile profile, Workplane workplane, Vec2 axisPoint, Vec2 axisDirection, Angle? angle = null, string? name = null, ModelingTolerance? tolerance = null)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (axisDirection.Length <= 1e-12)
        {
            throw new ArgumentException("The axis direction must be non-zero.", nameof(axisDirection));
        }

        double sweep = angle?.Radians ?? 2 * System.Math.PI;
        if (sweep < 0)
        {
            // Turning by −θ about d is turning by θ about −d.
            sweep = -sweep;
            axisDirection = -axisDirection;
        }

        if (sweep <= 1e-9 || sweep > (2 * System.Math.PI) + 1e-12 || !double.IsFinite(sweep))
        {
            throw new ArgumentException($"A revolve sweep must be in (0°, 360°] (got {angle}).", nameof(angle));
        }

        return new Revolver(profile, workplane, axisPoint, axisDirection, System.Math.Min(sweep, 2 * System.Math.PI), name, tolerance).Build();
    }
}
