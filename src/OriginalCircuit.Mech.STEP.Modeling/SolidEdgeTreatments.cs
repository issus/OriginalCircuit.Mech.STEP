namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>Fillets and chamfers on the edges of an existing solid.</summary>
public sealed partial class Solid
{
    /// <summary>
    /// Rounds the selected edges with a constant-radius fillet: a cylinder along a straight edge
    /// between two planes, or between a plane or cylinder and a cylinder it runs along; a torus
    /// along a circular edge between a plane and a coaxial cylinder or cone (or two such surfaces).
    /// Convex edges lose material, concave edges gain it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// At each end of a filleted edge exactly three edges must meet. Where the other two are left
    /// sharp the fillet runs out on the third face; where one of them is filleted too the two
    /// fillets meet in a mitre (a circle where the edges continue smoothly into each other, as
    /// around a rounded corner, or a planar ellipse at a symmetric sharp corner such as the top of
    /// a drafted box); where all three are filleted a sphere patch closes the corner. At the parting
    /// line of a body drafted both ways, where four edges meet, the corner edges above and below it
    /// meet in the parting plane, and four fillets close in a four-sided sphere patch.
    /// </para>
    /// <para>
    /// With <paramref name="followTangents"/> (the default) the selection grows along every edge
    /// that continues a selected one smoothly (its tangent carrying on through the shared vertex)
    /// with the same convexity, so selecting one straight edge of a rounded outline rounds the
    /// whole perimeter, as CAD systems do. A fillet cannot stop part way round such a chain.
    /// </para>
    /// <para>
    /// The fillet faces take role <see cref="FaceRole.Fillet"/>, sphere corners
    /// <see cref="FaceRole.Blend"/>, with feature name <paramref name="name"/>; each takes the
    /// colour of the faces it joins if they agree, else the body's.
    /// </para>
    /// </remarks>
    /// <param name="edges">The edges to round.</param>
    /// <param name="radius">The fillet radius.</param>
    /// <param name="name">The feature name recorded in the new faces' lineage (default "fillet").</param>
    /// <param name="followTangents">Whether to extend the selection along tangent-continuous edges of the same convexity.</param>
    /// <exception cref="ArgumentOutOfRangeException">The radius is not positive.</exception>
    /// <exception cref="UnsupportedGeometryException">An edge, corner or face configuration outside the supported set, or a radius too large for the edges it touches.</exception>
    /// <exception cref="ModelingException">A smooth edge was selected, or the result failed validation.</exception>
    public Solid Fillet(EdgeQuery edges, double radius, string? name = null, bool followTangents = true)
    {
        ArgumentNullException.ThrowIfNull(edges);
        if (!(radius > Tolerance.Linear) || !double.IsFinite(radius))
        {
            throw new ArgumentOutOfRangeException(nameof(radius), radius, "A fillet radius must be positive.");
        }

        return EdgeBlender.Fillet(this, Chains(edges.Select(this), followTangents), radius, name ?? "fillet");
    }

    /// <summary>Bevels the selected edges with an equal-distance chamfer (see <see cref="Chamfer(EdgeQuery, double, double, FaceQuery?, string?, bool)"/>).</summary>
    /// <param name="edges">The edges to bevel.</param>
    /// <param name="distance">How far the chamfer reaches along each face, measured from the edge.</param>
    /// <param name="name">The feature name recorded in the new faces' lineage (default "chamfer").</param>
    /// <param name="followTangents">Whether to extend the selection along tangent-continuous edges of the same convexity.</param>
    public Solid Chamfer(EdgeQuery edges, double distance, string? name = null, bool followTangents = true) =>
        Chamfer(edges, distance, distance, null, name, followTangents);

