namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>
/// A formed lead's joggle: two equal bends of radius <see cref="Radius"/> turning by
/// <see cref="Angle"/> out and back, joined by a straight <see cref="Run"/>, taking the lead
/// <see cref="Shift"/> across as it drops <see cref="Drop"/>.
/// </summary>
internal readonly record struct LeadJoggle(double Shift, double Radius, double Angle, double Run, double Drop)
{
    /// <summary>
    /// The joggle across <paramref name="shift"/> (negative: inwards), leaning
    /// <paramref name="degrees"/> from vertical, or less where two bends alone already go that
    /// far (1 − cos α = |shift| / 2R).
    /// </summary>
    public static LeadJoggle Across(double shift, double radius, double degrees)
    {
        double s = Math.Abs(shift), alpha = Math.Min(degrees * Math.PI / 180, Math.Acos(1 - Math.Min(1, s / (2 * radius))));
        double run = s > 0 ? (s - (2 * radius * (1 - Math.Cos(alpha)))) / Math.Sin(alpha) : 0;
        return new LeadJoggle(shift, radius, alpha, Math.Max(0, run), s > 0 ? (2 * radius * Math.Sin(alpha)) + (Math.Max(0, run) * Math.Cos(alpha)) : 0);
    }

    /// <summary>
    /// The joggle across <paramref name="shift"/> that drops exactly <paramref name="drop"/>, or null
    /// when even the steepest lean drops more. The drop falls as the lean grows, so the lean is
    /// found by bisection between nearly vertical and nearly level.
    /// </summary>
    public static LeadJoggle? Within(double shift, double radius, double drop)
    {
        const double steep = 89.99;
        if (Across(shift, radius, steep).Drop > drop + 1e-9)
        {
            return null;
        }

        double lo = 1e-3, hi = steep;
        for (int i = 0; i < 100; i++)
        {
            double mid = (lo + hi) / 2;
            if (Across(shift, radius, mid).Drop > drop)
            {
                lo = mid;
            }
            else
            {
                hi = mid;
            }
        }

        return Across(shift, radius, (lo + hi) / 2);
    }
}
