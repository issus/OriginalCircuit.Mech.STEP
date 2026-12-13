using System.Globalization;
using OriginalCircuit.Mech.STEP.Core;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Build;

/// <summary>
/// Writes modelled parts as STEP files: the product structure, units and uncertainty, exact
/// B-rep geometry for every body, and AP214 colour styling for bodies and faces. Output is
/// deterministic — the same part and options always produce byte-identical text.
/// </summary>
/// <remarks>
/// The structure mirrors what mainstream CAD systems write, so the file imports cleanly:
/// <c>PRODUCT → PRODUCT_DEFINITION_FORMATION → PRODUCT_DEFINITION → PRODUCT_DEFINITION_SHAPE →
/// SHAPE_DEFINITION_REPRESENTATION → SHAPE_REPRESENTATION</c>, related by
/// <c>SHAPE_REPRESENTATION_RELATIONSHIP</c> to an <c>ADVANCED_BREP_SHAPE_REPRESENTATION</c> that
/// holds one <c>MANIFOLD_SOLID_BREP</c> per body. Both representations share one geometric context
/// with millimetre / radian / steradian units and the model tolerance as distance uncertainty.
/// Colours are <c>STYLED_ITEM</c>s collected in a
/// <c>MECHANICAL_DESIGN_GEOMETRIC_PRESENTATION_REPRESENTATION</c>.
/// </remarks>
public static class StepExporter
{
    private const string Ap214Schema = "AUTOMOTIVE_DESIGN { 1 0 10303 214 1 1 1 1 }";
    private const string Ap242Schema = "AP242_MANAGED_MODEL_BASED_3D_ENGINEERING_MIM_LF { 1 0 10303 442 1 1 4 }";
    private const string SystemName = "OriginalCircuit.Mech.STEP";

