using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components;

/// <summary>
/// The colours templates paint their bodies with. Replace any entry with <c>with</c>:
/// <c>Palette.Default with { Epoxy = Appearance.FromHex("#202020") }</c>.
/// </summary>
public sealed record Palette
{
    /// <summary>The default colours.</summary>
    public static Palette Default { get; } = new();

    /// <summary>Black moulding compound.</summary>
    public Appearance Epoxy { get; init; } = Appearance.FromHex("#1C1C1C", "black epoxy");

    /// <summary>Matte tin plating on leads and terminations.</summary>
    public Appearance Tin { get; init; } = Appearance.FromHex("#C8CACC", "matte tin");

    /// <summary>Gold-flashed lands.</summary>
    public Appearance Gold { get; init; } = Appearance.FromHex("#D4AF37", "gold flash");

    /// <summary>Silver-plated lead frames.</summary>
    public Appearance Silver { get; init; } = Appearance.FromHex("#D9DBDE", "silver plating");

    /// <summary>Bare copper (windings).</summary>
    public Appearance Copper { get; init; } = Appearance.FromHex("#B87333", "copper");

    /// <summary>
    /// The pin-1 mark on moulded tops, dimple or dot. White rather than a true laser grey, so the
    /// mark stands out in documentation renders.
    /// </summary>
    public Appearance Marking { get; init; } = Appearance.FromHex("#F2F2F2", "white marking");

    /// <summary>Printed polarity bands on diodes and capacitors.</summary>
    public Appearance Band { get; init; } = Appearance.FromHex("#B8B8B8", "printed band");

    /// <summary>MLCC ceramic.</summary>
    public Appearance Ceramic { get; init; } = Appearance.FromHex("#B9A47E", "X7R ceramic");

    /// <summary>Alumina substrate of chip resistors and arrays.</summary>
    public Appearance Alumina { get; init; } = Appearance.FromHex("#F1EFE8", "alumina");

    /// <summary>The overcoat of chip resistors.</summary>
    public Appearance Overcoat { get; init; } = Appearance.FromHex("#151515", "black overcoat");

    /// <summary>Ferrite (inductor cores, chip inductors).</summary>
    public Appearance Ferrite { get; init; } = Appearance.FromHex("#4B4B4F", "ferrite");

    /// <summary>Laminate substrate of LGA and BGA packages.</summary>
    public Appearance Substrate { get; init; } = Appearance.FromHex("#3E5B3A", "BT substrate");

    /// <summary>Bare silicon: the exposed die of flip-chip and wafer-level packages.</summary>
    public Appearance Silicon { get; init; } = Appearance.FromHex("#4A505C", "silicon");

    /// <summary>Tantalum capacitor moulding.</summary>
    public Appearance Tantalum { get; init; } = Appearance.FromHex("#D8A31A", "tantalum yellow");

    /// <summary>Aluminium electrolytic can.</summary>
    public Appearance Aluminium { get; init; } = Appearance.FromHex("#C9CDD2", "aluminium can");

    /// <summary>The polarity marking printed on an electrolytic can's top.</summary>
    public Appearance CanMarking { get; init; } = Appearance.FromHex("#1A1A1A", "can marking");

    /// <summary>
    /// The polarity mark printed on an SMD electrolytic's top, where it differs from the vent's
    /// <see cref="CanMarking"/> (red on some makers' parts); null (the default) prints it in
    /// <see cref="CanMarking"/>.
    /// </summary>
    public Appearance? PolarityMark { get; init; }

    /// <summary>The plastic seat plate under an electrolytic can.</summary>
    public Appearance SeatPlate { get; init; } = Appearance.FromHex("#2A2A2A", "seat plate");

    /// <summary>The printed sleeve over a radial electrolytic's can.</summary>
    public Appearance Sleeve { get; init; } = Appearance.FromHex("#1F2329", "black sleeve");

    /// <summary>The polarity stripe printed on a radial electrolytic's sleeve, on the cathode side.</summary>
    public Appearance SleeveStripe { get; init; } = Appearance.FromHex("#A9AEB4", "polarity stripe");

