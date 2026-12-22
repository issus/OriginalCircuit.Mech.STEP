using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>
/// What a template (or a custom build) works with: the options, the palette, dimension
/// resolution that records every value in the report, and soft-failing cosmetic features.
/// </summary>
public sealed class BuildContext
{
    internal BuildContext(ComponentBuildOptions options)
    {
        Options = options;
    }

    /// <summary>The build options.</summary>
    public ComponentBuildOptions Options { get; }

    /// <summary>The colours.</summary>
    public Palette Palette => Options.Palette ?? Palette.Default;

    /// <summary>The report being built.</summary>
    public BuildReport Report { get; } = new();

    /// <summary>Whether cosmetic detail is built.</summary>
    public bool FullDetail => Options.Detail == DetailLevel.Full;

    /// <summary>
    /// The value of <paramref name="value"/> for the build's variant, recorded under
    /// <paramref name="name"/> in <paramref name="unit"/> (millimetres unless said otherwise).
    /// </summary>
    public double Use(string name, Dim value, DimensionUnit unit = DimensionUnit.Millimetre)
    {
        double v = value.At(Options.Variant);
        if (!double.IsFinite(v))
        {
            throw new ArgumentOutOfRangeException(name, v, $"{name} must be a finite number.");
        }

        Report.Add(new UsedDimension(name, value, v, unit));
        return v;
    }

    /// <summary>The given value if there is one, else <paramref name="assumed"/> recorded as an assumption with <paramref name="note"/>.</summary>
    public double Use(string name, Dim? given, double assumed, string note, DimensionUnit unit = DimensionUnit.Millimetre) =>
        Use(name, given ?? Dim.Assumed(assumed, note), unit);

    /// <summary>A value computed from others, recorded as derived.</summary>
    public double Derive(string name, double value, string note, DimensionUnit unit = DimensionUnit.Millimetre) => Use(name, Dim.Derived(value, note), unit);

    /// <summary>A positive value: as <see cref="Use(string, Dim)"/>, rejecting zero or negative values.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is not positive.</exception>
    public double Positive(string name, Dim value, DimensionUnit unit = DimensionUnit.Millimetre)
    {
        double v = Use(name, value, unit);
        return v > 0 ? v : throw new ArgumentOutOfRangeException(name, v, $"{name} must be positive.");
    }

    /// <summary>Records a warning in the report.</summary>
    public void Warn(string message) => Report.Warn(message);

    /// <summary>
    /// Applies a cosmetic feature that must not stop the build: <paramref name="operation"/>, else
    /// each fallback in turn, else nothing. Each fallback taken is recorded in the report's
    /// degradations. At <see cref="DetailLevel.Simplified"/> the input is returned unchanged.
    /// </summary>
    public Solid Cosmetic(string name, Solid input, Func<Solid, Solid> operation, params Func<Solid, Solid>[] fallbacks)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(operation);
        if (!FullDetail)
        {
            return input;
        }

        Func<Solid, Solid>[] attempts = [operation, .. fallbacks];
        for (int i = 0; i < attempts.Length; i++)
        {
            try
            {
                Solid result = attempts[i](input);
                ValidationReport report = result.Validate();
                if (!report.IsValid)
                {
                    throw new ValidationException(report);
                }

                return result;
            }
            catch (ModelingException e)
            {
                Report.Degrade(i + 1 < attempts.Length
                    ? $"{name}: {e.Message} Fell back to the simpler form."
                    : $"{name}: {e.Message} Left out.");
            }
        }