    /// <summary>Exports a part as a complete STEP file.</summary>
    /// <exception cref="ArgumentException">The part has no bodies.</exception>
    /// <exception cref="ValidationException">A body failed validation (when <see cref="StepExportOptions.ValidateBeforeWrite"/>).</exception>
    public static StepFile Export(Part part, StepExportOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(part);
        StepExportOptions o = options ?? StepExportOptions.Default;
        if (part.Bodies.Count == 0)
        {
            throw new ArgumentException($"Part '{part.Name}' has no bodies to export.", nameof(part));
        }

        if (o.ValidateBeforeWrite)
        {
            foreach (PartBody body in part.Bodies)
            {
                ValidationReport report = body.Solid.Validate();
                if (!report.IsValid)
                {
                    throw new ValidationException(report, $"{part.Name}/{body.Name}");
                }
            }
        }

        StepFile file = StepFile.Parse(HeaderText(part.Name, o));
        var w = new EntityWriter(file);
        double uncertainty = part.Bodies.Max(b => b.Solid.Tolerance.Linear);

        // ---- application context and units ------------------------------------------------
        bool ap242 = o.Schema == StepSchemaId.Ap242;
        long appContext = w.Add("APPLICATION_CONTEXT", Text(ap242
            ? "managed model based 3d engineering"
            : "core data for automotive mechanical design processes"));
        w.Add("APPLICATION_PROTOCOL_DEFINITION",
            Text("international standard"),
            Text(ap242 ? "ap242_managed_model_based_3d_engineering" : "automotive_design"),
            StepValue.Int(ap242 ? 2014 : 2000),
            StepValue.Ref(appContext));

        long mm = w.AddComplex(
            Rec("LENGTH_UNIT"),
            Rec("NAMED_UNIT", StepRedeclared.Instance),
            Rec("SI_UNIT", StepValue.Enum("MILLI"), StepValue.Enum("METRE")));
        long rad = w.AddComplex(
            Rec("NAMED_UNIT", StepRedeclared.Instance),
            Rec("PLANE_ANGLE_UNIT"),
            Rec("SI_UNIT", StepValue.Unset, StepValue.Enum("RADIAN")));
        long sr = w.AddComplex(
            Rec("NAMED_UNIT", StepRedeclared.Instance),
            Rec("SI_UNIT", StepValue.Unset, StepValue.Enum("STERADIAN")),
            Rec("SOLID_ANGLE_UNIT"));
        long uncertaintyMeasure = w.Add("UNCERTAINTY_MEASURE_WITH_UNIT",
            new StepTypedValue("LENGTH_MEASURE", [Real(uncertainty)]),
            StepValue.Ref(mm),
            Text("distance_accuracy_value"),
            Text("confusion accuracy"));
        long context = w.AddComplex(
            Rec("GEOMETRIC_REPRESENTATION_CONTEXT", StepValue.Int(3)),
            Rec("GLOBAL_UNCERTAINTY_ASSIGNED_CONTEXT", StepValue.List(StepValue.Ref(uncertaintyMeasure))),
            Rec("GLOBAL_UNIT_ASSIGNED_CONTEXT", StepValue.List(StepValue.Ref(mm), StepValue.Ref(rad), StepValue.Ref(sr))),
            Rec("REPRESENTATION_CONTEXT", Text(string.Empty), Text("3D")));

        long productContext = w.Add("PRODUCT_CONTEXT", Text(string.Empty), StepValue.Ref(appContext), Text("mechanical"));
        long definitionContext = w.Add("PRODUCT_DEFINITION_CONTEXT", Text("part definition"), StepValue.Ref(appContext), Text("design"));
        var products = new List<long>();

        ProductEntities NewProduct(string name, string? description)
        {
            long product = w.Add("PRODUCT", Text(name), Text(name), Text(description ?? string.Empty),
                StepValue.List(StepValue.Ref(productContext)));
            products.Add(product);
            long formation = w.Add("PRODUCT_DEFINITION_FORMATION", Text(string.Empty), Text(string.Empty), StepValue.Ref(product));
            long definition = w.Add("PRODUCT_DEFINITION", Text("design"), Text(string.Empty), StepValue.Ref(formation), StepValue.Ref(definitionContext));
            long pds = w.Add("PRODUCT_DEFINITION_SHAPE", Text(string.Empty), Text(string.Empty), StepValue.Ref(definition));
            long origin = w.Placement(Vec3.Zero, Vec3.UnitZ, Vec3.UnitX);
            long shapeRep = w.Add("SHAPE_REPRESENTATION", Text(string.Empty),
                StepValue.List(StepValue.Ref(origin)), StepValue.Ref(context));
            w.Add("SHAPE_DEFINITION_REPRESENTATION", StepValue.Ref(pds), StepValue.Ref(shapeRep));
            return new ProductEntities(definition, shapeRep, origin);
        }

        long AddBrepRepresentation(long shapeRep, IReadOnlyList<long> breps)
        {
            long origin = w.Placement(Vec3.Zero, Vec3.UnitZ, Vec3.UnitX);
            long absr = w.Add("ADVANCED_BREP_SHAPE_REPRESENTATION", Text(string.Empty),
                StepValue.List([.. breps.Select(StepValue.Ref), StepValue.Ref(origin)]), StepValue.Ref(context));
            w.Add("SHAPE_REPRESENTATION_RELATIONSHIP", Text(string.Empty), Text(string.Empty),
                StepValue.Ref(shapeRep), StepValue.Ref(absr));
            return absr;
        }

        // ---- products and bodies ------------------------------------------------------------
        var written = new List<(PartBody Body, BrepWriter.Result Brep)>();
        ProductEntities root = NewProduct(part.Name, o.Description);
        if (o.Layout == BodyLayout.SingleProductMultiBody)
        {
            foreach (PartBody body in part.Bodies)
            {
                written.Add((body, BrepWriter.Write(w, body.Solid, body.Name)));
            }

            AddBrepRepresentation(root.ShapeRepresentation, [.. written.Select(x => x.Brep.BrepId)]);
        }
        else
        {
            int index = 1;
            foreach (PartBody body in part.Bodies)
            {
                ProductEntities child = NewProduct(body.Name, null);
                BrepWriter.Result brep = BrepWriter.Write(w, body.Solid, body.Name);
                written.Add((body, brep));
                AddBrepRepresentation(child.ShapeRepresentation, [brep.BrepId]);

                // Place the child at the root's origin (identity): ITEM_DEFINED_TRANSFORMATION maps
                // the child's origin placement onto the root's.
                long usage = w.Add("NEXT_ASSEMBLY_USAGE_OCCURRENCE",
                    Text(index.ToString(CultureInfo.InvariantCulture)), Text(body.Name), Text(string.Empty),
                    StepValue.Ref(root.Definition), StepValue.Ref(child.Definition), StepValue.Unset);
                long placementShape = w.Add("PRODUCT_DEFINITION_SHAPE", Text("Placement"), Text("Placement of an item"), StepValue.Ref(usage));
                long transform = w.Add("ITEM_DEFINED_TRANSFORMATION", Text(string.Empty), Text(string.Empty),
                    StepValue.Ref(child.Origin), StepValue.Ref(root.Origin));
                long relation = w.AddComplex(
                    Rec("REPRESENTATION_RELATIONSHIP", Text(string.Empty), Text(string.Empty),
                        StepValue.Ref(child.ShapeRepresentation), StepValue.Ref(root.ShapeRepresentation)),
                    Rec("REPRESENTATION_RELATIONSHIP_WITH_TRANSFORMATION", StepValue.Ref(transform)),
                    Rec("SHAPE_REPRESENTATION_RELATIONSHIP"));
                w.Add("CONTEXT_DEPENDENT_SHAPE_REPRESENTATION", StepValue.Ref(relation), StepValue.Ref(placementShape));
                index++;
            }
        }

        w.Add("PRODUCT_RELATED_PRODUCT_CATEGORY", Text("part"), StepValue.Unset, StepValue.List(products.Select(StepValue.Ref)));

        // ---- colours ------------------------------------------------------------------------
        var styles = new StyleWriter(w);
        var styledItems = new List<long>();
        foreach ((PartBody body, BrepWriter.Result brep) in written)
        {
            Appearance? bodyLook = body.Solid.Appearance;
            if (bodyLook is not null)
            {
                styledItems.Add(styles.StyledItem(bodyLook, brep.BrepId));
            }

            if (!o.WriteFaceColors)
            {
                continue;
            }

            foreach (Face face in body.Solid.Faces)
            {
                if (face.Appearance is { } look && look != bodyLook)
                {
                    styledItems.Add(styles.StyledItem(look, brep.FaceIds[face]));
                }
            }
        }

        if (styledItems.Count > 0)
        {
            w.Add("MECHANICAL_DESIGN_GEOMETRIC_PRESENTATION_REPRESENTATION", Text(string.Empty),
                StepValue.List(styledItems.Select(StepValue.Ref)), StepValue.Ref(context));
        }

        return file;
    }

