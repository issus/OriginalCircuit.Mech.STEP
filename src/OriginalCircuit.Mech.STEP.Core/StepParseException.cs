namespace OriginalCircuit.Mech.STEP.Core;

/// <summary>
/// Thrown when a STEP Part 21 file is malformed in a way that prevents even the
/// lossless syntactic model from being built (for example, the file does not begin
/// with <c>ISO-10303-21;</c>). Per-entity value-parsing problems do not raise this:
/// such instances are still preserved verbatim for round-tripping.
/// </summary>
public sealed class StepParseException : Exception
{
    /// <summary>Creates the exception with a message.</summary>
    public StepParseException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with a message and the character offset where it occurred.</summary>
    public StepParseException(string message, int offset)
        : base(message)
    {
        Offset = offset;
    }

    /// <summary>Creates the exception with a message and inner exception.</summary>
    public StepParseException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>The character offset into the source where the problem was detected, if known.</summary>
    public int Offset { get; }
}
