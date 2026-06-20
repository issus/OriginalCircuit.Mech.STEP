using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Schema;

namespace OriginalCircuit.Mech.STEP.Assembly;

/// <summary>
/// One placed occurrence of a component in an assembly tree: the component's product
/// definition together with its accumulated world-space transform. A component used several
/// times (e.g. a lead repeated across a package) yields several occurrences.
/// </summary>
public sealed class AssemblyOccurrence
{
    private readonly List<AssemblyOccurrence> _children = [];

    internal AssemblyOccurrence(
        ProductDefinition component,
        Matrix4 worldTransform,
        NextAssemblyUsageOccurrence? usage,
        AssemblyOccurrence? parent,
        int depth)
    {
        Component = component;
        WorldTransform = worldTransform;
        Usage = usage;
        Parent = parent;
        Depth = depth;
    }

    /// <summary>The product definition placed at this occurrence.</summary>
    public ProductDefinition Component { get; }

    /// <summary>The accumulated local→world transform for this occurrence.</summary>
    public Matrix4 WorldTransform { get; }

    /// <summary>The usage edge that introduced this occurrence, or null for a root.</summary>
    public NextAssemblyUsageOccurrence? Usage { get; }

    /// <summary>The parent occurrence, or null for a root.</summary>
    public AssemblyOccurrence? Parent { get; }

    /// <summary>Depth in the tree (0 for roots).</summary>
    public int Depth { get; }

    /// <summary>Child occurrences directly contained by this one.</summary>
    public IReadOnlyList<AssemblyOccurrence> Children => _children;

    /// <summary>True if this occurrence has no children (a placed leaf part).</summary>
    public bool IsLeaf => _children.Count == 0;

    internal void AddChild(AssemblyOccurrence child) => _children.Add(child);

    /// <summary>Enumerates this occurrence and all descendants (depth-first, pre-order).</summary>
    public IEnumerable<AssemblyOccurrence> DescendantsAndSelf()
    {
        yield return this;
        foreach (AssemblyOccurrence child in _children)
        {
            foreach (AssemblyOccurrence d in child.DescendantsAndSelf())
            {
                yield return d;
            }
        }
    }

    /// <inheritdoc/>
    public override string ToString() => $"{Component.Id_ ?? Component.Keyword} @ depth {Depth}";
}
