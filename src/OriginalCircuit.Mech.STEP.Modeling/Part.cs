namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>
/// A named part made of one or more named bodies (for a component: housing, lens, lead frame…).
/// A part is exported as one STEP product whose shape holds one solid per body. Parts are
/// immutable; <see cref="Add"/> returns a new part.
/// </summary>
public sealed class Part
{
    /// <summary>Creates an empty part.</summary>
    /// <exception cref="ArgumentException">The name is empty.</exception>
    public Part(string name)
        : this(name, [])
    {
    }

    private Part(string name, IReadOnlyList<PartBody> bodies)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A part needs a name.", nameof(name));
        }

        Name = name;
        Bodies = bodies;
    }

    /// <summary>The part (product) name.</summary>
    public string Name { get; }

    /// <summary>The bodies, in the order they were added (also the export order).</summary>
    public IReadOnlyList<PartBody> Bodies { get; }

    /// <summary>
    /// A new part with an extra body. If <paramref name="appearance"/> is given it becomes the
    /// body's default appearance.
    /// </summary>
    /// <exception cref="ArgumentException">The body name is empty or already used.</exception>
    public Part Add(string name, Solid solid, Appearance? appearance = null)
    {
        ArgumentNullException.ThrowIfNull(solid);
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A body needs a name.", nameof(name));
        }

        if (Bodies.Any(b => b.Name == name))
        {
            throw new ArgumentException($"The part already has a body named '{name}'.", nameof(name));
        }

        Solid body = appearance is null ? solid : solid.WithAppearance(appearance);
        return new Part(Name, [.. Bodies, new PartBody(name, body)]);
    }
}

/// <summary>A named solid within a part.</summary>
/// <param name="Name">The body name, written as the solid's name.</param>
/// <param name="Solid">The body geometry and appearance.</param>
public sealed record PartBody(string Name, Solid Solid);