    /// <summary>
    /// Appends a solid's B-rep geometry (no product structure or styling) to an existing file and
    /// returns its <c>MANIFOLD_SOLID_BREP</c> entity.
    /// </summary>
    public static StepEntity AppendSolid(StepFile file, Solid solid, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(solid);
        BrepWriter.Result result = BrepWriter.Write(new EntityWriter(file), solid, name ?? string.Empty);
        return file.GetEntity(result.BrepId)!;
    }

    private static string HeaderText(string name, StepExportOptions o)
    {
        string stamp = (o.Timestamp ?? DateTimeOffset.UnixEpoch).ToUniversalTime()
            .ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture);
        string schema = o.Schema == StepSchemaId.Ap242 ? Ap242Schema : Ap214Schema;
        return
            "ISO-10303-21;\r\n" +
            "HEADER;\r\n" +
            $"FILE_DESCRIPTION(({StepText.Literal(o.Description)}),'2;1');\r\n" +
            $"FILE_NAME({StepText.Literal(name)},'{stamp}',({StepText.Literal(o.Author)}),({StepText.Literal(o.Organization)})," +
            $"'{SystemName}','{SystemName}','');\r\n" +
            $"FILE_SCHEMA(('{schema}'));\r\n" +
            "ENDSEC;\r\n" +
            "DATA;\r\n" +
            "ENDSEC;\r\n" +
            "END-ISO-10303-21;\r\n";
    }

    internal static StepString Text(string? value) => StepValue.Text(StepText.Encode(value));

    /// <summary>
    /// A real value with sub-femtometre noise (e.g. cos π/2 ≈ 6e-17) snapped to zero, so exact
    /// geometry is written cleanly and −0 never appears.
    /// </summary>
    internal static StepReal Real(double value) => StepValue.Real(Math.Abs(value) < 1e-15 ? 0.0 : value);

    private static StepSimpleRecord Rec(string keyword, params StepValue[] parameters) => new(keyword, parameters);

    private readonly record struct ProductEntities(long Definition, long ShapeRepresentation, long Origin);
}