    /// <summary>The rubber seal in the base of a radial electrolytic.</summary>
    public Appearance Rubber { get; init; } = Appearance.FromHex("#2B2B2B", "rubber seal");

    /// <summary>The ceramic base of crystal and oscillator packages.</summary>
    public Appearance CeramicPackage { get; init; } = Appearance.FromHex("#242424", "black ceramic");

    /// <summary>The seam-welded metal lid of crystal and oscillator packages.</summary>
    public Appearance Lid { get; init; } = Appearance.FromHex("#C3C2BC", "nickel lid");

    /// <summary>The pin-1 mark on a metal lid: dark, so it shows against the metal.</summary>
    public Appearance LidMarking { get; init; } = Appearance.FromHex("#3A3A3A", "lid marking");

    /// <summary>The white moulded housing of PLCC and EMC LEDs.</summary>
    public Appearance LedHousing { get; init; } = Appearance.FromHex("#F4F4F0", "white housing");

    /// <summary>The phosphor-filled silicone in a white LED's reflector cavity.</summary>
    public Appearance Phosphor { get; init; } = Appearance.FromHex("#F2C14E", "phosphor");

    /// <summary>A clear silicone fill in an LED's reflector cavity.</summary>
    public Appearance ClearLens { get; init; } = Appearance.FromHex("#D6E2E8", "clear silicone");

    /// <summary>A diffused (milky) silicone fill in an LED's reflector cavity.</summary>
    public Appearance DiffusedLens { get; init; } = Appearance.FromHex("#E9ECEA", "diffused silicone");

    /// <summary>The laminate substrate of a chip LED.</summary>
    public Appearance LedSubstrate { get; init; } = Appearance.FromHex("#EFE9D8", "white laminate");

    /// <summary>The glass body of a MELF diode: translucent amber.</summary>
    public Appearance Glass { get; init; } = Appearance.FromHex("#C9822B", "amber glass") with { Transparency = 0.4 };

    /// <summary>A printed cathode mark on an LED: green, so it shows on a white housing.</summary>
    public Appearance CathodeMark { get; init; } = Appearance.FromHex("#2E8B57", "cathode mark");

    /// <summary>The ceramic former of a wire-wound chip inductor.</summary>
    public Appearance CoilCore { get; init; } = Appearance.FromHex("#ECEBE6", "ceramic core");

    /// <summary>The resin coated over the top of a wire-wound chip inductor, its pick-up face.</summary>
    public Appearance CoilCoat { get; init; } = Appearance.FromHex("#5C5E62", "resin top coat");

    /// <summary>Enamelled copper winding wire.</summary>
    public Appearance MagnetWire { get; init; } = Appearance.FromHex("#D4A64A", "enamelled wire");

    /// <summary>Red-enamelled magnet wire, as RF transformers' multifilar windings are coloured.</summary>
    public Appearance EnamelRed { get; init; } = Appearance.FromHex("#A8322D", "red enamelled wire");

    /// <summary>Green-enamelled magnet wire.</summary>
    public Appearance EnamelGreen { get; init; } = Appearance.FromHex("#2F7A45", "green enamelled wire");

    /// <summary>The white plastic base an RF transformer's core is glued to.</summary>
    public Appearance PlasticBase { get; init; } = Appearance.FromHex("#ECE9E2", "white plastic base");

    /// <summary>The adhesive that holds an RF transformer's core to its base: red epoxy.</summary>
    public Appearance CoreAdhesive { get; init; } = Appearance.FromHex("#B5352B", "red adhesive");

    /// <summary>A flat pick-and-place cap ("top hat") on an RF transformer's core.</summary>
    public Appearance TopHat { get; init; } = Appearance.FromHex("#3C2E28", "top hat");

    /// <summary>A red LED emitter's lens colour (opaque; <see cref="LedLens"/> tints it by fill).</summary>
    public Appearance LedRed { get; init; } = Appearance.FromHex("#D8261E", "red");

