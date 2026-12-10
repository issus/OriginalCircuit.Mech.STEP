using System.Globalization;
using System.Text;
using OriginalCircuit.Mech.STEP.Geometry;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>What a dimension in a build report counts in.</summary>
public enum DimensionUnit
{
    /// <summary>A length in millimetres: nearly every dimension.</summary>
    Millimetre,

    /// <summary>An angle in degrees (a mould draft, a stripe's width round a sleeve).</summary>
    Degree,

    /// <summary>A plain number of things (turns of wire), with no unit.</summary>
    Count,
}

/// <summary>A dimension a build used: its name, the value as given or assumed, and the number used.</summary>
/// <param name="Name">The dimension's name (JEDEC/IPC symbol or a description).</param>
/// <param name="Value">The dimension with its provenance.</param>
/// <param name="Used">The value the build used (for the build's variant).</param>
/// <param name="Unit">What <paramref name="Used"/> counts in.</param>
public sealed record UsedDimension(string Name, Dim Value, double Used, DimensionUnit Unit = DimensionUnit.Millimetre)
{
    /// <summary>The unit's symbol: "mm", "°", or empty for a count.</summary>
    public string UnitSymbol => Unit switch { DimensionUnit.Degree => "°", DimensionUnit.Count => "", _ => "mm" };
}

/// <summary>One axis of the envelope check.</summary>
/// <param name="Axis">"X", "Y" or "Z".</param>
/// <param name="StatedMin">The envelope's lower face.</param>
/// <param name="StatedMax">The envelope's upper face.</param>
/// <param name="ActualMin">The part's lower extent.</param>
/// <param name="ActualMax">The part's upper extent.</param>
public sealed record EnvelopeAxis(string Axis, double StatedMin, double StatedMax, double ActualMin, double ActualMax);

/// <summary>What a build used, assumed and skipped.</summary>
public sealed class BuildReport
{
    private readonly List<UsedDimension> _dimensions = [];
    private readonly List<string> _degradations = [];
    private readonly List<string> _warnings = [];
    private readonly List<EnvelopeAxis> _envelope = [];

    /// <summary>Every dimension the build resolved, in the order it used them.</summary>
    public IReadOnlyList<UsedDimension> Dimensions => _dimensions;

    /// <summary>The dimensions that did not come from the drawing (assumed or derived).</summary>
    public IReadOnlyList<UsedDimension> Assumptions => [.. _dimensions.Where(d => d.Value.Source != Provenance.Datasheet)];

    /// <summary>Cosmetic features that fell back to a simpler form or were skipped, with the reason.</summary>
    public IReadOnlyList<string> Degradations => _degradations;

    /// <summary>Warnings (for example, the part falling short of its envelope).</summary>
    public IReadOnlyList<string> Warnings => _warnings;

    /// <summary>The envelope check, per axis.</summary>
    public IReadOnlyList<EnvelopeAxis> Envelope => _envelope;

    internal void Add(UsedDimension d)
    {
        int i = _dimensions.FindIndex(x => x.Name == d.Name);
        if (i < 0)
        {
            _dimensions.Add(d);
        }
        else
        {
            _dimensions[i] = d;
        }
    }

    internal void Degrade(string message) => _degradations.Add(message);

    internal void Warn(string message) => _warnings.Add(message);

    internal void CheckEnvelope(Envelope envelope, Box3 actual, string part)
    {
        Box3 s = envelope.Bounds;
        (string, double, double, double, double)[] axes =
        [
            ("X", s.Min.X, s.Max.X, actual.Min.X, actual.Max.X),
            ("Y", s.Min.Y, s.Max.Y, actual.Min.Y, actual.Max.Y),
            ("Z", s.Min.Z, s.Max.Z, actual.Min.Z, actual.Max.Z),
        ];
        const double tolerance = 1e-6;
        foreach ((string axis, double smin, double smax, double amin, double amax) in axes)
        {
            _envelope.Add(new EnvelopeAxis(axis, smin, smax, amin, amax));
            if (amin < smin - tolerance || amax > smax + tolerance)
            {
                throw new EnvelopeViolationException(string.Create(CultureInfo.InvariantCulture,
                    $"{part}: the part spans {amin:0.####} to {amax:0.####} in {axis}, outside the envelope {smin:0.####} to {smax:0.####}."));
            }

            if (amin > smin + Components.Envelope.ShortfallTolerance || amax < smax - Components.Envelope.ShortfallTolerance)
            {
                Warn(string.Create(CultureInfo.InvariantCulture,
                    $"The part spans {amin:0.####} to {amax:0.####} in {axis}, short of the envelope {smin:0.####} to {smax:0.####}."));
            }
        }
    }

    /// <summary>The report as text: dimensions (assumed ones marked), degradations, warnings and the envelope check.</summary>
    public string ToText()
    {
        var sb = new StringBuilder();
        sb.AppendLine("Dimensions:");
        foreach (UsedDimension d in _dimensions)
        {
            string source = d.Value.Source == Provenance.Datasheet ? "" : $"  [{d.Value.Source.ToString().ToLowerInvariant()}] {d.Value.Note}";
            // Lengths, nearly all of them, go unmarked; angles carry their degree sign.
            string unit = d.Unit == DimensionUnit.Degree ? d.UnitSymbol : "";
            sb.AppendLine(string.Create(CultureInfo.InvariantCulture, $"  {d.Name} = {d.Used:0.####}{unit}{source}").TrimEnd());
        }

        foreach ((string title, List<string> items) in (ReadOnlySpan<(string, List<string>)>)[("Degradations", _degradations), ("Warnings", _warnings)])
        {
            if (items.Count > 0)
            {
                sb.AppendLine(CultureInfo.InvariantCulture, $"{title}:");
                foreach (string item in items)
                {
                    sb.AppendLine(CultureInfo.InvariantCulture, $"  {item}");
                }
            }
        }

        sb.AppendLine("Envelope:");
        foreach (EnvelopeAxis a in _envelope)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"  {a.Axis}: stated {a.StatedMin:0.####} to {a.StatedMax:0.####}, actual {a.ActualMin:0.####} to {a.ActualMax:0.####}");
        }

        return sb.ToString();
    }

    /// <inheritdoc/>
    public override string ToString() => ToText();
}
