# Chip LEDs: `ChipLed`

Chip LEDs (EIA 0603, 0805, 1206 and their kind): a thin laminate substrate with a termination
wrapped round each end, under a moulded lens. One template covers the three ways they are
mounted:

- **top-emitting**: flat on the board, the lens up;
- **reverse-mount**: upside down, the lens down through a hole in the board so the light comes out
  of its far side;
- **right-angle** (side-view): standing on one long edge, the light along the board.

Each part is built the way these LEDs are made:

- a laminate **substrate** (the drawing's "PC board"), with a plated half-round **castellation**
  in each end, or plain ends;
- two **terminations**: plating wrapped round each end, along the underside, up the end and round
  the castellation, and along the top;
- a moulded **lens** on top: a block with drafted ends, sawn flush with the substrate's sides (or
  drafted all round where it is narrower), or a cylindrical dome; clear, diffused or phosphor;
- **polarity marks**: a dot or band printed on the lens at the cathode end, and a bar or triangle
  printed underneath, or a tab of plating on the cathode's underside termination.

![A 0603 chip LED from six views](images/chip-led-0603.png)

## Mounting and orientation

The template builds the part flat, as it is drawn, then mounts it. Built flat, the origin is the
body's centre and Z = 0 the substrate's underside. `L` runs along X and `W` along Y. Pin 1 is the
cathode (`"K"`), on the left (−X), and pin 2 the anode (`"A"`). Some makers number the anode 1:
with `AnodeFirst = true` the part is turned end for end, so pin 1 is the anode on the left and the
marks are at the right-hand end.

| `Mounting` | On the board | Seating contact | Envelope |
| --- | --- | --- | --- |
| `Top` (the default) | Flat, the lens up | Each termination's band on the underside | L × W × A, from Z = 0 up |
| `Reverse` | Turned over about X: the substrate's lens face on the board, the lens below Z = 0 through a hole | Each termination's band on the lens face (`TopTerminalLength`) | Z from −(A − substrate) to the substrate's thickness |
| `RightAngle` | Stood on the substrate's −Y edge, the lens facing −Y (the front); centred on its overall plan | The plating's C-shaped section at the edge | L × A × W, W standing up |

A reverse-mount part needs a hole in the board under its lens. Its drawing gives the hole's size.

| Body | Contents |
| --- | --- |
| `substrate` | The laminate, with its castellations and any bottom mark |
| `lens` | The moulded lens, with any top mark |
| `pin1`, `pin2` | The terminations: the cathode and the anode (the other way round with `AnodeFirst`) |

Colours come from the palette: `LedSubstrate`, `ClearLens`, `DiffusedLens` or `Phosphor` for the
lens, `CathodeMark` for printed marks, and `Gold` for the terminations.

## Parameters

| Property | Meaning | If omitted |
| --- | --- | --- |
| `Mounting` | `Top`, `Reverse` or `RightAngle` | `Top` |
| `L`, `W` | Length over the terminations (X) and width (Y) | Required |
| `A` | Height built flat: the substrate and the lens | Required |
| `SubstrateThickness` | The substrate's thickness | min(0.5, 0.4A) |
| `TerminalLength` | How far each termination reaches along the underside from its end | Required |
| `TopTerminalLength` | How far each termination reaches along the top (under the lens where they overlap) | `TerminalLength` |
| `NotchDiameter` | The castellation's diameter (0 for plain ends) | min(0.3, 0.35W), less where the terminations are too short for it |
| `CoatThickness` | The terminations' plating thickness | min(0.03, 0.1 × the substrate) |
| `Lens` | `ChipLedLens.Block` or `ChipLedLens.Dome` | `Block` |
| `LensLength` | The lens's length along X where it meets the substrate | max(0.6L, L − 2 × `TerminalLength`) |
| `LensTopLength` | A block lens's length at its top | The base length less 0.2 × the lens's height (a draft of about 6°) |
| `LensWidth` | The lens's width along Y | W: sawn flush with the substrate |
| `LensRound` | Radius rounding a block lens's top edges (0 for sharp) | min(0.05, 0.1 × the lens's height) |
| `Fill` | `LedFill.Clear`, `Diffused` or `Phosphor` | `Clear` |
| `TopMark` | `ChipLedTopMark.None`, `Dot` or `Band`, on the lens top at the cathode end | `None` |
| `TopMarkSize` | The dot's diameter, or the band's width along X | A dot min(0.3, 0.3 × the lens top's smaller side); a band max(0.1, 0.12 × the lens top's length) |
| `BottomMark` | `ChipLedBottomMark.None`, `Bar`, `Triangle` or `Tab` | `Bar` |
| `BottomMarkSize` | The bar's width along X, the triangle's length, or the tab's side | A bar min(0.15, a quarter of the half-gap); a triangle min(0.6, the half-gap, 0.6W); a tab min(0.3, 0.4W, half the half-gap) |
| `AnodeFirst` | Whether pin 1 is the anode | `false` |
| `Name` | The part name | `LEDC{L}{W}X{A}` in the IPC-7351 style, with `-RV` for reverse-mount and `-RA` for right-angle parts, for example `LEDC1608X80` |

