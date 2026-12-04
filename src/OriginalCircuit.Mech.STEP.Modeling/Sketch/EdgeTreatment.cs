namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>
/// A corner or edge treatment: a round (<see cref="FilletTreatment"/>) or a bevel
/// (<see cref="ChamferTreatment"/>). Used for profile corners and for the cap edges of an
/// extrusion.
/// </summary>
public abstract record EdgeTreatment
{
    /// <summary>A round of the given radius.</summary>
    public static FilletTreatment Fillet(double radius) => new(radius);

    /// <summary>A symmetric bevel cutting back <paramref name="distance"/> along both sides.</summary>
    public static ChamferTreatment Chamfer(double distance) => new(distance, distance);

    /// <summary>
    /// An asymmetric bevel: <paramref name="distance1"/> along the first side and
    /// <paramref name="distance2"/> along the second. For a profile corner the first side is the
    /// incoming segment; for an extrusion cap edge it is the cap (across the top), the second
    /// being the side wall (down the side).
    /// </summary>
    public static ChamferTreatment Chamfer(double distance1, double distance2) => new(distance1, distance2);
}

/// <summary>A round of constant radius.</summary>
/// <param name="Radius">The radius; must be positive.</param>
public sealed record FilletTreatment(double Radius) : EdgeTreatment;

/// <summary>A bevel cutting back <see cref="Distance1"/> and <see cref="Distance2"/> along the two sides.</summary>
/// <param name="Distance1">The setback along the first side.</param>
/// <param name="Distance2">The setback along the second side.</param>
public sealed record ChamferTreatment(double Distance1, double Distance2) : EdgeTreatment;

/// <summary>Per-corner treatments of a rectangle (null leaves the corner sharp).</summary>
/// <param name="BottomLeft">The (−X, −Y) corner.</param>
/// <param name="BottomRight">The (+X, −Y) corner.</param>
/// <param name="TopRight">The (+X, +Y) corner.</param>
/// <param name="TopLeft">The (−X, +Y) corner.</param>
public sealed record CornerSpec(
    EdgeTreatment? BottomLeft = null,
    EdgeTreatment? BottomRight = null,
    EdgeTreatment? TopRight = null,
    EdgeTreatment? TopLeft = null)
{
    /// <summary>The same treatment on every corner.</summary>
    public static CornerSpec All(EdgeTreatment treatment) => new(treatment, treatment, treatment, treatment);
}

/// <summary>How an offset profile joins its segments where the offset opens a gap at a corner.</summary>
public enum OffsetJoin
{
    /// <summary>Extend the neighbouring segments until they meet (sharp corners stay sharp).</summary>
    Miter,

    /// <summary>Fill the gap with an arc about the original corner (corners become rounded).</summary>
    Round,
}

/// <summary>Selects corners of a profile for corner operations.</summary>
public sealed class CornerQuery
{
    private readonly Func<ProfileCorner, bool> _predicate;

    private CornerQuery(Func<ProfileCorner, bool> predicate) => _predicate = predicate;

    /// <summary>Every sharp corner.</summary>
    public static CornerQuery All { get; } = new(_ => true);

    /// <summary>Sharp convex corners.</summary>
    public static CornerQuery Convex { get; } = new(c => c.IsConvex);

    /// <summary>Sharp concave (re-entrant) corners.</summary>
    public static CornerQuery Concave { get; } = new(c => c.IsConcave);

    /// <summary>Corners of the outer contour with the given indices (corner <c>i</c> starts segment <c>i</c>).</summary>
    public static CornerQuery At(params int[] indices)
    {
        var set = new HashSet<int>(indices);
        return new CornerQuery(c => c.Contour == 0 && set.Contains(c.Index));
    }

    /// <summary>The corner(s) within <paramref name="tolerance"/> of a point.</summary>
    public static CornerQuery Near(Geometry.Vec2 point, double tolerance = 1e-6) =>
        new(c => c.Point.DistanceTo(point) <= tolerance);

    /// <summary>Corners matching an arbitrary predicate.</summary>
    public static CornerQuery Where(Func<ProfileCorner, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return new CornerQuery(predicate);
    }

    /// <summary>True if the corner is selected (tangent corners never are).</summary>
    public bool Matches(ProfileCorner corner) => !corner.IsTangent && _predicate(corner);
}