/// <summary>Thin helper over <see cref="StepFile"/> that returns new entity ids.</summary>
internal sealed class EntityWriter(StepFile file)
{
    public StepFile File { get; } = file;

    public long Add(string keyword, params StepValue[] parameters) => File.AddEntity(keyword, parameters).Id;

    public long AddComplex(params StepSimpleRecord[] records) => File.AddComplexEntity(records).Id;

    public long Point(Vec3 p) => Add("CARTESIAN_POINT", StepExporter.Text(string.Empty),
        StepValue.List(StepExporter.Real(p.X), StepExporter.Real(p.Y), StepExporter.Real(p.Z)));

    public long Direction(Vec3 d) => Add("DIRECTION", StepExporter.Text(string.Empty),
        StepValue.List(StepExporter.Real(d.X), StepExporter.Real(d.Y), StepExporter.Real(d.Z)));

    public long Placement(Vec3 origin, Vec3 axis, Vec3 refDirection) => Add("AXIS2_PLACEMENT_3D", StepExporter.Text(string.Empty),
        StepValue.Ref(Point(origin)), StepValue.Ref(Direction(axis)), StepValue.Ref(Direction(refDirection)));

    public long Placement(Frame f) => Placement(f.Origin, f.Z, f.X);
}

/// <summary>Writes one solid's topology and geometry.</summary>
internal static class BrepWriter
{
    public sealed record Result(long BrepId, IReadOnlyDictionary<Face, long> FaceIds);

    public static Result Write(EntityWriter w, Solid solid, string name)
    {
        var vertexIds = new Dictionary<Vertex, long>(ReferenceEqualityComparer.Instance);
        foreach (Vertex v in solid.Vertices)
        {
            vertexIds[v] = w.Add("VERTEX_POINT", StepExporter.Text(string.Empty), StepValue.Ref(w.Point(v.Point)));
        }

        var edgeIds = new Dictionary<Edge, long>(ReferenceEqualityComparer.Instance);
        foreach (Edge e in solid.Edges)
        {
            long curve = Curve(w, e.Curve);
            edgeIds[e] = w.Add("EDGE_CURVE", StepExporter.Text(string.Empty),
                StepValue.Ref(vertexIds[e.Start]), StepValue.Ref(vertexIds[e.End]), StepValue.Ref(curve), StepValue.Enum("T"));
        }

        var faceIds = new Dictionary<Face, long>(ReferenceEqualityComparer.Instance);
        var faceRefs = new List<StepValue>(solid.Faces.Count);
        foreach (Face face in solid.Faces)
        {
            var bounds = new List<StepValue>(face.Loops.Count);
            foreach (Loop loop in face.Loops)
            {
                StepValue[] oriented = [.. loop.Coedges.Select(ce => (StepValue)StepValue.Ref(w.Add("ORIENTED_EDGE",
                    StepExporter.Text(string.Empty), StepRedeclared.Instance, StepRedeclared.Instance,
                    StepValue.Ref(edgeIds[ce.Edge]), StepValue.Enum(ce.SameSense ? "T" : "F"))))];
                long edgeLoop = w.Add("EDGE_LOOP", StepExporter.Text(string.Empty), StepValue.List(oriented));
                bounds.Add(StepValue.Ref(w.Add(loop.IsOuter ? "FACE_OUTER_BOUND" : "FACE_BOUND",
                    StepExporter.Text(string.Empty), StepValue.Ref(edgeLoop), StepValue.Enum("T"))));
            }

            long surface = Surface(w, face.Surface);
            long faceId = w.Add("ADVANCED_FACE", StepExporter.Text(string.Empty), StepValue.List(bounds),
                StepValue.Ref(surface), StepValue.Enum(face.SameSense ? "T" : "F"));
            faceIds[face] = faceId;
            faceRefs.Add(StepValue.Ref(faceId));
        }

        long shell = w.Add("CLOSED_SHELL", StepExporter.Text(string.Empty), StepValue.List(faceRefs));
        long brep = w.Add("MANIFOLD_SOLID_BREP", StepExporter.Text(name), StepValue.Ref(shell));
        return new Result(brep, faceIds);
    }

