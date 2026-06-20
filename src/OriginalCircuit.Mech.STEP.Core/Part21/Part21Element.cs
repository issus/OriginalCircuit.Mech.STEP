namespace OriginalCircuit.Mech.STEP.Core.Part21;

/// <summary>The kind of a top-level syntactic element in a Part 21 file.</summary>
internal enum Part21ElementKind
{
    /// <summary>The <c>ISO-10303-21;</c> start tag.</summary>
    StartTag,

    /// <summary>The <c>HEADER;</c> section opener.</summary>
    HeaderStart,

    /// <summary>The <c>DATA;</c> (optionally <c>DATA(...);</c>) section opener.</summary>
    DataStart,

    /// <summary>An <c>ENDSEC;</c> section terminator.</summary>
    SectionEnd,

    /// <summary>The <c>END-ISO-10303-21;</c> end tag.</summary>
    EndTag,

    /// <summary>A header entity instance such as <c>FILE_NAME(...);</c>.</summary>
    HeaderEntity,

    /// <summary>A data entity instance such as <c>#10=CARTESIAN_POINT(...);</c>.</summary>
    DataEntity,

    /// <summary>An unrecognised top-level construct, preserved verbatim.</summary>
    Unknown,
}

/// <summary>
/// One top-level syntactic element of a Part 21 file, in document order. Each element
/// owns the exact source span <c>[RawStart, RawEnd)</c> it occupies (its leading
/// trivia plus its text). The ordered list of elements, concatenated, reproduces the
/// file up to the final epilogue trivia — this is the serialization source of truth.
/// </summary>
internal sealed class Part21Element
{
    /// <summary>Sentinel for <see cref="RawStart"/>/<see cref="RawEnd"/> on synthetic (API-created) elements.</summary>
    public const int SyntheticSpan = -1;

    public Part21Element(Part21ElementKind kind, int rawStart, int rawEnd)
    {
        Kind = kind;
        RawStart = rawStart;
        RawEnd = rawEnd;
    }

    public Part21ElementKind Kind { get; }

    /// <summary>Start index of this element's full span (including leading trivia).</summary>
    public int RawStart { get; }

    /// <summary>End index (exclusive) of this element's span (the position after its <c>;</c>).</summary>
    public int RawEnd { get; }

    /// <summary>The parsed data entity, when <see cref="Kind"/> is <see cref="Part21ElementKind.DataEntity"/>.</summary>
    public StepEntity? DataEntity { get; init; }

    /// <summary>
    /// For an entity added through the API (no source span), the separator text written before
    /// the entity (typically a newline). When set, the writer emits this plus the entity's
    /// freshly serialized text instead of slicing the source.
    /// </summary>
    public string? SyntheticSeparator { get; init; }

    /// <summary>The parsed header entity, when <see cref="Kind"/> is <see cref="Part21ElementKind.HeaderEntity"/>.</summary>
    public StepHeaderEntity? HeaderEntity { get; init; }
}
