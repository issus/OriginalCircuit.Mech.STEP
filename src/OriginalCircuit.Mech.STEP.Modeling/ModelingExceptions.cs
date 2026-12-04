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

/// <summary>Thrown when a 2D profile is malformed or an operation on it is impossible (for example an offset that collapses an arc).</summary>
public sealed class InvalidProfileException : ModelingException
{
    /// <summary>Creates the exception with a message.</summary>
    public InvalidProfileException(string message)
        : base(message)
    {
    }
}

/// <summary>
/// Thrown when a feature is asked to build a geometric configuration the kernel does not support
/// exactly. The kernel never approximates: it refuses, naming what it could not build.
/// </summary>
public sealed class UnsupportedGeometryException : ModelingException
{
    /// <summary>Creates the exception with a message.</summary>
    public UnsupportedGeometryException(string message)
        : base(message)
    {
    }
}