        return input;
    }

    /// <summary>The terminal for a body of <paramref name="part"/>: its faces on Z = 0 give the seating contact.</summary>
    internal static Terminal TerminalOf(Part part, TerminalSpec spec)
    {
        Solid solid = part.Bodies.FirstOrDefault(b => b.Name == spec.Body)?.Solid
            ?? throw new ArgumentException($"{part.Name} has no body '{spec.Body}' for terminal {spec.Name}.", nameof(spec));
        var contacts = new List<IReadOnlyList<Vec2>>();
        if (spec.Contact is { Count: >= 3 } given)
        {
            List<Vec2> outline = [.. given];
            if (Terminal.SignedArea(outline) < 0)
            {
                outline.Reverse();
            }

            contacts.Add(outline);
            return new Terminal(spec.Name, spec.Function, spec.Body, contacts, Centroid(contacts) ?? new Vec3(solid.Bounds.Center.X, solid.Bounds.Center.Y, 0));
        }

        // Downward planar faces; those on Z = 0 touch the seating plane. A terminal that stands
        // off it by design (an exposed pad under a leaded body) takes its lowest such faces.
        List<Face> down = [.. solid.Faces.Where(f => f.Surface is PlaneGeom p && (f.SameSense ? p.Frame.Z : -p.Frame.Z).Z < -1 + 1e-9)];
        double level = spec.Seated || down.Count == 0 ? 0 : down.Min(f => ((PlaneGeom)f.Surface).Frame.Origin.Z);
        foreach (Face f in down)
        {
            if (Math.Abs(((PlaneGeom)f.Surface).Frame.Origin.Z - level) > 1e-9)
            {
                continue;
            }

            foreach (Loop loop in f.Loops.Where(l => l.IsOuter))
            {
                var outline = new List<Vec2>();
                foreach (Coedge c in loop.Coedges)
                {
                    int samples = c.Edge.Curve is LineGeom ? 1 : 16;
                    for (int k = 0; k < samples; k++)
                    {
                        double t = (double)k / samples;
                        Vec3 q = c.Edge.PointAtFraction(c.SameSense ? t : 1 - t);
                        outline.Add(new Vec2(q.X, q.Y));
                    }
                }

                if (Terminal.SignedArea(outline) < 0)
                {
                    outline.Reverse();
                }

                contacts.Add(outline);
            }
        }

        Vec3 centre = solid.Bounds.Center;
        return new Terminal(spec.Name, spec.Function, spec.Body, contacts, Centroid(contacts) ?? new Vec3(centre.X, centre.Y, solid.Bounds.Min.Z));
    }

    /// <summary>The area centroid of the outlines on Z = 0, or null if they enclose no area.</summary>
    private static Vec3? Centroid(List<IReadOnlyList<Vec2>> contacts)
    {
        double area = contacts.Sum(Terminal.SignedArea);
        if (!(area > 1e-12))
        {
            return null;
        }

        double cx = 0, cy = 0;
        foreach (IReadOnlyList<Vec2> poly in contacts)
        {
            for (int i = 0; i < poly.Count; i++)
            {
                Vec2 u = poly[i], v = poly[(i + 1) % poly.Count];
                double cross = (u.X * v.Y) - (v.X * u.Y);
                cx += (u.X + v.X) * cross;
                cy += (u.Y + v.Y) * cross;
            }
        }

        return new Vec3(cx / (6 * area), cy / (6 * area), 0);
    }
}

/// <summary>Which body of a part is which terminal.</summary>
/// <param name="Name">The pin number or ball name.</param>
/// <param name="Body">The part body that is the terminal.</param>
/// <param name="Function">What the pin is, where the package fixes it.</param>
/// <param name="Seated">
/// Whether the terminal is meant to touch the seating plane (false for an exposed pad that
/// stands off it under a leaded body: its contact is then its lowest downward faces).
/// </param>
/// <param name="Contact">
/// The terminal's outline on the seating plane, for a terminal that touches it only at a point
/// (a solder ball: its outline in plan, the area its land must cover). Default: found from the
/// body's faces on Z = 0.
/// </param>
public sealed record TerminalSpec(string Name, string Body, string? Function = null, bool Seated = true, IReadOnlyList<Vec2>? Contact = null);

/// <summary>Builds components from code, with the same contract as the templates.</summary>
public static class ComponentBuilder
{
    /// <summary>
    /// Builds a non-standard component: <paramref name="build"/> makes the part and names its
    /// terminals; the part is checked against <paramref name="envelope"/>, validated, and its
    /// terminals' seating contacts found, exactly as for a template.
    /// </summary>
    /// <exception cref="EnvelopeViolationException">The part reaches outside the envelope.</exception>
    /// <exception cref="ValidationException">A body fails validation.</exception>
    public static ComponentModel Custom(string family, Envelope envelope,
        Func<BuildContext, (Part Part, IReadOnlyList<TerminalSpec> Terminals)> build, ComponentBuildOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        ArgumentNullException.ThrowIfNull(build);
        return Assemble(family, options, ctx =>
        {
            (Part part, IReadOnlyList<TerminalSpec> terminals) = build(ctx);
            return new PackageBuild(part, envelope, terminals);
        });
    }

    internal static ComponentModel Assemble(string family, ComponentBuildOptions? options, Func<BuildContext, PackageBuild> build)
    {
        var ctx = new BuildContext(options ?? ComponentBuildOptions.Default);
        PackageBuild b = build(ctx);
        foreach (PartBody body in b.Part.Bodies)
        {
            ValidationReport report = body.Solid.Validate();
            if (!report.IsValid)
            {
                throw new ValidationException(report);
            }
        }

        Box3 actual = b.Part.Bodies.Aggregate(Box3.Empty, (box, body) => box.Union(body.Solid.Bounds));
        ctx.Report.CheckEnvelope(b.Envelope, actual, b.Part.Name);
        Terminal[] terminals = [.. b.Terminals.Select(t => BuildContext.TerminalOf(b.Part, t))];
        foreach (Terminal t in terminals.Where(t => t.SeatingContact.Count == 0 && b.Terminals.First(s => s.Name == t.Name).Seated))
        {
            ctx.Warn($"Terminal {t.Name} ({t.Body}) does not touch the seating plane.");
        }

        return new ComponentModel(b.Part, family, b.Envelope, actual, terminals, ctx.Report);
    }
}