The marks:

- A **dot** sits in the corner of the lens top at the cathode end, toward +Y; a **band** runs
  across the lens top there. Both stay inside the round of the lens's top edges. A domed lens
  takes no top mark.
- A **bar** runs across the underside in the middle of the gap's cathode half. A **triangle** sits
  in the middle of the gap, pointing to the cathode as in the diode symbol. A **tab** is a square
  of plating on the cathode's underside termination, reaching toward the middle: it is part of
  the terminal, and of its contact.

A block lens as wide as the substrate is drafted at its ends only, as these lenses are moulded in
a strip and sawn. A narrower block lens is drafted all round by the same amount. A dome is a
circular arc `LensLength` across and A − substrate high, carried across the lens's width.

## Presets

`ChipLed.Standard(eia, height)` gives a top-emitting part with castellated ends, a clear block
lens and a bottom bar. `height` is the overall height, and defaults to the usual one. A thinner
part gets a thinner substrate, 0.4 × the height.

| EIA | L × W | Height | Substrate | Terminal length | Lens at its base | Castellation |
| --- | --- | --- | --- | --- | --- | --- |
| `"0603"` | 1.6 × 0.8 | 0.8 | 0.3 | 0.35 | 1.1 | ϕ0.3 |
| `"0805"` | 2.0 × 1.25 | 0.8 | 0.3 | 0.40 | 1.5 | ϕ0.3 |
| `"1206"` | 3.2 × 1.6 | 1.1 | 0.5 | 0.50 | 2.2 | ϕ0.4 |

These are representative values from the makers' drawings, not a standard. Makers differ in
lens size, termination lengths and marks, and in which end is pin 1. For a library, enter the
maker's drawing, as the examples below do.

<!-- example: ChipLedPreset -->
```csharp
// A diffused 0805 chip LED with a cathode dot on its lens.
ChipLed led = ChipLed.Standard("0805") with { Fill = LedFill.Diffused, TopMark = ChipLedTopMark.Dot };
ComponentModel model = led.Build();
```

## Full parameter set: top-emitting, castellated

This is the 0603 shown at the top of the page.

<!-- example: ChipLed0603 -->
```csharp
// A 0603 chip LED from its drawing: castellated ends, a clear lens 1.10 long at its base,
// and the cathode's underside termination drawn with a tab toward the middle.
var led = new ChipLed
{
    Name = "LEDC1608X80",
    Mounting = ChipLedMounting.Top,
    L = Dim.Range(1.50, 1.70, 1.60),
    W = Dim.Range(0.70, 0.90, 0.80),
    A = Dim.Range(0.70, 0.90, 0.80),
    SubstrateThickness = 0.28,
    TerminalLength = Dim.Range(0.30, 0.50, 0.40),
    TopTerminalLength = 0.40,
    NotchDiameter = 0.30,
    CoatThickness = 0.03,
    Lens = ChipLedLens.Block,
    LensLength = 1.10,
    LensTopLength = 0.95,
    LensWidth = 0.80,
    LensRound = 0.10,
    Fill = LedFill.Clear,
    TopMark = ChipLedTopMark.None,
    BottomMark = ChipLedBottomMark.Tab,
    BottomMarkSize = 0.25,
    AnodeFirst = false,
};
ComponentModel model = led.Build();
```

## Full parameter set: anode first

![A 0805 chip LED numbered anode first, from six views](images/chip-led-0805.png)

This maker marks the cathode end on top with green solder mask on the substrate, under the clear
lens. The model leaves it out, since the lens is drawn opaque; the triangle underneath marks the
polarity.

