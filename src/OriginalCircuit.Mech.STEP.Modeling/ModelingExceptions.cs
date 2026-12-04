namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>Base class for errors raised by modelling operations.</summary>
public class ModelingException : Exception
{
    /// <summary>Creates the exception.</summary>
    public ModelingException()
    {
    }

    /// <summary>Creates the exception with a message.</summary>
    public ModelingException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with a message and inner exception.</summary>
    public ModelingException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>
/// Thrown when a solid fails B-rep validation. The full <see cref="ValidationReport"/> is
/// attached so the failing checks and entities can be inspected.
/// </summary>
public sealed class ValidationException : ModelingException
{
    /// <summary>Creates the exception for a failed report.</summary>
    public ValidationException(ValidationReport report)
        : base("The solid is not a valid B-rep:" + Environment.NewLine + (report ?? throw new ArgumentNullException(nameof(report))))
    {
        Report = report;
    }

    /// <summary>The validation report describing every failed check.</summary>
    public ValidationReport Report { get; }
}
