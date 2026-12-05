using System.Globalization;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>Where a dimension's value came from.</summary>
public enum Provenance
{
    /// <summary>Read off the package drawing.</summary>
    Datasheet,

    /// <summary>Computed from other dimensions.</summary>
    Derived,

    /// <summary>Not on the drawing: a typical or proportional value chosen by the template.</summary>
    Assumed,
}

/// <summary>Which value of each toleranced dimension a build uses.</summary>
public enum BuildVariant
{
    /// <summary>The nominal values.</summary>
    Nominal,

    /// <summary>The maximum values where a maximum is given (the largest body the drawing allows), else the nominal.</summary>
    MaxMaterial,
}

/// <summary>
/// A package dimension in millimetres (or degrees, for angles): its nominal value, the drawing's
/// limits if it gives them, and where it came from. A plain number converts to a datasheet
/// value, so templates read naturally: <c>new Soic { D = 4.90, E = Dim.Range(5.80, 6.20) }</c>.
/// </summary>
/// <param name="Nominal">The nominal value.</param>
/// <param name="Min">The drawing's minimum, if given.</param>
/// <param name="Max">The drawing's maximum, if given.</param>
/// <param name="Source">Where the value came from.</param>
/// <param name="Note">Why an assumed or derived value was chosen.</param>
public readonly record struct Dim(double Nominal, double? Min = null, double? Max = null, Provenance Source = Provenance.Datasheet, string? Note = null)
{
    /// <summary>A datasheet value with no tolerance.</summary>
    public static implicit operator Dim(double nominal) => new(nominal);

    /// <summary>A datasheet value with no tolerance (the named form of the implicit conversion).</summary>
    public static Dim FromDouble(double nominal) => new(nominal);

    /// <summary>A datasheet range; the nominal is its middle unless given.</summary>
    public static Dim Range(double min, double max, double? nominal = null) => new(nominal ?? ((min + max) / 2), min, max);

    /// <summary>A value the drawing does not give, with the reason it was chosen.</summary>
    public static Dim Assumed(double value, string note) => new(value, Source: Provenance.Assumed, Note: note);

    /// <summary>A value computed from other dimensions.</summary>
    public static Dim Derived(double value, string note) => new(value, Source: Provenance.Derived, Note: note);

    /// <summary>The value a build of <paramref name="variant"/> uses.</summary>
    public double At(BuildVariant variant) => variant == BuildVariant.MaxMaterial && Max is double max ? max : Nominal;

    /// <inheritdoc/>
    public override string ToString()
    {
        string s = Nominal.ToString("0.####", CultureInfo.InvariantCulture);
        if (Min is not null || Max is not null)
        {
            s += $" ({(Min is double a ? a.ToString("0.####", CultureInfo.InvariantCulture) : "?")}–{(Max is double b ? b.ToString("0.####", CultureInfo.InvariantCulture) : "?")})";
        }

        return Source == Provenance.Datasheet ? s : $"{s} [{Source.ToString().ToLowerInvariant()}{(Note is null ? "" : ": " + Note)}]";
    }
}
