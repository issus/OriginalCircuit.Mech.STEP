using OriginalCircuit.Mech.STEP.Core;
using OriginalCircuit.Mech.STEP.Schema;

namespace OriginalCircuit.Mech.STEP.Tessellation;

/// <summary>
/// Resolves AP214 presentation colours. Walks every <c>STYLED_ITEM</c> through
/// <c>PRESENTATION_STYLE_ASSIGNMENT → SURFACE_STYLE_USAGE → SURFACE_SIDE_STYLE →
/// SURFACE_STYLE_FILL_AREA → FILL_AREA_STYLE → FILL_AREA_STYLE_COLOUR → COLOUR_RGB</c> and maps
/// the styled item (a face, or the whole solid for a body colour) to its colour.
/// </summary>
public sealed class ColorResolver
{
    private readonly StepModel _model;
    private readonly Dictionary<long, (Rgba Color, string? Name)> _byStyledItem = new();

    /// <summary>Builds the colour map for a model.</summary>
    public ColorResolver(StepModel model)
    {
        _model = model;
        foreach (StyledItem styled in model.OfType<StyledItem>())
        {
            if (styled.Item is not { } item)
            {
                continue;
            }

            if (ResolveColor(styled.Styles) is { } resolved)
            {
                _byStyledItem[item.Id] = resolved;
            }
        }
    }

    /// <summary>The colour assigned to the entity with the given id, or null if none.</summary>
    public Rgba? ColorFor(long entityId) =>
        _byStyledItem.TryGetValue(entityId, out (Rgba Color, string? Name) v) ? v.Color : null;

    /// <summary>
    /// The name of the <c>COLOUR_RGB</c> assigned to the entity, or null if none. AP214 exporters
    /// commonly name presentation colours by material ("Gold Plating", "Steel - Satin", "Nylon 6-6"),
    /// which is the only metal-vs-dielectric signal a downstream PBR mapping has to work from.
    /// </summary>
    public string? NameFor(long entityId) =>
        _byStyledItem.TryGetValue(entityId, out (Rgba Color, string? Name) v) ? v.Name : null;

    private (Rgba Color, string? Name)? ResolveColor(IReadOnlyList<PresentationStyleAssignment> styles)
    {
        foreach (PresentationStyleAssignment psa in styles)
        {
            foreach (StepValue styleSel in psa.Styles)
            {
                if (Deref<SurfaceStyleUsage>(styleSel) is not { } usage)
                {
                    continue;
                }

                if (Deref<SurfaceSideStyle>(usage.Style) is not { } sideStyle)
                {
                    continue;
                }

                foreach (StepValue s in sideStyle.Styles)
                {
                    if (Deref<SurfaceStyleFillArea>(s) is not { } fillStyleUsage ||
                        fillStyleUsage.FillArea is not { } fillArea)
                    {
                        continue;
                    }

                    foreach (StepValue f in fillArea.FillStyles)
                    {
                        if (Deref<FillAreaStyleColour>(f) is { FillColour: ColourRgb rgb })
                        {
                            return (new Rgba(rgb.Red, rgb.Green, rgb.Blue), rgb.Name);
                        }
                    }
                }
            }
        }

        return null;
    }

    private T? Deref<T>(StepValue? value)
        where T : StepInstance =>
        value is StepReference r ? _model.Resolve<T>(r.Id) : null;
}