<!-- example: ChipLed0805 -->
```csharp
// A 2.0 x 1.25 chip LED from its drawing, numbered as its maker numbers it: pin 1 the
// anode. Plain ends, a clear lens 1.3 long at its base and 1.2 at its top, and a triangle
// underneath pointing to the cathode.
var led = new ChipLed
{
    Name = "LEDC2012X75",
    Mounting = ChipLedMounting.Top,
    L = Dim.Range(1.90, 2.10, 2.00),
    W = Dim.Range(1.15, 1.35, 1.25),
    A = Dim.Range(0.65, 0.85, 0.75),
    SubstrateThickness = 0.25,
    TerminalLength = Dim.Range(0.30, 0.50, 0.40),
    TopTerminalLength = 0.40,
    NotchDiameter = 0,
    CoatThickness = 0.03,
    Lens = ChipLedLens.Block,
    LensLength = 1.30,
    LensTopLength = 1.20,
    LensWidth = 1.25,
    LensRound = 0.03,
    Fill = LedFill.Clear,
    TopMark = ChipLedTopMark.None,
    BottomMark = ChipLedBottomMark.Triangle,
    BottomMarkSize = 0.50,
    AnodeFirst = true,
};
ComponentModel model = led.Build();
```

## Full parameter set: reverse-mount

![A reverse-mount chip LED, its lens below the board, from six views](images/chip-led-reverse.png)

<!-- example: ChipLedReverse -->
```csharp
// A reverse-mount chip LED from its drawing: the lens goes down through a hole in the
// board, and the part solders by the terminations on its lens face.
var led = new ChipLed
{
    Name = "LEDC3412X110-RV",
    Mounting = ChipLedMounting.Reverse,
    L = Dim.Range(3.30, 3.50, 3.40),
    W = Dim.Range(1.15, 1.35, 1.25),
    A = Dim.Range(1.00, 1.20, 1.10),
    SubstrateThickness = 0.30,
    TerminalLength = Dim.Range(0.35, 0.65, 0.50),
    TopTerminalLength = Dim.Range(0.35, 0.65, 0.50),
    NotchDiameter = 0,
    CoatThickness = 0.03,
    Lens = ChipLedLens.Block,
    LensLength = 1.20,
    LensTopLength = 1.10,
    LensWidth = 1.25,
    LensRound = 0.05,
    Fill = LedFill.Clear,
    TopMark = ChipLedTopMark.None,
    BottomMark = ChipLedBottomMark.Bar,
    BottomMarkSize = 0.20,
    AnodeFirst = false,
};
ComponentModel model = led.Build();
```

## Full parameter set: right-angle

![A right-angle chip LED with a domed lens, standing on its edge, from six views](images/chip-led-right-angle.png)

<!-- example: ChipLedRightAngle -->
```csharp
// A right-angle chip LED from its drawing: a 3.2 x 1.0 substrate standing on its edge,
// a clear domed lens 2.6 long on its face, shining along the board.
var led = new ChipLed
{
    Name = "LEDC3210X150-RA",
    Mounting = ChipLedMounting.RightAngle,
    L = Dim.Range(3.10, 3.30, 3.20),
    W = Dim.Range(0.90, 1.10, 1.00),
    A = Dim.Range(1.40, 1.60, 1.50),
    SubstrateThickness = 0.50,
    TerminalLength = 0.30,
    TopTerminalLength = 0.30,
    NotchDiameter = 0,
    CoatThickness = 0.03,
    Lens = ChipLedLens.Dome,
    LensLength = 2.60,
    LensWidth = 1.00,
    Fill = LedFill.Clear,
    TopMark = ChipLedTopMark.None,
    BottomMark = ChipLedBottomMark.Bar,
    BottomMarkSize = 0.15,
    AnodeFirst = false,
};
ComponentModel model = led.Build();
```

Standing on its edge, each termination touches the board only along the edge of its plating: a
thin C-shaped contact. The solder fillet forms up the termination's end and its bands.

## What the build rejects

- A substrate as thick as the part, terminations that meet in the middle, or plating a third of
  the substrate or half the terminations thick.
- A castellation that does not fit inside the terminations' bands and the width.
- A lens longer or wider than the substrate, a block lens wider at its top than its base or with
  no top left, a lens round a third of the lens's height or top, or a dome more than a half round.
- A top mark on a domed lens, or a mark that does not fit its place.
- `Fill = LedFill.None`: a chip LED always has its lens.
- An unknown preset size.

## Not yet inputtable

- Castellations at the corners (quarter rounds), as some right-angle parts have, or more than one
  per end.
- Terminations narrower than the substrate, or plated only on the underside.
- Printed marks on the substrate rather than the lens, and solder-mask stripes. Marks under a
  clear lens would not show: appearances are opaque.
- The die and bond wires under a clear lens; renders do not show through it.
- Multi-colour (bi-colour, RGB) chip LEDs with three or four terminations.
