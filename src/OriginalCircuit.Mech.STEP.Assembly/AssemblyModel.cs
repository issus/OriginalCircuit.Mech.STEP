using OriginalCircuit.Mech.STEP.Core;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Schema;

namespace OriginalCircuit.Mech.STEP.Assembly;

/// <summary>
/// The resolved assembly structure of a model: the component-occurrence tree with world
/// transforms, plus the mapping from a product definition to its shape representation.
/// </summary>
/// <remarks>
/// <para>
/// Each <c>NEXT_ASSEMBLY_USAGE_OCCURRENCE</c> is an edge from a parent product definition to a
/// child. The relative placement comes from the linked
/// <c>CONTEXT_DEPENDENT_SHAPE_REPRESENTATION</c> →
/// <c>REPRESENTATION_RELATIONSHIP_WITH_TRANSFORMATION(rep₁, rep₂)</c> →
/// <c>ITEM_DEFINED_TRANSFORMATION(item₁, item₂)</c>, where item₁ lives in rep₁ and item₂ in rep₂.
/// </para>
/// <para>
/// The child geometry is authored in the child part's representation and is placed into the parent
/// assembly's representation, so the relative transform is <c>M(parentItem) · M(childItem)⁻¹</c>
/// where <c>parentItem</c> is the IDT item that belongs to the <em>parent</em> (assembly)
/// representation and <c>childItem</c> the one in the child part's representation. The exporter's
/// ordering of rep₁/rep₂ (and therefore item₁/item₂) is NOT fixed: SolidWorks lists the assembly as
/// rep₁ while other tools list the component first. Which item is the parent's is resolved by
/// matching rep₁/rep₂ against the shapes of the usage edge's relating (parent) / related (child)
/// product definitions — getting this backwards mirror-doubles any part whose geometry is authored
/// at its assembled position rather than at the origin, scattering the assembly.
/// </para>
/// </remarks>
public sealed class AssemblyModel
{
    private readonly Dictionary<long, Representation> _shapeByProductDefinition;

    private AssemblyModel(
        StepModel model,
        IReadOnlyList<AssemblyOccurrence> roots,
        Dictionary<long, Representation> shapeByProductDefinition)
    {
        Model = model;
        Roots = roots;
        _shapeByProductDefinition = shapeByProductDefinition;
    }

    /// <summary>The underlying typed model.</summary>
    public StepModel Model { get; }

    /// <summary>The root occurrences (top-level assemblies / standalone parts).</summary>
    public IReadOnlyList<AssemblyOccurrence> Roots { get; }

    /// <summary>Every occurrence in the tree, depth-first.</summary>
    public IEnumerable<AssemblyOccurrence> AllOccurrences => Roots.SelectMany(r => r.DescendantsAndSelf());

    /// <summary>Only the leaf occurrences (placed parts that contain geometry, not sub-assemblies).</summary>
    public IEnumerable<AssemblyOccurrence> Leaves => AllOccurrences.Where(o => o.IsLeaf);

    /// <summary>The shape representation associated with a product definition, if any.</summary>
    public Representation? ShapeOf(ProductDefinition productDefinition) =>
        _shapeByProductDefinition.TryGetValue(productDefinition.Id, out Representation? rep) ? rep : null;

    /// <summary>Builds the assembly model from a typed model.</summary>
    public static AssemblyModel Build(StepModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        Dictionary<long, Representation> shapeByPd = BuildShapeMap(model);

        List<NextAssemblyUsageOccurrence> usages = model.OfType<NextAssemblyUsageOccurrence>().ToList();

        // parent product-definition id -> outgoing usage edges
        var childrenByParent = new Dictionary<long, List<NextAssemblyUsageOccurrence>>();
        var relatedIds = new HashSet<long>();
        var relatingIds = new HashSet<long>();
        foreach (NextAssemblyUsageOccurrence nauo in usages)
        {
            ProductDefinition? parent = nauo.RelatingProductDefinition;
            ProductDefinition? child = nauo.RelatedProductDefinition;
            if (parent is null || child is null)
            {
                continue;
            }

            relatingIds.Add(parent.Id);
            relatedIds.Add(child.Id);
            if (!childrenByParent.TryGetValue(parent.Id, out List<NextAssemblyUsageOccurrence>? list))
            {
                list = [];
                childrenByParent[parent.Id] = list;
            }

            list.Add(nauo);
        }

        Dictionary<long, Matrix4> transformByUsage = BuildUsageTransforms(model, shapeByPd);

        var roots = new List<AssemblyOccurrence>();
        if (usages.Count == 0)
        {
            // No assembly structure: every product definition is a standalone root.
            foreach (ProductDefinition pd in model.OfType<ProductDefinition>())
            {
                roots.Add(BuildOccurrence(pd, Matrix4.Identity, null, null, 0, childrenByParent, transformByUsage, model, []));
            }
        }
        else
        {
            // Roots are parents that are never themselves a child.
            foreach (ProductDefinition pd in model.OfType<ProductDefinition>())
            {
                if (relatingIds.Contains(pd.Id) && !relatedIds.Contains(pd.Id))
                {
                    roots.Add(BuildOccurrence(pd, Matrix4.Identity, null, null, 0, childrenByParent, transformByUsage, model, []));
                }
            }
        }

        return new AssemblyModel(model, roots, shapeByPd);
    }