    /// <summary>
    /// Bevels the selected edges: a plane along a straight edge between planes or cylinders it runs
    /// along (the setback on a cylinder measured as arc length); along a
    /// circular edge between coaxial surfaces of revolution, a cone (or a plane or cylinder). Corners
    /// are resolved as for <see cref="Fillet"/>, except that where three chamfered edges between
    /// planes meet, the three chamfer planes close the corner in a point.
    /// </summary>
    /// <param name="edges">The edges to bevel.</param>
    /// <param name="d1">How far the chamfer reaches along the first face, measured from the edge.</param>
    /// <param name="d2">How far it reaches along the other face.</param>
    /// <param name="d1Face">Faces along which <paramref name="d1"/> is measured; by default, each edge's first face in the solid's face order.</param>
    /// <param name="name">The feature name recorded in the new faces' lineage (default "chamfer").</param>
    /// <param name="followTangents">Whether to extend the selection along tangent-continuous edges of the same convexity (see <see cref="Fillet"/>).</param>
    /// <exception cref="ArgumentOutOfRangeException">A distance is not positive.</exception>
    /// <exception cref="UnsupportedGeometryException">An edge, corner or face configuration outside the supported set, or distances too large for the edges.</exception>
    /// <exception cref="ModelingException">A smooth edge was selected, or the result failed validation.</exception>
    public Solid Chamfer(EdgeQuery edges, double d1, double d2, FaceQuery? d1Face = null, string? name = null, bool followTangents = true)
    {
        ArgumentNullException.ThrowIfNull(edges);
        foreach ((double d, string param) in (ReadOnlySpan<(double, string)>)[(d1, nameof(d1)), (d2, nameof(d2))])
        {
            if (!(d > Tolerance.Linear) || !double.IsFinite(d))
            {
                throw new ArgumentOutOfRangeException(param, d, "A chamfer distance must be positive.");
            }
        }

        return EdgeBlender.Chamfer(this, Chains(edges.Select(this), followTangents), d1, d2, d1Face?.Select(this), name ?? "chamfer");
    }

    private IReadOnlyList<Edge> Chains(IReadOnlyList<Edge> edges, bool follow) => follow ? EdgeBlender.TangentChains(this, edges) : edges;

    /// <summary>
    /// A cosmetic edge round that degrades softly: the fillet if it can be built, else a chamfer of
    /// the same size, else the solid unchanged. Each fallback taken is added to
    /// <paramref name="report"/> with the reason.
    /// </summary>
    /// <param name="edges">The edges to treat.</param>
    /// <param name="size">The fillet radius, and the chamfer distance if the fillet fails.</param>
    /// <param name="report">Receives a line for each fallback taken (may be null).</param>
    /// <param name="name">The feature name, used in the lineage and the report (default "fillet").</param>
    /// <param name="followTangents">Whether to extend the selection along tangent-continuous edges of the same convexity.</param>
    public Solid FilletOrChamfer(EdgeQuery edges, double size, ICollection<string>? report = null, string? name = null, bool followTangents = true)
    {
        string n = name ?? "fillet";
        return Cosmetic.Apply(this, n, report, s => s.Fillet(edges, size, n, followTangents), s => s.Chamfer(edges, size, n, followTangents));
    }
}

/// <summary>
/// Soft-fail chains for cosmetic features: details such as edge rounds that make a model look
/// right but do not change how it fits. A part should still build when one of them is beyond the
/// kernel, so each is tried with fallbacks and every fallback taken is reported.
/// </summary>
public static class Cosmetic
{
    /// <summary>
    /// Applies the first of <paramref name="attempts"/> that succeeds. An attempt fails by throwing
    /// a <see cref="ModelingException"/> (unsupported geometry, an invalid result or a selection
    /// that does not match); its reason is reported and the next is tried. When every attempt
    /// fails the input is returned unchanged and the skip is reported.
    /// </summary>
    /// <param name="input">The solid to modify.</param>
    /// <param name="name">The feature's name, used in the report.</param>
    /// <param name="report">Receives a line for each failed attempt and for a skip (may be null).</param>
    /// <param name="attempts">The operations to try, best first.</param>
    public static Solid Apply(Solid input, string name, ICollection<string>? report, params Func<Solid, Solid>[] attempts)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(attempts);
        for (int i = 0; i < attempts.Length; i++)
        {
            try
            {
                return attempts[i](input);
            }
            catch (ModelingException e)
            {
                string next = i + 1 < attempts.Length ? $"falling back to alternative {i + 2}" : "skipped";
                report?.Add($"{name}: alternative {i + 1} failed ({e.Message}); {next}.");
            }
        }

        if (attempts.Length == 0)
        {
            report?.Add($"{name}: nothing to apply; skipped.");
        }

        return input;
    }
}
