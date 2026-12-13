using OriginalCircuit.Mech.STEP.Core;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Schema;

namespace OriginalCircuit.Mech.STEP.Tessellation;

/// <summary>The translucent solids of a STEP file that share one transparency, as their own file.</summary>
/// <param name="Transparency">Their transparency, 0–1 (rounded to six places).</param>
/// <param name="File">A STEP file holding only those solids, placed and styled as in the original.</param>
/// <param name="Bounds">Their world-space bounds, measured on their mesh.</param>
public sealed record TranslucentStep(double Transparency, StepFile File, Box3 Bounds);

/// <summary>A STEP file split by translucency (<see cref="StepTranslucency.Split"/>).</summary>
/// <param name="Opaque">The opaque solids, or the whole file when it was not split; null when every solid is translucent.</param>
/// <param name="Translucent">One file per distinct transparency, least transparent first; empty when nothing was split off.</param>
/// <param name="Note">Why the file was returned whole, when it holds translucent solids but could not be split; else null.</param>
public sealed record TranslucencySplit(StepFile? Opaque, IReadOnlyList<TranslucentStep> Translucent, string? Note = null);

/// <summary>
/// Splits a STEP file's solids by translucency, for a consumer (such as Altium) that ignores
/// <c>SURFACE_STYLE_TRANSPARENT</c> and sets opacity per body instead.
/// </summary>
/// <remarks>
/// A solid is any <c>SOLID_MODEL</c> (such as a <c>MANIFOLD_SOLID_BREP</c>) or
/// <c>SHELL_BASED_SURFACE_MODEL</c> listed in a representation's items. Its transparency is that
/// of its own style, or else the one transparency shared by every styled face in it (see
/// <see cref="ColorResolver"/>). Each output is the original file with the other solids taken
/// out of their representations, their styles taken out of the presentation, and whatever is
/// then no longer reachable from the file's roots deleted. Everything else (products,
/// placements, units, the remaining styles, entity ids) is kept as it was, so each file lands
/// where the original does.
/// </remarks>
public static class StepTranslucency
{
    /// <summary>
    /// Splits <paramref name="file"/> by translucency. A file with no translucent solids is
    /// returned as it is (the same instance) as the opaque part. A file whose structure the split
    /// does not understand is returned whole as the opaque part, with a <see cref="TranslucencySplit.Note"/>,
    /// rather than throwing. The input is not changed.
    /// </summary>
    public static TranslucencySplit Split(StepFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        try
        {
            return SplitCore(file);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return new TranslucencySplit(file, [], $"Not split: {ex.Message}");
        }
    }

    private static TranslucencySplit SplitCore(StepFile file)
    {
        var model = new StepModel(file);
        var colours = new ColorResolver(model);

        // The solids, each with the representations listing it and its transparency.
        var reps = new Dictionary<long, List<long>>();   // representation id → its solid items
        var solids = new Dictionary<long, double>();      // solid id → transparency
        foreach (Representation rep in model.OfType<Representation>())
        {
            List<long> items = [.. ItemRefs(rep.Entity).Where(id => model.Resolve(id) is SolidModel or ShellBasedSurfaceModel)];
            if (items.Count == 0)
            {
                continue;
            }

            if (rep.Entity.IsComplex)
            {
                throw new NotSupportedException($"the representation #{rep.Id} holding solids is a complex instance.");
            }

            reps[rep.Id] = items;
            foreach (long s in items)
            {
                solids.TryAdd(s, 0);
            }
        }

        var reach = new Dictionary<long, HashSet<long>>();
        foreach (long s in solids.Keys.ToList())
        {
            reach[s] = Reachable(file, [s]);
            solids[s] = TransparencyOf(model, colours, s, reach[s]);
        }

        List<double> classes = [.. solids.Values.Where(t => t > 0).Distinct().Order()];
        if (classes.Count == 0)
        {
            return new TranslucencySplit(file, []);
        }

        HashSet<long> roots = Roots(file);
        StepFile? opaque = solids.Values.Any(t => t == 0) ? Keep(file, roots, reps, reach, solids, 0) : null;
        List<TranslucentStep> translucent = [.. classes.Select(t =>
        {
            StepFile part = Keep(file, roots, reps, reach, solids, t);
            return new TranslucentStep(t, part, Bounds(part));
        })];
        return new TranslucencySplit(opaque, translucent);
    }

