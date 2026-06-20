namespace OriginalCircuit.Mech.STEP.Schema;

/// <summary>
/// The EXPRESS <c>LOGICAL</c> three-valued type: <c>.T.</c>, <c>.F.</c>, or <c>.U.</c>.
/// (EXPRESS <c>BOOLEAN</c>, which is only true/false, maps to <see cref="bool"/>.)
/// </summary>
public enum StepLogical
{
    /// <summary><c>.U.</c> — unknown / indeterminate.</summary>
    Unknown = 0,

    /// <summary><c>.T.</c> — true.</summary>
    True = 1,

    /// <summary><c>.F.</c> — false.</summary>
    False = 2,
}
