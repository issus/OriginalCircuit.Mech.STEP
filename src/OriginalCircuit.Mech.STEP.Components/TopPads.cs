using System.Globalization;
using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>
/// A piece of exposed metal on a package's top, such as the drain clip of a top-cooled DFN
/// (onsemi Dual Cool): a rectangle <paramref name="Width"/> (X) × <paramref name="Length"/> (Y)
/// centred at (<paramref name="X"/>, <paramref name="Y"/>) from the body's centre, seen from above.
/// </summary>
/// <param name="X">Its centre's X.</param>
/// <param name="Y">Its centre's Y.</param>
/// <param name="Width">Its size along X.</param>
/// <param name="Length">Its size along Y.</param>
public sealed record TopPad(double X, double Y, double Width, double Length)
{
    /// <summary>The radius rounding its corners in plan (default 0: square).</summary>
    public double CornerRadius { get; init; }
}

/// <summary>Sets <see cref="TopPad"/>s into a moulded body's top.</summary>
internal static class TopMetal
{
    /// <summary>Rejects top pads that would cover the pin-1 band from <paramref name="min"/> to <paramref name="max"/>.</summary>
    public static void CheckClearOf(string family, IReadOnlyList<TopPad>? pads, Vec2 min, Vec2 max)
    {
        foreach ((TopPad p, int i) in (pads ?? []).Select((p, i) => (p, i)))
        {
            if (p.X - (p.Width / 2) < max.X && p.X + (p.Width / 2) > min.X && p.Y - (p.Length / 2) < max.Y && p.Y + (p.Length / 2) > min.Y)
            {
                throw new ArgumentException($"{family}: top pad {i + 1} would cover the pin-1 mark.");
            }
        }
    }

    /// <summary>
    /// Cuts each pad's outline into <paramref name="body"/>'s top at <paramref name="top"/>,
    /// <paramref name="depth"/> deep, and returns the pads as solids filling the cuts and standing
    /// <paramref name="proud"/> above the top. Each pad must lie on the flat of the top,
    /// within ±<paramref name="halfX"/> × ±<paramref name="halfY"/>, and clear of the others.
    /// </summary>
    public static (Solid Body, List<Solid> Pads) Apply(string family, Solid body, IReadOnlyList<TopPad> pads, double top, double depth, double proud,
        double halfX, double halfY)
    {
        var outlines = new List<Profile>();
        for (int i = 0; i < pads.Count; i++)
        {
            TopPad p = pads[i];
            string which = string.Create(CultureInfo.InvariantCulture, $"{family}: top pad {i + 1} ({p.Width} × {p.Length} at {p.X}, {p.Y})");
            if (!(p.Width > 0) || !(p.Length > 0) || p.CornerRadius < 0 || !(p.CornerRadius < Math.Min(p.Width, p.Length) / 2))
            {
                throw new ArgumentException($"{which} needs a positive size and a corner radius under half its smaller side.");
            }

            if (p.X - (p.Width / 2) < -halfX - 1e-9 || p.X + (p.Width / 2) > halfX + 1e-9 || p.Y - (p.Length / 2) < -halfY - 1e-9 || p.Y + (p.Length / 2) > halfY + 1e-9)
            {
                throw new ArgumentException($"{which} must lie on the flat of the top, within {2 * halfX:0.###} × {2 * halfY:0.###}.");
            }

            Vec2 centre = new(p.X, p.Y);
            Profile outline = p.CornerRadius > 0 ? Profile.RoundedRect(p.Width, p.Length, p.CornerRadius, centre) : Profile.Rect(p.Width, p.Length, centre);
            foreach ((Profile other, int j) in outlines.Select((o, j) => (o, j)))
            {
                if (Profile.Boolean(outline, other, ProfileBooleanOp.Intersect).Count > 0)
                {
                    throw new ArgumentException($"{which} overlaps top pad {j + 1}.");
                }
            }

            outlines.Add(outline);
        }

        var solids = new List<Solid>();
        foreach (Profile outline in outlines)
        {
            body = body.Subtract(Feature.Extrude(outline, Workplane.XY.Offset(top - depth), depth + 0.05, new ExtrudeOptions(Name: "top pad")));
            solids.Add(Feature.Extrude(outline, Workplane.XY.Offset(top - depth), depth + proud, new ExtrudeOptions(Name: "top pad")));
        }

        return (body, solids);
    }

    /// <summary>Adds the pads to the part as bodies "top pad" (or "top pad 1", "top pad 2", …).</summary>
    public static Part Add(Part part, List<Solid> pads, Appearance finish)
    {
        for (int k = 0; k < pads.Count; k++)
        {
            part = part.Add(pads.Count == 1 ? "top pad" : string.Create(CultureInfo.InvariantCulture, $"top pad {k + 1}"), pads[k], finish);
        }

        return part;
    }
}
