namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>
/// The tolerances a model is built and checked with. One tolerance applies to a whole model and
/// is written to STEP as the representation context's distance uncertainty, so every coincidence,
/// tangency and on-surface decision uses the same value — operations never invent their own
/// epsilons.
/// </summary>
/// <param name="Linear">Points closer than this (mm) are the same point.</param>
/// <param name="Angular">Directions closer than this (radians) are parallel.</param>
public sealed record ModelingTolerance(double Linear = 1e-6, double Angular = 1e-9)
{
    /// <summary>The default tolerance: 1e-6 mm linear, 1e-9 rad angular.</summary>
    public static ModelingTolerance Default { get; } = new();
}
