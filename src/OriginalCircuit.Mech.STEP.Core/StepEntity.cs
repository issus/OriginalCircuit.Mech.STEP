using System.Globalization;

namespace OriginalCircuit.Mech.STEP.Core;

/// <summary>
/// One simple record of an entity instance: a type keyword and its parameter list.
/// A normal ("simple") instance has exactly one record; a complex instance
/// (<c>#id=(A(..)B(..))</c>) has several.
/// </summary>
public sealed class StepSimpleRecord
{
    /// <summary>Creates a record from a keyword and its parameters.</summary>
    public StepSimpleRecord(string keyword, IReadOnlyList<StepValue> parameters)
    {
        Keyword = keyword ?? throw new ArgumentNullException(nameof(keyword));
        Parameters = parameters ?? throw new ArgumentNullException(nameof(parameters));
    }

    /// <summary>The entity type name, e.g. <c>CARTESIAN_POINT</c>.</summary>
    public string Keyword { get; }

    /// <summary>The parameters of this record, in declaration order.</summary>
    public IReadOnlyList<StepValue> Parameters { get; }

    /// <inheritdoc/>
    public override string ToString() => Keyword + "(" + string.Join(",", Parameters) + ")";
}

/// <summary>
/// A single entity instance from the <c>DATA</c> section: a numeric id and one or
/// more typed records.
/// </summary>
/// <remarks>
/// The instance keeps a reference to the exact source text it was parsed from
/// (<see cref="RawText"/>). The parsed <see cref="Records"/> are a structured view;
/// the raw text is what the writer emits, which is what guarantees byte-faithful
/// round-tripping — including for entity types this library does not yet understand.
/// </remarks>
public sealed class StepEntity
{
    private readonly string _source;
    private readonly int _rawStart;
    private readonly int _rawEnd;

    internal StepEntity(
        long id,
        bool isComplex,
        IReadOnlyList<StepSimpleRecord> records,
        string source,
        int rawStart,
        int rawEnd)
    {
        Id = id;
        IsComplex = isComplex;
        Records = records ?? throw new ArgumentNullException(nameof(records));
        _source = source;
        _rawStart = rawStart;
        _rawEnd = rawEnd;
    }

    /// <summary>The instance id (the digits after <c>#</c>). Preserved exactly on write.</summary>
    public long Id { get; }

    /// <summary>
    /// True when this is a complex instance with multiple typed records
    /// (<c>#id=(A(..)B(..))</c>); false for a normal single-record instance.
    /// </summary>
    public bool IsComplex { get; }

    /// <summary>The record(s) making up this instance. One for a simple instance.</summary>
    public IReadOnlyList<StepSimpleRecord> Records { get; }

    /// <summary>
    /// The type keyword of a simple instance. For a complex instance this returns the
    /// keyword of the first record; inspect <see cref="Records"/> for the rest.
    /// </summary>
    public string Keyword => Records.Count > 0 ? Records[0].Keyword : string.Empty;

    /// <summary>
    /// The parameters of a simple instance. For a complex instance this returns the
    /// parameters of the first record; inspect <see cref="Records"/> for the rest.
    /// </summary>
    public IReadOnlyList<StepValue> Parameters =>
        Records.Count > 0 ? Records[0].Parameters : Array.Empty<StepValue>();

    /// <summary>
    /// The exact source text of this instance, from <c>#id</c> through the terminating
    /// <c>;</c> (leading whitespace/comments are not included). This is what the writer
    /// emits for an unmodified instance.
    /// </summary>
    public string RawText => _source.Substring(_rawStart, _rawEnd - _rawStart);

    /// <summary>Start index of this instance's raw text within the source.</summary>
    internal int RawStart => _rawStart;

    /// <summary>End index (exclusive) of this instance's raw text within the source.</summary>
    internal int RawEnd => _rawEnd;

    /// <inheritdoc/>
    public override string ToString() =>
        "#" + Id.ToString(CultureInfo.InvariantCulture) + "=" +
        (IsComplex ? "(" + string.Concat((IEnumerable<StepSimpleRecord>)Records) + ")" : Records.Count > 0 ? Records[0].ToString() : string.Empty);
}

/// <summary>
/// A header-section entity instance (<c>FILE_DESCRIPTION</c>, <c>FILE_NAME</c>,
/// <c>FILE_SCHEMA</c>, …). Like a <see cref="StepEntity"/> but unnamed (no id).
/// </summary>
public sealed class StepHeaderEntity
{
    private readonly string _source;
    private readonly int _rawStart;
    private readonly int _rawEnd;

    internal StepHeaderEntity(
        string keyword,
        IReadOnlyList<StepValue> parameters,
        string source,
        int rawStart,
        int rawEnd)
    {
        Keyword = keyword ?? throw new ArgumentNullException(nameof(keyword));
        Parameters = parameters ?? throw new ArgumentNullException(nameof(parameters));
        _source = source;
        _rawStart = rawStart;
        _rawEnd = rawEnd;
    }

    /// <summary>The header entity keyword, e.g. <c>FILE_SCHEMA</c>.</summary>
    public string Keyword { get; }

    /// <summary>The parameters of the header entity, in order.</summary>
    public IReadOnlyList<StepValue> Parameters { get; }

    /// <summary>The exact source text of this header entity, through its terminating <c>;</c>.</summary>
    public string RawText => _source.Substring(_rawStart, _rawEnd - _rawStart);

    /// <inheritdoc/>
    public override string ToString() => Keyword + "(" + string.Join(",", Parameters) + ")";
}
