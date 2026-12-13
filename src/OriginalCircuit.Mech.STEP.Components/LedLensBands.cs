using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>The colour an LED emitter gives off, which its lens takes (<see cref="Palette.LedLens"/>).</summary>
public enum LedColour
{
    /// <summary>Red.</summary>
    Red,

    /// <summary>Orange.</summary>
    Orange,

    /// <summary>Amber.</summary>
    Amber,

    /// <summary>Yellow.</summary>
    Yellow,

    /// <summary>Yellow-green.</summary>
    YellowGreen,

    /// <summary>Green.</summary>
    Green,

    /// <summary>Blue.</summary>
    Blue,

    /// <summary>Violet.</summary>
    Violet,

    /// <summary>Ultraviolet: coloured as violet.</summary>
    Ultraviolet,

    /// <summary>Infrared: nearly black.</summary>
    Infrared,

    /// <summary>White (phosphor-converted): the phosphor's yellow.</summary>
    White,
}

/// <summary>The plan axis an LED's emitters sit along, and so the axis its lens's bands run across.</summary>
public enum LedEmitterAxis
{
    /// <summary>Along X: bands from −X to +X.</summary>
    X,

    /// <summary>Along Y: bands from +Y to −Y (top to bottom seen from above, as pins are numbered).</summary>
    Y,
}

/// <summary>One coloured band of an LED's lens, as <see cref="LedLensBands.Split"/> gives it.</summary>
/// <param name="Name">The body name: the lens's name, numbered from 1 when there are several bands.</param>
/// <param name="Solid">The band's solid.</param>
/// <param name="Appearance">Its colour.</param>
/// <param name="Colour">The emitter colour it takes.</param>
public sealed record LensBand(string Name, Solid Solid, Appearance Appearance, LedColour Colour);

/// <summary>
/// Colours an LED's lens by its emitters, so templates and hand-built bodies share one rule:
/// the lens takes its emitters' colour, and a multi-colour LED's lens is striped.
/// </summary>
public static class LedLensBands
{
    /// <summary>
    /// Splits <paramref name="lens"/> into bands, one per run of equal neighbouring colours in
    /// <paramref name="emitters"/> (the emitters in the order they sit across the lens), each
    /// coloured by <see cref="Palette.LedLens"/>. Each emitter has an equal share of the lens
    /// along <paramref name="axis"/>, or by default its longer side seen from above (X when the
    /// sides are equal): −X to +X along X, +Y to −Y along Y.
    /// A run of neighbours that look the same takes its emitters' shares as one band, so one
    /// colour, or several the same, leaves the lens whole and simply coloured.
    /// </summary>
    /// <param name="lens">The lens solid, placed as it will be in the part.</param>
    /// <param name="emitters">The emitters' colours, in order across the lens; at least one.</param>
    /// <param name="fill">What the lens is: clear, diffused or phosphor.</param>
    /// <param name="palette">The colours (default <see cref="Palette.Default"/>).</param>
    /// <param name="name">The lens's body name; several bands are numbered from 1 after it.</param>
    /// <param name="axis">The axis the emitters sit along (default the lens's longer plan side).</param>
    /// <exception cref="ArgumentException">No emitters, or a fill of <see cref="LedFill.None"/>.</exception>
    public static IReadOnlyList<LensBand> Split(Solid lens, IReadOnlyList<LedColour> emitters, LedFill fill, Palette? palette = null, string name = "lens", LedEmitterAxis? axis = null)
    {
        ArgumentNullException.ThrowIfNull(lens);
        ArgumentNullException.ThrowIfNull(emitters);
        palette ??= Palette.Default;
        if (emitters.Count == 0)
        {
            throw new ArgumentException("An LED lens needs at least one emitter colour.", nameof(emitters));
        }

        // Runs of neighbours that look the same (ultraviolet beside violet, any colours under a
        // phosphor fill), each with the emitter slots it spans: [first, end).
        var runs = new List<(LedColour Colour, int First, int End)>();
        for (int i = 0; i < emitters.Count; i++)
        {
            if (runs.Count > 0 && palette.LedLens(runs[^1].Colour, fill) == palette.LedLens(emitters[i], fill))
            {
                runs[^1] = runs[^1] with { End = i + 1 };
            }
            else
            {
                runs.Add((emitters[i], i, i + 1));
            }
        }

        if (runs.Count == 1)
        {
            return [new LensBand(name, lens, palette.LedLens(runs[0].Colour, fill), runs[0].Colour)];
        }

        // Cut across the longer plan side at the runs' boundaries, with boxes reaching well past
        // the lens everywhere else so only the cutting planes are new.
        Box3 b = lens.Bounds;
        bool alongX = axis is { } given ? given == LedEmitterAxis.X : b.Size.X >= b.Size.Y;
        double over = Math.Max(Math.Max(b.Size.X, b.Size.Y), b.Size.Z) + 1;
        double length = alongX ? b.Size.X : b.Size.Y, slot = length / emitters.Count;
        var bands = new List<LensBand>();
        for (int r = 0; r < runs.Count; r++)
        {
            (LedColour colour, int first, int end) = runs[r];
            double s0 = r == 0 ? -over : first * slot, s1 = r == runs.Count - 1 ? length + over : end * slot;
            Vec3 lo, hi;
            if (alongX)
            {
                lo = new Vec3(b.Min.X + s0, b.Min.Y - over, b.Min.Z - over);
                hi = new Vec3(b.Min.X + s1, b.Max.Y + over, b.Max.Z + over);
            }
            else
            {
                lo = new Vec3(b.Min.X - over, b.Max.Y - s1, b.Min.Z - over);
                hi = new Vec3(b.Max.X + over, b.Max.Y - s0, b.Max.Z + over);
            }

            string bandName = name + (r + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
            Solid band = lens.Intersect(Primitives.Box(lo, hi, name: bandName));
            bands.Add(new LensBand(bandName, band, palette.LedLens(colour, fill), colour));
        }

        return bands;
    }

    /// <summary>
    /// Adds <paramref name="lens"/> to <paramref name="part"/>: as one body painted
    /// <paramref name="plain"/> when <paramref name="emitters"/> is null, or as the bands of
    /// <see cref="Split"/> otherwise.
    /// </summary>
    internal static Part AddLens(Part part, Solid lens, IReadOnlyList<LedColour>? emitters, LedFill fill, Palette palette, Appearance plain, LedEmitterAxis? axis) =>
        emitters is null
            ? part.Add("lens", lens, plain)
            : Split(lens, emitters, fill, palette, axis: axis).Aggregate(part, (p, band) => p.Add(band.Name, band.Solid, band.Appearance));
}
