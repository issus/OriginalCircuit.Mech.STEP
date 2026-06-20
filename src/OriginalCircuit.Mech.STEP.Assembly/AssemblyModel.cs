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
/// <c>REPRESENTATION_RELATIONSHIP_WITH_TRANSFORMATION</c> →
/// <c>ITEM_DEFINED_TRANSFORMATION(item₁, item₂)</c>. The child geometry is defined relative to
/// item₁ and placed at item₂ in the parent, so the relative transform is
/// <c>M(item₂) · M(item₁)⁻¹</c> (verified against the DFN fixture's grid of lead placements).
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

        Dictionary<long, Matrix4> transformByUsage = BuildUsageTransforms(model);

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
    private static Dictionary<long, Matrix4> BuildUsageTransforms(StepModel model)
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

            Matrix4 transform = TransformFromRepresentationRelation(model, relRef.Id);
            result[usageRef.Id] = transform;
        }

        return result;
    }

    private static Matrix4 TransformFromRepresentationRelation(StepModel model, long relationId)
    {
        long? transformId = FindTransformOperatorId(model, relationId);
        if (transformId is null)
        {
            return Matrix4.Identity;
        }

        // Only ITEM_DEFINED_TRANSFORMATION is handled for now (the form used by the fixtures);
        // CARTESIAN_TRANSFORMATION_OPERATOR_3D could be added later.
        if (model.Resolve<ItemDefinedTransformation>(transformId.Value) is not { } idt)
        {
            return Matrix4.Identity;
        }

        var item1 = idt.TransformItem1 as Axis2Placement3d;
        var item2 = idt.TransformItem2 as Axis2Placement3d;
        if (item1 is null || item2 is null)
        {
            return Matrix4.Identity;
        }

        return Placements.ToMatrix(item2) * Placements.ToMatrix(item1).Inverse();
    }

    private static long? FindTransformOperatorId(StepModel model, long relationId)
    {
        StepInstance? inst = model.Resolve(relationId);

        // The transformation lives on the REPRESENTATION_RELATIONSHIP_WITH_TRANSFORMATION record.
        IEnumerable<StepSimpleRecord> records = inst switch
        {
            StepComplexInstance complex => complex.Records,
            { } typed => typed.Entity.Records,
            _ => [],
        };

        foreach (StepSimpleRecord rec in records)
        {
            if (rec.Keyword == "REPRESENTATION_RELATIONSHIP_WITH_TRANSFORMATION" &&
                rec.Parameters.Count > 0 &&
                rec.Parameters[0] is StepReference tr)
            {
                return tr.Id;
            }
        }

        return null;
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