    private static AssemblyOccurrence BuildOccurrence(
        ProductDefinition pd,
        Matrix4 world,
        NextAssemblyUsageOccurrence? usage,
        AssemblyOccurrence? parent,
        int depth,
        Dictionary<long, List<NextAssemblyUsageOccurrence>> childrenByParent,
        Dictionary<long, Matrix4> transformByUsage,
        StepModel model,
        HashSet<long> pathVisited)
    {
        var occ = new AssemblyOccurrence(pd, world, usage, parent, depth);

        if (!pathVisited.Add(pd.Id))
        {
            return occ; // cycle guard
        }

        if (childrenByParent.TryGetValue(pd.Id, out List<NextAssemblyUsageOccurrence>? edges))
        {
            foreach (NextAssemblyUsageOccurrence edge in edges)
            {
                ProductDefinition? child = edge.RelatedProductDefinition;
                if (child is null)
                {
                    continue;
                }

                Matrix4 rel = transformByUsage.TryGetValue(edge.Id, out Matrix4 t) ? t : Matrix4.Identity;
                Matrix4 childWorld = world * rel;
                occ.AddChild(BuildOccurrence(child, childWorld, edge, occ, depth + 1, childrenByParent, transformByUsage, model, pathVisited));
            }
        }

        pathVisited.Remove(pd.Id);
        return occ;
    }

    /// <summary>Resolves the relative transform of every assembly-usage edge via its CDSR.</summary>
    private static Dictionary<long, Matrix4> BuildUsageTransforms(
        StepModel model, Dictionary<long, Representation> shapeByPd)
    {
        var result = new Dictionary<long, Matrix4>();

        foreach (ContextDependentShapeRepresentation cdsr in model.OfType<ContextDependentShapeRepresentation>())
        {
            // The CDSR's product relation is a PRODUCT_DEFINITION_SHAPE whose 'definition'
            // select references the assembly-usage occurrence this placement belongs to.
            ProductDefinitionShape? pds = cdsr.RepresentedProductRelation;
            if (pds?.Definition is not StepReference usageRef)
            {
                continue;
            }

            // The representation relation (param 0) is usually a complex instance combining
            // REPRESENTATION_RELATIONSHIP and REPRESENTATION_RELATIONSHIP_WITH_TRANSFORMATION.
            if (cdsr.Entity.Parameters.Count == 0 || cdsr.Entity.Parameters[0] is not StepReference relRef)
            {
                continue;
            }

            Matrix4 transform = TransformFromRepresentationRelation(model, relRef.Id, usageRef.Id, shapeByPd);
            result[usageRef.Id] = transform;
        }

        return result;
    }

    private static Matrix4 TransformFromRepresentationRelation(
        StepModel model, long relationId, long usageId, Dictionary<long, Representation> shapeByPd)
    {
        (long rep1Id, long rep2Id, long transformId) = ParseRepresentationRelation(model, relationId);
        if (transformId == 0)
        {
            return Matrix4.Identity;
        }

        // Only ITEM_DEFINED_TRANSFORMATION is handled for now (the form used by the fixtures);
        // CARTESIAN_TRANSFORMATION_OPERATOR_3D could be added later.
        if (model.Resolve<ItemDefinedTransformation>(transformId) is not { } idt)
        {
            return Matrix4.Identity;
        }

        var item1 = idt.TransformItem1 as Axis2Placement3d;
        var item2 = idt.TransformItem2 as Axis2Placement3d;
        if (item1 is null || item2 is null)
        {
            return Matrix4.Identity;
        }

        // item₁ lives in rep₁, item₂ in rep₂. The child geometry is placed FROM its own frame INTO
        // the parent assembly frame, so the relative transform is M(parentItem)·M(childItem)⁻¹.
        // Identify which item is the parent's by matching rep₁/rep₂ against the shapes of the usage
        // edge's relating (parent) and related (child) product definitions — exporters disagree on
        // the rep ordering and guessing mirror-doubles parts authored at their assembled position.
        bool item1IsParent = ResolveItem1IsParent(model, usageId, shapeByPd, rep1Id, rep2Id);
        Axis2Placement3d parentItem = item1IsParent ? item1 : item2;
        Axis2Placement3d childItem = item1IsParent ? item2 : item1;

        return Placements.ToMatrix(parentItem) * Placements.ToMatrix(childItem).Inverse();
    }

