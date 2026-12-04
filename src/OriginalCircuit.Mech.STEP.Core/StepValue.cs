using System.Globalization;

namespace OriginalCircuit.Mech.STEP.Core;

/// <summary>
/// Base type for a parsed Part 21 parameter value. The value tree is a structured
/// <em>view</em> over the entity table; it is used by higher layers (typed schema,
/// geometry) but is never the source of truth for serialization in the Core layer.
/// </summary>
public abstract class StepValue
{
    /// <summary>Creates a reference value <c>#id</c>.</summary>
    public static StepReference Ref(long id) => new(id);

    /// <summary>Creates a string value, escaping embedded quotes per Part 21.</summary>
    public static StepString Text(string value) =>
        new((value ?? string.Empty).Replace("'", "''", StringComparison.Ordinal));

    /// <summary>Creates an integer value.</summary>
    public static StepInteger Int(long value) =>
        new(value, value.ToString(CultureInfo.InvariantCulture));

    /// <summary>Creates a real value, formatted with a decimal point as Part 21 requires.</summary>
    public static StepReal Real(double value) => new(value, FormatReal(value));

    /// <summary>Creates an enumeration value (the symbol without dots), e.g. <c>Enum("T")</c>.</summary>
    public static StepEnumeration Enum(string name) => new(name);

    /// <summary>Creates an aggregate value <c>(...)</c>.</summary>
    public static StepList List(params StepValue[] items) => new(items);

    /// <summary>Creates an aggregate value <c>(...)</c> from a sequence.</summary>
    public static StepList List(IEnumerable<StepValue> items) => new([.. items]);

    /// <summary>The unset/omitted optional value <c>$</c>.</summary>
    public static StepUnset Unset => StepUnset.Instance;

    /// <summary>Formats a double as a Part 21 real literal (always containing a decimal point).</summary>
    /// <remarks>
    /// ISO 10303-21 requires a real literal to contain a decimal point before any exponent
    /// (<c>REAL = [sign] digit {digit} "." {digit} [ "E" [sign] digit {digit} ]</c>), so the
    /// round-trip form <c>1E-06</c> is written as <c>1.E-06</c>. Non-finite values have no
    /// Part 21 representation and are rejected.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="value"/> is NaN or infinite.</exception>
    internal static string FormatReal(double value)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Part 21 reals must be finite.");
        }

        string s = value.ToString("R", CultureInfo.InvariantCulture);
        if (s.IndexOf('.') >= 0)
        {
            return s;
        }

        int exponent = s.IndexOfAny(['E', 'e']);
        return exponent < 0 ? s + "." : s.Insert(exponent, ".");
    }
}

/// <summary>A reference to another entity instance, e.g. <c>#123</c>.</summary>
public sealed class StepReference : StepValue
{
    /// <summary>Creates a reference to the instance with the given numeric id.</summary>
    public StepReference(long id) => Id = id;

    /// <summary>The numeric id of the referenced instance (the digits after <c>#</c>).</summary>
    public long Id { get; }

    /// <inheritdoc/>
    public override string ToString() => "#" + Id.ToString(CultureInfo.InvariantCulture);
}

/// <summary>
/// A string literal. <see cref="Raw"/> preserves the exact characters between the
/// delimiting quotes (including <c>''</c> escapes and any <c>\X\</c> control
/// directives) so the value round-trips losslessly; <see cref="Value"/> applies the
/// minimal Part 21 unescaping of doubled quotes.
/// </summary>
public sealed class StepString : StepValue
{
    /// <summary>Creates a string value from the raw characters between the quotes.</summary>
    public StepString(string raw) => Raw = raw ?? throw new ArgumentNullException(nameof(raw));

    /// <summary>The exact characters between the quotes, with no unescaping applied.</summary>
    public string Raw { get; }

    /// <summary>
    /// The string with Part 21 quote-doubling (<c>''</c>) collapsed to a single quote.
    /// Higher-level control directives (e.g. <c>\X2\</c> Unicode) are left untouched
    /// for now and may be decoded by a later layer.
    /// </summary>
    public string Value => Raw.Contains("''", StringComparison.Ordinal) ? Raw.Replace("''", "'") : Raw;

    /// <inheritdoc/>
    public override string ToString() => "'" + Raw + "'";
}

/// <summary>An integer literal, e.g. <c>-42</c>.</summary>
public sealed class StepInteger : StepValue
{
    /// <summary>Creates an integer value, preserving its original text form.</summary>
    public StepInteger(long value, string raw)
    {
        Value = value;
        Raw = raw ?? throw new ArgumentNullException(nameof(raw));
    }

