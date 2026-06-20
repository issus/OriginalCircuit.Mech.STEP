namespace OriginalCircuit.Mech.STEP.Core;

/// <summary>
/// A typed, read-only view over the <c>HEADER</c> section of a STEP file
/// (<c>FILE_DESCRIPTION</c>, <c>FILE_NAME</c>, <c>FILE_SCHEMA</c>, and any other
/// header entities). Like the rest of the typed model, this is a view: the raw header
/// entities (<see cref="Entities"/>) remain the authority for serialization.
/// </summary>
public sealed class StepHeader
{
    internal StepHeader(IReadOnlyList<StepHeaderEntity> entities)
    {
        Entities = entities ?? throw new ArgumentNullException(nameof(entities));

        StepHeaderEntity? description = Find("FILE_DESCRIPTION");
        Description = StringListAt(description, 0);
        ImplementationLevel = StringAt(description, 1);

        StepHeaderEntity? name = Find("FILE_NAME");
        Name = StringAt(name, 0);
        TimeStamp = StringAt(name, 1);
        Author = StringListAt(name, 2);
        Organization = StringListAt(name, 3);
        PreprocessorVersion = StringAt(name, 4);
        OriginatingSystem = StringAt(name, 5);
        Authorisation = StringAt(name, 6);

        StepHeaderEntity? schema = Find("FILE_SCHEMA");
        SchemaIdentifiers = StringListAt(schema, 0);
    }

    /// <summary>All header entities, in order, including any beyond the three standard ones.</summary>
    public IReadOnlyList<StepHeaderEntity> Entities { get; }

    /// <summary>The informal description strings from <c>FILE_DESCRIPTION</c>.</summary>
    public IReadOnlyList<string> Description { get; }

    /// <summary>The implementation level token from <c>FILE_DESCRIPTION</c> (e.g. <c>2;1</c>).</summary>
    public string? ImplementationLevel { get; }

    /// <summary>The file name recorded in <c>FILE_NAME</c> (often the original path).</summary>
    public string? Name { get; }

    /// <summary>The ISO-8601 timestamp from <c>FILE_NAME</c>.</summary>
    public string? TimeStamp { get; }

    /// <summary>The author strings from <c>FILE_NAME</c>.</summary>
    public IReadOnlyList<string> Author { get; }

    /// <summary>The organization strings from <c>FILE_NAME</c>.</summary>
    public IReadOnlyList<string> Organization { get; }

    /// <summary>The preprocessor version from <c>FILE_NAME</c>.</summary>
    public string? PreprocessorVersion { get; }

    /// <summary>The originating system from <c>FILE_NAME</c>.</summary>
    public string? OriginatingSystem { get; }

    /// <summary>The authorisation string from <c>FILE_NAME</c>.</summary>
    public string? Authorisation { get; }

    /// <summary>
    /// The schema identifiers from <c>FILE_SCHEMA</c>, e.g.
    /// <c>AUTOMOTIVE_DESIGN { 1 0 10303 214 3 1 1 }</c>.
    /// </summary>
    public IReadOnlyList<string> SchemaIdentifiers { get; }

    /// <summary>Returns the first header entity with the given keyword, or null.</summary>
    public StepHeaderEntity? Find(string keyword)
    {
        foreach (StepHeaderEntity e in Entities)
        {
            if (string.Equals(e.Keyword, keyword, StringComparison.Ordinal))
            {
                return e;
            }
        }

        return null;
    }

    private static string? StringAt(StepHeaderEntity? entity, int index)
    {
        if (entity is null || index >= entity.Parameters.Count)
        {
            return null;
        }

        return entity.Parameters[index] is StepString s ? s.Value : null;
    }

    private static IReadOnlyList<string> StringListAt(StepHeaderEntity? entity, int index)
    {
        if (entity is null || index >= entity.Parameters.Count || entity.Parameters[index] is not StepList list)
        {
            return Array.Empty<string>();
        }

        var result = new List<string>(list.Items.Count);
        foreach (StepValue item in list.Items)
        {
            if (item is StepString s)
            {
                result.Add(s.Value);
            }
        }

        return result;
    }
}