    /// <summary>A copy of the file keeping only the solids of transparency <paramref name="keep"/>.</summary>
    private static StepFile Keep(StepFile original, HashSet<long> roots, Dictionary<long, List<long>> reps,
        Dictionary<long, HashSet<long>> reach, Dictionary<long, double> solids, double keep)
    {
        StepFile file = StepFile.Parse(original.ToText());
        HashSet<long> dropped = [.. solids.Where(s => s.Value != keep).Select(s => s.Key)];
        HashSet<long> kept = [.. reach.Where(r => !dropped.Contains(r.Key)).SelectMany(r => r.Value)];
        HashSet<long> gone = [.. reach.Where(r => dropped.Contains(r.Key)).SelectMany(r => r.Value).Where(id => !kept.Contains(id))];

        // Take the dropped solids out of their representations.
        foreach ((long rep, List<long> items) in reps)
        {
            StepEntity e = file.GetEntity(rep)!;
            var list = (StepList)e.Parameters[1];
            e.SetParameter(1, new StepList([.. list.Items.Where(v => v is not StepReference r || !dropped.Contains(r.Id))]));
        }

        // The styles of what has gone, and anything else pointing only at it, go too.
        HashSet<long> removed = [.. dropped];
        foreach (StepEntity e in file.Entities)
        {
            if (e.Keyword.EndsWith("STYLED_ITEM", StringComparison.Ordinal) && !e.IsComplex
                && e.Parameters.Count > 2 && e.Parameters[2] is StepReference item && gone.Contains(item.Id))
            {
                removed.Add(e.Id);
            }
        }

        var orphaned = new List<long>();
        foreach (StepEntity e in file.Entities)
        {
            if (removed.Contains(e.Id) || reps.ContainsKey(e.Id))
            {
                continue;
            }

            bool emptied = false;
            for (int i = 0; i < e.Parameters.Count && !e.IsComplex; i++)
            {
                StepValue p = e.Parameters[i];
                if (p is StepReference r && removed.Contains(r.Id))
                {
                    // A direct reference: a root that exists for the removed item goes with it.
                    if (!roots.Contains(e.Id))
                    {
                        throw new NotSupportedException($"#{e.Id} ({e.Keyword}) refers directly to #{r.Id}, which is split off.");
                    }

                    emptied = true;
                }
                else if (p is StepList list && list.Items.Any(v => v is StepReference lr && removed.Contains(lr.Id)))
                {
                    var rest = new StepList([.. list.Items.Where(v => v is not StepReference lr || !removed.Contains(lr.Id))]);
                    e.SetParameter(i, rest);
                    emptied |= rest.Items.Count == 0;
                }
            }

            if (emptied)
            {
                if (!roots.Contains(e.Id))
                {
                    throw new NotSupportedException($"#{e.Id} ({e.Keyword}) would be left with nothing in it.");
                }

                orphaned.Add(e.Id);
            }
        }

        foreach (long id in removed.Concat(orphaned))
        {
            file.RemoveEntity(id);
        }

        // Delete whatever the file's roots no longer reach.
        HashSet<long> live = Reachable(file, [.. roots.Where(file.ContainsEntity)]);
        foreach (long id in file.Entities.Select(e => e.Id).Where(id => !live.Contains(id)).ToList())
        {
            file.RemoveEntity(id);
        }

        return file;
    }

    /// <summary>A solid's transparency: its own style's, else that shared by all its styled faces, else 0.</summary>
    private static double TransparencyOf(StepModel model, ColorResolver colours, long solid, HashSet<long> parts)
    {
        if (colours.ColorFor(solid) is { } own)
        {
            return Math.Round(1 - own.A, 6);
        }

        List<double> faces = [.. parts.Where(id => id != solid).Select(colours.ColorFor).OfType<Rgba>().Select(c => Math.Round(1 - c.A, 6)).Distinct()];
        return faces.Count == 1 ? faces[0] : 0;
    }

    /// <summary>The entities nothing refers to: the file's roots.</summary>
    private static HashSet<long> Roots(StepFile file)
    {
        var referenced = new HashSet<long>();
        foreach (StepEntity e in file.Entities)
        {
            foreach (long id in RefsOf(e))
            {
                referenced.Add(id);
            }
        }

        return [.. file.Entities.Select(e => e.Id).Where(id => !referenced.Contains(id))];
    }

    private static HashSet<long> Reachable(StepFile file, IEnumerable<long> from)
    {
        var seen = new HashSet<long>();
        var stack = new Stack<long>(from);
        while (stack.Count > 0)
        {
            long id = stack.Pop();
            if (!seen.Add(id) || file.GetEntity(id) is not { } e)
            {
                continue;
            }

            foreach (long next in RefsOf(e))
            {
                stack.Push(next);
            }
        }

        return seen;
    }

    private static IEnumerable<long> ItemRefs(StepEntity rep) =>
        rep.Parameters.Count > 1 && rep.Parameters[1] is StepList items ? items.Items.OfType<StepReference>().Select(r => r.Id) : [];

    private static IEnumerable<long> RefsOf(StepEntity e) => e.Records.SelectMany(r => r.Parameters).SelectMany(Refs);

    private static IEnumerable<long> Refs(StepValue v) => v switch
    {
        StepReference r => [r.Id],
        StepList l => l.Items.SelectMany(Refs),
        StepTypedValue t => t.Parameters.SelectMany(Refs),
        _ => [],
    };

    /// <summary>The world-space bounds of a file's meshed solids.</summary>
    private static Box3 Bounds(StepFile file)
    {
        SceneNode scene = new Tessellator(new StepModel(file)).TessellateScene();
        Box3 box = Box3.Empty;
        void Walk(SceneNode node, Matrix4 parent)
        {
            Matrix4 world = parent * node.Transform;
            if (node.Mesh is { } mesh)
            {
                foreach (Vec3 p in mesh.Positions)
                {
                    box = box.Union(world.TransformPoint(p));
                }
            }

            foreach (SceneNode child in node.Children)
            {
                Walk(child, world);
            }
        }

        Walk(scene, Matrix4.Identity);
        return box;
    }
}