    /// <summary>An orange LED emitter's lens colour.</summary>
    public Appearance LedOrange { get; init; } = Appearance.FromHex("#F26B1D", "orange");

    /// <summary>An amber LED emitter's lens colour.</summary>
    public Appearance LedAmber { get; init; } = Appearance.FromHex("#F5A000", "amber");

    /// <summary>A yellow LED emitter's lens colour.</summary>
    public Appearance LedYellow { get; init; } = Appearance.FromHex("#F2D21B", "yellow");

    /// <summary>A yellow-green LED emitter's lens colour.</summary>
    public Appearance LedYellowGreen { get; init; } = Appearance.FromHex("#A4CF2A", "yellow-green");

    /// <summary>A green LED emitter's lens colour.</summary>
    public Appearance LedGreen { get; init; } = Appearance.FromHex("#1DB24A", "green");

    /// <summary>A blue LED emitter's lens colour.</summary>
    public Appearance LedBlue { get; init; } = Appearance.FromHex("#2356D6", "blue");

    /// <summary>A violet or ultraviolet LED emitter's lens colour.</summary>
    public Appearance LedViolet { get; init; } = Appearance.FromHex("#7A3ED0", "violet");

    /// <summary>An infrared LED emitter's lens colour: nearly black.</summary>
    public Appearance LedInfrared { get; init; } = Appearance.FromHex("#231D24", "infrared");

    /// <summary>How transparent a clear lens's tint is, 0–1 (0 for an opaque tint).</summary>
    public double LedClearTransparency { get; init; } = 0.5;

    /// <summary>How transparent a diffused lens's tint is, 0–1 (0 for an opaque tint).</summary>
    public double LedDiffusedTransparency { get; init; } = 0.25;

    /// <summary>How far a diffused lens's tint is mixed toward white, 0–1: its milkiness.</summary>
    public double LedDiffusedWhitening { get; init; } = 0.3;

    /// <summary>
    /// The lens colour of an LED emitter of <paramref name="colour"/> under a lens of
    /// <paramref name="fill"/>. A white emitter, or a phosphor fill, gives <see cref="Phosphor"/>.
    /// Otherwise a clear lens is the emitter's colour (ultraviolet as violet) made
    /// <see cref="LedClearTransparency"/> transparent, and a diffused one is that colour mixed
    /// <see cref="LedDiffusedWhitening"/> toward white and made <see cref="LedDiffusedTransparency"/>
    /// transparent.
    /// </summary>
    /// <exception cref="ArgumentException">The fill is <see cref="LedFill.None"/>: there is no lens.</exception>
    public Appearance LedLens(LedColour colour, LedFill fill)
    {
        if (fill == LedFill.None)
        {
            throw new ArgumentException("An LED with no fill has no lens to colour.", nameof(fill));
        }

        if (colour == LedColour.White || fill == LedFill.Phosphor)
        {
            return Phosphor;
        }

        Appearance hue = colour switch
        {
            LedColour.Red => LedRed,
            LedColour.Orange => LedOrange,
            LedColour.Amber => LedAmber,
            LedColour.Yellow => LedYellow,
            LedColour.YellowGreen => LedYellowGreen,
            LedColour.Green => LedGreen,
            LedColour.Blue => LedBlue,
            LedColour.Violet or LedColour.Ultraviolet => LedViolet,
            LedColour.Infrared => LedInfrared,
            _ => throw new ArgumentOutOfRangeException(nameof(colour), colour, "Not an LED colour."),
        };

        if (fill == LedFill.Clear)
        {
            return new Appearance(hue.Red, hue.Green, hue.Blue, $"clear {hue.Name} lens") { Transparency = LedClearTransparency };
        }

        double k = LedDiffusedWhitening;
        return new Appearance(hue.Red + ((1 - hue.Red) * k), hue.Green + ((1 - hue.Green) * k), hue.Blue + ((1 - hue.Blue) * k), $"diffused {hue.Name} lens")
        {
            Transparency = LedDiffusedTransparency,
        };
    }
}