    /// <summary>The integer value.</summary>
    public long Value { get; }

    /// <summary>The original text of the literal (preserves any leading <c>+</c>).</summary>
    public string Raw { get; }

    /// <inheritdoc/>
    public override string ToString() => Raw;
}

/// <summary>
/// A real literal, e.g. <c>1.</c> or <c>0.5E-3</c>. The original text is preserved
/// in <see cref="Raw"/> so that re-serialization can reproduce the exact formatting
/// (<c>1.</c> versus <c>1.0</c>, exponent casing, and so on).
/// </summary>
public sealed class StepReal : StepValue
{
    /// <summary>Creates a real value, preserving its original text form.</summary>
    public StepReal(double value, string raw)
    {
        Value = value;
        Raw = raw ?? throw new ArgumentNullException(nameof(raw));
    }

    /// <summary>The real value parsed with the invariant culture.</summary>
    public double Value { get; }

    /// <summary>The original text of the literal.</summary>
    public string Raw { get; }

    /// <inheritdoc/>
    public override string ToString() => Raw;
}

/// <summary>
/// An enumeration, boolean or logical value, e.g. <c>.T.</c> or <c>.MILLI.</c>.
/// </summary>
public sealed class StepEnumeration : StepValue
{
    /// <summary>Creates an enumeration value from its symbol (without the dots).</summary>
    public StepEnumeration(string name) => Name = name ?? throw new ArgumentNullException(nameof(name));

    /// <summary>The enumeration symbol, without the surrounding dots.</summary>
    public string Name { get; }

    /// <inheritdoc/>
    public override string ToString() => "." + Name + ".";
}

/// <summary>A binary literal delimited by double quotes, e.g. <c>"0A1F"</c>.</summary>
public sealed class StepBinary : StepValue
{
    /// <summary>Creates a binary value from the raw characters between the quotes.</summary>
    public StepBinary(string raw) => Raw = raw ?? throw new ArgumentNullException(nameof(raw));

    /// <summary>The exact characters between the double quotes.</summary>
    public string Raw { get; }

    /// <inheritdoc/>
    public override string ToString() => "\"" + Raw + "\"";
}

/// <summary>An aggregate (list/set/bag/array) of values, written <c>(a, b, c)</c>.</summary>
public sealed class StepList : StepValue
{
    /// <summary>Creates a list from the given items.</summary>
    public StepList(IReadOnlyList<StepValue> items) =>
        Items = items ?? throw new ArgumentNullException(nameof(items));

    /// <summary>The list items, in order.</summary>
    public IReadOnlyList<StepValue> Items { get; }

    /// <inheritdoc/>
    public override string ToString() => "(" + string.Join(",", Items) + ")";
}

/// <summary>
/// A typed parameter: a keyword applied to a parenthesised parameter list, e.g.
/// <c>POSITIVE_LENGTH_MEASURE(0.1)</c>. Used for defined types and SELECT values.
/// </summary>
public sealed class StepTypedValue : StepValue
{
    /// <summary>Creates a typed value from its keyword and parameters.</summary>
    public StepTypedValue(string keyword, IReadOnlyList<StepValue> parameters)
    {
        Keyword = keyword ?? throw new ArgumentNullException(nameof(keyword));
        Parameters = parameters ?? throw new ArgumentNullException(nameof(parameters));
    }

    /// <summary>The type keyword.</summary>
    public string Keyword { get; }

    /// <summary>The wrapped parameters (usually exactly one).</summary>
    public IReadOnlyList<StepValue> Parameters { get; }

    /// <inheritdoc/>
    public override string ToString() => Keyword + "(" + string.Join(",", Parameters) + ")";
}

/// <summary>
/// The unset/omitted optional value, written <c>$</c>. A singleton; use
/// <see cref="Instance"/>.
/// </summary>
public sealed class StepUnset : StepValue
{
    private StepUnset()
    {
    }

    /// <summary>The shared instance.</summary>
    public static StepUnset Instance { get; } = new();

    /// <inheritdoc/>
    public override string ToString() => "$";
}

/// <summary>
/// The redeclared/derived value placeholder, written <c>*</c> (a value inherited from
/// a supertype). A singleton; use <see cref="Instance"/>.
/// </summary>
public sealed class StepRedeclared : StepValue
{
    private StepRedeclared()
    {
    }

    /// <summary>The shared instance.</summary>
    public static StepRedeclared Instance { get; } = new();

    /// <inheritdoc/>
    public override string ToString() => "*";
}
