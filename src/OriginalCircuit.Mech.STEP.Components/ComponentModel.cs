using OriginalCircuit.Mech.STEP.Build;
using OriginalCircuit.Mech.STEP.Core;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>How much of a package a template builds.</summary>
public enum DetailLevel
{
    /// <summary>Everything: drafts, rounds, pin-1 marks and markings.</summary>
    Full,

    /// <summary>The fit-relevant shapes only: cosmetic rounds, dimples and markings are skipped.</summary>
    Simplified,
}

/// <summary>Options for building a component from a template.</summary>
/// <param name="Variant">Nominal or maximum-material dimensions.</param>
/// <param name="Detail">How much cosmetic detail to build.</param>
/// <param name="Palette">The colours (default <see cref="Palette.Default"/>).</param>
public sealed record ComponentBuildOptions(
    BuildVariant Variant = BuildVariant.Nominal,
    DetailLevel Detail = DetailLevel.Full,
    Palette? Palette = null)
{
    /// <summary>Nominal dimensions, full detail, default colours.</summary>
    public static ComponentBuildOptions Default { get; } = new();
}

/// <summary>
/// The axis-aligned box a component must fill, in the component frame (origin at the body
/// centre, Z = 0 on the seating plane): the drawing's overall extents. The built part may not
/// reach outside it, and falling short of a face by more than <see cref="ShortfallTolerance"/>
/// is reported as a warning (a missing feature).
/// </summary>
/// <param name="Bounds">The stated extents.</param>
public sealed record Envelope(Box3 Bounds)
{
    /// <summary>How far short of a face the part may fall before a warning (mm).</summary>
    public const double ShortfallTolerance = 0.01;

    /// <summary>An envelope centred on the origin in X and Y, from the seating plane up.</summary>
    public static Envelope Centred(double length, double width, double height) =>
        new(new Box3(new Vec3(-length / 2, -width / 2, 0), new Vec3(length / 2, width / 2, height)));

    /// <summary>The extent along X.</summary>
    public double Length => Bounds.Size.X;

    /// <summary>The extent along Y.</summary>
    public double Width => Bounds.Size.Y;

    /// <summary>The height above the seating plane.</summary>
    public double Height => Bounds.Max.Z;
}

/// <summary>
/// A terminal of a component: where it touches the seating plane, so a footprint generator can
/// check pad coverage against the same dimensions the body was built from.
/// </summary>
/// <param name="Name">The pin number or ball name ("1", "A1").</param>
/// <param name="Function">What the pin is, where the package fixes it ("K", "A", "+", "tab").</param>
/// <param name="Body">The name of the part body that is this terminal.</param>
/// <param name="SeatingContact">The outlines (counter-clockwise, curved edges sampled) of the terminal's faces on Z = 0.</param>
/// <param name="Position">The centroid of the contact area on Z = 0 (the body's bounds centre if it has none).</param>
public sealed record Terminal(string Name, string? Function, string Body, IReadOnlyList<IReadOnlyList<Vec2>> SeatingContact, Vec3 Position)
{
    /// <summary>The contact area on the seating plane.</summary>
    public double ContactArea => SeatingContact.Sum(SignedArea);

    /// <summary>The bounding rectangle of the contact (empty contact: the position, twice).</summary>
    public (Vec2 Min, Vec2 Max) ContactBounds
    {
        get
        {
            IEnumerable<Vec2> all = SeatingContact.SelectMany(p => p);
            return !all.Any()
                ? (new Vec2(Position.X, Position.Y), new Vec2(Position.X, Position.Y))
                : (new Vec2(all.Min(p => p.X), all.Min(p => p.Y)), new Vec2(all.Max(p => p.X), all.Max(p => p.Y)));
        }
    }

    internal static double SignedArea(IReadOnlyList<Vec2> p)
    {
        double a = 0;
        for (int i = 0; i < p.Count; i++)
        {
            Vec2 u = p[i], v = p[(i + 1) % p.Count];
            a += (u.X * v.Y) - (v.X * u.Y);
        }

        return a / 2;
    }
}

/// <summary>A built component: the part, its envelope and terminals, and the build report.</summary>
/// <param name="Part">The multi-body part (export with <see cref="ToStep"/> or <see cref="StepExporter"/>).</param>
/// <param name="Family">The template family ("SOIC", "QFN", …).</param>
/// <param name="Envelope">The stated envelope.</param>
/// <param name="ActualBounds">The part's computed bounds.</param>
/// <param name="Terminals">The terminals, in pin order.</param>
/// <param name="Report">Every value used, what was assumed, and what was skipped.</param>
public sealed record ComponentModel(Part Part, string Family, Envelope Envelope, Box3 ActualBounds, IReadOnlyList<Terminal> Terminals, BuildReport Report)
{
    /// <summary>The part as an AP214 STEP file.</summary>
    public StepFile ToStep(StepExportOptions? options = null) => StepExporter.Export(Part, options);

    /// <summary>The named body.</summary>
    /// <exception cref="KeyNotFoundException">No body has that name.</exception>
    public Solid Body(string name) =>
        Part.Bodies.FirstOrDefault(b => b.Name == name)?.Solid ?? throw new KeyNotFoundException($"{Part.Name} has no body named '{name}'.");

    /// <summary>The terminal with the given pin name.</summary>
    /// <exception cref="KeyNotFoundException">No terminal has that name.</exception>
    public Terminal Pin(string name) =>
        Terminals.FirstOrDefault(t => t.Name == name) ?? throw new KeyNotFoundException($"{Part.Name} has no terminal '{name}'.");
}

/// <summary>The part reaches outside its stated envelope.</summary>
public sealed class EnvelopeViolationException : ModelingException
{
    /// <summary>Creates the exception.</summary>
    public EnvelopeViolationException()
    {
    }

    /// <summary>Creates the exception with a message.</summary>
    public EnvelopeViolationException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception with a message and an inner exception.</summary>
    public EnvelopeViolationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
