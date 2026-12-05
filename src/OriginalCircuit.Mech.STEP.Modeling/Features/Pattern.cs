using OriginalCircuit.Mech.STEP.Geometry;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>Repeats a solid in a row or around an axis (pins, leads, balls).</summary>
public static class Pattern
{
    /// <summary>
    /// <paramref name="count"/> copies of <paramref name="solid"/>, the first in place and each next
    /// one moved by a further <paramref name="step"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A count below 1.</exception>
    public static IReadOnlyList<Solid> Linear(Solid solid, Vec3 step, int count)
    {
        ArgumentNullException.ThrowIfNull(solid);
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        return [.. Enumerable.Range(0, count).Select(i => i == 0 ? solid : solid.Translated(step * i))];
    }

    /// <summary>
    /// A grid of copies: <paramref name="countA"/> along <paramref name="stepA"/> by
    /// <paramref name="countB"/> along <paramref name="stepB"/>, row by row (a BGA ball array).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A count below 1.</exception>
    public static IReadOnlyList<Solid> Grid(Solid solid, Vec3 stepA, int countA, Vec3 stepB, int countB)
    {
        ArgumentNullException.ThrowIfNull(solid);
        ArgumentOutOfRangeException.ThrowIfLessThan(countA, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(countB, 1);
        var result = new List<Solid>(countA * countB);
        for (int j = 0; j < countB; j++)
        {
            for (int i = 0; i < countA; i++)
            {
                result.Add(i == 0 && j == 0 ? solid : solid.Translated((stepA * i) + (stepB * j)));
            }
        }

        return result;
    }

    /// <summary>
    /// <paramref name="count"/> copies of <paramref name="solid"/> turned about the axis through
    /// <paramref name="axisPoint"/> along <paramref name="axisDirection"/>, the first in place.
    /// Without <paramref name="total"/> (or with a full turn) the copies are spread evenly round
    /// the whole circle; otherwise the last copy is turned by exactly <paramref name="total"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A count below 1.</exception>
    public static IReadOnlyList<Solid> Circular(Solid solid, Vec3 axisPoint, Vec3 axisDirection, int count, Angle? total = null)
    {
        ArgumentNullException.ThrowIfNull(solid);
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        double span = total?.Radians ?? 2 * System.Math.PI;
        bool fullTurn = System.Math.Abs(System.Math.Abs(span) - (2 * System.Math.PI)) <= 1e-12;
        double step = fullTurn || count == 1 ? span / count : span / (count - 1);
        return [.. Enumerable.Range(0, count).Select(i => i == 0 ? solid : solid.Rotated(axisPoint, axisDirection, Angle.Rad(step * i)))];
    }
}
