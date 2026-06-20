namespace OriginalCircuit.Mech.STEP.Topology;

/// <summary>
/// Controls how finely curves and surfaces are sampled. Tessellation is deterministic given
/// these options, so meshes are reproducible for snapshot testing.
/// </summary>
public sealed class TessellationOptions
{
    /// <summary>
    /// Maximum allowed chord deviation between the true curve/surface and the mesh, in model
    /// units (mm for these parts). Smaller is finer. Default 0.02 mm: adaptive, so sub-mm pins
    /// and large barrels both round out smoothly on mm-scale electronics components.
    /// </summary>
    public double ChordTolerance { get; init; } = 0.02;

    /// <summary>Minimum number of segments used for a full circle/curved span.</summary>
    public int MinCurveSegments { get; init; } = 8;

    /// <summary>Upper bound on segments for any single curved span (runaway guard).</summary>
    public int MaxCurveSegments { get; init; } = 360;

    /// <summary>The default options.</summary>
    public static TessellationOptions Default { get; } = new();

    /// <summary>
    /// The number of segments to span an angular sweep of <paramref name="absSweep"/> radians on
    /// a circle/arc of the given <paramref name="radius"/>, honouring the chord tolerance.
    /// </summary>
    public int SegmentsForArc(double radius, double absSweep)
    {
        double maxStep = MaxAngularStep(radius);
        int n = (int)System.Math.Ceiling(absSweep / maxStep);
        n = System.Math.Max(n, (int)System.Math.Ceiling(absSweep / (2 * System.Math.PI) * MinCurveSegments));
        return System.Math.Clamp(n, 1, MaxCurveSegments);
    }

    private double MaxAngularStep(double radius)
    {
        if (radius <= 1e-9)
        {
            return System.Math.PI;
        }

        double ratio = 1.0 - (ChordTolerance / radius);
        return ratio <= -1.0 ? System.Math.PI : 2.0 * System.Math.Acos(System.Math.Clamp(ratio, -1.0, 1.0));
    }
}