    private static long Curve(EntityWriter w, CurveGeom curve) => curve switch
    {
        // VECTOR magnitude 1 keeps the STEP line parameter equal to arc length, as in the kernel.
        LineGeom l => w.Add("LINE", StepExporter.Text(string.Empty), StepValue.Ref(w.Point(l.Origin)),
            StepValue.Ref(w.Add("VECTOR", StepExporter.Text(string.Empty), StepValue.Ref(w.Direction(l.Direction)), StepExporter.Real(1)))),
        CircleGeom c => w.Add("CIRCLE", StepExporter.Text(string.Empty), StepValue.Ref(w.Placement(c.Frame)), StepExporter.Real(c.Radius)),
        EllipseGeom e => w.Add("ELLIPSE", StepExporter.Text(string.Empty), StepValue.Ref(w.Placement(e.Frame)),
            StepExporter.Real(e.SemiAxis1), StepExporter.Real(e.SemiAxis2)),
        ParabolaGeom p => w.Add("PARABOLA", StepExporter.Text(string.Empty), StepValue.Ref(w.Placement(p.Frame)), StepExporter.Real(p.FocalDistance)),
        HyperbolaGeom h => w.Add("HYPERBOLA", StepExporter.Text(string.Empty), StepValue.Ref(w.Placement(h.Frame)),
            StepExporter.Real(h.SemiAxis), StepExporter.Real(h.SemiImagAxis)),
        SplineGeom sp => Spline(w, sp),
        _ => throw new NotSupportedException($"Cannot write curve type {curve.GetType().Name}."),
    };

    /// <summary>
    /// A cubic spline in Bézier form as a B_SPLINE_CURVE_WITH_KNOTS: the breaks are the knots,
    /// with multiplicity 4 at the ends and 3 between spans.
    /// </summary>
    private static long Spline(EntityWriter w, SplineGeom sp)
    {
        var points = sp.Points.Select(p => (StepValue)StepValue.Ref(w.Point(p))).ToList();
        var multiplicities = sp.Breaks.Select((_, i) => (StepValue)StepValue.Int(i == 0 || i == sp.Breaks.Count - 1 ? 4 : 3)).ToList();
        var knots = sp.Breaks.Select(t => (StepValue)StepExporter.Real(t)).ToList();
        return w.Add("B_SPLINE_CURVE_WITH_KNOTS", StepExporter.Text(string.Empty), StepValue.Int(3), StepValue.List(points),
            StepValue.Enum("UNSPECIFIED"), StepValue.Enum("F"), StepValue.Enum("F"), StepValue.List(multiplicities), StepValue.List(knots),
            StepValue.Enum("UNSPECIFIED"));
    }

