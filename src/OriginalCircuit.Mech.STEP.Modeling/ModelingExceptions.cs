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
    /// <param name="report">The failed validation report.</param>
    /// <param name="subject">Optional name of the solid (e.g. a part body) for the message.</param>
    public ValidationException(ValidationReport report, string? subject = null)
        : base((subject is null ? "The solid" : $"'{subject}'") + " is not a valid B-rep:" + Environment.NewLine +
               (report ?? throw new ArgumentNullException(nameof(report))))
    {
        Report = report;
    }

    /// <summary>The validation report describing every failed check.</summary>
    public ValidationReport Report { get; }
}