    // Decides whether IDT item₁ (which lives in rep₁) belongs to the parent assembly representation.
    // Falls back to treating item₂ as the parent's (the SolidWorks-component-first convention) when
    // the reps cannot be matched to the usage edge's product definitions.
    private static bool ResolveItem1IsParent(
        StepModel model, long usageId, Dictionary<long, Representation> shapeByPd, long rep1Id, long rep2Id)
    {
        long parentRepId = 0, childRepId = 0;
        if (model.Resolve<NextAssemblyUsageOccurrence>(usageId) is { } nauo)
        {
            if (nauo.RelatingProductDefinition is { } parent && shapeByPd.TryGetValue(parent.Id, out Representation? pr))
            {
                parentRepId = pr.Id;
            }

            if (nauo.RelatedProductDefinition is { } child && shapeByPd.TryGetValue(child.Id, out Representation? cr))
            {
                childRepId = cr.Id;
            }
        }

        if (parentRepId != 0 && rep1Id == parentRepId)
        {
            return true;
        }

        if (parentRepId != 0 && rep2Id == parentRepId)
        {
            return false;
        }

        if (childRepId != 0 && rep1Id == childRepId)
        {
            return false;
        }

        if (childRepId != 0 && rep2Id == childRepId)
        {
            return true;
        }

        return false; // fallback: item₂ is the parent's — M(item₂)·M(item₁)⁻¹
    }

    // Extracts (rep₁, rep₂, transform-operator) from a representation-relation record, which is
    // usually a complex instance combining REPRESENTATION_RELATIONSHIP (rep₁, rep₂) and
    // REPRESENTATION_RELATIONSHIP_WITH_TRANSFORMATION (the transform operator). Missing ids return 0.
    private static (long Rep1, long Rep2, long Transform) ParseRepresentationRelation(StepModel model, long relationId)
    {
        StepInstance? inst = model.Resolve(relationId);

        IEnumerable<StepSimpleRecord> records = inst switch
        {
            StepComplexInstance complex => complex.Records,
            { } typed => typed.Entity.Records,
            _ => [],
        };

        long rep1 = 0, rep2 = 0, transform = 0;
        foreach (StepSimpleRecord rec in records)
        {
            if (rec.Keyword == "REPRESENTATION_RELATIONSHIP" && rec.Parameters.Count >= 4)
            {
                if (rec.Parameters[2] is StepReference r1)
                {
                    rep1 = r1.Id;
                }

                if (rec.Parameters[3] is StepReference r2)
                {
                    rep2 = r2.Id;
                }
            }
            else if (rec.Keyword == "REPRESENTATION_RELATIONSHIP_WITH_TRANSFORMATION" &&
                     rec.Parameters.Count > 0 &&
                     rec.Parameters[0] is StepReference tr)
            {
                transform = tr.Id;
            }
        }

        return (rep1, rep2, transform);
    }

    /// <summary>Maps a product-definition id to its shape representation via SHAPE_DEFINITION_REPRESENTATION.</summary>
    private static Dictionary<long, Representation> BuildShapeMap(StepModel model)
    {
        var result = new Dictionary<long, Representation>();

        foreach (ShapeDefinitionRepresentation sdr in model.OfType<ShapeDefinitionRepresentation>())
        {
            // definition (a select) -> PRODUCT_DEFINITION_SHAPE -> definition -> PRODUCT_DEFINITION
            if (sdr.Definition is not StepReference pdsRef ||
                model.Resolve<ProductDefinitionShape>(pdsRef.Id) is not { } pds ||
                pds.Definition is not StepReference pdRef ||
                sdr.UsedRepresentation is not { } rep)
            {
                continue;
            }

            result.TryAdd(pdRef.Id, rep);
        }

        return result;
    }
}
