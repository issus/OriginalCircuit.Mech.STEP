using OriginalCircuit.Mech.STEP.Core;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Build;

/// <summary>
/// A low-level helper for constructing STEP geometry programmatically on top of a
/// <see cref="StepFile"/>. Each helper adds one entity and returns its id, so callers can wire
/// references together; <see cref="AddSolid"/> appends a solid built with the Modeling kernel.
/// For complete, importable parts use <see cref="StepExporter"/>.
/// </summary>
public sealed class StepBuilder
{
    private const string DefaultSchema = "AUTOMOTIVE_DESIGN { 1 0 10303 214 1 1 1 1 }";

    /// <summary>Wraps an existing file for further construction.</summary>
    public StepBuilder(StepFile file) => File = file ?? throw new ArgumentNullException(nameof(file));

    /// <summary>The file being built.</summary>
    public StepFile File { get; }

    /// <summary>Creates an empty, valid STEP file (header + empty DATA section) to build into.</summary>
    public static StepBuilder NewModel(string? name = null, string schemaIdentifier = DefaultSchema)
    {
        string n = (name ?? string.Empty).Replace("'", "''", StringComparison.Ordinal);
        string text =
            "ISO-10303-21;\r\n" +
            "HEADER;\r\n" +
            "FILE_DESCRIPTION((''),'2;1');\r\n" +
            $"FILE_NAME('{n}','',(''),(''),'OriginalCircuit.Mech.STEP','',''); \r\n" +
            $"FILE_SCHEMA(('{schemaIdentifier}'));\r\n" +
            "ENDSEC;\r\n" +
            "DATA;\r\n" +
            "ENDSEC;\r\n" +
            "END-ISO-10303-21;\r\n";
        return new StepBuilder(StepFile.Parse(text));
    }

    private long Add(string keyword, params StepValue[] parameters) => File.AddEntity(keyword, parameters).Id;

    /// <summary>Adds a CARTESIAN_POINT and returns its id.</summary>
    public long Point(Vec3 p) => Add("CARTESIAN_POINT", StepValue.Text(string.Empty),
        StepValue.List(StepValue.Real(p.X), StepValue.Real(p.Y), StepValue.Real(p.Z)));

    /// <summary>Adds a DIRECTION (normalised) and returns its id.</summary>
    public long Direction(Vec3 d)
    {
        Vec3 n = d.Normalized();
        return Add("DIRECTION", StepValue.Text(string.Empty),
            StepValue.List(StepValue.Real(n.X), StepValue.Real(n.Y), StepValue.Real(n.Z)));
    }

    /// <summary>Adds a VERTEX_POINT for a point id.</summary>
    public long Vertex(long pointId) => Add("VERTEX_POINT", StepValue.Text(string.Empty), StepValue.Ref(pointId));

    /// <summary>Adds an AXIS2_PLACEMENT_3D from an origin point and axis/reference directions.</summary>
    public long Axis2Placement(long originId, long axisId, long refId) =>
        Add("AXIS2_PLACEMENT_3D", StepValue.Text(string.Empty), StepValue.Ref(originId), StepValue.Ref(axisId), StepValue.Ref(refId));

    /// <summary>Adds a PLANE at the given placement.</summary>
    public long Plane(long placementId) => Add("PLANE", StepValue.Text(string.Empty), StepValue.Ref(placementId));

    /// <summary>
    /// Builds an axis-aligned box solid with one corner at <paramref name="origin"/> and the given
    /// extents, and returns the MANIFOLD_SOLID_BREP entity. The box is a closed, watertight,
    /// outward-facing manifold (built with <see cref="Primitives.Box"/>).
    /// </summary>
    public StepEntity AddBox(double width, double height, double depth, Vec3 origin = default) =>
        AddSolid(Primitives.Box(origin, origin + new Vec3(width, height, depth)));

    /// <summary>
    /// Appends a modelled solid's B-rep geometry to the file and returns its MANIFOLD_SOLID_BREP
    /// entity. Only geometry is written; use <see cref="StepExporter.Export"/> for a complete file
    /// with product structure, units and colours.
    /// </summary>
    public StepEntity AddSolid(Solid solid, string? name = null) => StepExporter.AppendSolid(File, solid, name);
}
