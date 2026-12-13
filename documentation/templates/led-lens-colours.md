# LED lens colours

An LED's lens takes the colour of its emitters. A multi-colour LED's lens is striped, one band
per colour. A white (phosphor-converted) emitter keeps the phosphor's yellow, including a white
band in a multi-colour part. [`ChipLed`](chip-led.md) and [`PlccLed`](plcc-led.md) follow this
rule through their `Emitters` property. Hand-built bodies use the same rule through
`LedLensBands.Split`.

![A 5050 RGB LED with a striped diffused lens](images/rgb-plcc-lens.png)

## Emitters

`Emitters` lists the emitters' colours, as `LedColour` values, in the order they sit across the
lens. Leave it out (null) and the lens keeps its plain `Fill` colour: `ClearLens`, `DiffusedLens`
or `Phosphor`.

| `LedColour` | Lens colour |
| --- | --- |
| `Red`, `Orange`, `Amber`, `Yellow`, `YellowGreen`, `Green`, `Blue` | The palette's `LedRed` … `LedBlue` |
| `Violet`, `Ultraviolet` | `LedViolet` |
| `Infrared` | `LedInfrared`: nearly black |
| `White` | `Phosphor` |

- **One colour**, or several the same, tints the whole lens. A dual-green part has a plain green
  lens.
- **Several colours** split the lens into bands across its longer side, seen from above: from
  −X to +X, or from +Y to −Y where the lens is longer along Y (X when the sides are equal).
  Where the dice sit along the other axis, as they often do under a square or round lens, set
  `EmitterAxis` to `LedEmitterAxis.X` or `LedEmitterAxis.Y`. Each axis keeps its own order,
  −X to +X and +Y to −Y, so the axis changes only which way the bands run. `EmitterAxis` is
  ignored without `Emitters`. Each emitter has an equal share.
  Neighbouring emitters that look the same share one band, so green, green, red gives a green
  band two thirds of the lens. The bands are bodies `lens1`, `lens2`, … in order. With one
  band the body keeps the name `lens`.

<!-- example: RgbPlccLens -->
```csharp
// A 5050 RGB LED: a diffused lens striped red, green and blue from left to right.
PlccLed led = PlccLed.Standard("5050") with
{
    Fill = LedFill.Diffused,
    Emitters = [LedColour.Red, LedColour.Green, LedColour.Blue],
};
ComponentModel model = led.Build();
```

![An amber 0603 chip LED](images/amber-chip-led.png)

<!-- example: AmberChipLed -->
```csharp
// An amber 0603 chip LED: its clear lens takes a translucent amber tint.
ChipLed led = ChipLed.Standard("0603") with { Emitters = [LedColour.Amber] };
ComponentModel model = led.Build();
```

## How the fill tints the colour

`Palette.LedLens(colour, fill)` gives the appearance of one emitter's colour under a lens of
`fill`:

| Fill | Appearance |
| --- | --- |
| `Clear` | The emitter's colour, `LedClearTransparency` transparent (default 0.45) |
| `Diffused` | The colour mixed `LedDiffusedWhitening` toward white (default 0.3), so it looks milky, and `LedDiffusedTransparency` transparent (default 0.15) |
| `Phosphor` | `Phosphor`, whatever the emitter |
| `None` | No lens: refused |

Every value is a palette property, so a caller can change any of them:

```csharp
// Opaque lens tints, for a viewer that does not show transparency well.
var options = new ComponentBuildOptions(Palette: Palette.Default with { LedClearTransparency = 0, LedDiffusedTransparency = 0 });
```

Transparency is written to STEP as a `SURFACE_STYLE_TRANSPARENT` beside the colour. This is the
ISO 10303-46 style that AP214 edition 3 and AP242 define. A reader that does not support it
shows the colour opaque. The renders in these documents are opaque.

### Viewers that set opacity per body

Altium ignores `SURFACE_STYLE_TRANSPARENT` and sets opacity per 3D body instead. For such a
viewer, split the model into an opaque file and one file per transparency, and give each its
own body with opacity 1 − transparency. From a template, split `ComponentModel.Part.Bodies` by
`Solid.Appearance.Transparency`. From a finished STEP file, use `StepTranslucency.Split` (in
`OriginalCircuit.Mech.STEP.Tessellation`):

```csharp
TranslucencySplit split = StepTranslucency.Split(StepFile.Load("led.step"));
// split.Opaque: the opaque solids (null if there are none).
// split.Translucent: (Transparency, File, Bounds) per distinct transparency.
// split.Note: why a file with translucent solids came back whole, if it did.
```

Each file is the original with the other solids, and their styles, taken out. It keeps the
original's products, placements, units and entity ids, so it lands in the same place.
`Bounds` is the translucent solids' world-space box, measured on their mesh. A file with
nothing translucent comes back as it is. A file whose structure the split cannot follow comes
back whole as the opaque part, with a `Note`, rather than failing.

## Hand-built bodies

`LedLensBands.Split(lens, emitters, fill, palette, name, axis)` splits any lens solid by the same
rule, `axis` taking the place of `EmitterAxis`.
It returns the bands as `LensBand(Name, Solid, Appearance, Colour)`, ready to add to a part. Place
the lens where it sits in the part before splitting it, because the bands run across its plan as
placed.

<!-- example: HandBuiltLens -->
```csharp
// A hand-built body's lens, banded by the same rule as the templates': a red and green
// dome 3.0 long, with a white body under it.
Solid dome = Feature.Extrude(
    Profile.Begin(new Vec2(1.5, 0)).ArcThrough(new Vec2(0, 1.0), new Vec2(-1.5, 0)).Close(),
    Workplane.XZ, 2.0, new ExtrudeOptions(Name: "lens")).Translated(new Vec3(0, 1.0, 0));
Part part = new Part("BICOLOUR-DOME")
    .Add("body", Primitives.Box(new Vec3(-1.5, -1.0, -0.5), new Vec3(1.5, 1.0, 0)), Palette.Default.LedHousing);
foreach (LensBand band in LedLensBands.Split(dome, [LedColour.Red, LedColour.Green], LedFill.Clear))
{
    part = part.Add(band.Name, band.Solid, band.Appearance);
}
```

## What is refused

- An empty `Emitters` list.
- `Emitters` on a `PlccLed` with `Fill = LedFill.None`: there is no lens to colour.