    private static long Surface(EntityWriter w, SurfaceGeom surface) => surface switch
    {
        PlaneGeom p => w.Add("PLANE", StepExporter.Text(string.Empty), StepValue.Ref(w.Placement(p.Frame))),
        CylinderGeom c => w.Add("CYLINDRICAL_SURFACE", StepExporter.Text(string.Empty), StepValue.Ref(w.Placement(c.Frame)),
            StepExporter.Real(c.Radius)),
        ConeGeom c => w.Add("CONICAL_SURFACE", StepExporter.Text(string.Empty), StepValue.Ref(w.Placement(c.Frame)),
            StepExporter.Real(c.Radius), StepExporter.Real(c.SemiAngle)),
        SphereGeom s => w.Add("SPHERICAL_SURFACE", StepExporter.Text(string.Empty), StepValue.Ref(w.Placement(s.Frame)),
            StepExporter.Real(s.Radius)),
        TorusGeom t => w.Add("TOROIDAL_SURFACE", StepExporter.Text(string.Empty), StepValue.Ref(w.Placement(t.Frame)),
            StepExporter.Real(t.MajorRadius), StepExporter.Real(t.MinorRadius)),
        _ => throw new NotSupportedException($"Cannot write surface type {surface.GetType().Name}."),
    };
}

/// <summary>
/// Writes AP214 colour styles, sharing one style chain per distinct appearance:
/// <c>STYLED_ITEM → PRESENTATION_STYLE_ASSIGNMENT → SURFACE_STYLE_USAGE → SURFACE_SIDE_STYLE →
/// SURFACE_STYLE_FILL_AREA → FILL_AREA_STYLE → FILL_AREA_STYLE_COLOUR → COLOUR_RGB</c>. A
/// transparent appearance adds a second side style element (ISO 10303-46, in AP214 E3 and
/// AP242): <c>SURFACE_STYLE_RENDERING_WITH_PROPERTIES(.NORMAL_SHADING., colour,
/// (SURFACE_STYLE_TRANSPARENT(t)))</c>, sharing the fill's <c>COLOUR_RGB</c>.
/// </summary>
internal sealed class StyleWriter(EntityWriter w)
{
    private readonly Dictionary<Appearance, long> _assignments = [];

    public long StyledItem(Appearance look, long item) =>
        w.Add("STYLED_ITEM", StepExporter.Text(string.Empty), StepValue.List(StepValue.Ref(Assignment(look))), StepValue.Ref(item));

    private long Assignment(Appearance look)
    {
        if (_assignments.TryGetValue(look, out long existing))
        {
            return existing;
        }

        string name = look.Name ?? string.Empty;
        long colour = w.Add("COLOUR_RGB", StepExporter.Text(name),
            StepExporter.Real(look.Red), StepExporter.Real(look.Green), StepExporter.Real(look.Blue));
        long fillColour = w.Add("FILL_AREA_STYLE_COLOUR", StepExporter.Text(name), StepValue.Ref(colour));
        long fill = w.Add("FILL_AREA_STYLE", StepExporter.Text(name), StepValue.List(StepValue.Ref(fillColour)));
        long surfaceFill = w.Add("SURFACE_STYLE_FILL_AREA", StepValue.Ref(fill));
        List<StepValue> elements = [StepValue.Ref(surfaceFill)];
        if (look.Transparency > 0)
        {
            long transparent = w.Add("SURFACE_STYLE_TRANSPARENT", StepExporter.Real(look.Transparency));
            elements.Add(StepValue.Ref(w.Add("SURFACE_STYLE_RENDERING_WITH_PROPERTIES", StepValue.Enum("NORMAL_SHADING"),
                StepValue.Ref(colour), StepValue.List(StepValue.Ref(transparent)))));
        }

        long side = w.Add("SURFACE_SIDE_STYLE", StepExporter.Text(name), StepValue.List(elements));
        long usage = w.Add("SURFACE_STYLE_USAGE", StepValue.Enum("BOTH"), StepValue.Ref(side));
        long assignment = w.Add("PRESENTATION_STYLE_ASSIGNMENT", StepValue.List(StepValue.Ref(usage)));
        _assignments[look] = assignment;
        return assignment;
    }
}
