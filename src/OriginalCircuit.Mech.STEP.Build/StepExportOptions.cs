namespace OriginalCircuit.Mech.STEP.Build;

/// <summary>The application protocol a part is exported under.</summary>
public enum StepSchemaId
{
    /// <summary>AP214 (<c>AUTOMOTIVE_DESIGN</c>): the most widely imported protocol. The default.</summary>
    Ap214,

    /// <summary>AP242 (<c>AP242_MANAGED_MODEL_BASED_3D_ENGINEERING_MIM_LF</c>).</summary>
    Ap242,
}

/// <summary>How a multi-body part is structured in the STEP file.</summary>
public enum BodyLayout
{
    /// <summary>
    /// One product whose shape holds one <c>MANIFOLD_SOLID_BREP</c> per body. The default: the
    /// simplest structure and the most widely imported.
    /// </summary>
    SingleProductMultiBody,

    /// <summary>
    /// An assembly: a root product with one child product per body, each placed by a
    /// <c>NEXT_ASSEMBLY_USAGE_OCCURRENCE</c>. Useful when consumers need bodies as separately
    /// selectable components.
    /// </summary>
    AssemblyPerBody,
}

/// <summary>Options for <see cref="StepExporter.Export"/>.</summary>
public sealed record StepExportOptions
{
    /// <summary>The default options: AP214, one product with multiple bodies, colours on, validation on.</summary>
    public static StepExportOptions Default { get; } = new();

    /// <summary>The application protocol. Defaults to <see cref="StepSchemaId.Ap214"/>.</summary>
    public StepSchemaId Schema { get; init; } = StepSchemaId.Ap214;

    /// <summary>The product structure. Defaults to <see cref="BodyLayout.SingleProductMultiBody"/>.</summary>
    public BodyLayout Layout { get; init; } = BodyLayout.SingleProductMultiBody;

    /// <summary>Write per-face colours that differ from their body colour. Defaults to true.</summary>
    public bool WriteFaceColors { get; init; } = true;

    /// <summary>Validate every body before writing and throw if one is invalid. Defaults to true.</summary>
    public bool ValidateBeforeWrite { get; init; } = true;

    /// <summary>Optional file description (<c>FILE_DESCRIPTION</c>) and product description.</summary>
    public string? Description { get; init; }

    /// <summary>Optional author written to <c>FILE_NAME</c>.</summary>
    public string? Author { get; init; }

    /// <summary>Optional organisation written to <c>FILE_NAME</c>.</summary>
    public string? Organization { get; init; }

    /// <summary>
    /// The <c>FILE_NAME</c> time stamp. Null (the default) writes a fixed time so the same part
    /// always produces byte-identical output, which keeps stored models diffable.
    /// </summary>
    public DateTimeOffset? Timestamp { get; init; }
}
