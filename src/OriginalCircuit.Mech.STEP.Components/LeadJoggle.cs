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
}
