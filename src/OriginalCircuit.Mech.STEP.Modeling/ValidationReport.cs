using System.Text;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>The individual checks run by B-rep validation.</summary>
public enum ValidationCheck
{
    /// <summary>The solid has no faces.</summary>
    NoFaces,

    /// <summary>A face does not have exactly one outer loop, listed first.</summary>
    LoopStructure,

    /// <summary>A loop's coedges do not connect end to start, or the loop is too short.</summary>
    LoopClosed,

    /// <summary>A face uses the same edge twice (a seam), which the kernel does not allow.</summary>
    SeamEdgePresent,

    /// <summary>An edge is not used by exactly two coedges (the shell is open or non-manifold).</summary>
    EdgeUseCount,

    /// <summary>The two uses of an edge traverse it in the same direction (inconsistent orientation).</summary>
    CoedgeSenseOpposite,

    /// <summary>An edge's vertices do not lie at its curve's end parameters.</summary>
    VertexOnCurve,

    /// <summary>An edge does not lie on the surface of a face that uses it.</summary>
    CurveOnSurface,

    /// <summary>A loop vertex does not lie on its face's surface.</summary>
    VertexOnSurface,

    /// <summary>A loop runs the wrong way round its face (outer must be counter-clockwise about the outward normal).</summary>
    LoopOrientation,

    /// <summary>The faces do not form a single connected shell.</summary>
    Connectivity,

    /// <summary>V − E + F − R is not 2 − 2g for a whole number genus g ≥ 0.</summary>
    EulerCharacteristic,

    /// <summary>The enclosed volume is not positive (the shell faces inward).</summary>
    PositiveVolume,

    /// <summary>Degenerate geometry: zero-length or closed edge, zero radius, etc.</summary>
    DegenerateGeometry,
}

/// <summary>One failed validation check.</summary>
/// <param name="Check">Which check failed.</param>
/// <param name="Message">A description naming the offending entities and values.</param>
/// <param name="Subjects">The faces, edges or vertices involved.</param>
public sealed record ValidationIssue(ValidationCheck Check, string Message, IReadOnlyList<object> Subjects);

/// <summary>The outcome of validating a solid.</summary>
public sealed class ValidationReport
{
    internal ValidationReport(IReadOnlyList<ValidationIssue> issues, int? genus, double? volume)
    {
        Issues = issues;
        Genus = genus;
        Volume = volume;
    }

    /// <summary>Every failed check (empty for a valid solid).</summary>
    public IReadOnlyList<ValidationIssue> Issues { get; }

    /// <summary>True if every check passed.</summary>
    public bool IsValid => Issues.Count == 0;

    /// <summary>The number of through-holes, when the topology was sound enough to compute it.</summary>
    public int? Genus { get; }

    /// <summary>The enclosed volume, when the topology was sound enough to compute it.</summary>
    public double? Volume { get; }

    /// <summary>True if any issue is of the given kind.</summary>
    public bool Has(ValidationCheck check) => Issues.Any(i => i.Check == check);

    /// <inheritdoc/>
    public override string ToString()
    {
        if (IsValid)
        {
            return "Valid";
        }

        var sb = new StringBuilder();
        foreach (ValidationIssue issue in Issues)
        {
            sb.Append("  [").Append(issue.Check).Append("] ").AppendLine(issue.Message);
        }

        return sb.ToString().TrimEnd();
    }
}
