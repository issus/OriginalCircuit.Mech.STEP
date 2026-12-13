using System.Globalization;

namespace OriginalCircuit.Mech.STEP.Modeling;

/// <summary>
/// The visual appearance of a body or face: an RGB colour (components in 0–1), an optional
/// transparency and an optional material name, written to STEP as a <c>STYLED_ITEM</c> colour
/// chain.
/// </summary>
/// <remarks>
/// This is deliberately separate from the tessellation <c>Rgba</c> type: the mesh contract
/// consumed by the external glTF library lives in the Tessellation namespace and must not move.
/// </remarks>
public sealed record Appearance
{
    /// <summary>Creates an appearance from RGB components in the range 0–1.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A component is outside 0–1.</exception>
    public Appearance(double red, double green, double blue, string? name = null)
    {
        Red = Check(red, nameof(red));
        Green = Check(green, nameof(green));
        Blue = Check(blue, nameof(blue));
        Name = name;
    }

    /// <summary>The red component, 0–1.</summary>
    public double Red { get; }

    /// <summary>The green component, 0–1.</summary>
    public double Green { get; }

    /// <summary>The blue component, 0–1.</summary>
    public double Blue { get; }

    /// <summary>An optional material name (e.g. "Matte tin"), written as the style name.</summary>
    public string? Name { get; }

    /// <summary>
    /// How transparent the surface is: 0 opaque (the default), 1 fully transparent. Above 0 it is
    /// written to STEP as a <c>SURFACE_STYLE_TRANSPARENT</c> beside the colour, which readers that
    /// do not show transparency ignore, showing the colour opaque.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is outside 0–1.</exception>
    public double Transparency
    {
        get;
        init => field = value is >= 0 and <= 1 ? value : throw new ArgumentOutOfRangeException(nameof(value), value, "Transparency must be in 0–1.");
    }

    /// <summary>Creates an appearance from 8-bit RGB components.</summary>
    public static Appearance FromBytes(byte red, byte green, byte blue, string? name = null) =>
        new(red / 255.0, green / 255.0, blue / 255.0, name);

    /// <summary>Creates an appearance from a <c>#RRGGBB</c> (or <c>RRGGBB</c>) hex string.</summary>
    /// <exception cref="FormatException">The string is not a 6-digit hex colour.</exception>
    public static Appearance FromHex(string hex, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(hex);
        string h = hex.StartsWith('#') ? hex[1..] : hex;
        if (h.Length != 6 || !int.TryParse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int rgb))
        {
            throw new FormatException($"'{hex}' is not a #RRGGBB colour.");
        }

        return FromBytes((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, name);
    }

    private static double Check(double value, string param) =>
        value is >= 0 and <= 1 ? value : throw new ArgumentOutOfRangeException(param, value, "Colour components must be in 0–1.");

    /// <inheritdoc/>
    public override string ToString() =>
        string.Create(CultureInfo.InvariantCulture,
            $"rgb({Red:0.###}, {Green:0.###}, {Blue:0.###}){(Transparency > 0 ? $" {Transparency:0.###} transparent" : string.Empty)}{(Name is null ? string.Empty : " " + Name)}");
}