/// <summary>What a template's construction produces.</summary>
internal sealed record PackageBuild(Part Part, Envelope Envelope, IReadOnlyList<TerminalSpec> Terminals)
{
    /// <summary>
    /// The build turned <paramref name="degrees"/> anticlockwise (seen from above) about the Z
    /// axis: the bodies and the envelope. Quarter turns only, built from exact 0 and ±1 terms so
    /// that no rounding noise creeps into the coordinates.
    /// </summary>
    /// <exception cref="ArgumentException">The angle is not a multiple of 90°.</exception>
    public PackageBuild Turned(int degrees)
    {
        if (degrees % 90 != 0)
        {
            throw new ArgumentException($"{Part.Name}: the rotation must be a multiple of 90° (got {degrees}°).", nameof(degrees));
        }

        int quarter = ((degrees / 90 % 4) + 4) % 4;
        if (quarter == 0)
        {
            return this;
        }

        (double c, double s) = quarter switch { 1 => (0.0, 1.0), 2 => (-1.0, 0.0), _ => (0.0, -1.0) };
        var turn = new Matrix4(
            c, -s, 0, 0,
            s, c, 0, 0,
            0, 0, 1, 0,
            0, 0, 0, 1);
        var part = new Part(Part.Name);
        foreach (PartBody body in Part.Bodies)
        {
            part = part.Add(body.Name, body.Solid.Transformed(turn));
        }

        Vec3 a = turn.TransformPoint(Envelope.Bounds.Min), b = turn.TransformPoint(Envelope.Bounds.Max);
        var bounds = new Box3(new Vec3(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Min(a.Z, b.Z)), new Vec3(Math.Max(a.X, b.X), Math.Max(a.Y, b.Y), Math.Max(a.Z, b.Z)));
        TerminalSpec[] terminals = [.. Terminals.Select(t => t.Contact is null ? t
            : t with { Contact = [.. t.Contact.Select(p => new Vec2((c * p.X) - (s * p.Y), (s * p.X) + (c * p.Y)))] })];
        return this with { Part = part, Envelope = new Envelope(bounds), Terminals = terminals };
    }

    /// <summary>The build moved by <paramref name="offset"/> in plan: the bodies, the envelope and the given contacts.</summary>
    public PackageBuild Moved(Vec2 offset)
    {
        if (offset.X == 0 && offset.Y == 0)
        {
            return this;
        }

        var shift = new Vec3(offset.X, offset.Y, 0);
        var part = new Part(Part.Name);
        foreach (PartBody body in Part.Bodies)
        {
            part = part.Add(body.Name, body.Solid.Translated(shift));
        }

        TerminalSpec[] terminals = [.. Terminals.Select(t => t.Contact is null ? t : t with { Contact = [.. t.Contact.Select(p => p + offset)] })];
        return this with { Part = part, Envelope = new Envelope(new Box3(Envelope.Bounds.Min + shift, Envelope.Bounds.Max + shift)), Terminals = terminals };
    }
}

/// <summary>
/// A package template: a record of the drawing's dimensions under their JEDEC/IPC names that
/// builds the component. Dimensions a drawing usually leaves out (draft, rounds, parting-line
/// height, mark sizes) are optional; when they are not given the template picks a typical or
/// proportional value and records it in the report as an assumption.
/// </summary>
public abstract record PackageTemplate
{
    /// <summary>The part name (default: made from the family and size).</summary>
    public string? Name { get; init; }

    /// <summary>The package family.</summary>
    public abstract string Family { get; }

    /// <summary>
    /// How far to turn the part anticlockwise (seen from above) about its centre, in degrees: a
    /// multiple of 90. The default, 0, leaves it in the template's orientation (IPC-7351 zero
    /// orientation); turn it to match, for example, its orientation in the carrier tape. The
    /// envelope and terminals turn with it.
    /// </summary>
    public int Rotation { get; init; }

    /// <summary>
    /// How far to move the part in plan (X, Y in mm, seen from above), after
    /// <see cref="Rotation"/>: to put its origin where a footprint has it, such as a through-hole
    /// part's body centre instead of its lead row. The envelope and terminals move with it.
    /// Default (0, 0).
    /// </summary>
    public Vec2 Offset { get; init; }

    /// <summary>Builds the component.</summary>
    /// <exception cref="ArgumentException">Inconsistent or out-of-range dimensions, or a rotation that is not a multiple of 90°.</exception>
    /// <exception cref="EnvelopeViolationException">The part reaches outside its envelope (a template bug or contradictory dimensions).</exception>
    /// <exception cref="ModelingException">A shape the kernel cannot build from these dimensions.</exception>
    public ComponentModel Build(ComponentBuildOptions? options = null) => ComponentBuilder.Assemble(Family, options, ctx => Construct(ctx).Turned(Rotation).Moved(Offset));

    private protected abstract PackageBuild Construct(BuildContext ctx);
}
