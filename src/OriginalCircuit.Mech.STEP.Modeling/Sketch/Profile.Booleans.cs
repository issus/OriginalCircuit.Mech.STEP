namespace OriginalCircuit.Mech.STEP.Modeling;

public sealed partial class Profile
{
    /// <summary>The region covered by this profile or <paramref name="other"/>.</summary>
    /// <exception cref="InvalidProfileException">The result is not a single region (the profiles are disjoint).</exception>
    public Profile Union(Profile other) => Single(Boolean(this, other, ProfileBooleanOp.Union), "union");

    /// <summary>This region with <paramref name="other"/> removed (for example a notch cut into a pad).</summary>
    /// <exception cref="InvalidProfileException">The result is empty or splits into several regions.</exception>
    public Profile Subtract(Profile other) => Single(Boolean(this, other, ProfileBooleanOp.Subtract), "subtraction");

    /// <summary>The region common to this profile and <paramref name="other"/>.</summary>
    /// <exception cref="InvalidProfileException">The result is empty or several regions.</exception>
    public Profile Intersect(Profile other) => Single(Boolean(this, other, ProfileBooleanOp.Intersect), "intersection");

    /// <summary>
    /// The exact boolean of two regions, as every resulting region (none if empty, several if
    /// the result is disconnected).
    /// </summary>
    public static IReadOnlyList<Profile> Boolean(Profile a, Profile b, ProfileBooleanOp op)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        return ProfileBoolean.Apply(a, b, op);
    }

    private static Profile Single(IReadOnlyList<Profile> result, string what) => result.Count switch
    {
        1 => result[0],
        0 => throw new InvalidProfileException($"The {what} is empty."),
        _ => throw new InvalidProfileException($"The {what} has {result.Count} separate regions; use Profile.Boolean to get them all."),
    };
}
